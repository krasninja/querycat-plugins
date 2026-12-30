using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub branches input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/branches/branches.
/// </remarks>
internal sealed class BranchesRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub branches of specific repository.")]
    [FunctionSignature("github_branches(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubBranchesFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new BranchesRowsInput(token));
    }

    public BranchesRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_branch.go.
        builder
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("name", p => p.GetString("name"), "Branch name.")
            .AddProperty("commit_sha", p => p.GetString("commit.sha"), "Commit SHA the branch refers to.")
            .AddProperty("commit_url", p => p.GetString("commit.url"), "Commit URL the branch refers to.")
            .AddProperty("protected", p => p.GetBoolean("protected"), "True if branch is protected.")
            .AddKeyColumn("repository_full_name", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/branches"), cancellationToken: cancellationToken);
    }
}
