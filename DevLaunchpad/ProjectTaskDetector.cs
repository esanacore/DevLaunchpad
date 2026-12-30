// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevLaunchpad;

/// <summary>
/// Finds the common things you run in a repository (npm scripts, dotnet test, cargo run,
/// make targets, docker compose, and so on) by reading files at the repository root.
///
/// Detection never runs a process. Every task name that comes from a file (a script name,
/// a make target) must match <see cref="IsSafeTaskToken"/> before it is put into a command
/// line, so a hostile package.json cannot inject extra shell commands.
/// </summary>
internal static partial class ProjectTaskDetector
{
    /// <summary>Most tasks listed from a single source (scripts, targets, recipes).</summary>
    internal const int MaxTasksPerSource = 25;

    private static readonly string[] ComposeFileNames = ["compose.yaml", "compose.yml", "docker-compose.yml", "docker-compose.yaml"];
    private static readonly string[] PytestMarkerFiles = ["pyproject.toml", "requirements.txt", "requirements-dev.txt", "pytest.ini"];

    /// <summary>Files larger than this are skipped rather than parsed.</summary>
    internal const long MaxFileBytes = 256 * 1024;

    // Letters, digits, and a few punctuation marks common in script names (build:prod, test.unit).
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9:_.@/+-]{0,63}$")]
    private static partial Regex SafeToken();

    // Makefile target at the start of a line: "build:", "test-unit: deps" or "clean::".
    // Not an assignment: "x := y", "x ::= y" or "x :::= y" (the colons run straight into "=").
    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9_.-]*)\s*:(?!:*=)")]
    private static partial Regex MakeTarget();

    // justfile recipe: "build:" or "test arg='x':". Not "x := y" assignments.
    [GeneratedRegex(@"^@?([A-Za-z0-9][A-Za-z0-9_-]*)(\s+[^:]*)?:(?!=)")]
    private static partial Regex JustRecipe();

    /// <summary>
    /// Returns <c>true</c> when <paramref name="token"/> is safe to place, unquoted, in a
    /// terminal command line: no spaces, quotes, or shell operators.
    /// </summary>
    public static bool IsSafeTaskToken(string? token)
        => !string.IsNullOrEmpty(token) && SafeToken().IsMatch(token);

    /// <summary>
    /// Detects tasks for the repository at <paramref name="repoPath"/>. Returns an empty list
    /// when nothing is found or the folder cannot be read.
    /// </summary>
    public static List<ProjectTask> Detect(string repoPath)
    {
        var tasks = new List<ProjectTask>();

        if (string.IsNullOrWhiteSpace(repoPath) || !Directory.Exists(repoPath))
        {
            return tasks;
        }

        try
        {
            AddNodeTasks(repoPath, tasks);
            AddDotNetTasks(repoPath, tasks);
            AddSimpleTasks(repoPath, tasks);
            AddMakeTasks(repoPath, tasks);
            AddJustTasks(repoPath, tasks);
            AddComposeTasks(repoPath, tasks);
        }
        catch (Exception ex)
        {
            DevLaunchpadConfig.WriteDebugLog($"Task detection failed for '{repoPath}': {ex.Message}");
        }

        return tasks;
    }

    /// <summary>
    /// Picks the Node package manager from the lockfile in the folder: pnpm, yarn, bun, or npm.
    /// </summary>
    internal static string DetectNodePackageManager(string repoPath)
    {
        if (File.Exists(Path.Combine(repoPath, "pnpm-lock.yaml"))) return "pnpm";
        if (File.Exists(Path.Combine(repoPath, "yarn.lock"))) return "yarn";
        if (File.Exists(Path.Combine(repoPath, "bun.lockb")) || File.Exists(Path.Combine(repoPath, "bun.lock"))) return "bun";
        return "npm";
    }

    /// <summary>
    /// Reads the script names from package.json text. Returns them in file order, skipping
    /// any name that is not a safe token.
    /// </summary>
    internal static List<string> ParsePackageScripts(string json)
    {
        var names = new List<string>();

        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
            });

            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("scripts", out JsonElement scripts) &&
                scripts.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty script in scripts.EnumerateObject())
                {
                    if (IsSafeTaskToken(script.Name) && !names.Contains(script.Name))
                    {
                        names.Add(script.Name);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // A broken package.json simply yields no scripts.
        }

        return names;
    }

    /// <summary>Reads Makefile target names, skipping special targets like <c>.PHONY</c>.</summary>
    internal static List<string> ParseMakeTargets(IEnumerable<string> lines)
    {
        var targets = new List<string>();
        foreach (string line in lines)
        {
            if (line.Length == 0 || char.IsWhiteSpace(line[0]) || line.Contains('%', StringComparison.Ordinal))
            {
                continue;
            }

            var match = MakeTarget().Match(line);
            if (!match.Success)
            {
                continue;
            }

            string name = match.Groups[1].Value;
            if (IsSafeTaskToken(name) && !targets.Contains(name))
            {
                targets.Add(name);
            }
        }

        return targets;
    }

    /// <summary>Reads justfile recipe names, skipping assignments and settings.</summary>
    internal static List<string> ParseJustRecipes(IEnumerable<string> lines)
    {
        var recipes = new List<string>();
        foreach (string line in lines)
        {
            if (line.Length == 0 || char.IsWhiteSpace(line[0]) || line.StartsWith('#') ||
                line.StartsWith("set ", StringComparison.Ordinal) || line.StartsWith("import ", StringComparison.Ordinal) ||
                line.StartsWith("mod ", StringComparison.Ordinal) || line.StartsWith("alias ", StringComparison.Ordinal) ||
                line.StartsWith("export ", StringComparison.Ordinal))
            {
                continue;
            }

            var match = JustRecipe().Match(line);
            if (!match.Success)
            {
                continue;
            }

            string name = match.Groups[1].Value;
            if (IsSafeTaskToken(name) && !recipes.Contains(name))
            {
                recipes.Add(name);
            }
        }

        return recipes;
    }

    private static void AddNodeTasks(string repoPath, List<ProjectTask> tasks)
    {
        string? json = ReadSmallFile(Path.Combine(repoPath, "package.json"));
        if (json is null)
        {
            return;
        }

        string pm = DetectNodePackageManager(repoPath);
        tasks.Add(new ProjectTask($"{pm} install", $"{pm} install", ProjectTaskKind.Terminal, "Node"));

        foreach (string script in ParsePackageScripts(json).Take(MaxTasksPerSource))
        {
            tasks.Add(new ProjectTask($"{pm} run {script}", $"{pm} run {script}", ProjectTaskKind.Terminal, "Node"));
        }
    }

    private static void AddDotNetTasks(string repoPath, List<ProjectTask> tasks)
    {
        // On Windows, "*.sln" also matches ".slnx" (a three-letter extension pattern matches longer
        // extensions too), so drop repeats before taking the first few.
        string[] solutions = SafeGetFiles(repoPath, "*.sln")
            .Concat(SafeGetFiles(repoPath, "*.slnx"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] projects = SafeGetFiles(repoPath, "*.csproj")
            .Concat(SafeGetFiles(repoPath, "*.fsproj"))
            .Concat(SafeGetFiles(repoPath, "*.vbproj"))
            .ToArray();

        if (solutions.Length == 0 && projects.Length == 0)
        {
            return;
        }

        foreach (string solution in solutions.Take(3))
        {
            // Opening the solution uses its default handler (usually Visual Studio).
            tasks.Add(new ProjectTask($"Open {Path.GetFileName(solution)}", solution, ProjectTaskKind.OpenFile, ".NET"));
        }

        tasks.Add(new ProjectTask("dotnet build", "dotnet build", ProjectTaskKind.Terminal, ".NET"));
        tasks.Add(new ProjectTask("dotnet test", "dotnet test", ProjectTaskKind.Terminal, ".NET"));

        if (projects.Length == 1)
        {
            tasks.Add(new ProjectTask("dotnet run", "dotnet run", ProjectTaskKind.Terminal, ".NET"));
        }
    }

    private static void AddSimpleTasks(string repoPath, List<ProjectTask> tasks)
    {
        if (File.Exists(Path.Combine(repoPath, "Cargo.toml")))
        {
            tasks.Add(new ProjectTask("cargo build", "cargo build", ProjectTaskKind.Terminal, "Rust"));
            tasks.Add(new ProjectTask("cargo test", "cargo test", ProjectTaskKind.Terminal, "Rust"));
            tasks.Add(new ProjectTask("cargo run", "cargo run", ProjectTaskKind.Terminal, "Rust"));
        }

        if (File.Exists(Path.Combine(repoPath, "go.mod")))
        {
            tasks.Add(new ProjectTask("go build ./...", "go build ./...", ProjectTaskKind.Terminal, "Go"));
            tasks.Add(new ProjectTask("go test ./...", "go test ./...", ProjectTaskKind.Terminal, "Go"));
            tasks.Add(new ProjectTask("go run .", "go run .", ProjectTaskKind.Terminal, "Go"));
        }

        bool usesUv = File.Exists(Path.Combine(repoPath, "uv.lock"));
        if (usesUv)
        {
            tasks.Add(new ProjectTask("uv sync", "uv sync", ProjectTaskKind.Terminal, "Python"));
        }

        if (UsesPytest(repoPath))
        {
            string command = usesUv ? "uv run pytest" : "python -m pytest";
            tasks.Add(new ProjectTask(command, command, ProjectTaskKind.Terminal, "Python"));
        }

        if (File.Exists(Path.Combine(repoPath, "gradlew.bat")))
        {
            tasks.Add(new ProjectTask("gradlew build", "gradlew.bat build", ProjectTaskKind.Terminal, "Java"));
            tasks.Add(new ProjectTask("gradlew test", "gradlew.bat test", ProjectTaskKind.Terminal, "Java"));
        }
        else if (File.Exists(Path.Combine(repoPath, "pom.xml")))
        {
            tasks.Add(new ProjectTask("mvn package", "mvn package", ProjectTaskKind.Terminal, "Java"));
            tasks.Add(new ProjectTask("mvn test", "mvn test", ProjectTaskKind.Terminal, "Java"));
        }
    }

    private static bool UsesPytest(string repoPath)
    {
        if (Directory.Exists(Path.Combine(repoPath, "tests")) &&
            (File.Exists(Path.Combine(repoPath, "pyproject.toml")) || File.Exists(Path.Combine(repoPath, "requirements.txt"))))
        {
            return true;
        }

        foreach (string name in PytestMarkerFiles)
        {
            string? text = ReadSmallFile(Path.Combine(repoPath, name));
            if (text is not null && (name == "pytest.ini" || text.Contains("pytest", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }

    private static void AddMakeTasks(string repoPath, List<ProjectTask> tasks)
    {
        string? text = ReadSmallFile(Path.Combine(repoPath, "Makefile"));
        if (text is null)
        {
            return;
        }

        foreach (string target in ParseMakeTargets(text.Split('\n')).Take(MaxTasksPerSource))
        {
            tasks.Add(new ProjectTask($"make {target}", $"make {target}", ProjectTaskKind.Terminal, "Make"));
        }
    }

    private static void AddJustTasks(string repoPath, List<ProjectTask> tasks)
    {
        string? text = ReadSmallFile(Path.Combine(repoPath, "justfile"))
            ?? ReadSmallFile(Path.Combine(repoPath, ".justfile"));
        if (text is null)
        {
            return;
        }

        foreach (string recipe in ParseJustRecipes(text.Split('\n')).Take(MaxTasksPerSource))
        {
            tasks.Add(new ProjectTask($"just {recipe}", $"just {recipe}", ProjectTaskKind.Terminal, "just"));
        }
    }

    private static void AddComposeTasks(string repoPath, List<ProjectTask> tasks)
    {
        bool hasCompose = ComposeFileNames
            .Any(name => File.Exists(Path.Combine(repoPath, name)));

        if (hasCompose)
        {
            tasks.Add(new ProjectTask("docker compose up", "docker compose up", ProjectTaskKind.Terminal, "Docker"));
            tasks.Add(new ProjectTask("docker compose down", "docker compose down", ProjectTaskKind.Terminal, "Docker"));
        }
    }

    private static string? ReadSmallFile(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxFileBytes)
            {
                return null;
            }

            return File.ReadAllText(path).Replace("\r", string.Empty, StringComparison.Ordinal);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string[] SafeGetFiles(string path, string pattern)
    {
        try
        {
            return Directory.GetFiles(path, pattern, SearchOption.TopDirectoryOnly);
        }
        catch (Exception)
        {
            return [];
        }
    }
}

/// <summary>How a <see cref="ProjectTask"/> is launched.</summary>
internal enum ProjectTaskKind
{
    /// <summary>Run <see cref="ProjectTask.Command"/> in a terminal at the repository folder.</summary>
    Terminal,

    /// <summary>Open the file at <see cref="ProjectTask.Command"/> with its default app.</summary>
    OpenFile,
}

/// <summary>
/// A runnable task found in a repository.
/// </summary>
/// <param name="Title">What the list shows, e.g. "pnpm run dev".</param>
/// <param name="Command">The command line (Terminal) or file path (OpenFile).</param>
/// <param name="Kind">How the task is launched.</param>
/// <param name="Source">The tool it came from, e.g. "Node" or ".NET".</param>
internal readonly record struct ProjectTask(string Title, string Command, ProjectTaskKind Kind, string Source);
