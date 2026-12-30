using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repository deployments input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/deployments/deployments#list-deployments.
/// </remarks>
internal sealed class RepositoryDeploymentsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub deployments of a specific repository.")]
    [FunctionSignature("github_repository_deployments(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubRepositoryDeploymentsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new RepositoryDeploymentsRowsInput(token));
    }

    public RepositoryDeploymentsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_repository_deployment.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the deployment.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the deployment.")
            .AddProperty("sha", p => p.GetString("sha"), "The SHA of the deployment.")
            .AddProperty("ref", p => p.GetString("ref"), "The ref of the deployment.")
            .AddProperty("task", p => p.GetString("task"), "The deployment task.")
            .AddProperty("environment", p => p.GetString("environment"), "The environment of the deployment.")
            .AddProperty("original_environment", p => p.GetString("original_environment"), "The original environment of the deployment.")
            .AddProperty("description", p => p.GetString("description"), "The description of the deployment.")
            .AddProperty("creator_login", p => p.GetString("creator.login"), "The login of the user who created the deployment.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the deployment was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the deployment was last updated.")
            .AddProperty("statuses_url", p => p.GetString("statuses_url"), "The URL for the deployment statuses.")
            .AddProperty("repository_url", p => p.GetString("repository_url"), "The URL of the repository.")
            .AddProperty("payload", DataType.String, p => VariantValue.CreateFromObject(p["payload"]), "The payload of the deployment.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("environment", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/deployments"), cancellationToken: cancellationToken);
    }
}
