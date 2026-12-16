// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;

namespace DevLaunchpad;

/// <summary>
/// Works out when a repository was last used, from the modified times of a few files in its
/// <c>.git</c> folder (HEAD, index, the HEAD reflog, FETCH_HEAD). This is a cheap filesystem
/// read with no git process, so it is safe to call for every repository in the list.
/// </summary>
internal static class RepoActivity
{
    /// <summary>Repositories untouched for this many days match the "stale" search word.</summary>
    internal const int StaleAfterDays = 90;

    private static readonly string[] ActivityFiles = ["HEAD", "index", Path.Combine("logs", "HEAD"), "FETCH_HEAD", "ORIG_HEAD"];

    /// <summary>
    /// Returns the most recent modified time (UTC) among the activity files, or <c>null</c>
    /// when none can be read.
    /// </summary>
    public static DateTime? GetLastActivityUtc(string repoPath)
    {
        try
        {
            string gitDir = Path.Combine(repoPath, ".git");
            if (!Directory.Exists(gitDir))
            {
                return null;
            }

            DateTime? latest = null;
            foreach (string name in ActivityFiles)
            {
                string file = Path.Combine(gitDir, name);
                if (!File.Exists(file))
                {
                    continue;
                }

                DateTime written = File.GetLastWriteTimeUtc(file);
                if (latest is null || written > latest)
                {
                    latest = written;
                }
            }

            return latest;
        }
        catch (Exception ex)
        {
            DevLaunchpadConfig.WriteDebugLog($"GetLastActivityUtc failed for '{repoPath}': {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Formats the time between <paramref name="thenUtc"/> and <paramref name="nowUtc"/> as a
    /// short label: "just now", "5m ago", "3h ago", "2d ago", "3w ago", "4mo ago", "2y ago".
    /// Future times (clock skew) read as "just now".
    /// </summary>
    public static string FormatRelative(DateTime thenUtc, DateTime nowUtc)
    {
        TimeSpan age = nowUtc - thenUtc;

        if (age < TimeSpan.FromMinutes(1)) return "just now";
        if (age < TimeSpan.FromHours(1)) return $"{(int)age.TotalMinutes}m ago";
        if (age < TimeSpan.FromDays(1)) return $"{(int)age.TotalHours}h ago";
        if (age < TimeSpan.FromDays(14)) return $"{(int)age.TotalDays}d ago";
        if (age < TimeSpan.FromDays(60)) return $"{(int)(age.TotalDays / 7)}w ago";
        if (age < TimeSpan.FromDays(365)) return $"{(int)(age.TotalDays / 30)}mo ago";
        return $"{(int)(age.TotalDays / 365)}y ago";
    }

    /// <summary>
    /// Returns <c>true</c> when the repository has had no activity for
    /// <see cref="StaleAfterDays"/> days or more.
    /// </summary>
    public static bool IsStale(DateTime? lastActivityUtc, DateTime nowUtc)
        => lastActivityUtc is not null && (nowUtc - lastActivityUtc.Value).TotalDays >= StaleAfterDays;
}
