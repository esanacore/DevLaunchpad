# Requirements Traceability

This matrix maps Dev Launchpad requirements to verification evidence. Update it in
the same change that adds or changes product behavior.

| Requirement ID | Requirement summary | Verification evidence | Status |
| --- | --- | --- | --- |
| FR-001 | Command Palette pages for core workflows | Manual Command Palette host verification before release; README command list | In Progress |
| FR-002 | Git repository discovery without read-only `git` process spawning | `RepoScannerTests`, `GitHelperTests`, `GitHelperStatusTests`, `ProjectTypeDetectorTests` | Verified |
| FR-003 | Manage and preserve packaged-storage configuration | `ConfigLogicTests`, `ConfigDefaultsTests`, `ConfigSerializationTests`, `DevLaunchpadSettingsTests` | Verified |
| FR-004 | Repo-aware quick actions | `GitHelperTests`, `ProcessLauncherTests`, `ProcessLauncherConfigTests`, `CloneRepoPageTests`, `GitInputValidatorTests` | Verified |
| FR-005 | Repeatable Microsoft Store readiness path | `StoreReadinessCheckerTests` | Verified |
| FR-006 | Run Task per repository | `ProjectTaskDetectorTests`, `TaskLaunchTests` | Verified (unit); host check pending |
| FR-007 | Running dev servers on Local Servers | `DevServerDetectorTests` | Verified (unit); host check pending |
| FR-008 | Last activity and `stale` search | `RepoActivityTests` | Verified (unit); host check pending |
| NFR-004 | Untrusted input never reaches a command line unvalidated | `GitInputValidatorTests`, `TaskLaunchTests`, `ProjectTaskDetectorTests`, `CloneRepoPageTests` | Verified |
| NFR-001 | Packaged storage and no credential defaults | `ConfigDefaultsTests`, `ConfigLogicTests`, `docs/PRIVACY.md`, `SECURITY.md` | Verified |
| NFR-002 | Avoid unnecessary app capabilities | `StoreReadinessCheckerTests`, `DevLaunchpad/Package.appxmanifest`, `docs/STORE.md` | Verified |
| NFR-003 | Extractable logic remains unit-testable | `DevLaunchpad.Tests/` suite and `docs/TEST_PLAN.md` | Verified |

## Open Traceability Gaps

- FR-006, FR-007, and FR-008 have unit evidence only; the pages that show them need a manual
  check in the Command Palette host on Windows before release.
- FR-001 still depends on manual Command Palette host verification because page rendering is tied to the host UI toolkit.
