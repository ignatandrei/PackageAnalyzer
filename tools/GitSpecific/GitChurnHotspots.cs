#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitChurnHotspots.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitChurnHotspots.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitChurnHotspotsCommand.RunAsync(workingDirectory);
var outputPath = Path.Combine(workingDirectory, "git-churn-hotspots.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitChurnHotspotsJsonContext.Default.GitChurnHotspots),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.Files.Count} unique changed files.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitChurnHotspotsCommand
{
    public static async Task<GitChurnHotspots> RunAsync(string workingDirectory)
    {
        var processResult = await GitRunner.RunAsync(
            workingDirectory,
            ["log", "--format=format:", "--name-only", "--since=2 years ago"]);
        var files = processResult.StandardOutput
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0)
            .GroupBy(static line => line, StringComparer.Ordinal)
            .Select(static group => new GitFileFrequency
            {
                FilePath = group.Key,
                ChangeCount = group.Count()
            })
            .OrderByDescending(static item => item.ChangeCount)
            .ThenBy(static item => item.FilePath, StringComparer.Ordinal)
            .ToList();

        return new GitChurnHotspots
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            Files = files
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitChurnHotspots))]
internal partial class GitChurnHotspotsJsonContext : JsonSerializerContext;
