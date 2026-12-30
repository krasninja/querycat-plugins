using System.ComponentModel;
using System.Text;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub repository contents input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/repos/contents#get-repository-content.
/// </remarks>
internal sealed class RepositoryContentsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub contents of a specific repository path.")]
    [FunctionSignature("github_repository_contents(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubRepositoryContentsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new RepositoryContentsRowsInput(token));
    }

    public RepositoryContentsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_repository_content.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository (owner/repo).")
            .AddProperty("type", p => p.GetEnumName("type"), "The type of content (file, dir, symlink, submodule).")
            .AddProperty("name", p => p.GetString("name"), "The name of the content.")
            .AddProperty("path", p => p.GetString("path"), "The path of the content.")
            .AddProperty("sha", p => p.GetString("sha"), "The SHA of the content.")
            .AddProperty("size", p => p.GetInteger("size"), "The size of the content in bytes.")
            .AddProperty("encoding", p => p.GetString("encoding"), "The encoding of the content (typically base64 for files).")
            .AddProperty("content", p => GetContent(p), "The decoded content of the file.")
            .AddProperty("url", p => p.GetString("url"), "The API URL of the content.")
            .AddProperty("git_url", p => p.GetString("git_url"), "The Git URL of the content.")
            .AddProperty("html_url", p => p.GetString("html_url"), "The HTML URL of the content.")
            .AddProperty("download_url", p => p.GetString("download_url"), "The download URL of the content.")
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("path", isRequired: false)
            .AddKeyColumn("ref", isRequired: false);
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var path = GetKeyColumnValue("path");
        var refValue = GetKeyColumnValue("ref");

        var url = GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/contents/");
        if (!path.IsNull)
        {
            // Keep path separators.
            url += string.Join('/', path.AsString.Trim('/').Split('/').Select(Uri.EscapeDataString));
        }
        if (!refValue.IsNull)
        {
            url += GitHubApiClient.FormatUrl($"?ref={refValue.AsString}");
        }
        return fetcher.FetchAllAsync(async ct =>
        {
            // GitHub returns an array for directories and an object for files.
            var json = await Client.GetAsync(url, ct);
            return json is JsonArray ? json.GetItems() : [json];
        }, cancellationToken);
    }

    private static string? GetContent(JsonNode node)
    {
        var content = node.GetString("content");
        return content != null && node.GetString("encoding") == "base64"
            ? Encoding.UTF8.GetString(Convert.FromBase64String(content))
            : content;
    }
}
