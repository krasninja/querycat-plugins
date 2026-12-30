using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub pull request comments input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/comments.
/// </remarks>
internal sealed class PullRequestCommentsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub comments for the specific pull request.")]
    [FunctionSignature("github_pull_comments(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPullRequestCommentsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PullRequestCommentsRowsInput(token));
    }

    public PullRequestCommentsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetInteger("id"), "Comment id.")
            .AddProperty("pull_review_id", p => p.GetInteger("pull_request_review_id"), "Pull request review id.")
            .AddProperty("pull_number", DataType.Integer, _ => GetKeyColumnValue("pull_number"), "Pull request number.")
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("body", p => p.GetString("body"), "Comment body.")
            .AddProperty("url", p => p.GetString("html_url"), "Comment URL.")
            .AddProperty("path", p => p.GetString("path"), "Relative path of the file the comment is about.")
            .AddProperty("commit_id", p => p.GetString("commit_id"), "Commit id.")
            .AddProperty("original_commit_id", p => p.GetString("original_commit_id"), "Original commit id.")
            .AddProperty("diff_hunk", p => p.GetString("diff_hunk"), "Diff hunk the comment is about.")
            .AddProperty("in_reply_to_id", p => p.GetInteger("in_reply_to_id"), "Id of the comment this comment replies to.")
            .AddProperty("position", p => p.GetInteger("position"), "Comment position.")
            .AddProperty("created_by_id", p => p.GetInteger("user.id"), "User id who created the comment.")
            .AddProperty("created_by_login", p => p.GetString("user.login"), "User login who created the comment.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "Date of comment creation.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "Date of comment update.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("pull_number", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var pullNumber = GetKeyColumnValue("pull_number").ToInt32();
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{pullNumber}/comments"), cancellationToken: cancellationToken);
    }
}
