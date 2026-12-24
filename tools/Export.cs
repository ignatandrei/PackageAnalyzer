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
    Console.WriteLine("Repository argument is missing or the supplied folder does not exist.");
    Console.Error.WriteLine("Usage: dotnet Export.cs <existing repository folder>");
    return 1;
}

var folder = Path.GetFullPath(args[0]);
Console.WriteLine($"Using repository folder: {folder}");
var toolsDirectory = Path.GetDirectoryName(SourcePath())!;
var output = Path.Combine(toolsDirectory, "output");
Console.WriteLine($"Using output folder: {output}");
Directory.CreateDirectory(output);
Console.WriteLine("Created the output folder if it did not already exist.");
var failures = 0;

var branch = await GitBranchCommand.RunAsync(folder);
Console.WriteLine("Read the current Git branch.");
await SaveAsync("git-branch.json", branch, GitBranchJsonContext.Default.GitBranch, branch.ExitCode);
Console.WriteLine("Saved the Git branch result.");
var origin = await GitOriginUrlCommand.RunAsync(folder);
Console.WriteLine("Read the Git origin URL.");
await SaveAsync("git-origin-url.json", origin, GitOriginUrlJsonContext.Default.GitOriginUrl, origin.ExitCode);
Console.WriteLine("Saved the Git origin URL result.");
var head = await GitHeadCommand.RunAsync(folder);
Console.WriteLine("Read the current Git HEAD.");
await SaveAsync("git-head.json", head, GitHeadJsonContext.Default.GitHead, head.ExitCode);
Console.WriteLine("Saved the Git HEAD result.");
var prefix = await GitPrefixCommand.RunAsync(folder);
Console.WriteLine("Read the repository-relative prefix.");
await SaveAsync("git-prefix.json", prefix, GitPrefixJsonContext.Default.GitPrefix, prefix.ExitCode);
Console.WriteLine("Saved the Git prefix result.");
var fileHistory = await GitFileHistoryCommand.RunAsync(folder);
Console.WriteLine("Collected Git file history.");
await SaveAsync("git-file-history.json", fileHistory, GitFileHistoryJsonContext.Default.GitFileHistory, fileHistory.ExitCode);
Console.WriteLine("Saved the Git file-history result.");
var commitHistory = await GitCommitHistoryCommand.RunAsync(folder);
Console.WriteLine("Collected Git commit history.");
await SaveAsync("git-commit-history.json", commitHistory, GitCommitHistoryJsonContext.Default.GitCommitHistory, commitHistory.ExitCode);
Console.WriteLine("Saved the Git commit-history result.");
var churn = await GitChurnHotspotsCommand.RunAsync(folder);
Console.WriteLine("Calculated Git churn hotspots.");
await SaveAsync("git-churn-hotspots.json", churn, GitChurnHotspotsJsonContext.Default.GitChurnHotspots, churn.ExitCode);
Console.WriteLine("Saved the Git churn-hotspots result.");
var busFactor = await GitBusFactorCommand.RunAsync(folder);
Console.WriteLine("Calculated the Git bus factor.");
await SaveAsync("git-bus-factor.json", busFactor, GitBusFactorJsonContext.Default.GitBusFactor, busFactor.ExitCode);
Console.WriteLine("Saved the Git bus-factor result.");
var currentYear = DateTime.Now.Year;
Console.WriteLine($"Using {currentYear} as the current year.");
var contributorsByYear = new List<(int Year, GitBusFactor Result)>();
Console.WriteLine("Initialized the yearly contributor results.");
foreach (var year in Enumerable.Range(currentYear - 2, 3).Reverse())
{
    var start = new DateTimeOffset(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Local));
    Console.WriteLine($"Set the start date for yearly contributors: {start:yyyy-MM-dd}.");
    var end = new DateTimeOffset(new DateTime(year + 1, 1, 1, 0, 0, 0, DateTimeKind.Local)).AddSeconds(-1);
    Console.WriteLine($"Set the end date for yearly contributors: {end:yyyy-MM-dd HH:mm:ss}.");
    var contributors = await GitBusFactorCommand.RunAsync(folder, start, end);
    Console.WriteLine($"Calculated contributors for {year}.");
    await SaveAsync($"git-contributors-{year}.json", contributors,
        GitBusFactorJsonContext.Default.GitBusFactor, contributors.ExitCode);
    Console.WriteLine($"Saved the contributor result for {year}.");
    contributorsByYear.Add((year, contributors));
    Console.WriteLine($"Added the {year} contributor result to the report data.");
}
var bugs = await GitBugHotspotsCommand.RunAsync(folder);
Console.WriteLine("Calculated Git bug hotspots.");
await SaveAsync("git-bug-hotspots.json", bugs, GitBugHotspotsJsonContext.Default.GitBugHotspots, bugs.ExitCode);
Console.WriteLine("Saved the Git bug-hotspots result.");
var velocity = await GitCommitVelocityCommand.RunAsync(folder);
Console.WriteLine("Calculated Git commit velocity.");
await SaveAsync("git-commit-velocity.json", velocity, GitCommitVelocityJsonContext.Default.GitCommitVelocity, velocity.ExitCode);
Console.WriteLine("Saved the Git commit-velocity result.");
var firefighting = await GitFirefightingCommand.RunAsync(folder);
Console.WriteLine("Calculated Git firefighting commits.");
await SaveAsync("git-firefighting.json", firefighting, GitFirefightingJsonContext.Default.GitFirefighting, firefighting.ExitCode);
Console.WriteLine("Saved the Git firefighting result.");

