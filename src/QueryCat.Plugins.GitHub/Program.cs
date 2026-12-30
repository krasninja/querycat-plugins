using QueryCat.Backend.Core.Utils;
using QueryCat.Plugins.Client;

namespace QueryCat.Plugins.GitHub;

/// <summary>
/// Program entry point. It is used only for native AOT build.
/// </summary>
internal static class Program
{
    public static void Main(string[] args)
    {
        var arguments = ThriftPluginClient.ConvertCommandLineArguments(args);
        ThriftPluginClient.SetupApplicationLogging(logLevel: arguments.LogLevel);
        AsyncUtils.RunSync(async ct =>
        {
            using var client = new ThriftPluginClient(arguments);
            Registration.RegisterFunctions(client.FunctionsManager);
            Registration.RegisterAuthProviders(client.AuthProviders);
            await client.StartAsync(cancellationToken: ct);
            await client.ReadyAsync(cancellationToken: ct);
            await client.WaitForServerExitAsync(ct);
        });
    }
}
