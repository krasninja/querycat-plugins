using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Functions;

internal static class GitCreateBranch
{
    [Description("Create a Git branch, optionally from a start point, and optionally check it out.")]
    [FunctionSignature("git_create_branch(branch: string, work_dir?: string := '.', checkout?: boolean := false, start_point?: string := ''): void")]
    public static async ValueTask<VariantValue> GitCreateBranchFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var branch = thread.Stack[0].AsString;
        var workingDirectory = thread.Stack[1].AsString;
        var checkout = thread.Stack[2].AsBoolean;
        var startPoint = thread.Stack[3].AsString;

        var runner = new GitRunner(checkout ? "checkout" : "branch");
        if (checkout)
        {
            runner.AddArgument("-b");
        }
        runner.AddArgument(branch);
        if (!string.IsNullOrWhiteSpace(startPoint))
        {
            runner.AddArgument(startPoint);
        }
        await runner.RunAsync(workingDirectory, cancellationToken);
        return VariantValue.Null;
    }
}
