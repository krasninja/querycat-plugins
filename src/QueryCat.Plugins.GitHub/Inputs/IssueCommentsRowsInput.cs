using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub issue comments input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/commits/comments.
/// </remarks>
internal sealed class IssueCommentsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub comments for the specific issue.")]
    [FunctionSignature("github_issue_comments(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubIssueCommentsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new IssueCommentsRowsInput(token));
    }

    public IssueCommentsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetInteger("id"), "Comment id.")
            .AddProperty("issue_number", p => GetKeyColumnValue("issue_number"), "Issue number.")
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("body", p => p.GetString("body"), "Comment body.")
            .AddProperty("url", p => p.GetString("url"), "Comment URL.")
            .AddProperty("created_by_id", p => p.GetInteger("user.id"), "User id who created the comment.")
            .AddProperty("created_by_login", p => p.GetString("user.login"), "User login who created the comment.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "Date of comment creation.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "Date of comment update.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("issue_number", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var issueNumber = GetKeyColumnValue("issue_number").ToInt32();
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/issues/{issueNumber}/comments"), cancellationToken: cancellationToken);
    }
}
