# Microsoft Store listing draft

Copy for the Partner Center **Store listing** page. Edit freely before submitting; nothing
here is published until a submission is made in Partner Center.

## Product name

Dev Launchpad

## Short description (up to 1,000 characters shown first)

Dev Launchpad integrates with the Windows Command Palette to put every Git repository on
your machine one search away. See each repo's branch, sync state, tech stack, and last
activity, then open it in your editor or terminal, run its own tasks (npm scripts,
dotnet test, cargo run, make targets, docker compose), switch branches, or jump to its
issues and pull requests.

> Microsoft's guidance asks that a Command Palette extension's description include the
> phrase "<Name> integrates with the Windows Command Palette to ...". Keep the first
> sentence above.

## Description

Dev Launchpad integrates with the Windows Command Palette to turn your projects folder into
a fast, searchable launcher for developers.

Find
- Search repositories by name, path, tech stack, or state: type "dirty", "unsynced",
  "stashed", or "stale".
- Pinned and recently used repositories stay at the top.

Understand
- Each result shows the current branch, whether it is out of sync with its remote, staged
  changes, stash count, detected stack, and when you last worked in it.
- Git details are read straight from disk, so listing stays fast with hundreds of repos.

Act
- Open in your editor or terminal, copy the path, or open the folder.
- Run Task: npm, pnpm, yarn, and bun scripts; open the .sln; dotnet build, test, and run;
  cargo; go; uv and pytest; Gradle and Maven; make targets; just recipes; docker compose.
- Switch local branches, open issues and pull requests on GitHub, GitLab, or Bitbucket,
  and clone a repository from a pasted URL.
- See which dev servers are running right now (Vite, Angular, Next.js, Django, and more)
  next to the local URLs you saved.

Private by design
- No account, no telemetry, no network calls while browsing. Configuration stays in the
  app's local storage.

Requires Microsoft PowerToys with Command Palette enabled.

## Category

Developer tools

## Search terms (up to 7)

command palette, powertoys, git, repositories, developer tools, launcher, projects

## Notes for certification (Additional testing information)

This is a Command Palette extension for Microsoft PowerToys, not a standalone app. To test:
1. Install Microsoft PowerToys from the Microsoft Store or GitHub and enable Command Palette.
2. Install this package, then open Command Palette (Win+Alt+Space by default).
3. Type "Repositories" or "Dev Launchpad". Commands appear once the extension loads.
The extension uses `runFullTrust` because Command Palette activates it as an
out-of-process COM server; it has no UI window of its own.

## Support contact

GitHub issues URL for the repository (or a support email of your choice).

## Privacy policy URL

Host [`PRIVACY.md`](PRIVACY.md) at a public URL (for example on the existing GitHub Pages
site) and paste that URL here.

## Screenshots

Capture per [`images/SCREENSHOTS.md`](images/SCREENSHOTS.md): at least the Repositories
list, the Run Task page, and Local Servers with a running dev server.
