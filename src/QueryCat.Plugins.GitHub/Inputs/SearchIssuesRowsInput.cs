using System.ComponentModel;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub search issues input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/search#search-issues-and-pull-requests.
/// https://docs.github.com/en/search-github/searching-on-github/searching-issues-and-pull-requests.
/// </remarks>
internal sealed class SearchIssuesRowsInput : BaseRowsInput
{
    private const string TermKey = "term";
    private const string DefaultQuery = "is:open archived:false assignee:@me";

    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(SearchIssuesRowsInput));

    [SafeFunction]
    [Description("Search GitHub issues and pull requests.")]
    [FunctionSignature("github_search_issues(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubSearchIssuesFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new SearchIssuesRowsInput(token, string.Empty));
    }

    private readonly string _term;

    public SearchIssuesRowsInput(string token, string term) : base(token)
    {
        _term = term;
    }

    private VariantValue GetTerm()
    {
        if (TryGetKeyColumnValue(TermKey, VariantValue.Operation.Equals, out var term))
        {
            return term;
        }
        return new VariantValue(_term);
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_search_issue.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetInteger("id"), "Issue id.")
            .AddProperty("title", p => p.GetString("title"), "Issue title.")
            .AddProperty("body", p => p.GetString("body"), "Issue body.")
            .AddProperty("state", p => p.GetString("state"), "Issue state.")
            .AddProperty("author", p => p.GetString("user.login"), "Issue author.")
            .AddProperty("comments", p => p.GetInteger("comments"), "Number of comments.")
            .AddProperty("number", p => p.GetInteger("number"), "Issue number.")
            .AddProperty("url", p => p.GetString("html_url"), "URL to HTML.")
            .AddProperty("closed_by_user_id", p => p.GetInteger("closed_by.id"), "The user who closed the issue.")
            .AddProperty("closed_at", p => p.GetTimestamp("closed_at"), "The date when issue was closed.")
            .AddProperty("merged_at", p => p.GetTimestamp("pull_request.merged_at"), "The date when pull request was merged.")
            .AddProperty("repository_full_name", p => Utils.ExtractRepositoryFullNameFromUrl(p.GetString("url") ?? string.Empty))
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "Issue creation date.")
            .AddProperty(TermKey, DataType.String, _ => GetKeyColumnValue(TermKey))
            .AddKeyColumn("created_at", VariantValue.Operation.GreaterOrEquals)
            .AddKeyColumn("created_at", VariantValue.Operation.LessOrEquals)
            .AddKeyColumn("closed_at", VariantValue.Operation.GreaterOrEquals)
            .AddKeyColumn("closed_at", VariantValue.Operation.LessOrEquals)
            .AddKeyColumn(TermKey, VariantValue.Operation.Equals);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        // Both "+" and space can be used as a terms separator.
        var query = GetTerm().AsString.Replace('+', ' ');
        if (string.IsNullOrWhiteSpace(query))
        {
            query = DefaultQuery;
        }
        query += GetDateRangeQualifier("created_at", "created") + GetDateRangeQualifier("closed_at", "closed");

        _logger.LogDebug("Search for query = '{Query}'.", query);
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"search/issues?q={query}"),
            itemsProperty: "items", cancellationToken: cancellationToken);
    }

    private string GetDateRangeQualifier(string columnName, string qualifier)
    {
        if (TryGetKeyColumnValue(columnName, VariantValue.Operation.GreaterOrEquals, out var start)
            && TryGetKeyColumnValue(columnName, VariantValue.Operation.LessOrEquals, out var end))
        {
            return $" {qualifier}:{FormatTimestamp(start)}..{FormatTimestamp(end)}";
        }
        return string.Empty;
    }
}
