using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub commits input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/commits/commits.
/// </remarks>
internal class CommitsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub commits of specific repository.")]
    [FunctionSignature("github_commits(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubCommitsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new CommitsRowsInput(token));
    }

    public CommitsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        AddCommitColumns(builder);
        builder
            .AddKeyColumn("repository_full_name", isRequired: true)
            .AddKeyColumn("sha", operation: VariantValue.Operation.GreaterOrEquals, VariantValue.Operation.Greater)
            .AddKeyColumn("author_date",
                operation: VariantValue.Operation.Greater,
                orOperation: VariantValue.Operation.GreaterOrEquals)
            .AddKeyColumn("author_date",
                operation: VariantValue.Operation.Less,
                orOperation: VariantValue.Operation.LessOrEquals)
            .AddKeyColumn("author_name", operation: VariantValue.Operation.Equals);
    }

    /// <summary>
    /// Add columns that are common for all commits inputs.
    /// </summary>
    /// <param name="builder">Frame builder.</param>
    protected void AddCommitColumns(ClassRowsFrameBuilder<JsonNode> builder)
    {
        // For reference: https://github.com/turbot/steampipe-plugin-github/blob/main/github/table_github_commit.go.
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("repository_full_name", DataType.String, _ => GetKeyColumnValue("repository_full_name"), "The full name of the repository.")
            .AddProperty("sha", p => p.GetString("sha"), "SHA of the commit.")
            .AddProperty("author_name", p => p.GetString("commit.author.name"), "The login name of the author of the commit.")
            .AddProperty("author_login", p => p.GetString("author.login"), "The login name of the author of the commit.")
            .AddProperty("author_date", p => p.GetTimestamp("commit.author.date"), "Timestamp when the author made this commit.")
            .AddProperty("committer_login", p => p.GetString("committer.login"), "The login name of committer of the commit.")
            .AddProperty("verified", p => p.GetBoolean("commit.verification.verified"), "True if the commit was verified with a signature.")
            .AddProperty("message", p => p.GetString("commit.message"), "Commit message.");
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = SplitFullRepositoryName(GetKeyColumnValue("repository_full_name"));
        var parameters = new List<string>();
        if (TryGetKeyColumnValue("committer_login", VariantValue.Operation.Equals, out var value))
        {
            parameters.Add(GitHubApiClient.FormatUrl($"author={value.AsString}"));
        }
        if (TryGetKeyColumnValue("author_date", VariantValue.Operation.GreaterOrEquals, out value))
        {
            parameters.Add(GitHubApiClient.FormatUrl($"since={FormatTimestamp(value)}"));
        }
        if (TryGetKeyColumnValue("author_date", VariantValue.Operation.LessOrEquals, out value))
        {
            parameters.Add(GitHubApiClient.FormatUrl($"until={FormatTimestamp(value)}"));
        }
        if (TryGetKeyColumnValue("sha", VariantValue.Operation.Equals, out value))
        {
            parameters.Add(GitHubApiClient.FormatUrl($"sha={value.AsString}"));
        }
        var url = GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/commits") + "?" + string.Join('&', parameters);
        return FetchPagesAsync(fetcher, url, cancellationToken: cancellationToken);
    }
}
