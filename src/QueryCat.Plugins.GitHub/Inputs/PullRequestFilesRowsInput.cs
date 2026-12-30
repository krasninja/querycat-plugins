using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub pull request files input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/pulls?list-pull-requests-files.
/// </remarks>
internal sealed class PullRequestFilesRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub files for the specific pull request.")]
    [FunctionSignature("github_pull_files(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubPullRequestFilesFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new PullRequestFilesRowsInput(token));
    }

    public PullRequestFilesRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("pull_number", DataType.Integer, _ => GetKeyColumnValue("pull_number"), "Pull request number.")
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("file_name", p => p.GetString("filename"), "File name.")
            .AddProperty("status", p => p.GetString("status"), "Status, one of: added, removed, modified, renamed, copied, changed, unchanged.")
            .AddProperty("additions", p => p.GetInteger("additions"), "Number of additions.")
            .AddProperty("deletions", p => p.GetInteger("deletions"), "Number of deletions.")
            .AddProperty("changes", p => p.GetInteger("changes"), "Number of changes.")
            .AddProperty("patch", p => p.GetString("patch"), "File patch.")
            .AddProperty("blob_url", p => p.GetString("blob_url"), "BLOB URL.")
            .AddProperty("contents_url", p => p.GetString("contents_url"), "Contents URL.")
            .AddProperty("raw_url", p => p.GetString("raw_url"), "Raw URL.")
            .AddProperty("sha", p => p.GetString("sha"), "File SHA.")
            .AddProperty("previous_file_name", p => p.GetString("previous_filename"), "Previous file name.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("pull_number", isRequired: true);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var pullNumber = GetKeyColumnValue("pull_number").ToInt32();
        fetcher.Limit = GitHubApiClient.MaxPageSize;
        return FetchPagesAsync(fetcher, GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{pullNumber}/files"), cancellationToken: cancellationToken);
    }
}
