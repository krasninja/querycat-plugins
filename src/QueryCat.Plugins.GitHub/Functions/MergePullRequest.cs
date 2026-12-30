using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Functions;

/// <summary>
/// Merge the pull request into the base branch.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/pulls/pulls#merge-a-pull-request.
/// </remarks>
internal static class MergePullRequest
{
    [Description("Merge GitHub pull request into the base branch. Merge method can be 'merge', 'squash' or 'rebase'. " +
        "If sha is set, the pull request head must match it. Returns the merge commit SHA.")]
    [FunctionSignature("github_merge_pull_request(repository_full_name: string, number: integer, merge_method?: string := 'merge', " +
        "commit_title?: string := '', commit_message?: string := '', sha?: string := ''): string")]
    public static async ValueTask<VariantValue> MergePullRequestFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var (owner, repository) = BaseRowsInput.SplitFullRepositoryName(thread.Stack[0].AsString);
        var number = thread.Stack[1].AsInteger
            ?? throw new QueryCatException("The pull request number is required.");
        var mergeMethod = thread.Stack[2].AsString.Trim().ToLowerInvariant();
        if (mergeMethod is not ("merge" or "squash" or "rebase"))
        {
            throw new QueryCatException($"Invalid merge method '{mergeMethod}'. Use 'merge', 'squash' or 'rebase'.");
        }

        var body = new JsonObject
        {
            ["merge_method"] = mergeMethod,
        };
        AddIfNotEmpty(body, "commit_title", thread.Stack[3].AsString);
        AddIfNotEmpty(body, "commit_message", thread.Stack[4].AsString);
        AddIfNotEmpty(body, "sha", thread.Stack[5].AsString);

        var client = new GitHubApiClient(await General.GetTokenAsync(thread, cancellationToken));
        var result = await client.SendJsonAsync(HttpMethod.Put,
            GitHubApiClient.FormatUrl($"repos/{owner}/{repository}/pulls/{number}/merge"), body, cancellationToken);
        return new VariantValue(result.GetString("sha"));
    }

    private static void AddIfNotEmpty(JsonObject body, string name, string value)
    {
        // Skip empty values, so GitHub uses its defaults.
        if (!string.IsNullOrWhiteSpace(value))
        {
            body[name] = value;
        }
    }
}
