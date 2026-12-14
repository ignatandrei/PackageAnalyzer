sealed class GitBugHotspots
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<GitBugFileFrequency> Files { get; init; } = [];
}

sealed class GitBugFileFrequency
{
    public string FilePath { get; init; } = "";
    public int BugCommitCount { get; init; }
}
