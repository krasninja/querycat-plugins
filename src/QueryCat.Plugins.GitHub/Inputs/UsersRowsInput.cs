using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub user input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/users/users#get-a-user.
/// </remarks>
internal sealed class UsersRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub user information by login.")]
    [FunctionSignature("github_user(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubUserFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new UsersRowsInput(token));
    }

    public UsersRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_user.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("login", p => p.GetString("login"), "The login name of the user.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the user.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the user.")
            .AddProperty("avatar_url", p => p.GetString("avatar_url"), "The avatar URL of the user.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The GitHub profile URL of the user.")
            .AddProperty("type", p => p.GetString("type"), "The type of account (User or Organization).")
            .AddProperty("site_admin", p => p.GetBoolean("site_admin"), "True if the user is a site admin.")
            .AddProperty("name", p => p.GetString("name"), "The name of the user.")
            .AddProperty("company", p => p.GetString("company"), "The company of the user.")
            .AddProperty("blog", p => p.GetString("blog"), "The blog URL of the user.")
            .AddProperty("location", p => p.GetString("location"), "The location of the user.")
            .AddProperty("email", p => p.GetString("email"), "The email of the user.")
            .AddProperty("hireable", p => p.GetBoolean("hireable"), "True if the user is hireable.")
            .AddProperty("bio", p => p.GetString("bio"), "The biography of the user.")
            .AddProperty("public_repos", p => p.GetInteger("public_repos"), "The number of public repositories.")
            .AddProperty("public_gists", p => p.GetInteger("public_gists"), "The number of public gists.")
            .AddProperty("followers", p => p.GetInteger("followers"), "The number of followers.")
            .AddProperty("following", p => p.GetInteger("following"), "The number of users following.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the user was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the user was last updated.")
            .AddKeyColumn("login", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var login = GetKeyColumnValue("login").AsString;
        return FetchOneAsync(fetcher, GitHubApiClient.FormatUrl($"users/{login}"), cancellationToken);
    }
}
