#!/usr/bin/env dotnet
#:include GitSpecific\GitBranch.cs
#:include GitSpecific\GitOriginUrl.cs
#:include GitSpecific\GitHead.cs
#:include GitSpecific\GitPrefix.cs
#:include GitSpecific\GitFileHistory.cs
#:include GitSpecific\GitCommitHistory.cs
#:include GitSpecific\GitChurnHotspots.cs
#:include GitSpecific\GitBusFactor.cs
#:include GitSpecific\GitBugHotspots.cs
#:include GitSpecific\GitCommitVelocity.cs
#:include GitSpecific\GitFirefighting.cs
#:property TargetFramework=net11.0
#:property PublishAot=false
#:property OutputType=Exe
#:property DefineConstants=GIT_EXPORT
#:property NoWarn=CS2002

// Each included command includes the shared runner and process-result model.

using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

if (args.Length != 1 || !Directory.Exists(args[0]))
{
    Console.Error.WriteLine("Usage: dotnet Export.cs <existing repository folder>");
    return 1;
}

var folder = Path.GetFullPath(args[0]);
var output = Path.Combine(Path.GetDirectoryName(SourcePath())!, "output");
Directory.CreateDirectory(output);
var failures = 0;

var branch = await GitBranchCommand.RunAsync(folder);
await SaveAsync("git-branch.json", branch, GitBranchJsonContext.Default.GitBranch, branch.ExitCode);
var origin = await GitOriginUrlCommand.RunAsync(folder);
await SaveAsync("git-origin-url.json", origin, GitOriginUrlJsonContext.Default.GitOriginUrl, origin.ExitCode);
var head = await GitHeadCommand.RunAsync(folder);
await SaveAsync("git-head.json", head, GitHeadJsonContext.Default.GitHead, head.ExitCode);
var prefix = await GitPrefixCommand.RunAsync(folder);
await SaveAsync("git-prefix.json", prefix, GitPrefixJsonContext.Default.GitPrefix, prefix.ExitCode);
var fileHistory = await GitFileHistoryCommand.RunAsync(folder);
await SaveAsync("git-file-history.json", fileHistory, GitFileHistoryJsonContext.Default.GitFileHistory, fileHistory.ExitCode);
var commitHistory = await GitCommitHistoryCommand.RunAsync(folder);
await SaveAsync("git-commit-history.json", commitHistory, GitCommitHistoryJsonContext.Default.GitCommitHistory, commitHistory.ExitCode);
var churn = await GitChurnHotspotsCommand.RunAsync(folder);
await SaveAsync("git-churn-hotspots.json", churn, GitChurnHotspotsJsonContext.Default.GitChurnHotspots, churn.ExitCode);
var busFactor = await GitBusFactorCommand.RunAsync(folder);
await SaveAsync("git-bus-factor.json", busFactor, GitBusFactorJsonContext.Default.GitBusFactor, busFactor.ExitCode);
var bugs = await GitBugHotspotsCommand.RunAsync(folder);
await SaveAsync("git-bug-hotspots.json", bugs, GitBugHotspotsJsonContext.Default.GitBugHotspots, bugs.ExitCode);
var velocity = await GitCommitVelocityCommand.RunAsync(folder);
await SaveAsync("git-commit-velocity.json", velocity, GitCommitVelocityJsonContext.Default.GitCommitVelocity, velocity.ExitCode);
var firefighting = await GitFirefightingCommand.RunAsync(folder);
await SaveAsync("git-firefighting.json", firefighting, GitFirefightingJsonContext.Default.GitFirefighting, firefighting.ExitCode);

Console.WriteLine($"Results written to {output}");
return failures == 0 ? 0 : 1;

async Task SaveAsync<T>(string name, T value, JsonTypeInfo<T> typeInfo, int exitCode)
{
    await File.WriteAllTextAsync(Path.Combine(output, name),
        JsonSerializer.Serialize(value, typeInfo), new UTF8Encoding(false));
    if (exitCode != 0)
    {
        Console.Error.WriteLine($"{name}: Git exited with code {exitCode}.");
        failures++;
    }
}

static string SourcePath([CallerFilePath] string path = "") => path;
