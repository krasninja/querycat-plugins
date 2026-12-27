using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Plugins;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Tempo;

/// <summary>
/// General plugin constants and helpers.
/// </summary>
internal static class General
{
    public const string AuthProviderId = "tempo";

    /// <summary>
    /// Plugin configuration option: Jira Cloud instance URL. Tempo requires it as the
    /// "jira_url" authorization request parameter to select the Jira site.
    /// </summary>
    public const string UrlOption = "tempo:url";

    /// <summary>
    /// Additional authorization request parameters. The dictionary is mutable: the host reads it
    /// when it builds the authorization URL during login, and <see cref="Registration.OnLoadAsync" />
    /// fills "jira_url" from the plugin configuration before that.
    /// </summary>
    internal static readonly Dictionary<string, string> AuthExtraParams = new();

    /// <summary>
    /// Create plugin configuration options.
    /// </summary>
    /// <returns>Options.</returns>
    internal static PluginConfigOption[] CreateConfigOptions() =>
    [
        new(UrlOption, DataType.String,
            "Jira Cloud instance URL (f.e. https://your-domain.atlassian.net). Tempo uses it as the "
            + "'jira_url' authorization parameter to select the Jira site for OAuth2 login."),
    ];

    /// <summary>
    /// Set the "jira_url" authorization parameter from the plugin configuration. Called on plugin load,
    /// before the host builds the authorization URL for OAuth2 login.
    /// </summary>
    /// <param name="thread">Execution thread.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    internal static async Task UpdateAuthExtraParamsAsync(IExecutionThread thread, CancellationToken cancellationToken)
    {
        // The config is loaded lazily on the first query run, so load it explicitly.
        await thread.ConfigStorage.LoadAsync(cancellationToken);
        var url = await thread.ConfigStorage.GetOrDefaultAsync(UrlOption, cancellationToken: cancellationToken);
        var urlString = url.IsNull ? string.Empty : url.AsString.Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(urlString))
        {
            AuthExtraParams.Remove("jira_url");
        }
        else
        {
            AuthExtraParams["jira_url"] = urlString;
        }
    }

    /// <summary>
    /// Get required integer value, throw an exception if it is null.
    /// </summary>
    /// <param name="value">Value.</param>
    /// <param name="name">Argument or column name for the error message.</param>
    /// <returns>Integer value.</returns>
    internal static long GetRequiredInteger(VariantValue value, string name)
        => value.AsInteger ?? throw new QueryCatException($"The '{name}' value must be a non-null integer.");

    /// <summary>
    /// Create Tempo configuration. The OAuth2 token or API token is provided by the host
    /// ("qcat plugin auth login tempo").
    /// </summary>
    /// <param name="thread">Execution thread.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Tempo configuration.</returns>
    internal static async ValueTask<TempoConfiguration> GetConfigurationAsync(
        IExecutionThread thread, CancellationToken cancellationToken)
    {
        var authToken = await thread.AuthTokensManager.GetTokenOrDefaultAsync(
            AuthProviderId, cancellationToken: cancellationToken);
        if (authToken == null)
        {
            throw new QueryCatException(
                """
                Tempo authorization is not set. Use 'qcat plugin auth login tempo' for OAuth2
                or 'qcat plugin auth login tempo --api-key' for API token.
                """);
        }
        return new TempoConfiguration
        {
            AccessToken = authToken.AccessToken,
        };
    }
}
