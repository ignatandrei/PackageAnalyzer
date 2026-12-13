sealed class GitChurnHotspots
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<GitFileFrequency> Files { get; init; } = [];
}

sealed class GitFileFrequency
{
    public string FilePath { get; init; } = "";
    public int ChangeCount { get; init; }
}
