using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repository collaborators input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/collaborators/collaborators#list-repository-collaborators.
/// </remarks>
internal sealed class RepositoryCollaboratorsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub collaborators of a specific repository.")]
    [FunctionSignature("github_repository_collaborators(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubRepositoryCollaboratorsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new RepositoryCollaboratorsRowsInput(token));
    }

    public RepositoryCollaboratorsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_repository_collaborator.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("login", p => p.GetString("login"), "The login name of the collaborator.")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the collaborator.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the collaborator.")
            .AddProperty("avatar_url", p => p.GetString("avatar_url"), "The avatar URL of the collaborator.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The GitHub profile URL of the collaborator.")
            .AddProperty("type", p => p.GetString("type"), "The type of the collaborator (User or Bot).")
            .AddProperty("site_admin", p => p.GetBoolean("site_admin"), "True if the collaborator is a site admin.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("affiliation", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var affiliation = "all";
        if (TryGetKeyColumnValue("affiliation", VariantValue.Operation.Equals, out var affiliationValue))
        {
            affiliation = affiliationValue.AsString.ToLowerInvariant();
        }
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/collaborators?affiliation={affiliation}"), cancellationToken: cancellationToken);
    }
}
