sealed class GitFirefighting
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<GitFirefightingCommit> FirefightingCommits { get; init; } = [];
}

sealed class GitFirefightingCommit
{
    public DateTimeOffset CommitDate { get; init; }
    public string CommitHash { get; init; } = "";
    public string CommitSubject { get; init; } = "";
}
