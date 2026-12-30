using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// List reviews for a pull request.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/reviews.
/// </remarks>
internal sealed class PullRequestReviewsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub reviews for the specific pull request.")]
    [FunctionSignature("github_pull_reviews(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPullReviewsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PullRequestReviewsRowsInput(token));
    }

    public PullRequestReviewsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_pull_request_review.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("id", p => p.GetInteger("id"), "The identifier of the review.")
            .AddProperty("body", p => p.GetString("body"), "The body of review.")
            .AddProperty("state", p => p.GetString("state"), "The state (approve, comment, etc).")
            .AddProperty("url", p => p.GetString("pull_request_url"), "The review URL.")
            .AddProperty("submitted_at", p => p.GetTimestamp("submitted_at"), "Identifies when the Pull Request Review was submitted.")
            .AddProperty("author_login", p => p.GetString("user.login"), "Author login.")
            .AddProperty("author_email", p => p.GetString("user.email"), "Author email.")
            .AddProperty("author_association", p => p.GetString("author_association"),
                "Author's association with the subject of the PR the review was raised on.")
            .AddProperty("commit_id", p => p.GetString("commit_id"), "Commit identifier.")
            .AddProperty("pull_number", DataType.Integer, p => GetKeyColumnValue("pull_number"), "Pull request number.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("pull_number", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var number = GetKeyColumnValue("pull_number").ToInt32();
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{number}/reviews"), cancellationToken: cancellationToken);
    }
}
