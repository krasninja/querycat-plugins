using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub list timeline events for an issue.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/issues/timeline.
/// </remarks>
internal sealed class IssueTimelineRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub timeline for the specific issue.")]
    [FunctionSignature("github_issue_timeline(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubIssueTimelineFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new IssueTimelineRowsInput(token));
    }

    public IssueTimelineRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetInteger("id"), "Timeline id.")
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("event", p => p.GetString("event"), "Event.")
            .AddProperty("label_name", p => p.GetString("label.name"), "Label name.")
            .AddProperty("commit_id", p => p.GetString("commit_id"), "The related commit identifier.")
            .AddProperty("actor_login", p => p.GetString("actor.login"), "Actor login.")
            .AddProperty("actor_email", p => p.GetString("actor.email"), "Actor email.")
            .AddProperty("assignee_login", p => p.GetString("assignee.login"), "Assignee login.")
            .AddProperty("assignee_email", p => p.GetString("assignee.email"), "Assignee email.")
            .AddProperty("number", DataType.Integer, _ => GetKeyColumnValue("number"), "Issue or pull request number.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "Creation date and time.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("number", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var number = GetKeyColumnValue("number").ToInt32();
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/issues/{number}/timeline"), cancellationToken: cancellationToken);
    }
}
