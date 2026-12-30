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
/// GitHub gists input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/gists/gists.
/// </remarks>
internal sealed class GistsRowsInput : BaseRowsInput
{
    private readonly ILogger _logger = QueryCat.Backend.Core.Application.LoggerFactory.CreateLogger(typeof(GistsRowsInput));

    [SafeFunction]
    [Description("Return GitHub gists.")]
    [FunctionSignature("github_gists(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubGistsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new GistsRowsInput(token));
    }

    public GistsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_gist.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetString("id"), "The unique id of the gist.")
            .AddProperty("description", p => p.GetString("description"), "The gist description.")
            .AddProperty("public", p => p.GetBoolean("public"), "If true, the gist is public, otherwise it is private.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the gist.")
            .AddProperty("comments", p => p.GetInteger("comments"), "The number of comments for the gist.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the gist was created.")
            .AddProperty("git_pull_url", p => p.GetString("git_pull_url"), "The https url to pull or clone the gist.")
            .AddProperty("git_push_url", p => p.GetString("git_push_url"), "The https url to push the gist.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The Node ID of the gist.")
            .AddProperty("owner_id", p => p.GetInteger("owner.id"), "The user id (number) of the gist owner.")
            .AddProperty("owner_login", p => p.GetString("owner.login"), "The user login name of the gist owner.")
            .AddProperty("owner_type", p => p.GetString("owner.type"), "The type of the gist owner (User or Organization).")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the gist was last updated.")
            .AddProperty("files", DataType.String, p => VariantValue.CreateFromObject(p["files"]), "Files in the gist.")
            .AddKeyColumn("id", isRequired: false)
            .AddKeyColumn("user_login", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var id = GetKeyColumnValue("id");
        var userLogin = GetKeyColumnValue("user_login");

        if (!id.IsNull)
        {
            _logger.LogDebug("Get gist by id = {GistId}.", id);
            return FetchOneAsync(fetcher, GitHubApiClient.FormatUrl($"gists/{id.AsString}"), cancellationToken);
        }
        if (!userLogin.IsNull)
        {
            _logger.LogDebug("Get gists for user = {UserLogin}.", userLogin);
            return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"users/{userLogin.AsString}/gists"),
                cancellationToken: cancellationToken);
        }
        _logger.LogDebug("Get gists for the authenticated user.");
        return FetchPagesAsync(fetcher, "gists", cancellationToken: cancellationToken);
    }
}
