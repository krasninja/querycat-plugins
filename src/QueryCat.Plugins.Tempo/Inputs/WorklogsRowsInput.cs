using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Data;
using RestSharp;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Tempo.Utils;

namespace QueryCat.Plugins.Tempo.Inputs;

/// <summary>
/// Tempo worklogs. Supports reading, inserting (POST /worklogs), updating (PUT /worklogs/{id})
/// and deleting (DELETE /worklogs/{id}) worklogs.
/// </summary>
/// <remarks>
/// https://apidocs.tempo.io/#tag/Worklogs/operation/getWorklogs.
/// </remarks>
internal sealed class WorklogsRowsInput : AsyncEnumerableRowsInput<JsonNode>, IRowsInputUpdate, IRowsInputDelete, IRowsOutput
{
    private readonly IExecutionThread _thread;
    private TempoConfiguration? _configuration;
    private int _deletedRowsInPage;

    private WorklogsRowsInput(IExecutionThread thread)
    {
        _thread = thread;
    }

    [SafeFunction]
    [Description("Get Tempo worklogs. Can be filtered by worklog id, user account id, issue id, project id and date range.")]
    [FunctionSignature("tempo_worklogs(): object<IRowsInput>")]
    public static VariantValue TempoWorklogsFunction(IExecutionThread thread)
    {
        return VariantValue.CreateFromObject(new WorklogsRowsInput(thread));
    }

    /// <summary>
    /// Add worklog columns shared by all worklog inputs.
    /// </summary>
    /// <param name="builder">Rows frame builder.</param>
    public static void InitializeBasicFields(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("tempo_worklog_id", p => p.GetValueByPath("tempoWorklogId").AsInteger, "The worklog identifier in Tempo.")
            .AddProperty("issue_id", p => p.GetValueByPath("issue.id").AsInteger, "The Jira issue identifier.")
            .AddProperty("issue_key", p => p.GetValueByPath("issue.key").AsString, "The Jira issue key.")
            .AddProperty("author_account_id", p => p.GetValueByPath("author.accountId").AsString, "The worklog author Jira account identifier.")
            .AddProperty("time_spent_seconds", p => p.GetValueByPath("timeSpentSeconds").AsInteger, "The total time spent in seconds.")
            .AddProperty("billable_seconds", p => p.GetValueByPath("billableSeconds").AsInteger, "The billable time in seconds.")
            .AddProperty("start_date", p => p.GetValueByPath("startDate").AsString, "The worklog start date (yyyy-MM-dd).")
            .AddProperty("start_time", p => p.GetValueByPath("startTime").AsString, "The worklog start time (HH:mm:ss).")
            .AddProperty("start_date_time_utc", p => p.GetValueByPath("startDateTimeUtc").AsTimestamp, "The worklog start date and time in UTC.")
            .AddProperty("description", p => p.GetValueByPath("description").AsString, "The worklog description.")
            .AddProperty("remaining_estimate_seconds", p => p.GetValueByPath("remainingEstimateSeconds").AsInteger,
                "The remaining estimate in seconds. Can be set on insert and update, but is not returned by Tempo.")
            .AddProperty("created_at", p => p.GetValueByPath("createdAt").AsTimestamp, "The date and time when the worklog was created.")
            .AddProperty("updated_at", p => p.GetValueByPath("updatedAt").AsTimestamp, "The date and time when the worklog was last updated.");
    }

    /// <summary>
    /// Get worklog items from a pageable response.
    /// </summary>
    /// <param name="json">Pageable response.</param>
    /// <returns>Worklogs.</returns>
    internal static IEnumerable<JsonNode> GetResults(JsonNode json)
        => json["results"]!.AsArray().Select(n => n!);

    /// <summary>
    /// Check if a pageable response has the next page.
    /// </summary>
    /// <param name="json">Pageable response.</param>
    /// <returns>True if the next page exists.</returns>
    internal static bool HasNextPage(JsonNode json)
        => json["metadata"]?["next"] != null;

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        InitializeBasicFields(builder);
        builder
            .AddKeyColumn("tempo_worklog_id", isRequired: false)
            .AddKeyColumn("account_id", isRequired: false)
            .AddKeyColumn("issue_id", isRequired: false)
            .AddKeyColumn("project_id", isRequired: false)
            .AddKeyColumn("from", isRequired: false)
            .AddKeyColumn("to", isRequired: false)
            .AddKeyColumn("updated_from", isRequired: false);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var config = await GetConfigurationAsync(cancellationToken);
        fetcher.Limit = 1000;
        _deletedRowsInPage = 0;

