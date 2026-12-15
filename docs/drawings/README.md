# Drawings

Dev Launchpad's plate: the main parts of the extension and how a command moves through them, drawn in the manner of an antique patent drawing. The standard is in `constitution/DOCUMENTATION.md`, "Drawings". For the precise picture, see `docs/ARCHITECTURE.md`.

![Plate: a command travelling from the Command Palette through the extension and its pages to the launched tool](plate.svg)

A decorative plate. It is not a patent or a patent application.

## Key

One row per reference numeral on the plate. Numerals go up in twos so a part can be added later without renumbering.

| No. | Part |
| --- | --- |
| 10 | The PowerToys Command Palette, where a command is typed and chosen. It is the host; it is not part of this repository |
| 12 | The extension: an out-of-process COM server that hands the palette its top-level commands (`DevLaunchpad/Program.cs`, `DevLaunchpad/DevLaunchpad.cs`, `DevLaunchpad/DevLaunchpadCommandsProvider.cs`) |
| 14 | The pages, one per command: repositories, clone, sync, developer tools, local servers, favorite websites, custom commands, and configuration, plus the Run Task page each repository opens (`DevLaunchpad/Pages/`) |
| 16 | The config store: `config.json` in the app's local folder, created with defaults on first run (`DevLaunchpad/DevLaunchpadConfig.cs`) |
| 18 | The repository scanner: finds Git repositories under the configured root, to a bounded depth, and reads each one's branch, tech stack, last activity, and runnable tasks (`DevLaunchpad/RepoScanner.cs`, `DevLaunchpad/GitHelper.cs`, `DevLaunchpad/ProjectTypeDetector.cs`, `DevLaunchpad/RepoActivity.cs`, `DevLaunchpad/ProjectTaskDetector.cs`) |
| 20 | The launcher: the one gate every action passes on its way to starting a process, so a missing program or a bad path becomes a message and not a crash, and a clone URL, branch name, or task that could inject commands is refused (`DevLaunchpad/ProcessLauncher.cs`, `DevLaunchpad/SafeInvokableCommand.cs`, `DevLaunchpad/GitInputValidator.cs`) |
| 22 | The repositories on disk, under the configured root folder |
| 24 | The sync script: a generated PowerShell script that clones every GitHub repository you can access and fast-forward-pulls the ones already present, using the GitHub CLI (`DevLaunchpad/GitHubSync.cs`) |
| 26 | The launched tools: a terminal, an editor, a browser, or a file window |

Left off the plate: the MSIX packaging, the Store readiness checker, the clipboard helper, the debug log, the dev server detector that the Local Servers page reads (`DevLaunchpad/DevServerDetector.cs`), and the demo page.

## How it is made

`plate.svg` is drawn by hand as SVG: there is no generator in this repository. It loads no external fonts, images, or scripts. When a part the plate shows is added, removed, or renamed, edit the figure and the key in the same change.

```bash
bash constitution/scripts/check_drawings.sh .
```