var churnHotspots = NamePerCountArray.FromData(
    churn.Files, item => item.FilePath, item => (long)item.ChangeCount, true);
Console.WriteLine("Formatted churn hotspots for the report.");
var busFactorCounts = NamePerCountArray.FromData(
    busFactor.Contributors, item => item.ContributorName, item => (long)item.CommitCount, true);
Console.WriteLine("Formatted bus-factor counts for the report.");
var bugHotspots = NamePerCountArray.FromData(
    bugs.Files, item => item.FilePath, item => (long)item.BugCommitCount, true);
Console.WriteLine("Formatted bug hotspots for the report.");
var yearlyFirefighting = firefighting.FirefightingCommits
    .GroupBy(item => item.CommitDate.Year)
    .OrderByDescending(group => group.Key)
    .Select(group => new { Year = group.Key, CommitCount = group.Count() });
Console.WriteLine("Grouped firefighting commits by year.");
var firefightingByYear = NamePerCountArray.FromData(
    yearlyFirefighting, item => item.Year.ToString(), item => (long)item.CommitCount, true);
Console.WriteLine("Formatted firefighting counts by year.");

var hasMoreThanOneYear = velocity.MonthlyCommitCounts
    .Select(item => item.Year)
    .Distinct()
    .Count() > 1;
Console.WriteLine($"Determined that commit velocity spans multiple years: {hasMoreThanOneYear}");
NamePerCountArray commitVelocity;
if (hasMoreThanOneYear)
{
    var yearlyCounts = velocity.MonthlyCommitCounts
        .GroupBy(item => item.Year)
        .OrderByDescending(group => group.Key)
        .Select(group => new { Year = group.Key, CommitCount = group.Sum(item => item.CommitCount) });
    Console.WriteLine("Grouped commit velocity by year.");
    commitVelocity = NamePerCountArray.FromData(
        yearlyCounts, item => $"Year {item.Year}:", item => (long)item.CommitCount, true);
    Console.WriteLine("Formatted yearly commit velocity.");
}
else
{
    commitVelocity = NamePerCountArray.FromData(
        velocity.MonthlyCommitCounts,
        item => $"{item.Year:D4}-{item.Month:D2}",
        item => (long)item.CommitCount,
        true);
    Console.WriteLine("Formatted monthly commit velocity.");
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
Console.WriteLine("Calculated the top changed files for the current three years.");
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
Console.WriteLine("Calculated the top commits for each year.");
var distinctFilesByYear = NamePerCountArray.FromData(
    commitHistory.Commits
        .GroupBy(commit => commit.CommitDate.Year)
        .Select(group => new
        {
            Year = group.Key,
            DistinctFileCount = group
                .SelectMany(commit => commit.Files)
                .Select(FilePathForFrequency)
                .Distinct(StringComparer.Ordinal)
                .LongCount()
        })
        .OrderByDescending(item => item.Year),
    item => item.Year.ToString(),
    item => item.DistinctFileCount,
    true);
Console.WriteLine("Calculated distinct files touched for each year.");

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
    CommitVelocity = commitVelocity,
    DistinctFilesByYear = distinctFilesByYear
};
Console.WriteLine("Built the report data object.");
var indexTemplatePath = Path.Combine(toolsDirectory, "index.template.html");
Console.WriteLine($"Using report template: {indexTemplatePath}");
var indexTemplate = await File.ReadAllTextAsync(indexTemplatePath);
Console.WriteLine("Read the HTML report template.");
const string reportDataPlaceholder = "__REPORT_DATA__";
if (!indexTemplate.Contains(reportDataPlaceholder, StringComparison.Ordinal))
{
    Console.WriteLine($"The HTML template is missing {reportDataPlaceholder}.");
    throw new InvalidOperationException($"The HTML template is missing {reportDataPlaceholder}.");
}

