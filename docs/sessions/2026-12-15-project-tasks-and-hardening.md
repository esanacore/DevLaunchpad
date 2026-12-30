# Session: Product direction, Run Task, dev servers, and launch hardening

- **Date:** 2026-12-15
- **Agent:** Claude Code (Claude Duet task thread)
- **Branch / PR:** feature/project-tasks-and-hardening (no PR yet)
- **Topics:** product direction, ADR-0002, Run Task, ProjectTaskDetector, DevServerDetector, RepoActivity, last activity, stale, GitInputValidator, clone injection, ArgumentList, git switch, RunGit timeout, Microsoft Store, Partner Center, WinGet, Extension Gallery, STORE_LISTING
- **Related:** ADR-0002, FR-006, FR-007, FR-008, NFR-004, FR-005

## Request

The owner asked to get Dev Launchpad solid for a Windows Store release: add a lot of features
now and steer the project's direction. Constraints: work on a branch, don't merge to the
default branch, and don't publish anything to the Store or Partner Center without the owner's
go-ahead.

## Context

The repo was at v1.2.0 with green CI, 210 tests, and Store docs mostly written. The Command
Palette SDK package is at 0.5 while 0.12 is current. Other Command Palette extensions already
cover editor recents, plain repo search and clone, SSH, and bookmarks (built in). Nothing looks
inside a repository to offer what you would run there.

## Decisions

- Position the extension as a repo-centric developer launcher (agent proposal, ADR-0002).
  Rejected: general productivity launcher (overlaps PowerToys) and an in-palette GitHub client
  (needs auth and network).
- Run tasks in a terminal rather than in the background, so output and prompts stay visible.
  Windows Terminal gets `wt -d <repo> cmd /k <task>`; any other terminal setting gets a
  `cmd /k` window, because the configured shell's own flag syntax varies.
- Detect dev servers from the OS listener table on a fixed list of dev ports only, so system
  services never show and no connection is made.
- Keep the SDK upgrade for a separate change, since it needs a Windows host check.

## Discoveries

- The clone page built `git clone "<pasted text>" "<dest>"` as one string. A value starting
  with `--upload-pack=` or using `ext::` could run a program. Fixed with validation,
  `ArgumentList`, and a `--` separator.
- `RunGit` read stderr to the end before `WaitForExit(30_000)`, so the timeout never applied.
- Branch switching reported "Switched" even when git failed.
- The build and most tests run on Linux with `EnableWindowsTargeting`, CsWinRT projection off,
  and the MSIX build-tools package removed from a scratch copy. One test
  (`IsWindowsTerminal_FullPath_DetectsWt`) fails on Linux only because it uses a backslash path.
- The demo-page check flags a localhost URL built in script; sample URLs belong in a hidden
  `<pre>` data block like the default config.

## Outcome

- New: `ProjectTaskDetector`, `ProjectTasksPage` (Run Task…), `DevServerDetector` on Local
  Servers, `RepoActivity` (subtitle age and `stale` search word), `GitInputValidator`.
- Hardened: `ProcessLauncher.RunGit`/`RunGitBackground` take argument arrays, real timeout;
  `git switch` with validated names; clone URL and destination folder checks; task command
  lines limited to a safe character set.
- Docs: ADR-0002, roadmap in TODO.md, requirements FR-006 to FR-008 and NFR-004 with
  traceability, `docs/STORE_LISTING.md`, `docs/WINGET.md`, STORE.md updates, README, CHANGELOG,
  demo.html, drawings key.
- Tests: 371 total on Linux, 370 pass; the one failure is the known Linux-only path test.
  Windows CI has not run on this branch yet.

## Open Questions

- Whether to open a pull request so Windows CI builds and checks the branch (owner's call).
- Host verification of the new pages on Windows is still needed.
- Store account steps (Partner Center sign-up, name reservation, identity values, privacy
  policy hosting, screenshots) are the owner's.
