# Git command inventory

This document inventories Git commands invoked by the repository. It covers source-code process executions and scripts, not the generated `eshopJSON/output_*.json` test fixtures.

## Summary

| Executable | Location | Command(s) |
|---|---|---|
| `git.exe` | `src/NetPackageAnalyzer/NPA.GitInfo/GitInfo.cs` | `branch --show-current`, `config --get remote.origin.url`, `rev-parse HEAD` |
| `git.exe` | `src/NetPackageAnalyzer/AnalyzeMerge/ProcessOutput.cs` | `branch --show-current`, `diff --name-only HEAD`, `rev-parse --show-prefix` |
| `git.exe` | `src/NetPackageAnalyzer/NetPackageAnalyzeHistory/FileHistorySimple.cs` | `log --date=iso-strict --pretty="<...>" -- <path>` |
| `git` | `src/NetPackageAnalyzer/NetPackageAnalyzeHistory/Commits.cs` | `log --name-status --date=iso-strict --pretty="%ad %H" .` |
| `git` by default; configurable | `src/NetPackageAnalyzer/NPA.GitSummary/GitRepositorySummaryAnalyzer.cs` | `log` variants for churn, bus factor, bugs, velocity, and firefighting |
| `git` | `AnalyzeOthers.ps1` | `clone <url>` |

The executable name is inconsistent: most direct process launches use `git.exe`, while history and repository-summary code use `git`. On Windows, `git.exe` and `git` normally resolve to the same Git executable when Git is on `PATH`.

## C# commands

### Repository identity

**File:** `src/NetPackageAnalyzer/NPA.GitInfo/GitInfo.cs`

| Arguments | Purpose | Output handling |
|---|---|---|
| `branch --show-current` | Get the checked-out branch name. | Exactly one non-empty line is required. |
| `config --get remote.origin.url` | Get the origin remote URL. | Exactly one non-empty line is required; a trailing `.git` suffix is removed. |
| `rev-parse HEAD` | Get the full current commit hash. | Exactly one non-empty line is required. |

The common launcher sets `WorkingDirectory` to the requested repository folder and redirects standard output and error. Any standard-error text causes `ArgumentException`. The cache in `GitInfo.Construct` prevents repeated queries for the same folder.

### Merge-analysis queries

**File:** `src/NetPackageAnalyzer/AnalyzeMerge/ProcessOutput.cs`

| `GitData` | Arguments | Purpose | Output handling |
|---|---|---|---|
| `BranchName` | `branch --show-current` | Get the current branch. | Return standard output as text. |
| `Files` | `diff --name-only HEAD` | Get files changed relative to `HEAD`. | Return standard output as text. |
| `RelativeFolder` | `rev-parse --show-prefix` | Get the repository-relative prefix for the working directory. | Return standard output as text. |

The switch throws `ArgumentException` for unsupported `GitData` values. Standard error is treated as a failure. The `Files` and `BranchName` cases are present but some call sites are commented out.

### File and folder history

**File:** `src/NetPackageAnalyzer/NetPackageAnalyzeHistory/FileHistorySimple.cs`

The command is built dynamically:

```text
git.exe log --date=iso-strict --pretty="%ad" -- <path-or-.>
```

- `<path>` is the filename passed to `FileFolderHistorySimple`.
- `.` is used for whole-folder history when `Initialize(true)` is called.

The output is one strict ISO date per line. The code parses the first 10 characters as `yyyy-MM-dd`, groups counts by year, and records the earliest and latest commit dates.

The initial one-off 100,000-line `log --pretty=oneline` form is commented out.

### Commit and file-status history

**File:** `src/NetPackageAnalyzer/NetPackageAnalyzeHistory/Commits.cs`

```text
git log --name-status --date=iso-strict --pretty="%ad %H" .
```

This command asks Git to show commit dates and hashes together with each commit's file status. The parser:

