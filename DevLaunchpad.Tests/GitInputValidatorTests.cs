// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using Xunit;

namespace DevLaunchpad.Tests;

/// <summary>
/// Tests for <see cref="GitInputValidator"/>: the guard that keeps pasted clone URLs and
/// branch names from being read by git as options or special transports.
/// </summary>
public sealed class GitInputValidatorTests
{
    [Theory]
    [InlineData("https://github.com/owner/repo.git")]
    [InlineData("https://github.com/owner/repo")]
    [InlineData("http://gitea.local/owner/repo.git")]
    [InlineData("ssh://git@github.com/owner/repo.git")]
    [InlineData("git@github.com:owner/repo.git")]
    [InlineData("git@gitlab.com:group/sub/project")]
    [InlineData("  https://github.com/owner/repo  ")]
    public void IsSafeCloneUrl_NormalRemotes_AreAccepted(string url)
    {
        Assert.True(GitInputValidator.IsSafeCloneUrl(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--upload-pack=calc.exe")]
    [InlineData("-u calc.exe https://github.com/a/b")]
    [InlineData("ext::sh -c touch% /tmp/pwned")]
    [InlineData("fd::17")]
    [InlineData("file:///C:/secrets")]
    [InlineData("C:\\Projects\\repo")]
    [InlineData("https://github.com/a/b\" --upload-pack=calc")]
    [InlineData("https://github.com/a/b && calc")]
    [InlineData("https://github.com/a/b;calc")]
    [InlineData("https://github.com/a/b|calc")]
    [InlineData("https://github.com/a/b\ncalc")]
    [InlineData("ftp://example.com/repo.git")]
    [InlineData("https://github.com/")]
    [InlineData("git@github.com:-oProxyCommand=calc")]
    [InlineData("ssh://-oProxyCommand=calc@github.com/owner/repo.git")]
    [InlineData("ssh://git@-oProxyCommand=calc/owner/repo.git")]
    [InlineData("git@-oProxyCommand:owner/repo.git")]
    [InlineData("not-a-url")]
    public void IsSafeCloneUrl_DangerousOrInvalid_AreRejected(string? url)
    {
        Assert.False(GitInputValidator.IsSafeCloneUrl(url));
    }

    [Theory]
    [InlineData("main")]
    [InlineData("feature/project-tasks")]
    [InlineData("release-1.2.0")]
    [InlineData("fix_ISSUE-42")]
    [InlineData("user@team/work")]
    public void IsSafeBranchName_ValidNames_AreAccepted(string name)
    {
        Assert.True(GitInputValidator.IsSafeBranchName(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("@")]
    [InlineData("-f")]
    [InlineData("--orphan")]
    [InlineData("a..b")]
    [InlineData("a b")]
    [InlineData("name~1")]
    [InlineData("name^")]
    [InlineData("a:b")]
    [InlineData("what?")]
    [InlineData("star*")]
    [InlineData("br[1]")]
    [InlineData("back\\slash")]
    [InlineData("ends/")]
    [InlineData("/starts")]
    [InlineData("ends.")]
    [InlineData("thing.lock")]
    [InlineData("a@{1}")]
    [InlineData("feature/.hidden")]
    [InlineData("double//slash")]
    [InlineData("quote\"d")]
    public void IsSafeBranchName_InvalidNames_AreRejected(string? name)
    {
        Assert.False(GitInputValidator.IsSafeBranchName(name));
    }
}
