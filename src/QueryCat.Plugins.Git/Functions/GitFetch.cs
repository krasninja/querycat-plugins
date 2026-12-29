using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Functions;

internal static class GitFetch
{
    [Description("Download objects and refs from a Git remote repository.")]
    [FunctionSignature("git_fetch(work_dir?: string := '.', remote?: string := 'origin'): void")]
    public static async ValueTask<VariantValue> GitFetchFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var workingDirectory = thread.Stack[0].AsString;
        var remote = thread.Stack[1].AsString;

        var runner = new GitRunner("fetch");
        if (!string.IsNullOrWhiteSpace(remote))
        {
            runner.AddArgument(remote);
        }
        await runner.RunAsync(workingDirectory, cancellationToken);
        return VariantValue.Null;
    }
}