- Recognizes lines beginning with a commit date and extracts the hash.
- Recognizes subsequent file-status lines and adds the named file to the current commit.
- Runs in the repository folder supplied to `FolderHistoryCommits`.
- Has no redirect for standard error, unlike the other C# Git integrations.

### Repository summary

**File:** `src/NetPackageAnalyzer/NPA.GitSummary/GitRepositorySummaryAnalyzer.cs`

The executable is configurable through the `GitRepositorySummaryAnalyzer` constructor. It defaults to `git`, and `ArgumentList` is used instead of a combined argument string.

All five commands run concurrently and receive the repository path as `WorkingDirectory`.

| Report | Arguments | Default scope | Purpose |
|---|---|---|---|
| Churn hotspots | `log --format=format: --name-only [--since=<ChurnSince>]` | 2 years | Lists changed file names for frequency counting. |
| Bus factor | `log --format=%aN --no-merges` | Unlimited | Lists author names from non-merge commits. |
| Bug hotspots | `log --format=format: --name-only --regexp-ignore-case --extended-regexp --grep=fix\|bug\|broken [--since=<BugSince>]` | 2 years | Lists files changed in commits whose subject or body matches bug-related terms. |
| Commit velocity | `log --format=%aI` | Unlimited | Lists ISO-8601 author dates, grouped into monthly commit counts. |
| Firefighting | `log --format=%aI%x09%H%x09%s [--since=<FirefightingSince>]` | 2 years | Returns date, SHA, and subject separated by tabs for firefighting detection. |

Default summary options are declared in `src/NetPackageAnalyzer/NPA.GitSummary/GitRepositorySummaryReport.cs`.

The runner throws `InvalidOperationException` if Git exits with a nonzero code. It includes the reconstructed `git <arguments>` command and standard error in the exception.

The HTML export configures this analyzer with `git` in `src/NetPackageAnalyzer/NetPackageAnalyzerExportHTML/GenerateHTML.cs`.

## PowerShell command

**File:** `AnalyzeOthers.ps1`

```powershell
git clone $url
```

This command runs only when the target repository directory does not already exist. `$url` is the repository URL supplied by the script input, and the clone destination is the directory named `$name`.

## Current-folder parameter verification

The following commands have parameters that can use `.` or the current working directory:

| Command | Current-folder parameter | Verified result |
|---|---|---|
| `git.exe log --date=iso-strict --pretty="%ad" -- .` | `.` selects repository-folder history. | Exit 0; 470 output lines. |
| `git log --name-status --date=iso-strict --pretty="%ad %H" .` | `.` selects repository-folder history. | Exit 0; 7,333 output lines. |
| `git log --format=format: --name-only --since=2 years ago` | Repository root is the working directory; no path argument is required. | Exit 0; 817 output lines. |
| `git log --format=%aN --no-merges` | Repository root is the working directory; no path argument is required. | Exit 0; 467 output lines. |
| `git log --format=format: --name-only --regexp-ignore-case --extended-regexp --grep=fix\|bug\|broken --since=2 years ago` | Repository root is the working directory; no path argument is required. | Exit 0; 5 output lines. |
| `git log --format=%aI` | Repository root is the working directory; no path argument is required. | Exit 0; 481 output lines. |
| `git log --format=%aI%x09%H%x09%s --since=2 years ago` | Repository root is the working directory; no path argument is required. | Exit 0; 61 output lines. |

The following parameterized commands cannot use the current folder as their required parameter:

- `git clone <url>` requires a repository URL.
- `git diff --name-only HEAD` uses `HEAD` and does not require a path parameter.
- `git rev-parse` and `branch` queries operate on the repository selected by the working directory.

The following commands have separate .NET 11 file-based C# applications. Each requires a folder argument and defines an asynchronous `RunAsync(string workingDirectory)` method that returns its parsed data. JSON output files are written to the supplied folder.

To export all results as separate JSON files in `tools/output/`, run:

```powershell
dotnet ".\tools\Export.cs" "<repository folder>"
```

The exporter also writes `git-branch.json`, `git-origin-url.json`, `git-head.json`, and `git-prefix.json`. Existing files with these output names are overwritten.

