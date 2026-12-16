using System;
using System.Diagnostics;
using System.IO;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DevLaunchpad;

/// <summary>
/// Centralized, exception-safe process launching for the extension.
///
/// Every launch is wrapped so that a missing executable or invalid path surfaces a toast to the
/// user and is written to the debug log, rather than throwing out of an <c>Invoke</c> call and
/// risking the out-of-process COM server being torn down.
/// </summary>
internal static class ProcessLauncher
{
    public static CommandResult Start(ProcessStartInfo startInfo)
    {
        ArgumentNullException.ThrowIfNull(startInfo);

        try
        {
            Process.Start(startInfo);
            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            string target = string.IsNullOrWhiteSpace(startInfo.FileName) ? "(unknown)" : startInfo.FileName;
            DevLaunchpadConfig.WriteDebugLog($"Launch failed for '{target}' '{startInfo.Arguments}': {ex}");
            return CommandResult.ShowToast($"Could not launch \"{target}\": {ex.Message}");
        }
    }

    public static CommandResult OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return CommandResult.ShowToast($"Folder not found: {path}");
        }

        return Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{path}\"",
            UseShellExecute = true
        });
    }

    public static CommandResult OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return CommandResult.ShowToast("No URL configured.");
        }

        return Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    public static CommandResult OpenInEditor(string path)
    {
        var config = DevLaunchpadConfig.Load();

        if (string.IsNullOrWhiteSpace(config.EditorCommand))
        {
            return CommandResult.ShowToast("No editor command configured.");
        }

        return Start(new ProcessStartInfo
        {
            FileName = config.EditorCommand,
            Arguments = $"\"{path}\"",
            UseShellExecute = true
        });
    }

    public static CommandResult OpenInTerminal(string path)
    {
        var config = DevLaunchpadConfig.Load();

        if (string.IsNullOrWhiteSpace(config.TerminalCommand))
        {
            return CommandResult.ShowToast("No terminal command configured.");
        }

        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return CommandResult.ShowToast($"Folder not found: {path}");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = config.TerminalCommand,
            UseShellExecute = true,
            WorkingDirectory = path
        };

        // Windows Terminal launches its profile in its own default directory and ignores the
        // parent process working directory, so it needs an explicit "-d". Classic shells honor
        // WorkingDirectory set above.
        if (IsWindowsTerminal(config.TerminalCommand))
        {
            startInfo.Arguments = $"-d \"{path}\"";
        }

        return Start(startInfo);
    }

    public static CommandResult RunCommand(string target, string arguments)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return CommandResult.ShowToast("No command target configured.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = target,
            UseShellExecute = true
        };

        if (!string.IsNullOrWhiteSpace(arguments))
        {
            startInfo.Arguments = arguments;
        }

        return Start(startInfo);
    }

    /// <summary>How long <see cref="RunGit"/> waits for a quick git command before giving up.</summary>
    internal const int GitTimeoutMilliseconds = 30_000;

    /// <summary>
    /// Runs a git command in <paramref name="workingDirectory"/>, waits up to 30 seconds for it
    /// to finish, and surfaces errors as a toast. Suitable for quick operations like
    /// <c>git switch</c>. Arguments go through <see cref="ProcessStartInfo.ArgumentList"/>, so
    /// each one reaches git as a single argument with no shell or quoting involved.
    /// </summary>
    public static CommandResult RunGit(string workingDirectory, params string[] arguments)
    {
        if (string.IsNullOrWhiteSpace(workingDirectory))
        {
            return CommandResult.ShowToast("No repository path available.");
        }

        string display = string.Join(' ', arguments);

        try
        {
            var psi = CreateGitStartInfo(workingDirectory, arguments);
            psi.RedirectStandardError = true;

            using var process = Process.Start(psi);
            if (process is null)
            {
                return CommandResult.ShowToast("Could not start git.");
            }

            // Read stderr asynchronously so a chatty or hung git cannot block the timeout.
            var stderrTask = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(GitTimeoutMilliseconds))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (Exception killEx)
                {
                    DevLaunchpadConfig.WriteDebugLog($"Could not stop timed-out git: {killEx.Message}");
                }

                DevLaunchpadConfig.WriteDebugLog($"git {display} in '{workingDirectory}' timed out.");
                return CommandResult.ShowToast("git took too long and was stopped.");
            }

            string stderr = stderrTask.Wait(2_000) ? stderrTask.Result : string.Empty;

            if (process.ExitCode != 0)
            {
                string message = string.IsNullOrWhiteSpace(stderr) ? $"exit code {process.ExitCode}" : stderr.Trim();
                DevLaunchpadConfig.WriteDebugLog(
                    $"git {display} in '{workingDirectory}' exited {process.ExitCode}: {message}");
                return CommandResult.ShowToast($"git error: {message}");
            }

            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            DevLaunchpadConfig.WriteDebugLog($"RunGit failed '{display}' in '{workingDirectory}': {ex}");
            return CommandResult.ShowToast($"Could not run git: {ex.Message}");
        }
    }

    /// <summary>
    /// Starts a git command in <paramref name="workingDirectory"/> without waiting for it to
    /// finish. Suitable for long-running operations like <c>git clone</c>.
    /// </summary>
    public static CommandResult RunGitBackground(string workingDirectory, params string[] arguments)
    {
        if (string.IsNullOrWhiteSpace(workingDirectory))
        {
            return CommandResult.ShowToast("No working directory configured.");
        }

        string display = string.Join(' ', arguments);

        try
        {
            Process.Start(CreateGitStartInfo(workingDirectory, arguments));
            return CommandResult.ShowToast("Git operation started in the background.");
        }
        catch (Exception ex)
        {
            DevLaunchpadConfig.WriteDebugLog($"RunGitBackground failed '{display}' in '{workingDirectory}': {ex}");
            return CommandResult.ShowToast($"Could not start git: {ex.Message}");
        }
    }

    /// <summary>
    /// Builds the start info for a git process. Each argument is added to
    /// <see cref="ProcessStartInfo.ArgumentList"/> separately; nothing is concatenated.
    /// </summary>
    internal static ProcessStartInfo CreateGitStartInfo(string workingDirectory, string[] arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        foreach (string argument in arguments)
        {
            psi.ArgumentList.Add(argument);
        }

        return psi;
    }

    /// <summary>
    /// Runs a PowerShell script in a new, visible console window so the user can watch progress of
    /// a long-running operation (e.g. bulk cloning). The window stays open after the script exits
    /// (<c>-NoExit</c>) so results remain readable. The script runs with
    /// <paramref name="workingDirectory"/> as its working directory.
    /// </summary>
    public static CommandResult RunPowerShellScriptVisible(string scriptPath, string workingDirectory)
    {
        if (string.IsNullOrWhiteSpace(scriptPath) || !File.Exists(scriptPath))
        {
            return CommandResult.ShowToast("Sync script not found.");
        }

        if (string.IsNullOrWhiteSpace(workingDirectory) || !Directory.Exists(workingDirectory))
        {
            return CommandResult.ShowToast($"Folder not found: {workingDirectory}");
        }

        return Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoExit -ExecutionPolicy Bypass -File \"{scriptPath}\"",
            WorkingDirectory = workingDirectory,
            UseShellExecute = true,
        });
    }

    /// <summary>
    /// Launches a WSL command in a new terminal window via <c>wsl.exe</c>.
    /// </summary>
    public static CommandResult RunWslCommand(string wslCommand, string arguments)
    {
        if (string.IsNullOrWhiteSpace(wslCommand))
        {
            return CommandResult.ShowToast("No WSL command configured.");
        }

        string wslArgs = string.IsNullOrWhiteSpace(arguments)
            ? $"-- {wslCommand}"
            : $"-- {wslCommand} {arguments}";

        return Start(new ProcessStartInfo
        {
            FileName = "wsl.exe",
            Arguments = wslArgs,
            UseShellExecute = true,
        });
    }

    /// <summary>
    /// Opens an SSH session to <paramref name="host"/> in the configured terminal.
    /// For Windows Terminal, the session runs inside a new tab via <c>wt -- ssh host</c>;
    /// for other terminals, <c>ssh</c> is launched directly.
    /// </summary>
    public static CommandResult OpenSshSession(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return CommandResult.ShowToast("No SSH host configured.");
        }

        var config = DevLaunchpadConfig.Load();

        if (string.IsNullOrWhiteSpace(config.TerminalCommand))
        {
            return CommandResult.ShowToast("No terminal command configured.");
        }

        if (IsWindowsTerminal(config.TerminalCommand))
        {
            return Start(new ProcessStartInfo
            {
                FileName = config.TerminalCommand,
                Arguments = $"-- ssh {host}",
                UseShellExecute = true,
            });
        }

        return Start(new ProcessStartInfo
        {
            FileName = "ssh",
            Arguments = host,
            UseShellExecute = true,
        });
    }

    /// <summary>
    /// Runs a project task such as <c>npm run dev</c> in a new terminal window at
    /// <paramref name="workingDirectory"/>. The window stays open afterwards so output stays
    /// readable. Only command lines that pass <see cref="IsSafeTaskCommandLine"/> are run.
    /// </summary>
    public static CommandResult RunInTerminal(string workingDirectory, string commandLine)
    {
        if (string.IsNullOrWhiteSpace(workingDirectory) || !Directory.Exists(workingDirectory))
        {
            return CommandResult.ShowToast($"Folder not found: {workingDirectory}");
        }

        var config = DevLaunchpadConfig.Load();
        ProcessStartInfo? startInfo = BuildTaskStartInfo(config.TerminalCommand, workingDirectory, commandLine);
        if (startInfo is null)
        {
            DevLaunchpadConfig.WriteDebugLog($"Refused to run task '{commandLine}' in '{workingDirectory}'.");
            return CommandResult.ShowToast("That task can't be run safely from here.");
        }

        return Start(startInfo);
    }

    /// <summary>
    /// Builds the start info for <see cref="RunInTerminal"/>. Windows Terminal gets
    /// <c>wt -d "folder" cmd /k task</c>; any other terminal setting falls back to a classic
    /// <c>cmd.exe /k task</c> window. Returns <c>null</c> when the command line or folder
    /// contains characters that could change what runs.
    /// </summary>
    internal static ProcessStartInfo? BuildTaskStartInfo(string terminalCommand, string workingDirectory, string commandLine)
    {
        if (!IsSafeTaskCommandLine(commandLine) ||
            workingDirectory.IndexOfAny(['"', ';', '%', '^', '&', '|', '<', '>']) >= 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(terminalCommand) && IsWindowsTerminal(terminalCommand))
        {
            return new ProcessStartInfo
            {
                FileName = terminalCommand,
                Arguments = $"-d \"{workingDirectory}\" cmd /k {commandLine}",
                WorkingDirectory = workingDirectory,
                UseShellExecute = true,
            };
        }

        return new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/k {commandLine}",
            WorkingDirectory = workingDirectory,
            UseShellExecute = true,
        };
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="commandLine"/> holds only letters, digits,
    /// spaces, and <c>: _ . @ / + -</c>. That rules out every cmd.exe and Windows Terminal
    /// operator (<c>&amp; | ; &lt; &gt; ^ % "</c>), so the task cannot chain extra commands.
    /// </summary>
    internal static bool IsSafeTaskCommandLine(string? commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine) || commandLine.Length > 200 || commandLine.StartsWith('-'))
        {
            return false;
        }

        foreach (char c in commandLine)
        {
            bool allowed = char.IsAsciiLetterOrDigit(c) || c is ' ' or ':' or '_' or '.' or '@' or '/' or '+' or '-';
            if (!allowed)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Opens <paramref name="filePath"/> with its default app (for example a .sln in
    /// Visual Studio).
    /// </summary>
    public static CommandResult OpenFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return CommandResult.ShowToast($"File not found: {filePath}");
        }

        return Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true,
        });
    }

    internal static bool IsWindowsTerminal(string terminalCommand)
    {
        string exe = Path.GetFileNameWithoutExtension(terminalCommand).ToLowerInvariant();
        return exe is "wt" or "wtd";
    }
}
