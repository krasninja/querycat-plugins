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
/// Issue transitions.
/// </summary>
/// <remarks>
/// https://developer.atlassian.com/cloud/jira/platform/rest/v3/api-group-issues/#api-rest-api-3-issue-issueidorkey-transitions-get.
/// </remarks>
internal sealed class IssueTransitionsRowsInput : AsyncEnumerableRowsInput<JsonNode>
{
    private readonly IExecutionThread _thread;

    private IssueTransitionsRowsInput(IExecutionThread thread)
    {
        _thread = thread;
    }

    [SafeFunction]
    [Description("Get the transitions (available statuses) the current user can perform on the issue.")]
    [FunctionSignature("jira_issue_transitions(): object<IRowsInput>")]
    public static VariantValue JiraIssueTransitionsFunction(IExecutionThread thread)
    {
        return VariantValue.CreateFromObject(new IssueTransitionsRowsInput(thread));
    }

    /// <summary>
    /// Get the transitions that the current user can perform on the issue in its current status.
    /// </summary>
    /// <param name="client">REST client.</param>
    /// <param name="issueKey">Issue key or identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Transitions.</returns>
    internal static async Task<IReadOnlyList<JsonNode>> GetTransitionsAsync(RestClient client, string issueKey,
        CancellationToken cancellationToken)
    {
        var request = new RestRequest("issue/{key}/transitions")
            .AddUrlSegment("key", issueKey);
        var response = await client.ExecuteAsync(request, cancellationToken);
        response.EnsureSuccess();
        return response.ToJson()["transitions"]!.AsArray().Select(n => n!).ToList();
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetValueByPath("id").AsString, "The transition identifier.")
            .AddProperty("name", p => p.GetValueByPath("name").AsString, "The transition name.")
            .AddProperty("issue_key", DataType.String, _ => GetKeyColumnValue("issue_key"), "The issue key.")
            .AddProperty("status", p => p.GetValueByPath("to.name").AsString, "The issue status after the transition.")
            .AddProperty("status_id", p => p.GetValueByPath("to.id").AsString, "The issue status identifier after the transition.")
            .AddProperty("status_category", p => p.GetValueByPath("to.statusCategory.name").AsString, "The category of the issue status after the transition.")
            .AddProperty("has_screen", DataType.Boolean, p => p.GetValueByPath("hasScreen"), "Does the transition have a screen. The screen can have required fields.")
            .AddKeyColumn("issue_key", isRequired: true);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var config = await General.GetConfigurationAsync(_thread, cancellationToken);
        var issueKey = GetKeyColumnValue("issue_key").AsString;
        var list = fetcher.FetchAllAsync(
            async ct => await GetTransitionsAsync(config.Client, issueKey, ct), cancellationToken);
        await foreach (var item in list)
        {
            yield return item;
        }
    }
}
