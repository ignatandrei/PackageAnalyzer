sealed class GitCommitHistory
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<GitCommitWithFiles> Commits { get; init; } = [];
}

sealed class GitCommitWithFiles
{
    public DateTimeOffset CommitDate { get; init; }
    public string CommitHash { get; init; } = "";
    public string CommitTitle { get; init; } = "";
    public List<GitFileChange> Files { get; init; } = [];
}

sealed class GitFileChange
{
    public string Status { get; init; } = "";
    public string FilePath { get; init; } = "";
}
