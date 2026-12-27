using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using RestSharp;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Jira.Utils;

namespace QueryCat.Plugins.Jira.Inputs;

/// <summary>
/// Issues.
/// </summary>
/// <remarks>
/// https://developer.atlassian.com/cloud/jira/platform/rest/v3/api-group-issues/#api-rest-api-3-issue-issueidorkey-get.
/// https://github.com/turbot/steampipe-plugin-jira/blob/main/jira/table_jira_issue.go.
/// </remarks>
internal sealed class IssuesRowsInput : AsyncEnumerableRowsInput<JsonNode>
{
    private readonly IExecutionThread _thread;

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

    public static void InitializeBasicFields(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetValueByPath("id").AsString, "The issue identifier.")
            .AddProperty("key", p => p.GetValueByPath("key").AsString, "The issue key.")
            .AddProperty("jira_url", GetIssueUrl, "The issue URL in the Jira web interface.")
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
    /// Get the issue URL in the Jira web interface. The "self" property contains the REST API URL
    /// (for example, https://your-domain.atlassian.net/rest/api/3/issue/10002), so the site URL
    /// is taken from it and combined with the issue key.
    /// </summary>
    private static string GetIssueUrl(JsonNode node)
    {
        var self = node.GetValueByPath("self").AsString;
        var key = node.GetValueByPath("key").AsString;
        if (string.IsNullOrEmpty(self) || string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }
        var restIndex = self.IndexOf("/rest/", StringComparison.OrdinalIgnoreCase);
        var baseUrl = restIndex >= 0 ? self[..restIndex] : self;
        return $"{baseUrl.TrimEnd('/')}/browse/{key}";
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        InitializeBasicFields(builder);
        builder
            .AddProperty("description", p => p.GetValueByPath("renderedFields.description").AsString, "The issue description.")
            .AddKeyColumn("key", isRequired: true);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var config = await General.GetConfigurationAsync(_thread, cancellationToken);
        var request = new RestRequest("issue/{key}")
            .AddUrlSegment("key", GetKeyColumnValue("key").AsString)
            .AddQueryParameter("expand", "renderedFields");
        var list = fetcher.FetchOneAsync(
            async ct => (await config.Client.GetAsync(request, ct)).ToJson(), cancellationToken);
        await foreach (var item in list)
        {
            yield return item;
        }
    }
}
