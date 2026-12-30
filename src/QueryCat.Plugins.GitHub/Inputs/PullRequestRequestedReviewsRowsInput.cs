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
/// List reviews for a pull request "request reviews".
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/review-requests.
/// </remarks>
internal sealed class PullRequestRequestedReviewsRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(PullRequestRequestedReviewsRowsInput));

    [SafeFunction]
    [Description("Return GitHub review requests for the specific pull request.")]
    [FunctionSignature("github_pull_reviews_requests(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPullRequestedReviewsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PullRequestRequestedReviewsRowsInput(token));
    }

    public PullRequestRequestedReviewsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_pull_request_review.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("type", p => IsUser(p) ? "user" : "team", "Type (team or user).")
            .AddProperty("id", p => p.GetInteger("id"), "The identifier of the review request.")
            .AddProperty("name", p => p.GetString("name") ?? p.GetString("login"), "Name of user or team.")
            .AddProperty("ldap_name", p => p.GetString("ldap_dn") ?? string.Empty, "LDAP distinguished name.")
            .AddProperty("user_login", p => p.GetString("login") ?? string.Empty, "Login for user type items.")
            .AddProperty("html_url", p => p.GetString("html_url"), "HTML URL.")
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
        return fetcher.FetchAllAsync(async ct =>
        {
            _logger.LogDebug("Get for repository = {Repository}, pull number = {PullNumber}.", repository, number);
            var result = await Client.GetAsync(
                GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{number}/requested_reviewers"), ct);
            return result["teams"].GetItems().Concat(result["users"].GetItems());
        }, cancellationToken);
    }

    // Teams do not have login.
    private static bool IsUser(JsonNode node) => node["login"] != null;
}
