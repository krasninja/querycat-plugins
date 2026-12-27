using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Plugins;
using QueryCat.Backend.Core.Plugins.Auth;
using QueryCat.Plugins.Tempo.Inputs;

namespace QueryCat.Plugins.Tempo;

/// <summary>
/// The special registration class that is called by plugin loader.
/// </summary>
public static class Registration
{
    /// <summary>
    /// Register plugin functions.
    /// </summary>
    /// <param name="functionsManager">Functions manager.</param>
    public static void RegisterFunctions(IFunctionsManager functionsManager)
    {
        functionsManager.RegisterFunction(WorklogsRowsInput.TempoWorklogsFunction);
        functionsManager.RegisterFunction(WorklogsSearchRowsInput.TempoWorklogsSearchFunction);
    }

    /// <summary>
    /// Register authentication providers. QueryCat host performs login and token refresh.
    /// </summary>
    /// <param name="registry">Authentication providers registry.</param>
    public static void RegisterAuthProviders(IAuthProvidersRegistry registry)
    {
        registry.Register(new AuthProviderInfo
        {
            Id = General.AuthProviderId,
            DisplayName = "Tempo",
            ClientId = "S3Q9aWeeW2mhj2F9zpmiOltjwcixjza9LRVVW0PpysSL924NYz",
            AuthorizationUrl = "https://api.tempo.io/oauth/authorize/redirect",
            TokenUrl = "https://api.tempo.io/oauth/token/",
            AllowApiKey = true,
            RedirectPort = 53123,
            RedirectLoopback = "localhost",
            RedirectPath = "/",
            ExtraParams = General.AuthExtraParams,
        });
    }

    /// <summary>
    /// Register plugin configuration options. The values are stored by QueryCat host.
    /// </summary>
    /// <param name="registry">Configuration options registry.</param>
    public static void RegisterConfigOptions(IPluginConfigOptionsRegistry registry)
    {
        foreach (var option in General.CreateConfigOptions())
        {
            registry.Register(option);
        }
    }

    /// <summary>
    /// Called after the plugin is loaded. Set the "jira_url" authorization parameter from the
    /// "tempo:url" option before the host builds the authorization URL for OAuth2 login.
    /// </summary>
    /// <param name="executionThread">Execution thread.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public static Task OnLoadAsync(IExecutionThread executionThread, CancellationToken cancellationToken)
        => General.UpdateAuthExtraParamsAsync(executionThread, cancellationToken);
}
