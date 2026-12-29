using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Functions;

internal static class GitRemoveBranch
{
    [Description("Remove a local Git branch. Set force to true to remove an unmerged branch.")]
    [FunctionSignature("git_remove_branch(branch: string, work_dir?: string := '.', force?: boolean := false): void")]
    public static async ValueTask<VariantValue> GitRemoveBranchFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var branch = thread.Stack[0].AsString;
        var workingDirectory = thread.Stack[1].AsString;
        var force = thread.Stack[2].AsBoolean;

        var runner = new GitRunner("branch");
        runner.AddArgument(force ? "-D" : "-d").AddArgument(branch);
        await runner.RunAsync(workingDirectory, cancellationToken);
        return VariantValue.Null;
    }
}
