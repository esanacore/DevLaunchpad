// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Linq;
using Xunit;

namespace DevLaunchpad.Tests;

/// <summary>
/// Tests for <see cref="ProjectTaskDetector"/>: finding npm scripts, .NET, Rust, Go, Python,
/// Java, make, just, and compose tasks, and refusing names that could inject commands.
/// </summary>
public sealed class ProjectTaskDetectorTests : IDisposable
{
    private readonly string _dir;

    public ProjectTaskDetectorTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "DevLaunchpadTaskTests_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    private void Write(string name, string content = "")
        => File.WriteAllText(Path.Combine(_dir, name), content);

    private string[] Titles() => ProjectTaskDetector.Detect(_dir).Select(t => t.Title).ToArray();

    // ── Safety ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("dev")]
    [InlineData("build:prod")]
    [InlineData("test.unit")]
    [InlineData("lint-fix")]
    [InlineData("e2e@ci")]
    public void IsSafeTaskToken_NormalNames_AreAccepted(string token)
    {
        Assert.True(ProjectTaskDetector.IsSafeTaskToken(token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-rf")]
    [InlineData("dev && calc")]
    [InlineData("dev&calc")]
    [InlineData("dev|calc")]
    [InlineData("dev;calc")]
    [InlineData("dev>out")]
    [InlineData("%PATH%")]
    [InlineData("dev\"")]
    [InlineData("dev^x")]
    [InlineData("a b")]
    public void IsSafeTaskToken_Dangerous_AreRejected(string? token)
    {
        Assert.False(ProjectTaskDetector.IsSafeTaskToken(token));
    }

    // ── Node ────────────────────────────────────────────────────────

    [Fact]
    public void ParsePackageScripts_ReadsNamesInOrder_AndSkipsUnsafe()
    {
        const string json = """
        {
          "name": "app",
          "scripts": {
            "dev": "vite",
            "build": "vite build",
            "x && calc": "evil",
            "test": "vitest"
          }
        }
        """;

        Assert.Equal(["dev", "build", "test"], ProjectTaskDetector.ParsePackageScripts(json));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("{\"scripts\": \"nope\"}")]
    [InlineData("{}")]
    public void ParsePackageScripts_BadOrMissing_ReturnsEmpty(string json)
    {
        Assert.Empty(ProjectTaskDetector.ParsePackageScripts(json));
    }

    [Theory]
    [InlineData("pnpm-lock.yaml", "pnpm")]
    [InlineData("yarn.lock", "yarn")]
    [InlineData("bun.lockb", "bun")]
    [InlineData("bun.lock", "bun")]
    [InlineData("package-lock.json", "npm")]
    public void DetectNodePackageManager_UsesLockfile(string lockfile, string expected)
    {
        Write(lockfile);
        Assert.Equal(expected, ProjectTaskDetector.DetectNodePackageManager(_dir));
    }

    [Fact]
    public void Detect_PackageJson_AddsInstallAndScriptsWithPackageManager()
    {
        Write("package.json", """{"scripts":{"dev":"vite","test":"vitest"}}""");
        Write("pnpm-lock.yaml");

        Assert.Equal(["pnpm install", "pnpm run dev", "pnpm run test"], Titles());
    }

    [Fact]
    public void Detect_ManyScripts_CapsAtLimit()
    {
        string scripts = string.Join(",", Enumerable.Range(0, 40).Select(i => $"\"s{i}\":\"x\""));
        Write("package.json", $"{{\"scripts\":{{{scripts}}}}}");

        int scriptTasks = ProjectTaskDetector.Detect(_dir).Count(t => t.Title.StartsWith("npm run", StringComparison.Ordinal));
        Assert.Equal(ProjectTaskDetector.MaxTasksPerSource, scriptTasks);
    }

    // ── .NET ────────────────────────────────────────────────────────

    [Fact]
    public void Detect_Solution_AddsOpenFileAndDotnetTasks()
    {
        Write("App.sln");
        Write("App.csproj", "<Project />");

        var tasks = ProjectTaskDetector.Detect(_dir);

        var open = Assert.Single(tasks, t => t.Kind == ProjectTaskKind.OpenFile);
        Assert.Equal("Open App.sln", open.Title);
        Assert.Equal(Path.Combine(_dir, "App.sln"), open.Command);
        Assert.Contains(tasks, t => t.Command == "dotnet build");
        Assert.Contains(tasks, t => t.Command == "dotnet test");
        Assert.Contains(tasks, t => t.Command == "dotnet run");
    }

    [Fact]
    public void Detect_TwoProjectsNoSolution_SkipsDotnetRun()
    {
        Write("A.csproj", "<Project />");
        Write("B.fsproj", "<Project />");

        var commands = ProjectTaskDetector.Detect(_dir).Select(t => t.Command).ToArray();
        Assert.Contains("dotnet test", commands);
        Assert.DoesNotContain("dotnet run", commands);
    }

    [Fact]
    public void Detect_SlnAndSlnx_EachListedOnce()
    {
        Write("App.sln");
        Write("App.slnx", "<Solution />");

        string[] opens = ProjectTaskDetector.Detect(_dir)
            .Where(t => t.Kind == ProjectTaskKind.OpenFile)
            .Select(t => t.Title)
            .ToArray();

        Assert.Equal(["Open App.sln", "Open App.slnx"], opens);
    }

    [Fact]
    public void Detect_Slnx_IsRecognized()
    {
        Write("App.slnx", "<Solution />");
        Assert.Contains("Open App.slnx", Titles());
    }

    // ── Other stacks ────────────────────────────────────────────────

    [Theory]
    [InlineData("Cargo.toml", "cargo test")]
    [InlineData("go.mod", "go test ./...")]
    [InlineData("pom.xml", "mvn test")]
    [InlineData("gradlew.bat", "gradlew test")]
    [InlineData("compose.yaml", "docker compose up")]
    [InlineData("docker-compose.yml", "docker compose down")]
    public void Detect_MarkerFile_AddsExpectedTask(string marker, string expectedTitle)
    {
        Write(marker);
        Assert.Contains(expectedTitle, Titles());
    }

    [Fact]
    public void Detect_GradleWrapper_WinsOverMaven()
    {
        Write("gradlew.bat");
        Write("pom.xml");

        string[] titles = Titles();
        Assert.Contains("gradlew build", titles);
        Assert.DoesNotContain("mvn test", titles);
    }

    [Fact]
    public void Detect_PythonWithPytest_AddsPytest()
    {
        Write("pyproject.toml", "[project.optional-dependencies]\ndev = [\"pytest\"]\n");
        Assert.Contains("python -m pytest", Titles());
    }

    [Fact]
    public void Detect_PythonWithUv_UsesUvRun()
    {
        Write("pyproject.toml", "[tool.pytest.ini_options]\n");
        Write("uv.lock");

        string[] titles = Titles();
        Assert.Contains("uv sync", titles);
        Assert.Contains("uv run pytest", titles);
    }

    [Fact]
    public void Detect_PythonWithoutPytest_AddsNoTestTask()
    {
        Write("requirements.txt", "requests\n");
        Assert.DoesNotContain(Titles(), t => t.Contains("pytest", StringComparison.Ordinal));
    }

    // ── make / just ─────────────────────────────────────────────────

    [Fact]
    public void ParseMakeTargets_SkipsVariablesSpecialTargetsAndRecipeLines()
    {
        string[] lines =
        [
            "CC := gcc",
            "VERSION = 1.0",
            ".PHONY: build test",
            "build: deps",
            "\tgo build ./...",
            "test:",
            "%.o: %.c",
            "export FOO := bar",
            "build: again",
            "deploy-prod:",
            "IMMEDIATE ::= value",
            "POSIX_IMMEDIATE :::= value",
            "clean::",
        ];

        Assert.Equal(["build", "test", "deploy-prod", "clean"], ProjectTaskDetector.ParseMakeTargets(lines));
    }

    [Fact]
    public void ParseJustRecipes_SkipsAssignmentsSettingsAndBodies()
    {
        string[] lines =
        [
            "set shell := [\"powershell\", \"-c\"]",
            "version := \"1.0\"",
            "image := \"ghcr.io/owner/app:latest\"",
            "url := 'http://localhost:8080'",
            "tag:= \"v1:2\"",
            "alias b := build",
            "# comment",
            "build:",
            "    cargo build",
            "test filter='':",
            "@lint: build",
            "[private]",
            "helper:",
        ];

        Assert.Equal(["build", "test", "lint", "helper"], ProjectTaskDetector.ParseJustRecipes(lines));
    }

    [Fact]
    public void Detect_MakefileAndJustfile_AddTasks()
    {
        Write("Makefile", "build:\n\tcc main.c\n");
        Write("justfile", "serve:\n    python -m http.server\n");

        string[] titles = Titles();
        Assert.Contains("make build", titles);
        Assert.Contains("just serve", titles);
    }

    // ── Robustness ──────────────────────────────────────────────────

    [Fact]
    public void Detect_EmptyFolder_ReturnsEmpty()
    {
        Assert.Empty(ProjectTaskDetector.Detect(_dir));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Z:\\definitely\\missing\\folder")]
    public void Detect_MissingFolder_ReturnsEmpty(string? path)
    {
        Assert.Empty(ProjectTaskDetector.Detect(path!));
    }

    [Fact]
    public void Detect_OversizedPackageJson_IsSkipped()
    {
        Write("package.json", "{\"scripts\":{\"dev\":\"x\"}," + new string(' ', (int)ProjectTaskDetector.MaxFileBytes) + "}");
        Assert.Empty(ProjectTaskDetector.Detect(_dir));
    }

    [Fact]
    public void Detect_EveryTerminalTask_PassesLauncherSafetyCheck()
    {
        Write("package.json", """{"scripts":{"dev":"x","build:prod":"y"}}""");
        Write("Cargo.toml");
        Write("go.mod");
        Write("Makefile", "build:\n");
        Write("compose.yaml");
        Write("App.csproj", "<Project />");

        foreach (var task in ProjectTaskDetector.Detect(_dir).Where(t => t.Kind == ProjectTaskKind.Terminal))
        {
            Assert.True(ProcessLauncher.IsSafeTaskCommandLine(task.Command), task.Command);
        }
    }
}
