// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using Xunit;

namespace DevLaunchpad.Tests;

/// <summary>
/// Tests for <see cref="RepoActivity"/>: last-activity time from .git files and the short
/// relative labels shown in the repository list.
/// </summary>
public sealed class RepoActivityTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(30, "just now")]
    [InlineData(5 * 60, "5m ago")]
    [InlineData(3 * 3600, "3h ago")]
    [InlineData(2 * 86400, "2d ago")]
    [InlineData(13 * 86400, "13d ago")]
    [InlineData(21 * 86400, "3w ago")]
    [InlineData(120 * 86400, "4mo ago")]
    [InlineData(800 * 86400, "2y ago")]
    [InlineData(-3600, "just now")]
    public void FormatRelative_ReturnsShortLabel(int secondsAgo, string expected)
    {
        Assert.Equal(expected, RepoActivity.FormatRelative(Now.AddSeconds(-secondsAgo), Now));
    }

    [Fact]
    public void IsStale_NinetyDaysOrMore_IsTrue()
    {
        Assert.True(RepoActivity.IsStale(Now.AddDays(-RepoActivity.StaleAfterDays), Now));
        Assert.False(RepoActivity.IsStale(Now.AddDays(-RepoActivity.StaleAfterDays + 1), Now));
        Assert.False(RepoActivity.IsStale(null, Now));
    }

    [Fact]
    public void GetLastActivityUtc_ReturnsNewestActivityFile()
    {
        string repo = Path.Combine(Path.GetTempPath(), "DevLaunchpadActivity_" + Guid.NewGuid().ToString("N")[..8]);
        string git = Path.Combine(repo, ".git");
        Directory.CreateDirectory(Path.Combine(git, "logs"));

        try
        {
            string head = Path.Combine(git, "HEAD");
            string index = Path.Combine(git, "index");
            string reflog = Path.Combine(git, "logs", "HEAD");
            File.WriteAllText(head, "ref: refs/heads/main\n");
            File.WriteAllText(index, "");
            File.WriteAllText(reflog, "");

            var older = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var newest = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(head, older);
            File.SetLastWriteTimeUtc(index, older);
            File.SetLastWriteTimeUtc(reflog, newest);

            Assert.Equal(newest, RepoActivity.GetLastActivityUtc(repo));
        }
        finally
        {
            Directory.Delete(repo, recursive: true);
        }
    }

    [Fact]
    public void GetLastActivityUtc_NoGitFolder_ReturnsNull()
    {
        Assert.Null(RepoActivity.GetLastActivityUtc(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    }
}
