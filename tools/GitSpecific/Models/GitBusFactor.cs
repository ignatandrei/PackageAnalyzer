sealed class GitBusFactor
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<GitContributorFrequency> Contributors { get; init; } = [];
}

sealed class GitContributorFrequency
{
    public string ContributorName { get; init; } = "";
    public int CommitCount { get; init; }
}