var indexHtml = indexTemplate.Replace(
    reportDataPlaceholder,
    JsonSerializer.Serialize(reportData),
    StringComparison.Ordinal);
Console.WriteLine("Inserted report data into the HTML template.");
var tabulatorCssSource = Path.Combine(output, "tabulator.min.css");
Console.WriteLine($"Using Tabulator CSS source: {tabulatorCssSource}");
var tabulatorCss = await File.ReadAllTextAsync(tabulatorCssSource);
indexHtml = ReplaceRequired(
    indexHtml,
    "<link rel=\"stylesheet\" href=\"tabulator.min.css\">",
    $"<style>\n{tabulatorCss}\n</style>");
Console.WriteLine("Embedded tabulator.min.css in the HTML report.");

foreach (var (fileName, scriptTag) in new[]
{
    ("tabulator.min-6.7.1.js", "<script src=\"tabulator.min-6.7.1.js\"></script>"),
    ("tabby.polyfills.min-12.0.3.js", "<script src=\"tabby.polyfills.min-12.0.3.js\"></script>"),
    ("echarts.min-6.1.0.js", "<script src=\"echarts.min-6.1.0.js\"></script>")
})
{
    var scriptPath = Path.Combine(output, fileName);
    Console.WriteLine($"Reading JavaScript for inline report: {scriptPath}");
    var script = await File.ReadAllTextAsync(scriptPath);
    script = script.Replace("</script", "<\\/script", StringComparison.OrdinalIgnoreCase);
    indexHtml = ReplaceRequired(indexHtml, scriptTag, $"<script>\n{script}\n</script>");
    Console.WriteLine($"Embedded {fileName} in the HTML report.");
}

await File.WriteAllTextAsync(Path.Combine(output, "index.html"), indexHtml, new UTF8Encoding(false));
Console.WriteLine("Wrote self-contained index.html.");

Console.WriteLine($"Results written to {output}");
return failures == 0 ? 0 : 1;

async Task SaveAsync<T>(string name, T value, JsonTypeInfo<T> typeInfo, int exitCode)
{
    await File.WriteAllTextAsync(Path.Combine(output, name),
        JsonSerializer.Serialize(value, typeInfo), new UTF8Encoding(false));
    Console.WriteLine($"Wrote JSON result file: {name}");
    if (exitCode != 0)
    {
        Console.WriteLine($"{name}: Git exited with code {exitCode}.");
        Console.Error.WriteLine($"{name}: Git exited with code {exitCode}.");
        failures++;
        Console.WriteLine("Incremented the Git failure count.");
    }
}

static string SourcePath([CallerFilePath] string path = "") => path;

static string ReplaceRequired(string content, string value, string replacement)
{
    if (!content.Contains(value, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"The HTML template is missing expected content: {value}");
    }

    return content.Replace(value, replacement, StringComparison.Ordinal);
}

static string FilePathForFrequency(GitFileChange file)
{
    var separator = file.FilePath.LastIndexOf('\t');
    if ((file.Status.StartsWith('R') || file.Status.StartsWith('C')) && separator >= 0)
    {
        var destinationPath = file.FilePath[(separator + 1)..];
        Console.WriteLine($"Used the destination path for a renamed or copied file: {destinationPath}");
        return destinationPath;
    }

    Console.WriteLine($"Used the normal file path: {file.FilePath}");
    return file.FilePath;
}
