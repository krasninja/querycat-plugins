using System.ComponentModel;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub pull requests input. Supports update.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/pulls#get-a-pull-request.
/// https://docs.github.com/en/rest/pulls/pulls#update-a-pull-request.
/// </remarks>
internal sealed class PullRequestsRowsInput : BaseRowsInput, IRowsInputUpdate
{
    private const string OpenState = "open";
    private const string ClosedState = "closed";

    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(PullRequestsRowsInput));

    // The request body with the current row updates. It is sent before moving to the next row.
    private readonly JsonObject _pendingUpdates = new();

    // The state filter of the current list request, null if there is no filter.
    private string? _stateFilter;

    // The number of rows that do not match the state filter anymore, so GitHub removed them from the list.
    private int _removedRowsCount;

    [SafeFunction]
    [Description("Return GitHub pull requests of specific repository.")]
    [FunctionSignature("github_pulls(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPullsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PullRequestsRowsInput(token));
    }

    public PullRequestsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetInteger("id"), "Pull request id.")
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("number", p => p.GetInteger("number"), "The pull request issue number.")
            .AddProperty("title", p => p.GetString("title"), "Pull request title.")
            .AddProperty("author_name", p => p.GetString("user.name"), "The name of the user that submitted the PR.")
            .AddProperty("author_login", p => p.GetString("user.login"), "The login name of the user that submitted the PR.")
            .AddProperty("state", p => p.GetEnumName("state"), "The state of the PR (Open, Closed).")
            .AddProperty("body", p => p.GetString("body"), "Pull request body.")
            .AddProperty("additions", p => p.GetInteger("additions"), "The number of additions in this PR.")
            .AddProperty("deletions", p => p.GetInteger("deletions"), "The number of deletions in this PR.")
            .AddProperty("changed_files", p => p.GetInteger("changed_files"), "The number of changed files.")
            .AddProperty("closed_at", p => p.GetTimestamp("closed_at"), "The timestamp when the PR was closed.")
            .AddProperty("comments", p => p.GetInteger("comments"), "The number of comments on the PR.")
            .AddProperty("commits", p => p.GetInteger("commits"), "The number of commits in this PR.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the PR was created.")
            .AddProperty("draft", p => p.GetBoolean("draft"), "If true, the PR is in draft.")
            .AddProperty("base_ref", p => p.GetString("base.ref"), "The base branch of the PR in GitHub.")
            .AddProperty("head_ref", p => p.GetString("head.ref"), "The head branch of the PR in GitHub.")
            .AddProperty("locked", p => p.GetBoolean("locked"), "If true, the PR is locked.")
            .AddProperty("maintainer_can_modify", p => p.GetBoolean("maintainer_can_modify"),
                "If true, people with push access to the upstream repository of a fork owned by a user " +
                "account can commit to the forked branches.")
            .AddProperty("mergeable", p => p.GetBoolean("mergeable"), "If true, the PR can be merged.")
            .AddProperty("mergeable_state", p => p.GetEnumName("mergeable_state"), "The mergeability state of the PR.")
            .AddProperty("merged", p => p.GetTimestamp("merged_at").HasValue, "If true, the PR has been merged.")
            .AddProperty("merged_at", p => p.GetTimestamp("merged_at"), "The timestamp when the PR was merged.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("number", isRequired: false)
            .AddKeyColumn("state");
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));

        var number = GetKeyColumnValue("number");
        if (!number.IsNull)
        {
            _logger.LogDebug("Get for repository = {Repository}, pull number = {PullNumber}.", repository, number);
            return FetchOneAsync(fetcher,
                GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{number.ToInt32()}"), cancellationToken);
        }

        _stateFilter = null;
        _removedRowsCount = 0;
        if (TryGetKeyColumnValue("state", VariantValue.Operation.Equals, out var stateValue))
        {
            // The engine compares the filter with the column value, so other casing would silently return nothing.
            _stateFilter = stateValue.AsString switch
            {
                "Open" => OpenState,
                "Closed" => ClosedState,
                _ => throw new QueryCatException($"Invalid state '{stateValue.AsString}'. Use 'Open' or 'Closed'."),
            };
        }
        _logger.LogDebug("Get for repository = {Repository}.", repository);
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        var url = GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls?state={_stateFilter ?? "all"}");
        var offset = 0;
        return fetcher.FetchUntilHasMoreAsync(async ct =>
        {
            // The next rows are shifted if the state of the previous ones was changed, consider it to not miss them.
            offset -= _removedRowsCount;
            _removedRowsCount = 0;
            var (pageIndex, skip) = Math.DivRem(offset, fetcher.Limit);
            var (pageItems, hasMore) = await Client.GetPageAsync(url, pageIndex + 1, fetcher.Limit, cancellationToken: ct);
            var items = pageItems.Skip(skip).ToList();
            offset += items.Count;
            return (items, hasMore);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public override async ValueTask<bool> ReadNextAsync(CancellationToken cancellationToken = default)
    {
        await FlushUpdatesAsync(cancellationToken);
        return await base.ReadNextAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        // Updates are sent on read next. If there is something left, the query was interrupted.
        _pendingUpdates.Clear();
        await base.CloseAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ErrorCode> UpdateValueAsync(int columnIndex, VariantValue value, CancellationToken cancellationToken = default)
    {
        switch (Columns[columnIndex].Name)
        {
            case "title":
                _pendingUpdates["title"] = GetRequiredString(value, "title");
                break;
            case "body":
                _pendingUpdates["body"] = value.IsNull ? string.Empty : value.AsString;
                break;
            case "state":
                _pendingUpdates["state"] = GetRequiredString(value, "state").ToLowerInvariant() switch
                {
                    OpenState => OpenState,
                    ClosedState => ClosedState,
                    _ => throw new QueryCatException($"Invalid state '{value.AsString}'. Use 'Open' or 'Closed'."),
                };
                break;
            case "base_ref":
                _pendingUpdates["base"] = GetRequiredString(value, "base_ref");
                break;
            case "maintainer_can_modify":
                _pendingUpdates["maintainer_can_modify"] = value.AsBooleanNullable
                    ?? throw new QueryCatException("The 'maintainer_can_modify' value must be boolean.");
                break;
            default:
                return ValueTask.FromResult(ErrorCode.NotSupported);
        }
        return ValueTask.FromResult(ErrorCode.OK);
    }

    private async ValueTask FlushUpdatesAsync(CancellationToken cancellationToken)
    {
        if (_pendingUpdates.Count == 0)
        {
            return;
        }
        try
        {
            await UpdatePullRequestAsync(_pendingUpdates, cancellationToken);
        }
        finally
        {
            _pendingUpdates.Clear();
        }
    }

    private async Task UpdatePullRequestAsync(JsonObject body, CancellationToken cancellationToken)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var number = ReadCurrentValue("number").ToInt64();
        _logger.LogDebug("Update for repository = {Repository}, pull number = {PullNumber}.", repository, number);
        await Client.SendJsonAsync(HttpMethod.Patch,
            GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{number}"), body, cancellationToken);

        var newState = body.GetString("state");
        if (_stateFilter != null && newState != null && newState != _stateFilter)
        {
            _removedRowsCount++;
        }
    }

    private VariantValue ReadCurrentValue(string columnName)
    {
        if (ReadValue(this.GetColumnIndexByName(columnName), out var value) != ErrorCode.OK || value.IsNull)
        {
            throw new QueryCatException($"Cannot read '{columnName}' of the current pull request.");
        }
        return value;
    }

    private static string GetRequiredString(VariantValue value, string columnName)
        => value.IsNull || string.IsNullOrWhiteSpace(value.AsString)
            ? throw new QueryCatException($"The '{columnName}' value cannot be empty.")
            : value.AsString.Trim();
}
