using RestSharp;
using RestSharp.Authenticators;

namespace QueryCat.Plugins.Tempo;

/// <summary>
/// Tempo REST API configuration.
/// </summary>
internal sealed class TempoConfiguration : IDisposable
{
    private const string BaseUrl = "https://api.tempo.io/4/";

    private RestClient? _client;

    /// <summary>
    /// OAuth2 access token or API token. Both are sent as bearer tokens.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    public RestClient Client
    {
        get
        {
            _client ??= new RestClient(BaseUrl, options =>
            {
                options.Authenticator = new JwtAuthenticator(AccessToken);
            });
            return _client;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client?.Dispose();
    }
}
