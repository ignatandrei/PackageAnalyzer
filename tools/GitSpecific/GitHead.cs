#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitHead.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitHead.cs <folder>");
    return 1;
}

var result = await GitHeadCommand.RunAsync(args[0]);
Console.WriteLine(JsonSerializer.Serialize(result, GitHeadJsonContext.Default.GitHead));
return result.ExitCode;
#endif

internal static class GitHeadCommand
{
    public static async Task<GitHead> RunAsync(string workingDirectory)
    {
        var result = await GitRunner.RunAsync(workingDirectory, ["rev-parse", "HEAD"]);
        return new GitHead(result.ExitCode, result.StandardError,
            result.ExitCode == 0 ? result.StandardOutput.TrimEnd('\r', '\n') : null);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitHead))]
internal partial class GitHeadJsonContext : JsonSerializerContext;
