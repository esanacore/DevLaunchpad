using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System.Collections.Generic;

namespace DevLaunchpad.Pages;

public sealed partial class LocalServersPage : ListPage
{
    private const string RunningGlyph = "\uE768";  // Play

    public LocalServersPage()
    {
        Title = "Local Servers";
        Name = "local-servers";
    }

    public override IListItem[] GetItems()
    {
        var items = new List<IListItem>();
        var config = DevLaunchpadConfig.Load();

        // Servers running right now on well-known dev ports, minus ones already configured.
        foreach (var server in DevServerDetector.ExcludeConfigured(DevServerDetector.Detect(), config.LocalUrls))
        {
            items.Add(new ListItem(new OpenUrlCommand(server.Url))
            {
                Title = $"Open localhost:{server.Port}",
                Subtitle = $"Running now · usually {server.Hint}",
                Icon = new IconInfo(RunningGlyph),
            });
        }

        foreach (var entry in config.LocalUrls ?? [])
        {
            if (string.IsNullOrWhiteSpace(entry.Title) || string.IsNullOrWhiteSpace(entry.Url))
            {
                continue;
            }

            items.Add(new ListItem(new OpenUrlCommand(entry.Url))
            {
                Title = $"Open {entry.Title}",
                Subtitle = entry.Url
            });
        }

        if (items.Count == 0)
        {
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = "No local servers running or configured",
                Subtitle = "Start a dev server, or add entries to LocalUrls in config.json"
            });
        }

        return items.ToArray();
    }

    private sealed partial class NoOpCommand : InvokableCommand
    {
        public override CommandResult Invoke() => CommandResult.KeepOpen();
    }
}