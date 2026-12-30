using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub commit SHA input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/commits/commits#get-a-commit.
/// </remarks>
internal sealed class CommitsRefRowsInput : CommitsRowsInput
{
    [SafeFunction]
    [Description("Return GitHub commit info of specific repository.")]
    [FunctionSignature("github_commits_ref(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubCommitsRefFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new CommitsRefRowsInput(token));
    }

    public CommitsRefRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // Do not call the base method because it adds keys that are not applicable for the single commit.
        AddCommitColumns(builder);
        builder
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("sha", _ => GetKeyColumnValue("sha"), "SHA of the commit.")
            .AddProperty("additions", p => p.GetInteger("stats.additions"), "The number of additions in the commit.")
            .AddProperty("deletions", p => p.GetInteger("stats.deletions"), "The number of deletions in the commit.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("sha", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var sha = GetKeyColumnValue("sha").AsString;
        return FetchOneAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/commits/{sha}"), cancellationToken);
    }
}
