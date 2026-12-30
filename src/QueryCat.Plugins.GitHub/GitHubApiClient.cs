using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core;

namespace QueryCat.Plugins.Github;

/// <summary>
/// Minimal GitHub REST API client. It returns raw JSON nodes and does not use reflection, so it is AOT compatible.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest.
/// </remarks>
internal sealed class GitHubApiClient
{
    /// <summary>
    /// The maximum page size GitHub supports.
    /// </summary>
    public const int MaxPageSize = 100;

    private const string ApiVersion = "2022-11-28";
    private const int MaxRedirects = 5;

    private static readonly Uri _baseUri = new("https://api.github.com/");

    // Redirects are processed manually because the default handler removes the authorization header.
    private static readonly HttpClient _httpClient = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    });

    private readonly string? _token;

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="token">Access token. Requests are anonymous if it is not set.</param>
    public GitHubApiClient(string? token = null)
    {
        _token = token;
    }

    /// <summary>
    /// Format relative URL. All arguments are escaped.
    /// </summary>
    /// <param name="url">URL format.</param>
    /// <returns>Relative URL.</returns>
    public static string FormatUrl(FormattableString url)
    {
        var arguments = url.GetArguments()
            .Select(object? (a) => Uri.EscapeDataString(Convert.ToString(a, CultureInfo.InvariantCulture) ?? string.Empty))
            .ToArray();
        return string.Format(CultureInfo.InvariantCulture, url.Format, arguments);
    }

    /// <summary>
    /// Get JSON by URL.
    /// </summary>
    /// <param name="url">URL relative to API root.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JSON node.</returns>
    public async Task<JsonNode> GetAsync(string url, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, url, null, cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    /// <summary>
    /// Get the page of items.
    /// </summary>
    /// <param name="url">URL relative to API root.</param>
    /// <param name="page">Page number, starts from 1.</param>
    /// <param name="limit">Page size.</param>
    /// <param name="itemsProperty">The property that contains items. If not set, the response itself must be an array.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Items and the flag that is <c>true</c> if there is a next page.</returns>
    public async Task<(IEnumerable<JsonNode> Items, bool HasMore)> GetPageAsync(
        string url,
        int page,
        int limit,
        string? itemsProperty = null,
        CancellationToken cancellationToken = default)
    {
        var separator = url.Contains('?') ? '&' : '?';
        var pageUrl = string.Create(CultureInfo.InvariantCulture,
            $"{url}{separator}page={page}&per_page={Math.Min(limit, MaxPageSize)}");
        using var response = await SendAsync(HttpMethod.Get, pageUrl, null, cancellationToken);
        var json = await ReadJsonAsync(response, cancellationToken);
        var items = itemsProperty == null ? json : json[itemsProperty];
        return (items.GetItems(), HasNextPage(response));
    }

    /// <summary>
    /// Send JSON to URL and get the response JSON.
    /// </summary>
    /// <param name="method">HTTP method.</param>
    /// <param name="url">URL relative to API root.</param>
    /// <param name="body">Request body.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JSON node.</returns>
    public async Task<JsonNode> SendJsonAsync(HttpMethod method, string url, JsonNode body,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(method, url, body.ToJsonString(), cancellationToken);
        return await ReadJsonAsync(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? body,
        CancellationToken cancellationToken)
    {
        var uri = new Uri(_baseUri, url);
        for (var i = 0; i <= MaxRedirects; i++)
        {
            using var request = new HttpRequestMessage(method, uri);
            if (body != null)
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue(Application.ProductName, null));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.Add("X-GitHub-Api-Version", ApiVersion);
            // Never send the token to another host.
            if (!string.IsNullOrEmpty(_token) && Uri.Compare(uri, _baseUri, UriComponents.SchemeAndServer,
                    UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            }

            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return response;
            }
            using (response)
            {
                // Renamed or transferred repositories are redirected to the new location.
                if (response.StatusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Found
                        or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect
                    && response.Headers.Location != null)
                {
                    uri = new Uri(uri, response.Headers.Location);
                    continue;
                }
                throw await CreateExceptionAsync(response, uri, cancellationToken);
            }
        }
        throw new QueryCatException($"GitHub request failed: too many redirects for '{url}'.");
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken)
            ?? throw new QueryCatException("GitHub returned an empty response.");
    }

    private static async Task<QueryCatException> CreateExceptionAsync(HttpResponseMessage response, Uri uri,
        CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        string? message = null;
        try
        {
            message = JsonNode.Parse(content)?.GetString("message");
        }
        catch (JsonException)
        {
            // The body is not JSON (for example, proxy error page), status code is enough.
        }
        return new QueryCatException(
            $"GitHub request failed: {(int)response.StatusCode} {message ?? response.ReasonPhrase} ({uri.AbsolutePath}).");
    }

    private static bool HasNextPage(HttpResponseMessage response)
        => response.Headers.TryGetValues("Link", out var links)
            && links.Any(l => l.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase));
}
