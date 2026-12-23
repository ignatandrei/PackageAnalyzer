using System.Diagnostics;

internal static class GitRunner
{
    public static async Task<GitProcessResult> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git.exe",
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            InheritedHandles = [],
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var result = await Process.RunAndCaptureTextAsync(startInfo);

        return new GitProcessResult(
            result.ExitStatus.ExitCode,
            result.StandardOutput,
            result.StandardError);
    }
}
