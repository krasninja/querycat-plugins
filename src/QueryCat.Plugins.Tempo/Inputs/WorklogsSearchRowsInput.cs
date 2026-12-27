using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using RestSharp;
using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Tempo.Utils;

namespace QueryCat.Plugins.Tempo.Inputs;

/// <summary>
/// Search Tempo worklogs.
/// </summary>
/// <remarks>
/// https://apidocs.tempo.io/#tag/Worklogs/operation/searchWorklogs.
/// </remarks>
internal sealed class WorklogsSearchRowsInput : AsyncEnumerableRowsInput<JsonNode>
{
    private readonly IExecutionThread _thread;

    private WorklogsSearchRowsInput(IExecutionThread thread)
    {
        _thread = thread;
    }

    [SafeFunction]
    [Description("Search Tempo worklogs by authors, issues, projects and date range.")]
    [FunctionSignature("tempo_worklogs_search(): object<IRowsInput>")]
    public static VariantValue TempoWorklogsSearchFunction(IExecutionThread thread)
    {
        return VariantValue.CreateFromObject(new WorklogsSearchRowsInput(thread));
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        WorklogsRowsInput.InitializeBasicFields(builder);
        builder
            .AddKeyColumn("author_ids", isRequired: false)
            .AddKeyColumn("issue_ids", isRequired: false)
            .AddKeyColumn("project_ids", isRequired: false)
            .AddKeyColumn("from", isRequired: false)
            .AddKeyColumn("to", isRequired: false)
            .AddKeyColumn("updated_from", isRequired: false);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var config = await General.GetConfigurationAsync(_thread, cancellationToken);
        fetcher.Limit = 1000;

        var body = new JsonObject();
        var authorIds = GetKeyColumnValue("author_ids");
        if (!authorIds.IsNull)
        {
            body["authorIds"] = ToJsonArray(authorIds.AsString);
        }
        var issueIds = GetKeyColumnValue("issue_ids");
        if (!issueIds.IsNull)
        {
            body["issueIds"] = ToInt64JsonArray(issueIds.AsString, "issue_ids");
        }
        var projectIds = GetKeyColumnValue("project_ids");
        if (!projectIds.IsNull)
        {
            body["projectIds"] = ToInt64JsonArray(projectIds.AsString, "project_ids");
        }
        var from = GetKeyColumnValue("from");
        if (!from.IsNull)
        {
            body["from"] = from.AsString;
        }
        var to = GetKeyColumnValue("to");
        if (!to.IsNull)
        {
            body["to"] = to.AsString;
        }
        var updatedFrom = GetKeyColumnValue("updated_from");
        if (!updatedFrom.IsNull)
        {
            body["updatedFrom"] = updatedFrom.AsString;
        }
        var jsonBody = body.ToJsonString();

        var offset = 0;
        var list = fetcher.FetchUntilHasMoreAsync(async ct =>
        {
            var request = new RestRequest("worklogs/search", Method.Post)
                .AddQueryParameter("offset", offset)
                .AddQueryParameter("limit", fetcher.Limit)
                .AddParameter("application/json", jsonBody, ParameterType.RequestBody);
            var json = (await config.Client.ExecuteAsync(request, ct)).ToJson();
            var results = WorklogsRowsInput.GetResults(json).ToList();
            // The server can return less items than requested, so advance by the actual count.
            offset += results.Count;
            return (results, WorklogsRowsInput.HasNextPage(json));
        }, cancellationToken);
        await foreach (var item in list)
        {
            yield return item;
        }
    }

    private static JsonArray ToJsonArray(string value)
    {
        var array = new JsonArray();
        foreach (var part in value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            array.Add((JsonNode?)JsonValue.Create(part));
        }
        return array;
    }

    private static JsonArray ToInt64JsonArray(string value, string columnName)
    {
        var array = new JsonArray();
        foreach (var part in value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!long.TryParse(part, out var id))
            {
                throw new QueryCatException($"Invalid '{columnName}' value: '{part}' is not an integer.");
            }
            array.Add((JsonNode?)JsonValue.Create(id));
        }
        return array;
    }
}
