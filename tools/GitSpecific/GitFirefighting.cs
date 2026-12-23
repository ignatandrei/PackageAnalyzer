#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitFirefighting.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitFirefighting.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitFirefightingCommand.RunAsync(workingDirectory);
var outputPath = Path.Combine(workingDirectory, "git-firefighting.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitFirefightingJsonContext.Default.GitFirefighting),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.FirefightingCommits.Count} firefighting commits.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitFirefightingCommand
{
    public static async Task<GitFirefighting> RunAsync(string workingDirectory)
    {
        var processResult = await GitRunner.RunAsync(
            workingDirectory,
            ["log", "--format=%aI%x09%H%x09%s", "--since=10 years ago"]);
        var commits = new List<GitFirefightingCommit>();
        var pattern = new Regex(
            @"(?i)\b(fix(ed|es|ing)?|bug(s)?|repair(ed)?|hotfix|patch(ed)?|broken)\b");

        foreach (var line in processResult.StandardOutput
                     .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split('\t', 3, StringSplitOptions.None);
            if (parts.Length != 3 ||
                !DateTimeOffset.TryParse(parts[0], CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var date))
            {
                continue;
            }

            if (pattern.IsMatch(parts[2]))
            {
                commits.Add(new GitFirefightingCommit
                {
                    CommitDate = date,
                    CommitHash = parts[1].Trim(),
                    CommitSubject = parts[2].Trim()
                });
            }
        }

        return new GitFirefighting
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            FirefightingCommits = commits
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitFirefighting))]
internal partial class GitFirefightingJsonContext : JsonSerializerContext;
