#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitCommitVelocity.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitCommitVelocity.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitCommitVelocityCommand.RunAsync(workingDirectory);
var outputPath = Path.Combine(workingDirectory, "git-commit-velocity.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitCommitVelocityJsonContext.Default.GitCommitVelocity),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.MonthlyCommitCounts.Count} months.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitCommitVelocityCommand
{
    public static async Task<GitCommitVelocity> RunAsync(string workingDirectory)
    {
        var processResult = await GitRunner.RunAsync(
            workingDirectory,
            ["log", "--format=%aI"]);
        var months = processResult.StandardOutput
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static line => line.Trim())
            .Where(static line => DateTimeOffset.TryParse(
                line, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
            .Select(static line => DateTimeOffset.Parse(
                line, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind))
            .GroupBy(static date => (date.Year, date.Month))
            .OrderBy(static group => group.Key.Year)
            .ThenBy(static group => group.Key.Month)
            .Select(static group => new GitMonthlyCommitFrequency
            {
                Year = group.Key.Year,
                Month = group.Key.Month,
                CommitCount = group.Count()
            })
            .ToList();

        return new GitCommitVelocity
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            MonthlyCommitCounts = months
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitCommitVelocity))]
internal partial class GitCommitVelocityJsonContext : JsonSerializerContext;
