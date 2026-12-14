sealed class GitCommitVelocity
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<GitMonthlyCommitFrequency> MonthlyCommitCounts { get; init; } = [];
}

sealed class GitMonthlyCommitFrequency
{
    public int Year { get; init; }
    public int Month { get; init; }
    public int CommitCount { get; init; }
}
