// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Text.RegularExpressions;

namespace DevLaunchpad;

/// <summary>
/// Validates user-supplied values before they reach a <c>git</c> command line.
///
/// Git treats some inputs as options or as special transports. A pasted "URL" such as
/// <c>--upload-pack=calc.exe</c> or <c>ext::sh -c ...</c> can run arbitrary programs, so the
/// clone page and branch switching only pass values that pass these checks. Arguments are
/// also passed through <c>ProcessStartInfo.ArgumentList</c> (no string building), and a
/// <c>--</c> separator is used where git supports it, as defense in depth.
/// </summary>
internal static partial class GitInputValidator
{
    // scp-style remote: user@host:path (e.g. git@github.com:owner/repo.git).
    [GeneratedRegex(@"^[A-Za-z0-9._-]+@[A-Za-z0-9.][A-Za-z0-9.-]*:[A-Za-z0-9._~/-][A-Za-z0-9._~/@+-]*$")]
    private static partial Regex ScpStyleUrl();

    /// <summary>
    /// Returns <c>true</c> when <paramref name="url"/> is a plain https, http, or ssh Git URL
    /// (or scp-style <c>user@host:path</c>) that is safe to hand to <c>git clone</c>.
    /// Rejects option-looking values, special transports (<c>ext::</c>, <c>fd::</c>,
    /// <c>file://</c>), whitespace, quotes, and control characters.
    /// </summary>
    public static bool IsSafeCloneUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        string value = url.Trim();

        if (value.StartsWith('-') || value.Contains("::", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (char c in value)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c) || c is '"' or '\'' or '`' or '|' or '&' or ';' or '<' or '>')
            {
                return false;
            }
        }

        if (ScpStyleUrl().IsMatch(value))
        {
            return true;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        bool allowedScheme = uri.Scheme is "https" or "http" or "ssh";

        // ssh builds "user@host" from the URL, so a user or host starting with "-" could be read
        // by ssh as an option (for example -oProxyCommand). Reject those outright.
        bool optionLikePart = uri.UserInfo.StartsWith('-') || uri.Host.StartsWith('-');

        return allowedScheme && !optionLikePart && !string.IsNullOrEmpty(uri.Host) && uri.AbsolutePath.Length > 1;
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="name"/> is a valid, non-option branch name,
    /// following the main rules of <c>git check-ref-format</c>.
    /// </summary>
    public static bool IsSafeBranchName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name == "@")
        {
            return false;
        }

        if (name.StartsWith('-') || name.StartsWith('/') || name.EndsWith('/') ||
            name.EndsWith('.') || name.EndsWith(".lock", StringComparison.Ordinal) ||
            name.Contains("..", StringComparison.Ordinal) || name.Contains("@{", StringComparison.Ordinal) ||
            name.Contains("//", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (char c in name)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c) || c is '~' or '^' or ':' or '?' or '*' or '[' or '\\' or '"')
            {
                return false;
            }
        }

        // No path component may start with a dot (e.g. "feature/.hidden").
        foreach (string part in name.Split('/'))
        {
            if (part.StartsWith('.'))
            {
                return false;
            }
        }

        return true;
    }
}