        // Single worklog by its identifier.
        var worklogId = GetKeyColumnValue("tempo_worklog_id");
        if (!worklogId.IsNull)
        {
            var single = fetcher.FetchOneAsync(async ct =>
            {
                var request = new RestRequest("worklogs/{id}")
                    .AddUrlSegment("id", General.GetRequiredInteger(worklogId, "tempo_worklog_id"));
                return (await config.Client.ExecuteAsync(request, ct)).ToJson();
            }, cancellationToken);
            await foreach (var item in single)
            {
                yield return item;
            }
            yield break;
        }

        // Worklogs of the specific user or general worklogs search with filters.
        var accountId = GetKeyColumnValue("account_id");
        var issueId = GetKeyColumnValue("issue_id");
        var projectId = GetKeyColumnValue("project_id");
        var from = GetKeyColumnValue("from");
        var to = GetKeyColumnValue("to");
        var updatedFrom = GetKeyColumnValue("updated_from");
        var offset = 0;
        var lastPageSize = 0;
        var list = fetcher.FetchUntilHasMoreAsync(async ct =>
        {
            // Advance by the actual previous page size: the server can return less items than
            // requested. Deleted rows disappear from the server result set, so do not count them.
            offset += lastPageSize - _deletedRowsInPage;
            _deletedRowsInPage = 0;
            var request = accountId.IsNull
                ? new RestRequest("worklogs")
                : new RestRequest("worklogs/user/{accountId}").AddUrlSegment("accountId", accountId.AsString);
            request
                .AddQueryParameter("offset", offset)
                .AddQueryParameter("limit", fetcher.Limit);
            if (!from.IsNull)
            {
                request.AddQueryParameter("from", from.AsString);
            }
            if (!to.IsNull)
            {
                request.AddQueryParameter("to", to.AsString);
            }
            if (!updatedFrom.IsNull)
            {
                request.AddQueryParameter("updatedFrom", updatedFrom.AsString);
            }
            if (accountId.IsNull)
            {
                if (!issueId.IsNull)
                {
                    request.AddQueryParameter("issueId", General.GetRequiredInteger(issueId, "issue_id"));
                }
                if (!projectId.IsNull)
                {
                    request.AddQueryParameter("projectId", General.GetRequiredInteger(projectId, "project_id"));
                }
            }
            var json = (await config.Client.ExecuteAsync(request, ct)).ToJson();
            var results = GetResults(json).ToList();
            lastPageSize = results.Count;
            return (results, HasNextPage(json));
        }, cancellationToken);
        await foreach (var item in list)
        {
            yield return item;
        }
    }

    #region Update and delete

    /// <summary>
    /// Writable columns mapped to the worklog request body fields.
    /// </summary>
    private static readonly Dictionary<string, string> WriteFields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["issue_id"] = "issueId",
        ["author_account_id"] = "authorAccountId",
        ["start_date"] = "startDate",
        ["start_time"] = "startTime",
        ["time_spent_seconds"] = "timeSpentSeconds",
        ["billable_seconds"] = "billableSeconds",
        ["description"] = "description",
        ["remaining_estimate_seconds"] = "remainingEstimateSeconds",
    };

    private readonly Dictionary<int, VariantValue> _pendingUpdates = new();

    /// <inheritdoc />
    public ValueTask<ErrorCode> UpdateValueAsync(int columnIndex, VariantValue value, CancellationToken cancellationToken = default)
    {
        var columnName = Columns[columnIndex].Name;
        // The worklog issue cannot be changed by the update API.
        if (!WriteFields.ContainsKey(columnName) || columnName.Equals("issue_id", StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult(ErrorCode.NotSupported);
        }
        _pendingUpdates[columnIndex] = value;
        return ValueTask.FromResult(ErrorCode.OK);
    }

    /// <inheritdoc />
    public override async ValueTask<bool> ReadNextAsync(CancellationToken cancellationToken = default)
    {
        // Apply the accumulated updates of the current row before moving to the next one.
        await FlushUpdatesAsync(cancellationToken);
        return await base.ReadNextAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        await FlushUpdatesAsync(cancellationToken);
        await base.CloseAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<ErrorCode> DeleteAsync(CancellationToken cancellationToken = default)
    {
        var worklogId = GetCurrentRequiredInteger("tempo_worklog_id");
        var config = await GetConfigurationAsync(cancellationToken);
        var request = new RestRequest("worklogs/{id}", Method.Delete)
            .AddUrlSegment("id", worklogId);
        var response = await config.Client.ExecuteAsync(request, cancellationToken);
        response.EnsureSuccess();
        _deletedRowsInPage++;
        return ErrorCode.OK;
    }

    private async ValueTask FlushUpdatesAsync(CancellationToken cancellationToken)
    {
        if (_pendingUpdates.Count == 0)
        {
            return;
        }
        try
        {
            var worklogId = GetCurrentRequiredInteger("tempo_worklog_id");
            // The update API replaces the whole worklog, so start with the current row values.
            var body = new JsonObject();
            foreach (var (columnName, fieldName) in WriteFields)
            {
                if (columnName.Equals("issue_id", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var columnIndex = this.GetColumnIndexByName(columnName);
                if (columnIndex >= 0 && ReadValue(columnIndex, out var current) == ErrorCode.OK && !current.IsNull)
                {
                    body[fieldName] = ToJsonNode(current, Columns[columnIndex].DataType);
                }
            }
            foreach (var (columnIndex, value) in _pendingUpdates)
            {
                body[WriteFields[Columns[columnIndex].Name]] = ToJsonNode(value, Columns[columnIndex].DataType);
            }
            RequireField(body, "authorAccountId", "author_account_id");
            RequireField(body, "startDate", "start_date");
            RequireField(body, "timeSpentSeconds", "time_spent_seconds");

            var config = await GetConfigurationAsync(cancellationToken);
            var request = new RestRequest("worklogs/{id}", Method.Put)
                .AddUrlSegment("id", worklogId)
                .AddParameter("application/json", body.ToJsonString(), ParameterType.RequestBody);
            (await config.Client.ExecuteAsync(request, cancellationToken)).ToJson();
        }
        finally
        {
            _pendingUpdates.Clear();
        }
    }

    #endregion

    #region Insert

    /// <inheritdoc />
    public RowsOutputOptions Options { get; } = new();

    /// <inheritdoc />
    public async ValueTask<ErrorCode> WriteValuesAsync(VariantValue[] values, CancellationToken cancellationToken = default)
    {
        var columns = QueryContext.QueryInfo.Columns;
        var body = new JsonObject();
        for (var i = 0; i < values.Length && i < columns.Length; i++)
        {
            if (WriteFields.TryGetValue(columns[i].Name, out var fieldName))
            {
                body[fieldName] = ToJsonNode(values[i], columns[i].DataType);
            }
        }
        RequireField(body, "issueId", "issue_id");
        RequireField(body, "authorAccountId", "author_account_id");
        RequireField(body, "startDate", "start_date");
        RequireField(body, "timeSpentSeconds", "time_spent_seconds");

        var config = await GetConfigurationAsync(cancellationToken);
        var request = new RestRequest("worklogs", Method.Post)
            .AddParameter("application/json", body.ToJsonString(), ParameterType.RequestBody);
        (await config.Client.ExecuteAsync(request, cancellationToken)).ToJson();
        return ErrorCode.OK;
    }

    #endregion

    private async ValueTask<TempoConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
        => _configuration ??= await General.GetConfigurationAsync(_thread, cancellationToken);

    private long GetCurrentRequiredInteger(string columnName)
    {
        var columnIndex = this.GetColumnIndexByName(columnName);
        if (columnIndex < 0 || ReadValue(columnIndex, out var value) != ErrorCode.OK)
        {
            throw new QueryCatException($"Cannot read '{columnName}' of the current worklog row.");
        }
        return General.GetRequiredInteger(value, columnName);
    }

    private static JsonNode? ToJsonNode(VariantValue value, DataType dataType)
    {
        if (value.IsNull)
        {
            return null;
        }
        return dataType == DataType.Integer
            ? JsonValue.Create(value.AsInteger)
            : JsonValue.Create(value.AsString);
    }

    private static void RequireField(JsonObject body, string fieldName, string columnName)
    {
        if (body[fieldName] == null)
        {
            throw new QueryCatException($"The '{columnName}' value is required by the Tempo API.");
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _configuration?.Dispose();
            _configuration = null;
        }
        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _configuration?.Dispose();
        _configuration = null;
    }
}
