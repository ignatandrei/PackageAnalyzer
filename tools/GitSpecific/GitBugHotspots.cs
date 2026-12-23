#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitBugHotspots.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitBugHotspots.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitBugHotspotsCommand.RunAsync(workingDirectory);
var outputPath = Path.Combine(workingDirectory, "git-bug-hotspots.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitBugHotspotsJsonContext.Default.GitBugHotspots),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.Files.Count} bug-hotspot files.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitBugHotspotsCommand
{
    public static async Task<GitBugHotspots> RunAsync(string workingDirectory)
    {
        var processResult = await GitRunner.RunAsync(
            workingDirectory,
            ["log", "--format=format:", "--name-only", "--regexp-ignore-case",
             "--extended-regexp", "--grep=fix|bug|broken", "--since=2 years ago"]);
        var files = processResult.StandardOutput
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0)
            .GroupBy(static line => line, StringComparer.Ordinal)
            .Select(static group => new GitBugFileFrequency
            {
                FilePath = group.Key,
                BugCommitCount = group.Count()
            })
            .OrderByDescending(static item => item.BugCommitCount)
            .ThenBy(static item => item.FilePath, StringComparer.Ordinal)
            .ToList();

        return new GitBugHotspots
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            Files = files
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitBugHotspots))]
internal partial class GitBugHotspotsJsonContext : JsonSerializerContext;
