using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Functions;

internal static class GitPush
{
    [Description("Update Git remote refs using local refs.")]
    [FunctionSignature("git_push(work_dir?: string := '.', remote?: string := 'origin', branch?: string := ''): void")]
    public static async ValueTask<VariantValue> GitPushFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var workingDirectory = thread.Stack[0].AsString;
        var remote = thread.Stack[1].AsString;
        var branch = thread.Stack[2].AsString;

        var runner = new GitRunner("push");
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
