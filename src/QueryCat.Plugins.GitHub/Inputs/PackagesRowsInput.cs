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
/// GitHub packages input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/packages.
/// </remarks>
internal sealed class PackagesRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(PackagesRowsInput));

    [SafeFunction]
    [Description("Return GitHub packages for an organization.")]
    [FunctionSignature("github_packages(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPackagesFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PackagesRowsInput(token));
    }

    public PackagesRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_package.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("organization", DataType.String, _ => GetKeyColumnValue("organization"), "The organization login name.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the package.")
            .AddProperty("name", p => p.GetString("name"), "The name of the package.")
            .AddProperty("package_type", p => p.GetEnumName("package_type"), "The type of the package (npm, maven, rubygems, docker, nuget, or container).")
            .AddProperty("visibility", p => p.GetEnumName("visibility"), "The visibility of the package (public, private, or internal).")
            .AddProperty("version_count", p => p.GetInteger("version_count"), "The number of versions of the package.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the package.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the package.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the package was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the package was last updated.")
            .AddProperty("owner_login", p => p.GetString("owner.login"), "The login name of the package owner.")
            .AddProperty("owner_id", p => p.GetInteger("owner.id"), "The unique ID of the package owner.")
            .AddProperty("owner_type", p => p.GetString("owner.type"), "The type of the package owner.")
            .AddKeyColumn("organization", isRequired: true)
            .AddKeyColumn("package_type", isRequired: false)
            .AddKeyColumn("visibility", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var organization = GetKeyColumnValue("organization").AsString;
        var packageType = GetKeyColumnValue("package_type");
        var visibility = GetKeyColumnValue("visibility");

        // Default to container if package_type is not specified.
        var packageTypeName = packageType.IsNull ? "container" : packageType.AsString.ToLowerInvariant();
        var url = GitHubApiClient.FormatUrl($"orgs/{organization}/packages?package_type={packageTypeName}");
        if (!visibility.IsNull)
        {
            url += GitHubApiClient.FormatUrl($"&visibility={visibility.AsString.ToLowerInvariant()}");
        }

        _logger.LogDebug("Get packages for organization = {Organization}, package_type = {PackageType}, visibility = {Visibility}.",
            organization, packageTypeName, visibility);
        return FetchPagesAsync(fetcher, url, cancellationToken: cancellationToken);
    }
}
