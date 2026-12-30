using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub team members input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/teams/members#list-team-members.
/// </remarks>
internal sealed class TeamMembersRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub members of a specific team.")]
    [FunctionSignature("github_team_members(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubTeamMembersFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new TeamMembersRowsInput(token));
    }

    public TeamMembersRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_team_member.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("organization", DataType.String, _ => GetKeyColumnValue("organization"), "The organization login name.")
            .AddProperty("team_slug", DataType.String, _ => GetKeyColumnValue("team_slug"), "The team slug name.")
            .AddProperty("login", p => p.GetString("login"), "The login name of the team member.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the team member.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the team member.")
            .AddProperty("avatar_url", p => p.GetString("avatar_url"), "The avatar URL of the team member.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The GitHub profile URL of the team member.")
            .AddProperty("type", p => p.GetString("type"), "The type of the team member (User or Bot).")
            .AddProperty("site_admin", p => p.GetBoolean("site_admin"), "True if the team member is a site admin.")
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
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"orgs/{organization}/teams/{teamSlug}/members"), cancellationToken: cancellationToken);
    }
}
