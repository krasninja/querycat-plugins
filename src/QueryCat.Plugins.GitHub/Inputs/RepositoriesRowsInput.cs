using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repositories input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/repos/repos.
/// </remarks>
internal sealed class RepositoriesRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub repositories.")]
    [FunctionSignature("github_repositories(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubRepositoriesFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new RepositoriesRowsInput(token));
    }

    public RepositoriesRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_repository.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the repository.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The GraphQL node ID of the repository.")
            .AddProperty("name", p => p.GetString("name"), "The name of the repository.")
            .AddProperty("full_name", p => p.GetString("full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("owner_login", p => p.GetString("owner.login"), "The login name of the repository owner.")
            .AddProperty("owner_id", p => p.GetInteger("owner.id"), "The unique ID of the repository owner.")
            .AddProperty("owner_type", p => p.GetString("owner.type"), "The type of the repository owner (User or Organization).")
            .AddProperty("description", p => p.GetString("description"), "The description of the repository.")
            .AddProperty("homepage", p => p.GetString("homepage"), "The homepage URL of the repository.")
            .AddProperty("language", p => p.GetString("language"), "The primary language of the repository.")
            .AddProperty("is_private", p => p.GetBoolean("private"), "Whether the repository is private.")
            .AddProperty("is_fork", p => p.GetBoolean("fork"), "Whether the repository is a fork.")
            .AddProperty("is_template", p => p.GetBoolean("is_template"), "Whether the repository is a template repository.")
            .AddProperty("is_archived", p => p.GetBoolean("archived"), "Whether the repository is archived.")
            .AddProperty("visibility", p => p.GetEnumName("visibility"), "The visibility of the repository (public, private, or internal).")
            .AddProperty("default_branch", p => p.GetString("default_branch"), "The default branch of the repository.")
            .AddProperty("stargazers_count", p => p.GetInteger("stargazers_count"), "The number of stars on the repository.")
            .AddProperty("forks_count", p => p.GetInteger("forks_count"), "The number of forks of the repository.")
            .AddProperty("open_issues_count", p => p.GetInteger("open_issues_count"), "The number of open issues in the repository.")
            .AddProperty("subscribers_count", p => p.GetInteger("subscribers_count"), "The number of subscribers to the repository.")
            .AddProperty("size", p => p.GetInteger("size"), "The size of the repository in kilobytes.")
            .AddProperty("has_issues", p => p.GetBoolean("has_issues"), "Whether the repository has issues enabled.")
            .AddProperty("has_wiki", p => p.GetBoolean("has_wiki"), "Whether the repository has wiki enabled.")
            .AddProperty("has_pages", p => p.GetBoolean("has_pages"), "Whether the repository has GitHub Pages enabled.")
            .AddProperty("has_downloads", p => p.GetBoolean("has_downloads"), "Whether the repository has downloads enabled.")
            .AddProperty("has_discussions", p => p.GetBoolean("has_discussions"), "Whether the repository has discussions enabled.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the repository.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the repository.")
            .AddProperty("clone_url", p => p.GetString("clone_url"), "The clone URL of the repository.")
            .AddProperty("git_url", p => p.GetString("git_url"), "The git URL of the repository.")
            .AddProperty("ssh_url", p => p.GetString("ssh_url"), "The SSH URL of the repository.")
            .AddProperty("svn_url", p => p.GetString("svn_url"), "The SVN URL of the repository.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the repository was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the repository was last updated.")
            .AddProperty("pushed_at", p => p.GetTimestamp("pushed_at"), "The timestamp when the repository was last pushed to.")
            .AddProperty("license_name", p => p.GetString("license.name"), "The name of the license.")
            .AddProperty("license_key", p => p.GetString("license.key"), "The key of the license.")
            .AddKeyColumn("organization", isRequired: false)
            .AddKeyColumn("full_name", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var organization = GetKeyColumnValue("organization");
        var fullName = GetKeyColumnValue("full_name");

        if (!fullName.IsNull)
        {
            var (owner, repository) = SplitFullRepositoryName(fullName.AsString);
            return FetchOneAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}"), cancellationToken);
        }
        if (!organization.IsNull)
        {
            return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"orgs/{organization.AsString}/repos"),
                cancellationToken: cancellationToken);
        }
        return FetchPagesAsync(fetcher, "user/repos", cancellationToken: cancellationToken);
    }
}
