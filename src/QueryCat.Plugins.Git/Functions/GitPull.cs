using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Functions;

internal static class GitPull
{
    [Description("Fetch from a Git remote repository and integrate its changes into the current branch.")]
    [FunctionSignature("git_pull(work_dir?: string := '.', remote?: string := 'origin', branch?: string := ''): void")]
    public static async ValueTask<VariantValue> GitPullFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var workingDirectory = thread.Stack[0].AsString;
        var remote = thread.Stack[1].AsString;
        var branch = thread.Stack[2].AsString;

        var runner = new GitRunner("pull");
        if (!string.IsNullOrWhiteSpace(remote))
        {
            runner.AddArgument(remote);
        }
        if (!string.IsNullOrWhiteSpace(branch))
        {
            runner.AddArgument(branch);
        }
        await runner.RunAsync(workingDirectory, cancellationToken);
        return VariantValue.Null;
    }
}
