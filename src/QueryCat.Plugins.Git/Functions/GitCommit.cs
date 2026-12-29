using System.ComponentModel;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Functions;

internal static class GitCommit
{
    [Description("Create a Git commit from staged changes and return its SHA-1.")]
    [FunctionSignature("git_commit(message: string, work_dir?: string := '.'): string")]
    public static async ValueTask<VariantValue> GitCommitFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var message = thread.Stack[0].AsString;
        var workingDirectory = thread.Stack[1].AsString;

        var commitRunner = new GitRunner("commit");
        commitRunner.AddArgument("-m").AddArgument(message);
        await commitRunner.RunAsync(workingDirectory, cancellationToken);

        var revisionRunner = new GitRunner("rev-parse");
        revisionRunner.AddArgument("HEAD");
        var commitSha1 = await revisionRunner.RunAsync(workingDirectory, cancellationToken);
        return new VariantValue(commitSha1.Trim());
    }
}
