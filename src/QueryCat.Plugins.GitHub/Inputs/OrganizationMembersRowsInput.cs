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
/// GitHub organization members input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/orgs/members.
/// </remarks>
internal sealed class OrganizationMembersRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(OrganizationMembersRowsInput));

    [SafeFunction]
    [Description("Return GitHub organization members.")]
    [FunctionSignature("github_organization_members(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubOrganizationMembersFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new OrganizationMembersRowsInput(token));
    }

    public OrganizationMembersRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_organization_member.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("organization", DataType.String, _ => GetKeyColumnValue("organization"), "The organization login name.")
            .AddProperty("login", p => p.GetString("login"), "The login name of the member.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the member.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the member.")
            .AddProperty("name", p => p.GetString("name"), "The name of the member.")
            .AddProperty("company", p => p.GetString("company"), "The company of the member.")
            .AddProperty("blog", p => p.GetString("blog"), "The blog URL of the member.")
            .AddProperty("location", p => p.GetString("location"), "The location of the member.")
            .AddProperty("email", p => p.GetString("email"), "The email address of the member.")
            .AddProperty("bio", p => p.GetString("bio"), "The bio of the member.")
            .AddProperty("avatar_url", p => p.GetString("avatar_url"), "The avatar URL of the member.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the member's profile.")
            .AddProperty("type", p => p.GetString("type"), "The type of account.")
            .AddProperty("site_admin", p => p.GetBoolean("site_admin"), "Whether the member is a site administrator.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the member was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the member was last updated.")
            .AddProperty("followers", p => p.GetInteger("followers"), "The number of followers.")
            .AddProperty("following", p => p.GetInteger("following"), "The number of following.")
            .AddProperty("public_repos", p => p.GetInteger("public_repos"), "The number of public repositories.")
            .AddProperty("public_gists", p => p.GetInteger("public_gists"), "The number of public gists.")
            .AddKeyColumn("organization", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var organization = GetKeyColumnValue("organization").AsString;
        _logger.LogDebug("Get members for organization = {Organization}.", organization);
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"orgs/{organization}/members"), cancellationToken: cancellationToken);
    }
}
