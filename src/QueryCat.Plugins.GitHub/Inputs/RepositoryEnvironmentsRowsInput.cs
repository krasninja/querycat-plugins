using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repository environments input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/deployments/environments#list-environments.
/// </remarks>
internal sealed class RepositoryEnvironmentsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub environments of a specific repository.")]
    [FunctionSignature("github_repository_environments(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubRepositoryEnvironmentsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new RepositoryEnvironmentsRowsInput(token));
    }

    public RepositoryEnvironmentsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_repository_environment.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the environment.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the environment.")
            .AddProperty("name", p => p.GetString("name"), "The name of the environment.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the environment.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the environment.")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the environment was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the environment was last updated.")
            .AddKeyColumn("repository_full_name", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/environments"), itemsProperty: "environments", cancellationToken: cancellationToken);
    }
}
