#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitFileHistory.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitFileHistory.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitFileHistoryCommand.RunAsync(workingDirectory);

var outputPath = Path.Combine(workingDirectory, "git-file-history.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitFileHistoryJsonContext.Default.GitFileHistory),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.CommitDates.Count} commit dates.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitFileHistoryCommand
{
    public static async Task<GitFileHistory> RunAsync(string workingDirectory)
    {
        var processResult = await GitRunner.RunAsync(
            workingDirectory,
            ["log", "--date=iso-strict", "--pretty=%ad", "--", "."]);

        var commitDates = processResult.StandardOutput
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static line => line.Trim())
            .Where(static line => DateTimeOffset.TryParse(line, out _))
            .Select(static line => DateTimeOffset.Parse(line))
            .ToList();

        return new GitFileHistory
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            CommitDates = commitDates
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitFileHistory))]
internal partial class GitFileHistoryJsonContext : JsonSerializerContext;
