# ADR-0002: Product direction: a repo-centric dev launcher that knows each project's stack

Status: Proposed

Date: 2026-12-15

## Context

Dev Launchpad started as a grab bag of shortcuts: repositories, dev tools, local URLs,
favorite websites, and custom commands. We now want a Microsoft Store release, so the
extension needs a clear reason to install it over what already exists.

What already exists (checked December 2026):

- **Command Palette built-ins** cover bookmarks (overlaps our Favorite Websites page),
  running apps, Windows settings, and WinGet search.
- **Visual Studio / VS Code recents** extensions (for example
  `tanchekwei/VisualStudioCodeForCommandPalette`, the most-starred extension in the
  `windows-commandpalette-extension` topic) open recent workspaces in an editor.
- **Repo search** extensions (for example `joshuawowk/cmdpal-repo-search`) list local
  repositories and GitHub repositories, and can clone and sync.
- **Workspace launchers** (for example `tonythethompson/QuickShell`) and SSH launchers
  (`8LWXpg/CmdPal-SSH`) cover narrow slices.

None of these look inside a repository to see what it is and what you would run there.
That is where Dev Launchpad is already ahead: it reads the stack (`ProjectTypeDetector`),
the git state (`GitHelper`, no process spawn), and the remote (issues, pull requests).

## Decision

Position Dev Launchpad as **the repo-centric developer launcher for Windows**: search a
repository, see its state at a glance, and do the next thing in it in one or two keystrokes.

Features are prioritized by how well they serve that loop:

1. **Find**: fast search by name, path, stack, and state (dirty, unsynced, stashed, stale).
2. **Understand**: branch, sync state, stack, and last activity in the subtitle; a details
   pane once the SDK upgrade lands.
3. **Act**: open in editor or terminal, run the repository's own tasks (npm scripts,
   dotnet test, cargo run, make targets, compose), switch branches, open issues and PRs,
   see which dev servers are running.

Supporting rules:

- **Read the filesystem, don't spawn processes on the hot path.** Listing must stay fast
  with hundreds of repositories. Processes run only when the user picks an action.
- **Every value from a file or the clipboard is untrusted.** Script names, make targets,
  clone URLs, and branch names are validated before they reach a command line, and git
  arguments go through `ProcessStartInfo.ArgumentList`.
- **Don't duplicate built-ins.** Favorite Websites stays for existing users but is not
  extended; new web shortcuts belong in Command Palette's own Bookmarks.
- **Local-first, no telemetry by default, no network on list rendering.** Dev server
  detection reads the OS listener table only.

## Consequences

Positive:

- A clear Store pitch: "your repos, their state, and their tasks, from Win+Alt+Space."
- New work has a test for inclusion: does it help find, understand, or act on a repo?
- The security rules turn into tests (`GitInputValidatorTests`, `TaskLaunchTests`).

Negative:

- Favorite Websites and some Custom Commands types become maintenance-only.
- Task detection is a heuristic. It reads root-level files only and will miss monorepo
  sub-packages until a later change looks one level deeper.
- The SDK is at 0.5 while 0.12 is current; the details pane, filters, and Dock bands
  need an upgrade that must be verified on Windows.

## Alternatives Considered

- **General-purpose productivity launcher** (bookmarks, snippets, clipboard). Rejected:
  Command Palette and PowerToys already cover this, and the Store listing would compete
  with Microsoft's own features.
- **GitHub client inside Command Palette** (issues, PR review, notifications). Rejected
  for now: needs auth and network, raises privacy review cost, and `gh` already does it
  well. Links out to the forge remain.
- **Editor-recents extension.** Rejected: existing extensions do this well, and Dev
  Launchpad's value is the repo, not the editor.
