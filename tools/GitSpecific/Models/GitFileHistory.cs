sealed class GitFileHistory
{
    public int ExitCode { get; init; }
    public string StandardError { get; init; } = "";
    public List<DateTimeOffset> CommitDates { get; init; } = [];
}
