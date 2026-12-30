using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub organization teams input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/teams/teams#list-teams.
/// </remarks>
internal sealed class TeamsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub teams of specific organization.")]
    [FunctionSignature("github_teams(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubTeamsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new TeamsRowsInput(token));
    }

    public TeamsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddProperty("organization", DataType.String, _ => GetKeyColumnValue("organization"), "The organization login name.")
            .AddProperty("id", p => p.GetInteger("id"), "Team id.")
            .AddProperty("node_id", p => p.GetString("node_id"), "Team node id.")
            .AddProperty("name", p => p.GetString("name"), "Team name.")
            .AddProperty("slug", p => p.GetString("slug"), "Team slug.")
            .AddProperty("description", p => p.GetString("description"), "Team description.")
            .AddProperty("privacy", p => p.GetEnumName("privacy"), "Team privacy (secret or closed).")
            .AddProperty("permission", p => p.GetString("permission"), "Team permission.")
            .AddProperty("members_count", p => p.GetInteger("members_count"), "Number of team members.")
            .AddProperty("repos_count", p => p.GetInteger("repos_count"), "Number of repositories.")
            .AddProperty("url", p => p.GetString("url"), "Team URL.")
            .AddKeyColumn("organization", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var organization = GetKeyColumnValue("organization").AsString;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"orgs/{organization}/teams"), cancellationToken: cancellationToken);
    }
}
