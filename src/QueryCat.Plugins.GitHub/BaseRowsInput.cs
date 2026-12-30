using System.Globalization;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github;

/// <summary>
/// Base class for GitHub inputs.
/// </summary>
internal abstract class BaseRowsInput : AsyncEnumerableRowsInput<JsonNode>
{
    protected GitHubApiClient Client { get; }

    public BaseRowsInput(string? token = null)
    {
        Client = new GitHubApiClient(token);
    }

    /// <summary>
    /// Fetch the single object.
    /// </summary>
    /// <param name="fetcher">Remote data fetcher.</param>
    /// <param name="url">Relative URL, use <see cref="GitHubApiClient.FormatUrl" /> to create it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Objects.</returns>
    protected IAsyncEnumerable<JsonNode> FetchOneAsync(
        Fetcher<JsonNode> fetcher,
        string url,
        CancellationToken cancellationToken)
        => fetcher.FetchOneAsync(async ct => await Client.GetAsync(url, ct), cancellationToken);

    /// <summary>
    /// Fetch the list of objects page by page.
    /// </summary>
    /// <param name="fetcher">Remote data fetcher.</param>
    /// <param name="url">Relative URL, use <see cref="GitHubApiClient.FormatUrl" /> to create it.</param>
    /// <param name="itemsProperty">The property that contains items. If not set, the response itself must be an array.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Objects.</returns>
    protected IAsyncEnumerable<JsonNode> FetchPagesAsync(
        Fetcher<JsonNode> fetcher,
        string url,
        string? itemsProperty = null,
        CancellationToken cancellationToken = default)
    {
        fetcher.PageStart = 1;
        return fetcher.FetchPagedAsync(
            (page, limit, ct) => Client.GetPageAsync(url, page, limit, itemsProperty, ct), cancellationToken);
    }

    /// <summary>
    /// Format timestamp to use it in API requests.
    /// </summary>
    /// <param name="value">Timestamp value.</param>
    /// <returns>ISO 8601 string in UTC.</returns>
    protected static string FormatTimestamp(VariantValue value)
        => new DateTimeOffset(value.ToDateTime()).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    protected static (string Owner, string Repository) SplitFullRepositoryName(string fullRepositoryName)
    {
        var arr = fullRepositoryName.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (arr.Length != 2)
        {
            throw new QueryCatException($"Invalid '{fullRepositoryName}' format.");
        }
        return (arr[0], arr[1]);
    }

    protected static string GetFullRepositoryName(string owner, string repository)
        => $"{owner}/{repository}";
}
