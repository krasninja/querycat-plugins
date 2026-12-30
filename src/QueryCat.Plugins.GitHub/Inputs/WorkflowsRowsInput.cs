using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repository workflows input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/actions/workflows#list-repository-workflows.
/// </remarks>
internal sealed class WorkflowsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub Actions workflows of a specific repository.")]
    [FunctionSignature("github_workflows(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubWorkflowsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new WorkflowsRowsInput(token));
    }

    public WorkflowsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_workflow.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("id", p => p.GetInteger("id"), "The unique ID of the workflow.")
            .AddProperty("node_id", p => p.GetString("node_id"), "The node ID of the workflow.")
            .AddProperty("name", p => p.GetString("name"), "The name of the workflow.")
            .AddProperty("path", p => p.GetString("path"), "The path to the workflow file.")
            .AddProperty("state", p => p.GetString("state"), "The state of the workflow (active, deleted, disabled_fork, disabled_inactivity, disabled_manually).")
            .AddProperty("created_at", p => p.GetTimestamp("created_at"), "The timestamp when the workflow was created.")
            .AddProperty("updated_at", p => p.GetTimestamp("updated_at"), "The timestamp when the workflow was last updated.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the workflow.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the workflow.")
            .AddProperty("badge_url", p => p.GetString("badge_url"), "The badge URL of the workflow.")
            .AddKeyColumn("repository_full_name", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/actions/workflows"), itemsProperty: "workflows", cancellationToken: cancellationToken);
    }
}
