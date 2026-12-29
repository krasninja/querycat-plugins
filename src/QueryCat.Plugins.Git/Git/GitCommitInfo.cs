namespace QueryCat.Plugins.Git.Git;

internal sealed class GitCommitInfo
{
    private const char FieldSeparator = '\u001F';
    private const char RecordSeparator = '\u001E';

    // https://git-scm.com/docs/git-log#_pretty_formats.
    public const string Pattern =
        "%H%x1F" + // 0
        "%h%x1F" + // 1
        "%B%x1F" + // 2
        "%an%x1F" + // 3
        "%ae%x1F" + // 4
        "%at%x1F" + // 5
        "%cn%x1F" + // 6
        "%ce%x1F" + // 7
        "%ct%x1E"; // 8

    public string Sha1 { get; set; } = string.Empty;

    public string ShortSha1 { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string AuthorName { get; set; } = string.Empty;

    public string AuthorEmail { get; set; } = string.Empty;

    public DateTimeOffset? AuthorDate { get; set; }

    public string CommitterName { get; set; } = string.Empty;

    public string CommitterEmail { get; set; } = string.Empty;

    public DateTimeOffset? CommitterDate { get; set; }

    public static IEnumerable<GitCommitInfo> Parse(string output)
    {
        foreach (var record in output.Split(RecordSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var items = record.Split(FieldSeparator);
            if (items.Length < 9)
            {
                continue;
            }

            yield return new GitCommitInfo
            {
                Sha1 = items[0].Trim(),
                ShortSha1 = items[1],
                Message = items[2].Trim(),
                AuthorName = items[3],
                AuthorEmail = items[4],
                AuthorDate = GitUtils.ParseDate(items[5]),
                CommitterName = items[6],
                CommitterEmail = items[7],
                CommitterDate = GitUtils.ParseDate(items[8]),
            };
        }
    }
}
