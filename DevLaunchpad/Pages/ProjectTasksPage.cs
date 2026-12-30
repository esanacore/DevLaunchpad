// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System.Collections.Generic;

namespace DevLaunchpad.Pages;

/// <summary>
/// Lists the tasks <see cref="ProjectTaskDetector"/> finds in one repository (npm scripts,
/// dotnet test, make targets, and so on). Choosing a task runs it in a terminal at the
/// repository folder, or opens the file for "Open" tasks such as a .sln.
/// </summary>
public sealed partial class ProjectTasksPage : ListPage
{
    private const string TaskGlyph = "";  // Play
    private const string FileGlyph = "";  // OpenFile

    private readonly string _repoPath;

    public ProjectTasksPage(string repoPath, string repoName)
    {
        _repoPath = repoPath;
        Title = $"Run Task in {repoName}";
        Name = "Run Task…";
        Id = $"project-tasks:{repoPath}";
        Icon = new IconInfo(TaskGlyph);
        PlaceholderText = "Search tasks...";
    }

    public override IListItem[] GetItems()
    {
        var tasks = ProjectTaskDetector.Detect(_repoPath);

        if (tasks.Count == 0)
        {
            return
            [
                new ListItem(new NoOpCommand())
                {
                    Title = "No tasks found",
                    Subtitle = "Looked for package.json, .sln, Cargo.toml, go.mod, Makefile, justfile, and compose files",
                },
            ];
        }

        var items = new List<IListItem>(tasks.Count);
        foreach (var task in tasks)
        {
            string path = _repoPath;
            ProjectTask captured = task;

            var command = captured.Kind == ProjectTaskKind.OpenFile
                ? new SafeInvokableCommand(captured.Title, () => ProcessLauncher.OpenFile(captured.Command))
                : new SafeInvokableCommand(captured.Title, () =>
                {
                    DevLaunchpadConfig.RecordRecentRepo(path);
                    return ProcessLauncher.RunInTerminal(path, captured.Command);
                });

            items.Add(new ListItem(command)
            {
                Title = captured.Title,
                Subtitle = captured.Kind == ProjectTaskKind.OpenFile ? $"{captured.Source} · open file" : captured.Source,
                Icon = new IconInfo(captured.Kind == ProjectTaskKind.OpenFile ? FileGlyph : TaskGlyph),
            });
        }

        return items.ToArray();
    }

    private sealed partial class NoOpCommand : InvokableCommand
    {
        public override CommandResult Invoke() => CommandResult.KeepOpen();
    }
}