| C# file | Parsed class | Output file |
|---|---|---|
| [`tools/GitSpecific/GitFileHistory.cs`](../tools/GitSpecific/GitFileHistory.cs) | `GitFileHistory`, `List<DateTimeOffset> CommitDates` | `git-file-history.json` |
| [`tools/GitSpecific/GitCommitHistory.cs`](../tools/GitSpecific/GitCommitHistory.cs) | `GitCommitHistory`, `GitCommitWithFiles`, `GitFileChange` | `git-commit-history.json` |
| [`tools/GitSpecific/GitChurnHotspots.cs`](../tools/GitSpecific/GitChurnHotspots.cs) | `GitChurnHotspots`, `GitFileFrequency` | `git-churn-hotspots.json` |
| [`tools/GitSpecific/GitBusFactor.cs`](../tools/GitSpecific/GitBusFactor.cs) | `GitBusFactor`, `GitContributorFrequency` | `git-bus-factor.json` |
| [`tools/GitSpecific/GitBugHotspots.cs`](../tools/GitSpecific/GitBugHotspots.cs) | `GitBugHotspots`, `GitBugFileFrequency` | `git-bug-hotspots.json` |
| [`tools/GitSpecific/GitCommitVelocity.cs`](../tools/GitSpecific/GitCommitVelocity.cs) | `GitCommitVelocity`, `GitMonthlyCommitFrequency` | `git-commit-velocity.json` |
| [`tools/GitSpecific/GitFirefighting.cs`](../tools/GitSpecific/GitFirefighting.cs) | `GitFirefighting`, `GitFirefightingCommit` | `git-firefighting.json` |
| [`tools/GitSpecific/GitBranch.cs`](../tools/GitSpecific/GitBranch.cs) | `GitBranch` | stdout (JSON) |
| [`tools/GitSpecific/GitOriginUrl.cs`](../tools/GitSpecific/GitOriginUrl.cs) | `GitOriginUrl` | stdout (JSON) |
| [`tools/GitSpecific/GitHead.cs`](../tools/GitSpecific/GitHead.cs) | `GitHead` | stdout (JSON) |
| [`tools/GitSpecific/GitPrefix.cs`](../tools/GitSpecific/GitPrefix.cs) | `GitPrefix` | stdout (JSON) |

### .NET 11 file-based-app features used

The command-specific files use these file-based-app capabilities:

- `#!/usr/bin/env dotnet` as the first line for Unix direct execution.
- `#:include` directives to compile the shared process runner and the data models from `tools/GitSpecific/Models/` into each app.
- `#:property TargetFramework=net11.0` to target .NET 11.
- `#:property PublishAot=false` to keep these process-heavy utilities on the managed execution path.
- `#:property OutputType=Exe` to keep each file executable.
- Source-generated `System.Text.Json` contexts for reflection-free JSON serialization.

Run a command-specific file with the .NET 11 shorthand:

```powershell
dotnet ".\tools\GitSpecific\GitFileHistory.cs" "."
```

Or use explicit file-based-app commands:

```powershell
dotnet run --file ".\tools\GitSpecific\GitFileHistory.cs" -- "."
dotnet build ".\tools\GitSpecific\GitFileHistory.cs"
dotnet format ".\tools\GitSpecific\GitFileHistory.cs"
dotnet clean ".\tools\GitSpecific\GitFileHistory.cs"
```

The shared [`tools/GitSpecific/GitRunner.cs`](../tools/GitSpecific/GitRunner.cs) file contains no top-level statements and is included by each command file. The repository remains usable as a project: file-based apps avoid the repository's project cones by being stored in `tools/`, and `#:include` gives each app the shared process runner and models without creating a project file.

The shared runner uses .NET 11's `InheritedHandles = []` to restrict additional handle inheritance and `Process.RunAndCaptureTextAsync` to capture stdout, stderr, and the exit status. It retains complete output in memory for the command-specific parsers.
