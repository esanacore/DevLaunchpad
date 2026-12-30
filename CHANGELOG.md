# Changelog

All notable changes to the Dev Launchpad project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- **Run Task…** on every repository: lists tasks found in the repo's root files (npm, pnpm, yarn,
  and bun scripts picked by lockfile; Open .sln/.slnx; dotnet build/test/run; cargo; go; uv sync and
  pytest; Gradle wrapper or Maven; make targets; just recipes; docker compose up/down) and runs the
  chosen one in a terminal at the repo folder.
- **Running dev servers** on the Local Servers page: anything listening on a well-known dev port
  (5173 Vite, 4200 Angular, 3000 Node/Next.js, 8000 Django/FastAPI, 6006 Storybook, and others) shows
  as "Running now", minus ports already in `LocalUrls`. Reads the OS listener table only.
- **Last activity** in each repository's subtitle (`3d ago`), from `.git` file times, and a `stale`
  search word for repos idle 90 days or more.
- ADR-0002 sets the product direction (repo-centric dev launcher) and records what other Command
  Palette extensions already cover. `docs/STORE_LISTING.md` drafts the Store listing and
  certification notes; `docs/WINGET.md` covers WinGet and the Extension Gallery.
- **Plate** (`docs/drawings/plate.svg`, linked from the README): one page that draws the extension's main
  parts and how a command moves through them, in the manner of an antique patent drawing, with a numbered
  key in `docs/drawings/README.md`. Agent instruction files now also require keeping the drawings current
  (Engineering Constitution 1.57.0, ADR-0008).
- **Demo page published**: `.github/workflows/demo-pages.yml` publishes `demo.html` (and nothing else from the repository) to GitHub Pages at https://esanacore.github.io/DevLaunchpad/ whenever the page changes; the README links the live copy.
- **Interactive demo page** (`demo.html`, linked from the README): a self-contained, clearly labeled
  simulation of the Command Palette running Dev Launchpad. It reproduces the real top-level commands,
  page items, repository search (name, path, stack, and `dirty`/`unsynced`/`stashed` status words),
  pinned/recent ordering, the repo context menu, clone-URL parsing, the six custom command types and
  the default `config.json`, which readers can edit live. Nothing is launched: each action writes
  the command the extension would run to an on-page launch log. No build, network, or backend needed.

### Changed
- Branch switching runs `git switch` instead of `git checkout`, and reports git's error instead of
  always saying it switched.
- `docs/STORE.md` covers the free individual Partner Center account, msixbundle, the required
  description sentence, and certification tester notes.

### Security
- **Clone Repository** no longer builds a git command line from the pasted text. A pasted value like
  `--upload-pack=...` or `ext::...` could have run a program. URLs must now be https, http, ssh, or
  `user@host:path`, and are passed after `--` through `ProcessStartInfo.ArgumentList`. An ssh user
  or host that starts with `-` is rejected too, so ssh can't read it as an option.
- Branch names read from `.git` are validated (git ref rules, no leading dash) before a switch.
- Quick git commands now actually stop after 30 seconds; before, reading stderr first could block
  past the timeout.
- Task commands only run when they contain letters, digits, spaces, and `: _ . @ / + -`, so a
  hostile `package.json` script name cannot chain extra commands.

### Changed (agent instructions)
- Agent instruction files (`AGENTS.md`, `CLAUDE.md`, `CONTRIBUTING.md`, `HELP.md`, `SYSTEM_PROMPT.md`,
  `COPILOT_INSTRUCTIONS.md`, `.github/copilot-instructions.md`, `.cursorrules`, `.cursor/rules/project.mdc`,
  `.project-rules.md`, `.agent-instructions.md`, `.openhands_instructions`, `.antigravity/instructions.md`)
  now require keeping `demo.html` current whenever a change alters user-facing behavior.

## [1.2.0] - 2026-08-16

### Added
- **Sync All GitHub Repos** top-level command: bulk-clones every GitHub repository the authenticated
  user can access into the configured `RepoRoot` and fast-forward-pulls (`git pull --ff-only`) the
  ones already present. The action generates a PowerShell script (`GitHubSync.BuildSyncScript`) and
  runs it in a visible terminal window so progress stays watchable; the script verifies the GitHub
  CLI (`gh`), `git`, and authentication up front, continues past individual failures, and prints a
  cloned/updated/failed summary. The page also offers **Copy Sync Script** (to review or run the
  script manually) and **Open Projects Folder**. Requires `gh` (authenticated via `gh auth login`)
  and `git` on `PATH`; no credentials are stored by the extension. Covered by `GitHubSyncTests`
  (script content and repository-limit handling) and `ProcessLauncher` guard-path tests.
