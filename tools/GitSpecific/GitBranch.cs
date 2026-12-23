#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitBranch.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitBranch.cs <folder>");
    return 1;
}

var result = await GitBranchCommand.RunAsync(args[0]);
Console.WriteLine(JsonSerializer.Serialize(result, GitBranchJsonContext.Default.GitBranch));
return result.ExitCode;
#endif

internal static class GitBranchCommand
{
    public static async Task<GitBranch> RunAsync(string workingDirectory)
    {
        var result = await GitRunner.RunAsync(workingDirectory, ["branch", "--show-current"]);
        return new GitBranch(result.ExitCode, result.StandardError,
            result.ExitCode == 0 ? result.StandardOutput.TrimEnd('\r', '\n') : null);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitBranch))]
internal partial class GitBranchJsonContext : JsonSerializerContext;
