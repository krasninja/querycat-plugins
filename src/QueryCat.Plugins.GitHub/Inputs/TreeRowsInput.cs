using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repository tree input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/git/trees#get-a-tree.
/// </remarks>
internal sealed class TreeRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub tree entries of a specific repository and SHA.")]
    [FunctionSignature("github_tree(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubTreeFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new TreeRowsInput(token));
    }

    public TreeRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_tree.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("tree_sha", DataType.String, _ => GetKeyColumnValue("tree_sha"), "The SHA of the tree.")
            .AddProperty("recursive", DataType.Boolean, _ => GetKeyColumnValue("recursive"), "If true, return objects or subtrees referenced by the tree.")
            .AddProperty("path", p => p.GetString("path"), "The file path referenced in the tree.")
            .AddProperty("mode", p => p.GetString("mode"), "The file mode (100644 for blob, 100755 for executable, 040000 for tree, 160000 for commit, 120000 for symlink).")
            .AddProperty("type", p => p.GetString("type"), "The type of object (blob, tree, or commit).")
            .AddProperty("sha", p => p.GetString("sha"), "The SHA1 checksum ID of the object in the tree.")
            .AddProperty("size", p => p.GetInteger("size"), "The size of the blob in bytes.")
            .AddProperty("url", p => p.GetString("url"), "The URL to the object referenced in the tree.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("tree_sha", isRequired: true)
            .AddKeyColumn("recursive", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var treeSha = GetKeyColumnValue("tree_sha").AsString;
        var recursive = GetKeyColumnValue("recursive");

        var url = GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/git/trees/{treeSha}");
        if (!recursive.IsNull && recursive.AsBoolean)
        {
            url += "?recursive=1";
        }
        return fetcher.FetchAllAsync(async ct => (await Client.GetAsync(url, ct))["tree"].GetItems(), cancellationToken);
    }
}
