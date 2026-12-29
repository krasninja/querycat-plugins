using System.ComponentModel;
using System.Runtime.CompilerServices;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Git.Git;

namespace QueryCat.Plugins.Git.Inputs;

internal sealed class GitTagsRowsInput : AsyncEnumerableRowsInput<GitRef>
{
    [SafeFunction]
    [Description("Get Git tags.")]
    [FunctionSignature("git_tags(work_dir?: string := '.'): object<IRowsIterator>")]
    public static VariantValue GitTagsFunction(IExecutionThread thread)
    {
        var workingDirectory = thread.Stack[0].AsString;
        return VariantValue.CreateFromObject(new GitTagsRowsInput(workingDirectory));
    }

    private readonly string _workingDirectory;

    public GitTagsRowsInput(string workingDirectory)
    {
        _workingDirectory = workingDirectory;
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<GitRef> builder)
    {
        builder
            .AddProperty("full_name", p => p.FullName, "Tag full name.")
            .AddProperty("name", p => p.Name, "Tag short name.")
            .AddProperty("upstream", p => p.Upstream, "The name of a local ref which can be considered \"upstream\".")
            .AddProperty("is_current", p => p.IsCurrent, "Is it the current active ref.")
            .AddProperty("is_remote", p => p.IsRemote, "Is it the remote ref.")
            .AddProperty("is_merged", p => p.IsMerged, "Is it merged to the current ref.")
            .AddProperty("is_tag", p => p.IsTag, "Is it the tag ref.")
            .AddProperty("sha1", p => p.CommitSha1, "Tag SHA-1.")
            .AddProperty("message", p => p.CommitMessage, "Tag message.")
            .AddProperty("author_name", p => p.AuthorName, "Author name.")
            .AddProperty("author_email", p => p.AuthorEmail, "Author email.")
            .AddProperty("author_date", p => p.AuthorDate, "Author date.")
            .AddProperty("committer_name", p => p.Committer, "Committer name.")
            .AddProperty("committer_email", p => p.CommitterEmail, "Committer email.")
            .AddProperty("committer_date", p => p.CommitterDate, "Committer date.");
        base.Initialize(builder);
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<GitRef> GetDataAsync(Fetcher<GitRef> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var runner = new GitRunner("for-each-ref");
        runner.AddArgument("--format", GitRef.Pattern);
        runner.AddArgument("refs/tags");

        var output = await runner.RunAsync(_workingDirectory, cancellationToken);
        foreach (var tag in GitRef.Parse(output))
        {
            yield return tag;
        }
    }
}
