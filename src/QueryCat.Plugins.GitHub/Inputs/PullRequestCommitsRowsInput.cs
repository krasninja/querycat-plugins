using System.ComponentModel;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub pull request commits input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/pulls#list-commits-on-a-pull-request.
/// </remarks>
internal sealed class PullRequestCommitsRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(PullRequestCommitsRowsInput));

    [SafeFunction]
    [Description("Return GitHub commits for the specific pull request.")]
    [FunctionSignature("github_pull_commits(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPullRequestCommitsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PullRequestCommitsRowsInput(token));
    }

    public PullRequestCommitsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("pull_number", DataType.Integer, _ => GetKeyColumnValue("pull_number"), "Pull request number.")
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("node_id", p => p.GetString("node_id"), "Node id.")
            .AddProperty("message", p => p.GetString("commit.message"), "Commit message.")
            .AddProperty("is_verified", p => p.GetBoolean("commit.verification.verified"), "Is verified.")
            .AddProperty("sha", p => p.GetString("sha"), "Commit SHA.")
            .AddProperty("url", p => p.GetString("html_url"), "Commit URL.")
            .AddProperty("committer_login", p => p.GetString("committer.login"), "Committer login.")
            .AddProperty("committer_email", p => p.GetString("committer.email"), "Committer email.")
            .AddProperty("author_login", p => p.GetString("author.login"), "Author login.")
            .AddProperty("author_email", p => p.GetString("author.email"), "Author email.")
            .AddProperty("author_date", p => p.GetTimestamp("commit.author.date"), "Author contribution date.")
            .AddProperty("committer_date", p => p.GetTimestamp("commit.committer.date"), "Committer contribution date.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("pull_number", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var number = GetKeyColumnValue("pull_number").ToInt32();
        _logger.LogDebug("Get for repository = {Repository}, pull number = {PullNumber}.", repository, number);
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{number}/commits"), cancellationToken: cancellationToken);
    }
}
