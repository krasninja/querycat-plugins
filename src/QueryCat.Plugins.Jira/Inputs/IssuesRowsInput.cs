using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using RestSharp;
using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Jira.Utils;

namespace QueryCat.Plugins.Jira.Inputs;

/// <summary>
/// Issues. Supports the status update: the transition to the new status is performed.
/// </summary>
/// <remarks>
/// https://developer.atlassian.com/cloud/jira/platform/rest/v3/api-group-issues/#api-rest-api-3-issue-issueidorkey-get.
/// https://github.com/turbot/steampipe-plugin-jira/blob/main/jira/table_jira_issue.go.
/// </remarks>
internal sealed class IssuesRowsInput : AsyncEnumerableRowsInput<JsonNode>, IRowsInputUpdate
{
    private readonly IExecutionThread _thread;

    private string _siteUrl = string.Empty;

    private JsonNode? _currentIssue;

    private IssuesRowsInput(IExecutionThread thread)
    {
        _thread = thread;
    }

    [SafeFunction]
    [Description("Issues are the building blocks of any Jira project.")]
    [FunctionSignature("jira_issue(): object<IRowsInput>")]
    public static VariantValue JiraIssueFunction(IExecutionThread thread)
    {
        return VariantValue.CreateFromObject(new IssuesRowsInput(thread));
    }

