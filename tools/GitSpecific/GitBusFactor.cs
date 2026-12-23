#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitBusFactor.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitBusFactor.cs <folder>");
    return 1;
}

var workingDirectory = args[0];
var result = await GitBusFactorCommand.RunAsync(workingDirectory);
var outputPath = Path.Combine(workingDirectory, "git-bus-factor.json");
await File.WriteAllTextAsync(outputPath,
    JsonSerializer.Serialize(result, GitBusFactorJsonContext.Default.GitBusFactor),
    new UTF8Encoding(false));

Console.WriteLine($"Parsed {result.Contributors.Count} contributors.");
Console.WriteLine($"Results written to {outputPath}");
return result.ExitCode;
#endif

internal static class GitBusFactorCommand
{
    public static async Task<GitBusFactor> RunAsync(
        string workingDirectory, DateTimeOffset? since = null, DateTimeOffset? until = null)
    {
        List<string> arguments = ["log", "--format=%aN", "--no-merges"];
        if (since is not null)
        {
            arguments.Add($"--since-as-filter={since.Value.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture)}");
        }
        if (until is not null)
        {
            arguments.Add($"--until={until.Value.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture)}");
        }
        var processResult = await GitRunner.RunAsync(workingDirectory, arguments);
        var contributors = processResult.StandardOutput
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0)
            .GroupBy(static line => line, StringComparer.Ordinal)
            .Select(static group => new GitContributorFrequency
            {
                ContributorName = group.Key,
                CommitCount = group.Count()
            })
            .OrderByDescending(static item => item.CommitCount)
            .ThenBy(static item => item.ContributorName, StringComparer.Ordinal)
            .ToList();

        return new GitBusFactor
        {
            ExitCode = processResult.ExitCode,
            StandardError = processResult.StandardError,
            Contributors = contributors
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitBusFactor))]
internal partial class GitBusFactorJsonContext : JsonSerializerContext;
