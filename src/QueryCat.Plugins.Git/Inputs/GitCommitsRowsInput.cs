using System.ComponentModel;
using System.Runtime.CompilerServices;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Inputs;

internal sealed class GitCommitsRowsInput : AsyncEnumerableRowsInput<GitCommitInfo>
{
    [SafeFunction]
    [Description("Get Git commit history.")]
    [FunctionSignature("git_commits(work_dir?: string := '.', ref?: string := 'HEAD'): object<IRowsIterator>")]
    public static VariantValue GitCommitsFunction(IExecutionThread thread)
    {
        var workingDirectory = thread.Stack[0].AsString;
        var reference = thread.Stack[1].AsString;
        return VariantValue.CreateFromObject(new GitCommitsRowsInput(workingDirectory, reference));
    }

    private readonly string _workingDirectory;
    private readonly string _reference;

    public GitCommitsRowsInput(string workingDirectory, string reference)
    {
        _workingDirectory = workingDirectory;
        _reference = reference;
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<GitCommitInfo> builder)
    {
        builder
            .AddProperty("sha1", p => p.Sha1, "Commit SHA-1.")
            .AddProperty("short_sha1", p => p.ShortSha1, "Abbreviated commit SHA-1.")
            .AddProperty("message", p => p.Message, "Full commit message.")
            .AddProperty("author_name", p => p.AuthorName, "Author name.")
            .AddProperty("author_email", p => p.AuthorEmail, "Author email.")
            .AddProperty("author_date", p => p.AuthorDate, "Author date.")
            .AddProperty("committer_name", p => p.CommitterName, "Committer name.")
            .AddProperty("committer_email", p => p.CommitterEmail, "Committer email.")
            .AddProperty("committer_date", p => p.CommitterDate, "Committer date.");
        base.Initialize(builder);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<GitCommitInfo> GetDataAsync(Fetcher<GitCommitInfo> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var runner = new GitRunner("log");
        runner.AddArgument("--format", GitCommitInfo.Pattern);
        if (!string.IsNullOrWhiteSpace(_reference))
        {
            runner.AddArgument(_reference);
        }
        runner.AddArgument("--");

        var output = await runner.RunAsync(_workingDirectory, cancellationToken);
        foreach (var commit in GitCommitInfo.Parse(output))
        {
            yield return commit;
        }
    }
}
