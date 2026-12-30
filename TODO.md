# TODO

This file is the living roadmap for Dev Launchpad.

## Direction

Dev Launchpad is the repo-centric developer launcher for Windows: find a repository, see its
state, and do the next thing in it. See
[ADR-0002](docs/adr/0002-product-direction-repo-centric-launcher.md) for the reasoning and
what already exists.

### Next up (in order)

- [x] Harden every git launch: clone URL and branch name validation, `ArgumentList`, a real
      timeout on quick git commands.
- [x] Run Task per repository (npm/pnpm/yarn/bun scripts, .sln, dotnet, cargo, go, uv/pytest,
      gradle/maven, make, just, docker compose).
- [x] Running dev servers on the Local Servers page (known dev ports only, no network).
- [x] Last activity in the repository subtitle, and a `stale` search word (90+ days).
- [ ] Upgrade `Microsoft.CommandPalette.Extensions` from 0.5 to the current SDK and verify on
      Windows. Unlocks the items below.
- [ ] Details pane for a repository (README excerpt, branch, remote, recent commits, tasks).
- [ ] Filters on the Repositories page (stack, dirty, unsynced, stale) using SDK filters.
- [ ] Dock band with pinned repositories and running dev servers.
- [ ] Monorepo awareness: detect tasks one folder deep (`apps/*`, `packages/*`, `src/*`).
- [ ] Worktrees: list `git worktree` folders under their repository.
- [ ] Open in a chosen editor per repository (VS, VS Code, Rider, Cursor) from context menu.
- [ ] Fetch all / pull current branch as explicit actions (process spawn on demand only).

## Features

- [x] Terminal in Projects Root (Developer Tools page)
- [x] WSL command type for Custom Commands (`wsl-command`)
- [x] SSH command type for Custom Commands (`ssh`)
- [ ] Git integration (status, branches, operations)
  - [x] Read-only branch/remote inspection (no process spawn) via `GitHelper`
  - [x] Repository tech-stack detection (`ProjectTypeDetector`) shown in the list and searchable
  - [x] Quick links (Issues, Pull/Merge Requests) and Copy Clone Command for GitHub/GitLab/Bitbucket
  - [x] Dirty/ahead-behind status indicators (`↕` out-of-sync with remote, `*` staged changes or mid-operation)
  - [x] Stash count indicator (`~N`) in branch tag; reads `.git/logs/refs/stash`
  - [x] Branch switching from context menu (up to 15 local branches; runs `git switch`, names validated)
  - [x] Clone Repository top-level command (paste URL → clone into RepoRoot in background)
  - [x] Sync All GitHub Repos command (bulk clone new + `pull --ff-only` existing via `gh`, run in a
        visible terminal). Follow-up: optional owner/org scoping and a dry-run/preview mode.
- [x] Search and filtering for large repository lists (also filters by tech stack, dirty/unsynced/stashed)
- [x] Recent items tracking
- [ ] Theme support
- [ ] Keyboard shortcuts configuration
- [ ] Cloud sync for configuration (optional)

## Technical Debt

- [ ] Async/Await: Use async pattern for I/O operations.
- [ ] Background Services: Long-running tasks (git status, indexing).

## Refactoring

- [ ] Plugin System: Load additional features from external assemblies.

## Testing

- [x] Cover config defaults/paths/debug-log, `ProcessLauncher` guard paths, and the
      `DevLaunchpadSettings` config-seeding bridge.
- [ ] Increase test coverage for page implementations (`RepoPage`, `ConfigPage`, etc.). These are
      currently untested because they bind directly to the Command Palette UI toolkit; extracting
      their logic (as was done for `RepoScanner`) would make them testable.
- [x] Cover the `DevLaunchpadSettings` write-back path (`OnSettingsChanged` persistence), including
      blank-value handling for the settings form bridge.

## Documentation

- [ ] Add screenshots to README.md. *(README gallery + `docs/images/SCREENSHOTS.md` capture spec
      are wired; awaiting the actual PNGs captured on Windows.)*
- [ ] Icon customization per page/command (document how-to).

## Microsoft Store Release

**Status:** the repo is release-ready at **v1.2.0** — finalized changelog, accurate privacy policy,
filled governance docs, and a `StoreReadinessChecker` version-consistency gate. The remaining work is
the external submission (Partner Center + a Windows machine).

**Resume point (to keep going later):** use the `app-store-release` skill, which regenerates a
private, git-ignored `store-submission/` toolkit — a full submission runbook plus the
`build-packages.ps1` / `sign-trust-install.ps1` / `validate-package.ps1` / `run-all.ps1` helpers — and
walks through Partner Center step by step. [`docs/STORE.md`](docs/STORE.md) is the underlying technical
reference. Remaining external steps:

- [ ] Reserve the app name in Partner Center and obtain the identity values.
- [ ] Stamp the real `Identity/Name` + `Publisher` into `Package.appxmanifest` (do **not** commit
      real values to the public repo — use VS "Associate App with the Store").
- [ ] Capture the screenshots in `docs/images/SCREENSHOTS.md` and drop the PNGs into `docs/images/`.
- [ ] Host `docs/PRIVACY.md` (e.g. GitHub Pages) and enter the privacy-policy URL in the listing.
- [ ] Fill the Store listing from [`docs/STORE_LISTING.md`](docs/STORE_LISTING.md): description
      (must contain the Command Palette phrase), category (Developer tools), support contact,
      and the tester note that PowerToys is required.
- [ ] Build x64 + arm64 MSIX (CI artifacts or local), run WACK, then submit for certification.

## Tooling

- [x] Adopt gstack (optional mode) for AI-assisted contributor workflows; recommended install documented in `CLAUDE.md`.
- [ ] Decide whether to enforce gstack via team "required" mode (adds a PreToolUse install-check hook that blocks work without gstack) or keep it optional.

## Nice-to-Have

- [x] Export configuration backup snapshots from the Configuration page.
- [ ] Import configuration backup snapshots from the Configuration page.
- [ ] Add a contributor-facing command or CI job that runs `StoreReadinessChecker` outside the test suite.
- [ ] WinGet distribution (see [`docs/WINGET.md`](docs/WINGET.md)): Inno Setup installer per
      architecture, release workflow, first manifest submitted by hand.
- [ ] List in the Command Palette Extension Gallery (PR to `microsoft/CmdPal-Extensions`)
      once the Store or WinGet listing is live.
- [ ] Telemetry: Anonymous usage analytics (opt-in).
