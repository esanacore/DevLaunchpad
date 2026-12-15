# Agent Handoff

This document helps transition work between different AI agent sessions.

1. **Current Status**: The Engineering Constitution v1.46.0 has been installed and partially refined.
   - README.md has been merged with the constitution section.
   - docs/SETUP.md has been populated with DevLaunchpad-specific instructions.
   - doss/COMMAND_REFERENCE.md has been populated with dotnet build and test commands.

2. **Next Steps**:
   - (2026-12-15) Verify branch `feature/project-tasks-and-hardening` in the Command Palette host on
     Windows: Run Task from a repo's context menu, running dev servers on Local Servers, last-activity
     subtitles, branch switching via `git switch`, and the clone page refusing `--upload-pack=...`.
   - Upgrade `Microsoft.CommandPalette.Extensions` from 0.5 to the current SDK (TODO.md, "Next up"),
     then add the details pane, filters, and Dock band.
   - Store release: owner steps are in `docs/STORE.md` section 0 and `TODO.md` "Microsoft Store Release".
   - Review `docs/TROUBLESHOOTING.md` and populate it from README.md's Troubleshooting section.
   - Review `docs/ARCHITECTURE.md` and consider merging it with the constitution template.
   - Update `TODO.md` with the roadmap items from README.md.

3. **Known Blockers**: None.

4. **Context Hints**: DevLaunchpad is a .vs solution; tests are xUnit.