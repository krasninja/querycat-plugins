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
/// GitHub organizations input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/orgs/orgs.
/// </remarks>
internal sealed class OrganizationsRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(OrganizationsRowsInput));

    [SafeFunction]
    [Description("Return GitHub organizations.")]
    [FunctionSignature("github_organizations(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubOrganizationsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new OrganizationsRowsInput(token));
    }

    public OrganizationsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_organization.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("login", p => p.GetString("login"), "The login name of the organization.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the organization.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the organization.")
            .AddProperty("name", p => p.GetString("name"), "The name of the organization.")
            .AddProperty("company", p => p.GetString("company"), "The company name of the organization.")
            .AddProperty("description", p => p.GetString("description"), "The description of the organization.")
            .AddProperty("is_verified", p => p.GetBoolean("is_verified"), "Whether the organization is verified.")
            .AddProperty("avatar_url", p => p.GetString("avatar_url"), "The avatar URL of the organization.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the organization.")
            .AddProperty("blog", p => p.GetString("blog"), "The blog URL of the organization.")
            .AddProperty("email", p => p.GetString("email"), "The email address of the organization.")
            .AddProperty("location", p => p.GetString("location"), "The location of the organization.")
            .AddProperty("bio", p => p.GetString("bio"), "The bio of the organization.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the organization was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the organization was last updated.")
            .AddProperty("total_private_repos", p => p.GetInteger("total_private_repos"), "The total number of private repositories.")
            .AddProperty("owned_private_repos", p => p.GetInteger("owned_private_repos"), "The number of owned private repositories.")
            .AddProperty("public_repos", p => p.GetInteger("public_repos"), "The number of public repositories.")
            .AddProperty("public_gists", p => p.GetInteger("public_gists"), "The number of public gists.")
            .AddProperty("private_gists", p => p.GetInteger("private_gists"), "The number of private gists.")
            .AddProperty("followers", p => p.GetInteger("followers"), "The number of followers.")
            .AddProperty("following", p => p.GetInteger("following"), "The number of following.")
            .AddProperty("collaborators", p => p.GetInteger("collaborators"), "The number of collaborators.")
            .AddProperty("disk_usage", p => p.GetInteger("disk_usage"), "The disk usage in kilobytes.")
            .AddProperty("type", p => p.GetString("type"), "The type of the account.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the organization.")
            .AddKeyColumn("login", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var login = GetKeyColumnValue("login");

        if (!login.IsNull)
        {
            _logger.LogDebug("Get organization by login = {Login}.", login);
            return FetchOneAsync(fetcher, GitHubApiClient.FormatUrl($"orgs/{login.AsString}"), cancellationToken);
        }
        _logger.LogDebug("Get organizations for the authenticated user.");
        return FetchPagesAsync(fetcher, "user/orgs", cancellationToken: cancellationToken);
    }
}
