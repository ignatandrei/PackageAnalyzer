#!/usr/bin/env dotnet
#:include GitRunner.net$([MSBuild]::GetTargetFrameworkVersion('$(TargetFramework)',1)).cs
#:include Models\GitProcessResult.cs
#:include Models\GitOriginUrl.cs
#:property PublishAot=false
#:property OutputType=Exe

using System.Text.Json;
using System.Text.Json.Serialization;

#if !GIT_EXPORT
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet GitOriginUrl.cs <folder>");
    return 1;
}

var result = await GitOriginUrlCommand.RunAsync(args[0]);
Console.WriteLine(JsonSerializer.Serialize(result, GitOriginUrlJsonContext.Default.GitOriginUrl));
return result.ExitCode;
#endif

internal static class GitOriginUrlCommand
{
    public static async Task<GitOriginUrl> RunAsync(string workingDirectory)
    {
        var result = await GitRunner.RunAsync(workingDirectory, ["config", "--get", "remote.origin.url"]);
        return new GitOriginUrl(result.ExitCode, result.StandardError,
            result.ExitCode == 0 ? result.StandardOutput.TrimEnd('\r', '\n') : null);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GitOriginUrl))]
internal partial class GitOriginUrlJsonContext : JsonSerializerContext;
