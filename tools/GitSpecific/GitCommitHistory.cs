#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitCommitHistory.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitCommitHistory.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitCommitHistoryCommand.RunAsync(workingDirectory);

var outputPath = Path.Combine(workingDirectory, "git-commit-history.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitCommitHistoryJsonContext.Default.GitCommitHistory),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.Commits.Count} commits.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitCommitHistoryCommand
{
    public static async Task<GitCommitHistory> RunAsync(string workingDirectory)
    {
        var processResult = await GitRunner.RunAsync(
            workingDirectory,
            ["log", "--name-status", "--date=iso-strict", "--pretty=%ad %H %s", "."]);
        var commits = new List<GitCommitWithFiles>();
        GitCommitWithFiles? current = null;

        foreach (var line in processResult.StandardOutput
                     .Split(['\r', '\n'], StringSplitOptions.None))
        {
            var parts = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 &&
                DateTimeOffset.TryParse(parts[0], CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var date))
            {
                current = new GitCommitWithFiles
                {
                    CommitDate = date,
                    CommitHash = parts[1],
                    CommitTitle = parts.Length == 3 ? parts[2] : ""
                };
                commits.Add(current);
                continue;
            }

            var statusAndFile = line.Split(['\t', ' '], 2,
                StringSplitOptions.RemoveEmptyEntries);
            if (statusAndFile.Length == 2 && current is not null)
            {
                current.Files.Add(new GitFileChange
                {
                    Status = statusAndFile[0],
                    FilePath = statusAndFile[1]
                });
            }
        }

        return new GitCommitHistory
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            Commits = commits
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitCommitHistory))]
internal partial class GitCommitHistoryJsonContext : JsonSerializerContext;
