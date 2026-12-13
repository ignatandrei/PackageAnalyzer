internal sealed record GitProcessResult(
    int ExitCode,
    string StandardOutput,
    string StandardError);