- **Stash indicator** in the Repositories list: `~N` appended to the branch tag (e.g.
  `[main ~2]`) when the repository has stash entries. Count is read from
  `.git/logs/refs/stash` with no process spawn.
- **Status-based search filtering**: typing `dirty`, `unsynced`, `ahead`, `behind`, `stashed`,
  or `stash` in the Repositories search box filters to matching repos based on their git status.
- **Branch switching** in the Repositories context menu: all local branches (up to 15) appear
  as "Switch to `<branch>`" items. Switching runs `git checkout` and refreshes the list.
- **Clone Repository** top-level command: a search-as-you-type page that accepts any Git URL
  (https, git@, ssh://) and clones into the configured `RepoRoot` as a background process.
- **Terminal in Projects Root** in Developer Tools: opens the configured terminal directly at
  the root projects folder.
- **WSL command type** (`wsl-command`) for Custom Commands: runs a command inside WSL via
  `wsl.exe -- <command>`.
- **SSH command type** (`ssh`) for Custom Commands: opens an SSH session in the configured
  terminal (`wt -- ssh host` for Windows Terminal, raw `ssh host` otherwise).
- **MaxVersionTested bumped** from `10.0.22621.0` to `10.0.26100.0` in `Package.appxmanifest`
  to declare Windows 11 24H2 support.
- **Dirty/ahead-behind status indicators** in the Repositories list: `↕` appears in the branch
  tag when the local commit hash differs from the remote-tracking hash (needs push or pull);
  `*` appears when staged changes or an in-progress operation (merge, rebase, cherry-pick) is
  detected. Both compose: `[main ↕ *]`. Detection is filesystem-only with no process spawn;
  unstaged-only changes are not detected (see `docs/TEST_PLAN.md` gap log).
- **Repository tech-stack detection**: each repository is tagged with its primary stack
  (.NET, Node, Rust, Go, Python, Java, Dart, Ruby, PHP, Docker) inferred from root marker files
  (`*.sln`/`*.csproj`, `package.json`, `Cargo.toml`, `go.mod`, etc.) by a new read-only
  `ProjectTypeDetector`. The tag is shown in the Repositories list (e.g. `[main]  (Rust)`) and is
  matched by live search, so typing a stack name filters the list to that ecosystem. Like
  `GitHelper`, detection reads the filesystem and never spawns a process.
- **Repository quick links and clone command**: the Repositories context menu gains **Copy Clone
  Command** (`git clone <url>.git`) for any repo with a remote, plus host-aware **Open Issues** and
  **Open Pull Requests** / **Open Merge Requests** actions for GitHub, GitLab, and Bitbucket remotes.
- Unit tests for the new logic: `ProjectTypeDetectorTests` (all markers, priority ordering, and
  guard paths), `GitHelper` clone-command and issue/PR URL derivation, and `RepoScanner`
  project-type population.
- Initial release of Dev Launchpad Command Palette extension
- Repository browser with Git detection
- Developer tools quick launch
- Local server URL management
- Favorite websites bookmarking
- Custom command system (url, folder, command, terminal-in-folder)
- Configuration management system
- JSON-based configuration with auto-creation
- Debug logging system
- Centralized, exception-safe process launching (`ProcessLauncher`) that surfaces failures as
  toasts instead of crashing the extension
- Automatic migration of existing configuration from the legacy `LocalCacheFolder` location
- In-palette **Settings** form (toolkit `Settings`) to edit the repo root, editor command, and
  terminal command without hand-editing JSON; advertised to the Command Palette host via
  `CommandProvider.Settings` and exposed as a top-level "Settings" command. Edits are written
  straight back to `config.json` (single source of truth).
- Live search on the **Repositories** page via `DynamicListPage` — repos filter as you type by
  name or path
- Repository intelligence: each repo now shows its **current Git branch** (read directly from
  `.git/HEAD`, no process spawned) and a per-item **context menu** (open folder/terminal, copy
  path, open the origin remote in a browser, pin/unpin)
- **Pinned** and **recently opened** repositories are remembered (in `config.json`) and floated to
  the top of the list
- Expanded automated test coverage: config default generation and validity (all custom-command
  types present), path helpers, debug-log append, `ProcessLauncher` editor/terminal guard paths,
  and the `DevLaunchpadSettings` config-seeding bridge
- Microsoft Store packaging: a `MSIX` CI workflow that builds unsigned **x64** and **arm64**
  `.msix` packages and uploads them as artifacts, the `win-x64`/`win-arm64` publish profiles the
  packaging targets require, plus `docs/STORE.md` (submission checklist) and `docs/PRIVACY.md`
  (privacy policy required by the Store)
- README Update Check CI workflow (`readme-update-check.yml`) that fails a pull request into `main`
  when qualifying code is changed (`.cs`/`.csproj`/`.sln`/`.props`/`.targets`/`.appxmanifest` or a
  workflow file) without a matching `README.md` update; `docs/` changes and the workflow file
  itself are exempt, and draft PRs are skipped
- **Export Config Backup** action on the Configuration page. It copies the current `config.json`
  into a timestamped `backups` folder so users can preserve settings before upgrades,
  sideload testing, or Store package validation.
- **Store readiness checker** coverage that verifies the repo has the MSIX manifest, Store guide,
  privacy policy, x64/arm64 publish profiles, manifest identity fields, and the required
  `runFullTrust` capability before submission.
- **Version-consistency check** in `StoreReadinessChecker`: the readiness report now fails when the
  `VERSION` file and the manifest `Identity/@Version` disagree, so the app version cannot silently
  drift between the two before a release. Covered by `StoreReadinessCheckerTests`.

### Changed
- **Privacy policy** (`docs/PRIVACY.md`) updated to accurately describe that user-initiated actions
  (branch switching, Clone Repository, and Sync All GitHub Repos) invoke `git`/`gh` on your behalf,
  which may contact remote servers per your own configuration and credentials. The extension itself
  still declares no network capability, stores no credentials, and has no telemetry.
- Package manifest cleaned up for Store submission: real publisher identity placeholders
  (`Eric Sanacore` instead of `Microsoft Corporation` / `A Lone Developer`), a descriptive
  tile description, and the package version and `MaxVersionTested` fields finalized for Store
  submission
- Dropped the unused `internetClient` capability (the extension makes no network calls of its own)
- Configuration and debug log now stored in the persistent `LocalFolder` instead of the
  purgeable `LocalCacheFolder`
- Repository scan is now bounded (max depth) and skips heavy directories (`node_modules`, `bin`,
  `obj`, etc.) and caches results per page open, so opening Repositories no longer triggers an
  unbounded recursive walk on every keystroke
- "Developer Apps" now launches the configured editor/terminal commands
- Terminal launches now set the working directory correctly for non–Windows-Terminal shells
- Reconciled licensing on GNU GPL v3.0 (source headers, README, LICENSE)

### Fixed
- Fixed NETSDK1097 build error by adding RuntimeIdentifier
- Fixed missing functionality exposure in CommandsProvider
- Added regression coverage for the in-palette Settings write-back path, including blank-value
  handling so empty form values do not overwrite existing config values.
- Added focused tests for configuration backup export and Store readiness checks.
- Guarded all `Process.Start` calls so a missing editor/terminal/target no longer throws out of
  the COM server
- Removed dead template page (`DevLaunchpadPage`) that shipped a "TODO" placeholder item
- Repaired CI: removed the placeholder `.NET Core Desktop` workflow and fixed the build workflow
  (correct platform, removed nonexistent test step)
- Repaired the test project build: pinned its `WindowsSdkPackageVersion` to match the main project
  (so it can reference `DevLaunchpad.dll`, fixing `NETSDK1148`) and enabled `ImplicitUsings` (fixing
  `CS0246` on `System` types). `dotnet test` now compiles under both the .NET 9 and .NET 10 SDKs.
- Made config-touching tests run sequentially via a shared xUnit collection, eliminating races on
  the process-wide `ConfigDirectoryOverride` static

### Removed
- Stale internal `docs/DOCUMENTATION_SUMMARY.md` scaffolding (it referenced pre-LICENSE placeholders
  and an unrelated repository, and had drifted out of sync with the current docs).

### Security
- Configuration stored in Windows packaged app storage (LocalFolder)
- No credentials stored in configuration files

## [0.0.1.0] - 2026-03-06

### Added
- Initial project structure
- MSIX packaging for Windows Store distribution
- PowerToys Command Palette integration
- COM server registration

[Unreleased]: https://github.com/esanacore/DevLaunchpad/compare/v1.2.0...HEAD
[1.2.0]: https://github.com/esanacore/DevLaunchpad/compare/v0.0.1.0...v1.2.0
[0.0.1.0]: https://github.com/esanacore/DevLaunchpad/releases/tag/v0.0.1.0
