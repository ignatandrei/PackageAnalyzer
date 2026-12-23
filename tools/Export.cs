#!/usr/bin/env dotnet
#:include NamePerCountArray.cs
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
var toolsDirectory = Path.GetDirectoryName(SourcePath())!;
var output = Path.Combine(toolsDirectory, "output");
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
var currentYear = DateTime.Now.Year;
var contributorsByYear = new List<(int Year, GitBusFactor Result)>();
foreach (var year in Enumerable.Range(currentYear - 2, 3).Reverse())
{
    var start = new DateTimeOffset(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Local));
    var end = new DateTimeOffset(new DateTime(year + 1, 1, 1, 0, 0, 0, DateTimeKind.Local)).AddSeconds(-1);
    var contributors = await GitBusFactorCommand.RunAsync(folder, start, end);
    await SaveAsync($"git-contributors-{year}.json", contributors,
        GitBusFactorJsonContext.Default.GitBusFactor, contributors.ExitCode);
    contributorsByYear.Add((year, contributors));
}
var bugs = await GitBugHotspotsCommand.RunAsync(folder);
await SaveAsync("git-bug-hotspots.json", bugs, GitBugHotspotsJsonContext.Default.GitBugHotspots, bugs.ExitCode);
var velocity = await GitCommitVelocityCommand.RunAsync(folder);
await SaveAsync("git-commit-velocity.json", velocity, GitCommitVelocityJsonContext.Default.GitCommitVelocity, velocity.ExitCode);
var firefighting = await GitFirefightingCommand.RunAsync(folder);
await SaveAsync("git-firefighting.json", firefighting, GitFirefightingJsonContext.Default.GitFirefighting, firefighting.ExitCode);

var churnHotspots = NamePerCountArray.FromData(
    churn.Files, item => item.FilePath, item => (long)item.ChangeCount, true);
var busFactorCounts = NamePerCountArray.FromData(
    busFactor.Contributors, item => item.ContributorName, item => (long)item.CommitCount, true);
var bugHotspots = NamePerCountArray.FromData(
    bugs.Files, item => item.FilePath, item => (long)item.BugCommitCount, true);
var yearlyFirefighting = firefighting.FirefightingCommits
    .GroupBy(item => item.CommitDate.Year)
    .OrderByDescending(group => group.Key)
    .Select(group => new { Year = group.Key, CommitCount = group.Count() });
var firefightingByYear = NamePerCountArray.FromData(
    yearlyFirefighting, item => item.Year.ToString(), item => (long)item.CommitCount, true);

var hasMoreThanOneYear = velocity.MonthlyCommitCounts
    .Select(item => item.Year)
    .Distinct()
    .Count() > 1;
NamePerCountArray commitVelocity;
if (hasMoreThanOneYear)
{
    var yearlyCounts = velocity.MonthlyCommitCounts
        .GroupBy(item => item.Year)
        .OrderByDescending(group => group.Key)
        .Select(group => new { Year = group.Key, CommitCount = group.Sum(item => item.CommitCount) });
    commitVelocity = NamePerCountArray.FromData(
        yearlyCounts, item => $"Year {item.Year}:", item => (long)item.CommitCount, true);
}
else
{
    commitVelocity = NamePerCountArray.FromData(
        velocity.MonthlyCommitCounts,
        item => $"{item.Year:D4}-{item.Month:D2}",
        item => (long)item.CommitCount,
        true);
}

var topFilesByYear = Enumerable.Range(0, 3)
    .Select(yearOffset =>
    {
        var year = currentYear - yearOffset;
        var topFiles = commitHistory.Commits
            .Where(commit => commit.CommitDate.Year == year)
            .SelectMany(commit => commit.Files)
            .GroupBy(FilePathForFrequency, StringComparer.Ordinal)
            .Select(group => new { FilePath = group.Key, CommitCount = group.Count() })
            .OrderByDescending(item => item.CommitCount)
            .ThenBy(item => item.FilePath, StringComparer.Ordinal)
            .Take(10)
            .ToArray();
        return new
        {
            Year = year,
            Files = NamePerCountArray.FromData(
                topFiles, item => item.FilePath, item => (long)item.CommitCount, true)
        };
    })
    .ToArray();
var topCommitsByYear = commitHistory.Commits
    .GroupBy(commit => commit.CommitDate.Year)
    .OrderByDescending(group => group.Key)
    .Select(group => new
    {
        Year = group.Key,
        Commits = new
        {
            NamePerCounts = group
                .OrderByDescending(commit => commit.Files.Count)
                .ThenByDescending(commit => commit.CommitDate)
                .ThenBy(commit => commit.CommitHash, StringComparer.Ordinal)
                .Take(10)
                .Select(commit => new
                {
                    Name = $"{commit.CommitDate:yyyy-MM-dd} {commit.CommitHash[..Math.Min(8, commit.CommitHash.Length)]}",
                    Count = commit.Files.Count,
                    commit.CommitHash,
                    commit.CommitTitle
                })
                .ToArray(),
            Descending = true
        }
    })
    .ToArray();

var reportData = new
{
    BranchName = branch.BranchName,
    OriginUrl = origin.OriginUrl,
    RelativePrefix = prefix.RelativePrefix,
    CommitVelocityByYear = hasMoreThanOneYear,
    TopFilesByYear = topFilesByYear,
    TopCommitsByYear = topCommitsByYear,
    ChurnHotspots = churnHotspots,
    BusFactor = busFactorCounts,
    ContributorsByYear = contributorsByYear.Select(item => new
    {
        item.Year,
        Contributors = NamePerCountArray.FromData(
            item.Result.Contributors, contributor => contributor.ContributorName,
            contributor => (long)contributor.CommitCount, true)
    }).ToArray(),
    BugHotspots = bugHotspots,
    FirefightingByYear = firefightingByYear,
    CommitVelocity = commitVelocity
};
var indexTemplatePath = Path.Combine(toolsDirectory, "index.template.html");
var indexTemplate = await File.ReadAllTextAsync(indexTemplatePath);
const string reportDataPlaceholder = "__REPORT_DATA__";
if (!indexTemplate.Contains(reportDataPlaceholder, StringComparison.Ordinal))
{
    throw new InvalidOperationException($"The HTML template is missing {reportDataPlaceholder}.");
}

var indexHtml = indexTemplate.Replace(
    reportDataPlaceholder,
    JsonSerializer.Serialize(reportData),
    StringComparison.Ordinal);
await File.WriteAllTextAsync(
    Path.Combine(output, "index.html"),
    indexHtml,
    new UTF8Encoding(false));

var tabulatorCssSource = Path.GetFullPath(Path.Combine(
    toolsDirectory, "..", "src", "NetPackageAnalyzer", "NPA.Resources", "tabulator.min.css"));
File.Copy(tabulatorCssSource, Path.Combine(output, "tabulator.min.css"), true);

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

static string FilePathForFrequency(GitFileChange file)
{
    var separator = file.FilePath.LastIndexOf('\t');
    if ((file.Status.StartsWith('R') || file.Status.StartsWith('C')) && separator >= 0)
    {
        return file.FilePath[(separator + 1)..];
    }

    return file.FilePath;
}
