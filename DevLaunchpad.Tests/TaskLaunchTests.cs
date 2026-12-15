// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using Xunit;

namespace DevLaunchpad.Tests;

/// <summary>
/// Tests for how project tasks and git commands are turned into process start info.
/// Nothing here starts a process.
/// </summary>
public sealed class TaskLaunchTests
{
    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "my-app");

    [Theory]
    [InlineData("npm run dev")]
    [InlineData("go test ./...")]
    [InlineData("gradlew.bat build")]
    [InlineData("docker compose up")]
    [InlineData("pnpm run build:prod")]
    public void IsSafeTaskCommandLine_KnownTasks_AreAccepted(string commandLine)
    {
        Assert.True(ProcessLauncher.IsSafeTaskCommandLine(commandLine));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-x")]
    [InlineData("npm run dev & calc")]
    [InlineData("npm run dev && calc")]
    [InlineData("npm run dev | more")]
    [InlineData("npm run dev ; calc")]
    [InlineData("npm run dev > out.txt")]
    [InlineData("echo %USERPROFILE%")]
    [InlineData("npm run \"dev\"")]
    [InlineData("npm run dev^&calc")]
    [InlineData("npm run dev\ncalc")]
    public void IsSafeTaskCommandLine_Operators_AreRejected(string? commandLine)
    {
        Assert.False(ProcessLauncher.IsSafeTaskCommandLine(commandLine));
    }

    [Fact]
    public void IsSafeTaskCommandLine_VeryLong_IsRejected()
    {
        Assert.False(ProcessLauncher.IsSafeTaskCommandLine("npm run " + new string('a', 300)));
    }

    [Fact]
    public void BuildTaskStartInfo_WindowsTerminal_UsesDirectoryFlagAndCmdK()
    {
        var psi = ProcessLauncher.BuildTaskStartInfo("wt", Folder, "npm run dev");

        Assert.NotNull(psi);
        Assert.Equal("wt", psi!.FileName);
        Assert.Equal($"-d \"{Folder}\" cmd /k npm run dev", psi.Arguments);
        Assert.Equal(Folder, psi.WorkingDirectory);
    }

    [Theory]
    [InlineData("powershell.exe")]
    [InlineData("cmd.exe")]
    [InlineData("")]
    public void BuildTaskStartInfo_OtherTerminals_FallBackToCmdWindow(string terminal)
    {
        var psi = ProcessLauncher.BuildTaskStartInfo(terminal, Folder, "cargo test");

        Assert.NotNull(psi);
        Assert.Equal("cmd.exe", psi!.FileName);
        Assert.Equal("/k cargo test", psi.Arguments);
        Assert.Equal(Folder, psi.WorkingDirectory);
    }

    [Fact]
    public void BuildTaskStartInfo_UnsafeCommand_ReturnsNull()
    {
        Assert.Null(ProcessLauncher.BuildTaskStartInfo("wt", Folder, "npm run dev & calc"));
    }

    [Theory]
    [InlineData("C:\\Projects\\a;b")]
    [InlineData("C:\\Projects\\a&b")]
    [InlineData("C:\\Projects\\%TEMP%")]
    public void BuildTaskStartInfo_FolderWithOperators_ReturnsNull(string folder)
    {
        Assert.Null(ProcessLauncher.BuildTaskStartInfo("wt", folder, "npm run dev"));
    }

    [Fact]
    public void RunInTerminal_MissingFolder_ReturnsToastWithoutThrowing()
    {
        Assert.NotNull(ProcessLauncher.RunInTerminal(Path.Combine(Folder, Guid.NewGuid().ToString("N")), "npm run dev"));
    }

    [Fact]
    public void OpenFile_MissingFile_ReturnsToastWithoutThrowing()
    {
        Assert.NotNull(ProcessLauncher.OpenFile(Path.Combine(Folder, "missing.sln")));
    }

    [Fact]
    public void CreateGitStartInfo_PassesEachArgumentSeparately()
    {
        string url = "https://github.com/owner/repo with space";
        var psi = ProcessLauncher.CreateGitStartInfo(Folder, ["clone", "--", url, "dest"]);

        Assert.Equal("git", psi.FileName);
        Assert.Equal(["clone", "--", url, "dest"], psi.ArgumentList);
        Assert.Equal(string.Empty, psi.Arguments);
        Assert.False(psi.UseShellExecute);
        Assert.True(psi.CreateNoWindow);
    }

    [Fact]
    public void RunGit_EmptyWorkingDirectory_ReturnsToast()
    {
        Assert.NotNull(ProcessLauncher.RunGit("", "status"));
    }
}
