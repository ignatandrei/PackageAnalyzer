#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitPrefix.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitPrefix.cs <folder>");
    return 1;
}

var result = await GitPrefixCommand.RunAsync(args[0]);
Console.WriteLine(JsonSerializer.Serialize(result, GitPrefixJsonContext.Default.GitPrefix));
return result.ExitCode;
#endif

internal static class GitPrefixCommand
{
    public static async Task<GitPrefix> RunAsync(string workingDirectory)
    {
        var result = await GitRunner.RunAsync(workingDirectory, ["rev-parse", "--show-prefix"]);
        return new GitPrefix(result.ExitCode, result.StandardError,
            result.ExitCode == 0 ? result.StandardOutput.TrimEnd('\r', '\n') : null);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitPrefix))]
internal partial class GitPrefixJsonContext : JsonSerializerContext;
