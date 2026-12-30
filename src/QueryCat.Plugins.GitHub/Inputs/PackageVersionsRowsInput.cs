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
/// GitHub package versions input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/packages.
/// </remarks>
internal sealed class PackageVersionsRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(PackageVersionsRowsInput));

    [SafeFunction]
    [Description("Return GitHub package versions for a specific package in an organization.")]
    [FunctionSignature("github_package_versions(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPackageVersionsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PackageVersionsRowsInput(token));
    }

    public PackageVersionsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_package_version.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("organization", DataType.String, _ => GetKeyColumnValue("organization"), "The organization login name.")
            .AddProperty("package_name", DataType.String, _ => GetKeyColumnValue("package_name"), "The name of the package.")
            .AddProperty("package_type", DataType.String, _ => GetKeyColumnValue("package_type"), "The type of the package (npm, maven, rubygems, docker, nuget, or container).")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the package version.")
            .AddProperty("name", p => p.GetString("name"), "The name of the package version.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the package version.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the package version.")
            .AddProperty("package_html_url", p => p.GetString("package_html_url"), "The HTML URL of the package.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the package version was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the package version was last updated.")
            .AddKeyColumn("organization", isRequired: true)
            .AddKeyColumn("package_name", isRequired: true)
            .AddKeyColumn("package_type", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var organization = GetKeyColumnValue("organization").AsString;
        var packageType = GetKeyColumnValue("package_type").AsString.ToLowerInvariant();
        // The name might be already escaped by user ("group%2Fname").
        var packageName = Uri.UnescapeDataString(GetKeyColumnValue("package_name").AsString);

        _logger.LogDebug("Get package versions for organization = {Organization}, package_name = {PackageName}, package_type = {PackageType}.",
            organization, packageName, packageType);
        return FetchPagesAsync(fetcher,
            GitHubApiClient.FormatUrl($"orgs/{organization}/packages/{packageType}/{packageName}/versions?state=active"),
            cancellationToken: cancellationToken);
    }
}
