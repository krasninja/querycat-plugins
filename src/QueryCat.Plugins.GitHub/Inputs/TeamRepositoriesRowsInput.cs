using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub team repositories input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/teams/teams#list-team-repositories.
/// </remarks>
internal sealed class TeamRepositoriesRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub repositories of a specific team.")]
    [FunctionSignature("github_team_repositories(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubTeamRepositoriesFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new TeamRepositoriesRowsInput(token));
    }

    public TeamRepositoriesRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_team_repository.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("organization", DataType.String, _ => GetKeyColumnValue("organization"), "The organization login name.")
            .AddProperty("team_slug", DataType.String, _ => GetKeyColumnValue("team_slug"), "The team slug name.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the repository.")
            .AddProperty("name", p => p.GetString("name"), "The name of the repository.")
            .AddProperty("full_name", p => p.GetString("full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("description", p => p.GetString("description"), "The description of the repository.")
            .AddProperty("private", p => p.GetBoolean("private"), "True if the repository is private.")
            .AddProperty("fork", p => p.GetBoolean("fork"), "True if the repository is a fork.")
            .AddProperty("archived", p => p.GetBoolean("archived"), "True if the repository is archived.")
            .AddProperty("language", p => p.GetString("language"), "The primary language of the repository.")
            .AddProperty("stargazers_count", p => p.GetInteger("stargazers_count"), "The number of stars on the repository.")
            .AddProperty("forks_count", p => p.GetInteger("forks_count"), "The number of forks of the repository.")
            .AddProperty("open_issues_count", p => p.GetInteger("open_issues_count"), "The number of open issues.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the repository.")
            .AddProperty("clone_url", p => p.GetString("clone_url"), "The clone URL of the repository.")
            .AddProperty("default_branch", p => p.GetString("default_branch"), "The default branch of the repository.")
            .AddProperty("permissions_admin", p => p.GetBoolean("permissions.admin"), "True if the team has admin access to the repository.")
            .AddProperty("permissions_push", p => p.GetBoolean("permissions.push"), "True if the team has push access to the repository.")
            .AddProperty("permissions_pull", p => p.GetBoolean("permissions.pull"), "True if the team has pull access to the repository.")
            .AddKeyColumn("organization", isRequired: true)
            .AddKeyColumn("team_slug", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var organization = GetKeyColumnValue("organization").AsString;
        var teamSlug = GetKeyColumnValue("team_slug").AsString;
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"orgs/{organization}/teams/{teamSlug}/repos"), cancellationToken: cancellationToken);
    }
}