    public static void InitializeBasicFields(ClassRowsFrameBuilder<JsonNode> builder, Func<string> getSiteUrl)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetValueByPath("id").AsString, "The issue identifier.")
            .AddProperty("key", p => p.GetValueByPath("key").AsString, "The issue key.")
            .AddProperty("jira_url", p => GetIssueUrl(p, getSiteUrl()), "The issue URL in the Jira web interface.")
            .AddProperty("project_key", p => p.GetValueByPath("fields.project.key").AsString, "The issue project key.")
            .AddProperty("project_name", p => p.GetValueByPath("fields.project.name").AsString, "The issue project name.")
            .AddProperty("status", p => p.GetValueByPath("fields.status.name").AsString, "The issue status.")
            .AddProperty("status_id", p => p.GetValueByPath("fields.status.id").AsString, "The issue status identifier.")
            .AddProperty("created", p => p.GetValueByPath("fields.created").AsTimestamp, "The issue creation date and time.")
            .AddProperty("creator_account_id", p => p.GetValueByPath("fields.creator.accountId").AsString, "The issue creator account identifier.")
            .AddProperty("creator_display_name", p => p.GetValueByPath("fields.creator.displayName").AsString, "The issue creator name.")
            .AddProperty("reporter_account_id", p => p.GetValueByPath("fields.reporter.accountId").AsString, "The issue reporter account identifier.")
            .AddProperty("reporter_display_name", p => p.GetValueByPath("fields.reporter.displayName").AsString, "The issue reporter name.")
            .AddProperty("summary", p => p.GetValueByPath("fields.summary").AsString, "The issue summary.")
            .AddProperty("priority", p => p.GetValueByPath("fields.priority.name").AsString, "The issue priority.")
            .AddProperty("priority_id", p => p.GetValueByPath("fields.priority.id").AsString, "The issue priority identifier.");
    }

    /// <summary>
    /// Get the issue URL in the Jira web interface (for example, https://your-domain.atlassian.net/browse/KEY-1).
    /// The site URL from the plugin configuration is used, because with OAuth2 the "self" property points to
    /// the API gateway (https://api.atlassian.com/ex/jira/{cloudId}) instead of the site. If the site URL is
    /// not set, it is derived from the "self" REST API URL.
    /// </summary>
    private static string GetIssueUrl(JsonNode node, string siteUrl)
    {
        var key = node.GetValueByPath("key").AsString;
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }
        var baseUrl = siteUrl;
        if (string.IsNullOrEmpty(baseUrl))
        {
            var self = node.GetValueByPath("self").AsString;
            if (string.IsNullOrEmpty(self))
            {
                return string.Empty;
            }
            var restIndex = self.IndexOf("/rest/", StringComparison.OrdinalIgnoreCase);
            baseUrl = restIndex >= 0 ? self[..restIndex] : self;
        }
        return $"{baseUrl.TrimEnd('/')}/browse/{key}";
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        InitializeBasicFields(builder, () => _siteUrl);
        builder
            .AddProperty("description", p => p.GetValueByPath("renderedFields.description").AsString, "The issue description.")
            .AddKeyColumn("key", isRequired: true);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var config = await General.GetConfigurationAsync(_thread, cancellationToken);
        _siteUrl = config.BasePath;
        var request = new RestRequest("issue/{key}")
            .AddUrlSegment("key", GetKeyColumnValue("key").AsString)
            .AddQueryParameter("expand", "renderedFields");
        var list = fetcher.FetchOneAsync(
            async ct => (await config.Client.GetAsync(request, ct)).ToJson(), cancellationToken);
        await foreach (var item in list)
        {
            _currentIssue = item;
            yield return item;
        }
        _currentIssue = null;
    }

    #region Update

    /// <inheritdoc />
    /// <remarks>
    /// Jira does not allow to set the status directly. We should find the transition that leads to the status
    /// and perform it.
    /// https://developer.atlassian.com/cloud/jira/platform/rest/v3/api-group-issues/#api-rest-api-3-issue-issueidorkey-transitions-post.
    /// </remarks>
    public async ValueTask<ErrorCode> UpdateValueAsync(int columnIndex, VariantValue value, CancellationToken cancellationToken = default)
    {
        // The field of the status object to compare the new value with.
        string statusField;
        switch (Columns[columnIndex].Name)
        {
            case "status":
                statusField = "name";
                break;
            case "status_id":
                statusField = "id";
                break;
            default:
                return ErrorCode.NotSupported;
        }
        if (_currentIssue == null)
        {
            return ErrorCode.NoData;
        }

        var newStatus = value.IsNull ? string.Empty : value.AsString.Trim();
        if (string.IsNullOrEmpty(newStatus))
        {
            throw new QueryCatException("The issue status cannot be empty.");
        }
        if (IsSameStatus(_currentIssue.GetValueByPath("fields.status." + statusField), newStatus))
        {
            return ErrorCode.OK;
        }

        var issueKey = _currentIssue.GetValueByPath("key").AsString;
        using var config = await General.GetConfigurationAsync(_thread, cancellationToken);
        var transitions = await IssueTransitionsRowsInput.GetTransitionsAsync(config.Client, issueKey, cancellationToken);
        var transition = transitions.FirstOrDefault(t => IsSameStatus(t.GetValueByPath("to." + statusField), newStatus));
        if (transition == null)
        {
            throw new QueryCatException(
                $"Cannot change the status of the issue '{issueKey}' to '{newStatus}'. "
                + $"Available statuses: {FormatStatuses(transitions)}.");
        }

        var body = new JsonObject
        {
            ["transition"] = new JsonObject
            {
                ["id"] = transition.GetValueByPath("id").AsString,
            },
        };
        var request = new RestRequest("issue/{key}/transitions", Method.Post)
            .AddUrlSegment("key", issueKey)
            .AddParameter("application/json", body.ToJsonString(), ParameterType.RequestBody);
        (await config.Client.ExecuteAsync(request, cancellationToken)).EnsureSuccess();

        // Keep the current row actual, so the same status is not applied twice if both "status" and "status_id" are set.
        _currentIssue["fields"]!["status"] = transition["to"]!.DeepClone();
        return ErrorCode.OK;
    }

    private static bool IsSameStatus(VariantValue status, string newStatus)
        => !status.IsNull && string.Equals(status.AsString, newStatus, StringComparison.OrdinalIgnoreCase);

    private static string FormatStatuses(IReadOnlyList<JsonNode> transitions)
        => transitions.Count == 0
            ? "none (check the 'Transition issues' project permission)"
            : string.Join(", ", transitions
                .Select(t => $"{t.GetValueByPath("to.name").AsString} ({t.GetValueByPath("to.id").AsString})")
                .Distinct());

    #endregion
}
