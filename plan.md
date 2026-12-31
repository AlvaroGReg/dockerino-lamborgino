# Development plan and status

## Released version: 1.3.1

The source version is `1.3.1`. The user reports that the floating launcher
controls look and work as intended; scenario-level interaction evidence was not
recorded. There is no automated UI check for the launcher STOP interaction.

The `v1.3.1` GitHub release includes an unsigned Windows x64 installer, built
from source revision `bf81a4ca0017487de63f6f24540416a9e84c81fd` on 2026-12-31
using .NET SDK 11.0.101 and Inno Setup 7.1.1 on Windows 11 Pro 10.0.26300 x64.
The published CLI reports `1.3.1.0`; its `--help` command ran successfully.

- Installer:
  `artifacts/release/1.3.1-release-bf81a4c/installer/DockerinoLamborgino-Setup-1.3.1-win-x64.exe`
- Size: 68,965,245 bytes.
- SHA-256: `C132B88BCB17BE25F46C991D99FE8007CF06E047BF71773B9EE1FC8B1F8E2275`.
- Published asset:
  [DockerinoLamborgino-Setup-1.3.1-win-x64.exe](https://github.com/AlvaroGReg/dockerino-lamborgino/releases/download/v1.3.1/DockerinoLamborgino-Setup-1.3.1-win-x64.exe).

On merged application source revision
`8093ad7cd75191a48d55efbe372f35f9390013f9`, the Release build passed with zero
warnings and errors; 94 Core, 29 Terminal, and one LocalCommandServer test
passed, none failed or skipped. The standalone app sequence and Git panel
selection checks passed. The two Windows verification jobs for PR #1 passed:
[52927920006](https://github.com/AlvaroGReg/dockerino-lamborgino/actions/runs/52927920006)
and
[52927964040](https://github.com/AlvaroGReg/dockerino-lamborgino/actions/runs/52927964040).
The full Windows verification workflow also passed on release source revision
`bf81a4ca0017487de63f6f24540416a9e84c81fd`:
[run 52928935376](https://github.com/AlvaroGReg/dockerino-lamborgino/actions/runs/52928935376).
The installer build completed successfully after making the win-x64 restore
explicit so the build script could collect runtime notices. No install or
upgrade was performed on this development machine.

Clean-machine installation, upgrade, uninstall, dependency/PATH, and
application/CLI interoperability acceptance remain unverified. These gaps are
not implied to have passed by the successful build, automated tests, or
publication. WinGet distribution remains unavailable.

The product contract and acceptance scenarios live in the
[specifications](specs/README.md). This file tracks implementation sequencing,
verified status, and remaining work; it is not a second requirements document.

## Released version: 1.3.0

The source version is `1.3.0`. On 2026-12-23, the user confirmed that automated
and manual testing had been completed for this version. Scenario-level results
and evidence were not provided, so those checks are recorded as user-reported,
not independently reproduced here.

The `v1.3.0` GitHub release includes the unsigned Windows x64 installer. The
installer was built on 2026-12-23 from source revision
`d5febfe94c3711b63d434f6e55fe7cb3a3c96d5e` using .NET SDK 11.0.101 and Inno
Setup 7.1.1 on Windows 10.0.26300 x64. The CLI reported `1.3.0.0` and its help
command ran successfully.

- Installer:
  `artifacts/release/1.3.0-final-20261223/installer/DockerinoLamborgino-Setup-1.3.0-win-x64.exe`
- Size: 68,956,370 bytes.
- SHA-256: `AE66B3F0C5ADFE888D06B3924C9F125DA297DC96E546B458882BD08C2DA06682`.
- Published asset:
  [DockerinoLamborgino-Setup-1.3.0-win-x64.exe](https://github.com/AlvaroGReg/dockerino-lamborgino/releases/download/v1.3.0/DockerinoLamborgino-Setup-1.3.0-win-x64.exe).

User-reported testing does not provide scenario-specific outcomes for terminal
appearance, the observed terminal shutdown race, scrollback runtime behavior,
or clean-machine installer, upgrade, uninstall, dependency, and interoperability
checks. Those evidence limits remain explicit; they do not override the user's
confirmation that the version's automated and manual testing was completed.

## WinGet submission status

The initial WinGet package submission is for application version `1.1.0`, not
the current `1.3.0` release. The community repository PR
[microsoft/winget-pkgs#487967](https://github.com/microsoft/winget-pkgs/pull/487967)
is open and has not been merged, so WinGet installation is not yet available.
On 2026-12-31, a moderator requested that all three manifests use schema
`1.28.0` in both their `$schema` URLs and `ManifestVersion` fields. The three
local manifests under
`manifests/a/AlvaroGReg/DockerinoLamborgino/1.1.0/` reflect that request.
`winget validate` reported the manifest valid but could not validate the
`Microsoft.PowerShell` and `Git.Git` dependencies; dependency installation
behavior remains unverified. These local files have not themselves been
submitted to the PR.

### Recorded verification and evidence limits

After updating source version metadata to `1.3.0`, on 2026-12-23,
`dotnet test DockerinoLamborgino.sln -c Release --no-restore --verbosity quiet`
passed on Windows 10.0.26300 with .NET SDK 11.0.101: 94 Core and 29 Terminal
tests passed, none failed or skipped. Base revision `9751155` with uncommitted
version and documentation changes; command output was not retained as a separate
artifact. On the same source and environment, `dotnet build
DockerinoLamborgino.sln -c Release --no-restore` passed with zero warnings and
errors. The Release CLI's `--version` printed `1.3.0.0`. These checks do not
verify the interactive UI or packaging.

On 2026-12-23, the complete `pwsh -NoProfile -File
scripts/verify-windows.ps1` run passed against base revision `9751155` with the
1.3.0 version and documentation changes uncommitted. Windows 10.0.26300 x64,
.NET SDK 11.0.101, PowerShell 7.7.1, and Git 2.56.1.windows.2. Debug and Release
builds passed with zero warnings/errors; 94 Core, 29 Terminal, and one local
command-server test passed; standalone sequence and Git panel checks passed.
Evidence: `artifacts/verification/20261223-155555-c3559f0518a24a058b56c55f57f4b4eb/`.
This does not cover interactive desktop or clean-machine installer acceptance.

On 2026-12-23, `pwsh -NoProfile -File scripts/verify-windows.ps1` passed
on Windows 10.0.26300 x64 with .NET SDK 11.0.101 and PowerShell 7.7.1:
locked restore, Debug and Release builds, 94 Core, 29 Terminal and one local
command-server test, plus the standalone sequence and Git panel checks. The
base revision was `125e3b7de6ece769d003cfb44858c8bfc3f08197` with uncommitted
appearance and version changes; the revision alone does not identify the tested
source. Transcript, TRX and coverage evidence:
`artifacts/verification/20261223-145840-37c17220257c41e78667c425d97d4e85/`.
This does not cover the separate interactive and clean-machine checks.

#### Historical prerelease installer build

On 2026-12-23, `pwsh -NoProfile -File scripts/build-installer.ps1 -Version
1.3.0-beta.1` successfully published the self-contained Windows x64 app and CLI
and compiled an installer with Inno Setup 7.1.1 on the same environment. The
build used base revision `125e3b7de6ece769d003cfb44858c8bfc3f08197` with
uncommitted source and documentation changes; the embedded revision alone
does not identify the built source.

- Installer: `artifacts/release/1.3.0-beta.1/installer/DockerinoLamborgino-Setup-1.3.0-beta.1-win-x64.exe`
- Size: 68,962,741 bytes; SHA-256:
  `A3A009E425BE5AEA01CF92784856736F9A1CACA4A3789B29464B3CC60A6125FD`.
- The installer is unsigned. Its product version is `1.3.0-beta.1`; the published
  app and CLI product versions include the prerelease plus the base revision.
  The published CLI's `--version` reports the numeric assembly version
  `1.3.0.0`, without the prerelease suffix; its `--help` also ran successfully.
- This is a local build, not a published release. Installation, upgrade,
  uninstall and clean-machine acceptance were not run.
- This installer predates the subsequent **System** and **Themes** options-tab
  and font-preview changes and therefore does not contain them; a new installer
  build is needed to distribute those changes.

After the options-tab change, on 2026-12-23 in the same Windows environment and
base revision with uncommitted changes, the interactive
`dotnet run --project tests/TerminalAppearanceFeasibility/TerminalAppearanceFeasibility.csproj -c Release`
check passed, including tab separation and retention of unsaved edits when
switching tabs. `dotnet test DockerinoLamborgino.sln -c Release --no-restore
--verbosity quiet` also passed (94 Core and 29 Terminal tests). Evidence is
the command output; no interactive screenshot or report was retained.

On 2026-12-23, Windows 10.0.26300 x64 with .NET SDK 11.0.101, base revision
`435e00add65dca93e74c85a6daefe31b171976c7` plus uncommitted font-preview
changes, the interactive `dotnet run --project
tests/TerminalAppearanceFeasibility/TerminalAppearanceFeasibility.csproj -c
Release` check passed, including the preview template for two installed fonts
and selection retention. An earlier run of the same check passed the preview
assertions but failed an ANSI red screen-pixel assertion; a subsequent run
passed it. The cause was not established. The solution's `dotnet test
DockerinoLamborgino.sln -c Release --no-restore --verbosity quiet` also passed
(94 Core and 29 Terminal tests). Evidence is command output; no screenshots or
test reports were retained.

## Post-1.2.0 change: terminal scrollback

The embedded Windows Terminal core uses its default 9,001-line visual scrollback
history above the visible screen (`RUN-036`). The application does not override
this setting; the EasyWindowsTerminalControl wrapper exposes no scrollback-size
option. CLI session output remains untruncated. Runtime verification that the
rendered scrollback enforces this limit and that CLI output remains complete is
still open.

On 2026-12-23, `dotnet test DockerinoLamborgino.sln -c Release --no-restore
--verbosity quiet` passed on Windows 10.0.26300 with .NET SDK 11.0.101: 94 Core
and 15 Terminal tests passed, with none failed or skipped. This verifies the
solution build and automated tests, not the interactive visual scrollback limit.

## Terminal appearance configuration

**Status: implemented; the user reports whole-application manual testing and
accepts it for 1.3.0 closure. Detailed per-scenario runtime evidence is not
recorded.**
Normative behavior is defined in
[RUN-037](specs/launches-and-sessions.md#terminal-and-session-behavior) and
[UI-023](specs/desktop-experience.md#application-options-and-cli-activation).
Appearance settings do not change shell behavior, command output, or the CLI's
retained session output.

On 2026-12-23, an interactive feasibility experiment on Windows, at base
revision `125e3b7de6ece769d003cfb44858c8bfc3f08197` with uncommitted test
changes, observed the pinned control rendering ANSI red, bright blue,
256-color red and 24-bit backgrounds after `SetTheme`, and reducing its grid
from 85×24 to 42×12 when the font size changed from 12 to 24. In that run,
`SetTheme` alone did not produce the requested default background or a
measurable requested foreground. Sending OSC 10/11 made the requested
background visible while ANSI red remained unchanged; foreground measurement
remained inconclusive in that initial experiment. A later run using the
production adapter observed the requested background after `SGR 0` and a full
reset, ANSI red after reset, and ClearType pixels compatible with the requested
foreground; this is not an exact foreground-color measurement. The experiment is
[`TerminalAppearanceFeasibility`](tests/README.md#terminal-appearance-feasibility-experiment).
These observations are not full feature acceptance or a guarantee across DPI,
fonts, resets, or terminal applications.

On the same Windows environment and base revision with uncommitted changes,
`dotnet run --project tests/TerminalAppearanceFeasibility/TerminalAppearanceFeasibility.csproj -c Release`
passed after showing an initially collapsed production terminal: all 16 ANSI
backgrounds, selected 256-color and RGB backgrounds, default background and
reset, approximate foreground evidence, font-size grid change, a Consolas vs.
Courier New pixel comparison, and preset/edit UI checks. Evidence is the
command output; no screenshot or test report was retained.
An earlier failed experiment closed its host window immediately after stopping
the session and the process exited with a native access violation while
`TermPTY.Start` was sending output. The experiment now keeps the window alive
briefly after stopping; this is not proof that the underlying shutdown race is
fixed. Reproduction and lifecycle investigation remain open.

The initial implementation uses Consolas at 14 pt, `#CCCCCC` on `#0C0C0C`
for **Predeterminado**; the same colors at 18 pt for **Texto grande**;
14 pt `#FFFFFF` on `#000000` for **Alto contraste**; and 14 pt `#D9E8E6`
on `#101A1D` for **Oscuro suave**. Predeterminado leaves the original
control theme untouched. Detailed visual and high-DPI verification evidence was
not recorded.

### Scope

- Provide **Predeterminado**, **Texto grande**, **Alto contraste**, and
  **Oscuro suave**. **Predeterminado** represents the pre-feature terminal
  appearance; **Oscuro suave** is the initial-installation and invalid-settings
  fallback.
- Allow users to customize font size (10–28, step 1), installed font family,
  foreground, and background through editable `#RRGGBB` fields or color pickers
  opened from clickable swatches. Preserve ANSI colors and do not reject colors
  based on contrast.
- Persist application-wide settings for the current Windows user. Save applies
  settings to subsequently opened standalone and configured-launch sessions;
  open sessions remain unchanged. Cancel discards unsaved edits.
- Invalid appearance data and a saved font that is no longer installed use the
  corresponding **Oscuro suave** default and surface a warning without
  preventing terminal startup or discarding other valid application options.

### Verification evidence and known gaps

On 2026-12-23, Windows 10.0.26300, .NET SDK 11.0.101, base revision
`125e3b7de6ece769d003cfb44858c8bfc3f08197` with uncommitted changes,
`dotnet test DockerinoLamborgino.sln -c Release --no-restore --verbosity quiet`
passed: 94 Core and 29 Terminal tests. This includes fourteen appearance storage
cases, not full WPF or session acceptance.

Detailed evidence is not recorded for every preset and session type, Save/Cancel
and persisted settings through the UI, missing-font warnings, exact foreground
rendering, Unicode, ANSI styles, window resizing, and per-monitor DPI. The
shutdown observation above also remains without a recorded root-cause result.
These limitations remain documented after user-reported version closure.

## Status vocabulary

- **Implemented:** the behavior is present in the code.
- **Verified:** the stated checks have been performed and evidence is recorded.
- **Accepted:** the user has explicitly accepted the result.
- **Open:** work or evidence remains; do not treat the requirement as complete.

Implementation status is not the same as verification or user acceptance.
Update this file only when supported by code, test results, or recorded user
feedback.

## Completed release: version 1.2.0

On 2026-12-17, the user confirmed that version 1.2.0 testing was completed and
closed the release. This is a user-reported completion, not a newly reproduced
verification run. The confirmation did not include a final tested revision,
individual scenarios, environment/tool versions, or evidence locations; the
repository therefore does not claim independent verification of those details.
The last detailed verification record available below is the 2026-12-16 beta.2
snapshot and must not be mistaken for the final release test run.

At that release, the source version metadata was `1.2.0`. WinGet distribution
remains future work. This release closure does not claim that every separately specified
performance or packaging criterion has a detailed, auditable evidence record.

### Automated verification run on 2026-12-17

`pwsh -NoProfile -File scripts/verify-windows.ps1` passed at baseline revision
`740a7c2420d207e1d4ce8c091666283bf2b164f5`, with the 1.2.0 version metadata
and documentation updates uncommitted. Environment: Windows 10.0.26300 x64,
PowerShell 7.7.1, .NET SDK 11.0.101, and Git 2.56.1.windows.2.

- Locked restore and Debug/Release solution builds passed with zero warnings
  and errors.
- 94 Core, 15 Terminal, and 1 local command-server xUnit tests passed; none
  failed or were skipped.
- Standalone app sequence and Git panel selection checks passed.
- Evidence: `artifacts/verification/20261217-132413-fe7a85788bab4653949dbc3939bcb7fc/`.

This run independently verifies the automated checks listed above; it does not
record interactive desktop or installer acceptance scenarios. The user's
release-completion confirmation remains the record for those tests.

### Version 1.2.0 installer build

On 2026-12-17, after commit `001875da4bd7d82fba6eae79def17a7d601859c0` was
pushed, `pwsh -NoProfile -File scripts/build-installer.ps1 -Version 1.2.0`
completed successfully on Windows 10.0.26300 x64 with .NET SDK 11.0.101 and
Inno Setup 7.1.1. The published CLI reported assembly version `1.2.0.0`.

- Installer:
  `artifacts/release/1.2.0/installer/DockerinoLamborgino-Setup-1.2.0-win-x64.exe`
- Size: 68,960,869 bytes.
- SHA-256: `565C741FA9082308FA54C4F8FE0AD0E235B4E7C39D0621A49955AACA6E31A39B`.

The installer is unsigned. It was published as the stable GitHub release
[v1.2.0](https://github.com/AlvaroGReg/dockerino-lamborgino/releases/tag/v1.2.0)
on 2026-12-17. The uploaded
[installer asset](https://github.com/AlvaroGReg/dockerino-lamborgino/releases/download/v1.2.0/DockerinoLamborgino-Setup-1.2.0-win-x64.exe)
was downloaded from GitHub and its SHA-256 matched the local build:
`565C741FA9082308FA54C4F8FE0AD0E235B4E7C39D0621A49955AACA6E31A39B`.
This verifies the published file's integrity, not installation, upgrade, or
uninstall behavior.

Testing for previous versions was also confirmed complete by the user; their
results are historical and are not active release gates.

The beta implementation included excluding the floating launcher from Alt+Tab,
project-configuration edit protection/navigation, and single-level project
folders (`UI-019`).

### Detailed verification record before release closure

On 2026-12-16, `pwsh -NoProfile -File scripts/verify-windows.ps1` passed against
the then-current beta branch commit, with the documentation working tree dirty
only for `README.md` at the time of the run. Environment: Windows 10.0.26300 x64,
PowerShell 7.7.1, .NET SDK 11.0.101, Git 2.56.1. Results:

- Debug and Release solution builds completed with zero warnings and errors.
- 94 Core, 15 Terminal, and 1 local command server xUnit tests passed; none
  failed or were skipped.
- The standalone app sequence and Git panel selection checks passed.
- `dotnet run --project tests/LauncherWindowStyleChecks/LauncherWindowStyleChecks.csproj -c Release`
  passed against the current commit. This checks the native window style
  without opening a visible window; it does not verify interactive Alt+Tab or
  launcher activation.
- Evidence: `artifacts/verification/20261216-142019-e71fbd863621412a85a1956842d69fe7/`.

This recorded run did not include interactive desktop acceptance, installer
installation/upgrade/uninstall, clean-machine dependency checks, or an end-to-end
performance acceptance. The user's subsequent confirmation above records that
the release tests were completed, but supplies no run-specific results to amend
this historical record.

### Checklist status at the 2026-12-16 snapshot (historical)

- Verify interactively that Alt+Tab excludes the launcher while the dashboard
  remains selectable and launcher activation still opens it. The native-style
  regression command passed on the current revision as recorded above.
- Run and record `tests/UiSmoke/ProjectFoldersUiSmoke.ps1` on an interactive
  desktop. It covers create/rename, moving a project into a closed folder,
  collapse-state persistence, deletion, and project retention. Separately verify
  ordering, multi-folder movement, drag/drop edge cases, and folder status
  indicators; the script does not cover those scenarios.
- Re-run `tests/UiSmoke/ProjectConfigurationPersistenceUiSmoke.ps1` for the
  current edit-protection and configuration-navigation changes.
- Re-run relevant UI and regression checks after any 1.2.0 correction; record
  the tested commit, environment, exact command/scenario, result, and evidence.
- Keep assembly/package version metadata aligned with the active beta release;
  the 1.2.0-beta.2 correction and observed CLI assembly version are recorded
  below.
- Keep installation, upgrade, uninstall, dependency/PATH, and clean-machine
  checks separate from build/automated test results. Consult
  [quality and delivery](specs/quality-and-delivery.md) for the applicable
  acceptance scenarios.

### Beta.2 build correction

On 2026-12-16, `dotnet build DockerinoLamborgino.sln -c Debug` succeeded with
zero warnings and errors on Windows 10.0.26300 x64 with .NET SDK 11.0.101.
`dotnet run --project .\src\DockerinoLamborgino.App.csproj` failed because that
file does not exist: the WPF project file is
`src\DockerinoLamborgino.App\DockerinoLamborgino.App.csproj`. This was a
project-path invocation error, not a solution compilation failure. The README
now distinguishes the valid command from the invalid shortened path.

`Directory.Build.props` declared version `1.1.0`, inconsistent with the active
1.2.0 beta release. It now declares `1.2.0-beta.2`. On Windows 10.0.26300 x64
with PowerShell 7.7.1, .NET SDK 11.0.101 and Inno Setup 7.1.1, the repeatable
verification command passed at source revision `aaa50bb60b1f0c2d00d70013020767669edf45ab`
with these uncommitted changes included:

- Debug and Release builds completed with zero warnings/errors; 94 Core, 15
  Terminal and 1 local command-server tests passed, with no failures or skips.
- Standalone app sequence and Git panel selection checks passed.
- The corrected `dotnet run --project
  .\src\DockerinoLamborgino.App\DockerinoLamborgino.App.csproj` started the app.
  The self-contained packaged app also started with isolated project storage.
- The published CLI's `--version` output is `1.2.0.0` (assembly version; the
  CLI reports `Assembly.GetName().Version`, which does not include prerelease
  labels).
- `pwsh -NoProfile -File scripts/build-installer.ps1 -Version 1.2.0-beta.2
  -OutputRoot artifacts/release/1.2.0-beta.2-rebuilt-20261216 -Compiler
  "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe"` succeeded. The unsigned
  installer is
  `artifacts/release/1.2.0-beta.2-rebuilt-20261216/installer/DockerinoLamborgino-Setup-1.2.0-beta.2-win-x64.exe`
  (68,970,061 bytes), SHA-256
  `D6A03F0B8E1397C0D40EB637A384A14FE4A5F71C9CF1C525E0021807E2ECC75C`.

Verification evidence is under
`artifacts/verification/20261216-143758-9cf2b35b7b804b338a116c60c14ebf6d/`.
The pre-existing `artifacts/release/1.2.0-beta.2` directory was preserved.
At this 2026-12-16 snapshot, the installer had been built but not installed and
installation/upgrade/uninstall, dependency/PATH, and clean-machine acceptance
had not been recorded. This is historical status; the user's 2026-12-17 release
closure confirmation is recorded above, without detailed scenario evidence.

Historical verification for earlier versions is retained below for traceability.

<a id="version-110-consolidation"></a>
## Historical phase: version 1.1.0 consolidation

**Scope agreed on 2026-11-24:** reliability, measured performance, repeatable
verification, and delivery hardening of the existing application. This records
the historical milestone scope; it is not the active 1.2.0 plan.

**Scope update:** include the requested standalone-terminal working-directory
default and application option (`RUN-035`) as a targeted 1.1.0 addition. New
standalone terminals should default to `C:\`; users can select another directory
in **Application options** if that root is unavailable or unsuitable. This
setting does not affect configured launch processes.

Keep WPF/.NET, the shared Core, explicit configuration, conservative Git
operations, and per-session Job Objects. Make targeted extractions where
ownership or testability requires them; a rewrite, wholesale MVVM migration,
database migration, user features beyond `RUN-035`, and a new distribution
channel are not milestone goals. WinGet remains planned under `REL-026`, but is
deferred from 1.1.0; this does not waive installer safety or dependency checks.

### Historical review findings at `26a05dd`

These findings came from code inspection at the stated baseline. Subsequent
implementation and verification are recorded in the historical evidence below;
the Git selection race was not reproduced interactively at the baseline.

| ID / priority | Finding and implementation evidence | Required regression / acceptance |
|---|---|---|
| V110-01 / P1 | Loading validates every resource in `ProjectConfigurationService.Validate`; `MainWindow.RefreshProjects` hides projects with any issue and `StartLaunch` rejects them. A missing external repository or another action's directory blocks an otherwise valid launch. | Keep structurally valid projects visible with resource diagnostics. Verify a valid selected action remains usable when an unrelated resource is absent; reject missing resources needed by the selected operation. See `CFG-025`, `GIT-002`, `RUN-007`. |
| V110-02 / P2 | `GitRepositoriesPanel.SetProject` skips a new refresh while busy, and `RefreshRepositoriesAsync` publishes results without checking the current selection. A delayed response for A can populate B's panel. | Use controlled delayed responses to switch A to B and clear selection while a query is pending. Only the current selection may receive results or errors; its refresh must not be lost. See `GIT-034`. |
| V110-03 / P2 | Closing a tab removes presentation entries in `MainWindow.CloseSessionTab_Click`, while `session.output` still locates output through those entries in `MainWindow.Launches.cs`. Independent sessions can throw; configured sessions can return empty output or reject a previously valid offset. | For both session types, retain CLI inspection/output after tab close and let an existing follower finish consistently. Separate retained history from visible tabs. See `RUN-014`, `RUN-015`, `RUN-022`. |
| V110-04 / P2 | `TerminalSessionView.Output` copies the whole accumulated buffer; `session.output` calls it on the dispatcher before applying the offset. `LocalCommands` polls every 250 ms for `follow`. | Read only the requested suffix without dispatcher-bound history access. Benchmark large histories, no-new-output polling, and multiple followers. Preserve existing output/offset semantics; no silent truncation. See `REL-035`. |

### Historical implementation sequence

| Order | Workstream | Exit criteria |
|---|---|---|
| 1 | Resource isolation and Git selection correctness | V110-01 and V110-02 fixed with deterministic regressions; configuration/save validation remains explicit and UI/CLI behavior agrees. |
| 2 | Session history ownership and incremental output | V110-03 and V110-04 fixed; closed-tab output and followers verified; record before/after allocations and latency under the same workloads. |
| 3 | Lifecycle and prerequisite hardening | Verify reset acceptance/outcomes, failed response delivery, stop/tab-close races, integrated descendant containment, creation failures, and shutdown. Missing selected-action prerequisites produce actionable errors without implicit installation. |
| 4 | Repeatable verification | Add a documented verification entry point and Windows CI for noninteractive build, xUnit, sequence checks, and coverage. Keep interactive checks a separate explicit release gate. Map scenarios to requirement IDs. |
| 5 | Delivery and documentation closure | Verify the existing installer and publish variants, finalize notices, reconcile implementation status, and complete the release acceptance ledger below. No WinGet submission is required for this milestone. |

Do not use a single global coverage percentage as the release criterion.
Prioritize failure paths and component boundaries; preserve the existing Core
coverage while extending CLI, terminal, and application integration coverage.
Choose and record performance workloads and budgets before accepting the
optimization, rather than claiming improvement from code changes alone.

<a id="historical-review-verification-baseline"></a>
### Historical review verification baseline

On 2026-11-24 at `26a05dd`, in the local Windows development environment:

- `dotnet build DockerinoLamborgino.sln --no-restore -c Release` succeeded with
  zero warnings and errors.
- `dotnet test DockerinoLamborgino.sln --no-restore -c Release` passed 69 Core
  and 1 Terminal tests, with no failures or skips.
- `dotnet run --project tests/DockerinoLamborgino.App.SequenceChecks/DockerinoLamborgino.App.SequenceChecks.csproj --no-restore -c Release`
  passed.
- A second xUnit run with `--collect "Code Coverage;Format=Cobertura"` also
  passed. The local report is under `artifacts/audit-coverage/` (not a
  versioned or durable CI artifact).

| Measured assembly | Line coverage | Branch coverage |
|---|---|---|
| Core | 87.6% | 81.8% |
| CLI | 64.6% | 55.3% |
| Terminal | 70.4% | 47.1% |
| App/WPF | Not included | Not included |

These are assembly-level results from xUnit only, not whole-product coverage.
The collector also includes test assemblies; their coverage must not inflate a
product total. Sequence, UI, and installer checks are outside this measurement.
No new interactive UI, installation, upgrade, clean-machine, or performance
acceptance was performed during this review. Earlier evidence below remains
historical and is not superseded by the newer test count.

### Historical release evidence

The following records are snapshots from earlier revisions/releases. Their
open-gate labels describe the state at the recorded date and are not current
1.2.0 status. The user has since confirmed that testing of previous versions is
complete.

On 2026-12-16, against base `7199cd1` with uncommitted changes, the
`LauncherWindowStyleChecks` regression verified the native extended style for
`UI-001`; it failed before the change and passed afterward. Interactive Alt+Tab,
dashboard selection, and launcher click acceptance remain open. On Windows
10.0.26300 x64 with .NET SDK 11.0.101 and PowerShell 7.7.1,
`scripts/verify-windows.ps1` passed Debug/Release builds, 90 Core, 15 Terminal,
and 1 server tests, plus sequence and Git selection checks. Evidence is under
`artifacts/verification/20261216-113629-696eafd5a2494308b9c3e300e9190131/`.
Inno Setup 7.1.1 built an unsigned `1.2.0-beta` installer under
`artifacts/release/1.2.0-beta-alt-tab-fix/`; installation and upgrade were not
tested. This does not close the existing packaging or desktop acceptance gates.

Each gate remains open until its evidence records the tested revision,
environment/tool versions, exact command or scenario, outcome, and artifact
location. Record any unresolved gap and explicit release disposition; a
passing unit suite does not close an integrated or manual gate.

Local verification on 2026-11-24 used Windows 10.0.26300 x64 and .NET SDK
10.0.404 against base `26a05dd` with uncommitted changes.
`pwsh -NoProfile -File scripts/verify-windows.ps1` passed: 75 Core, 10 Terminal,
and 1 local command server tests, plus command-sequence and Git selection
checks. The run's transcript, TRX and coverage files are under
`artifacts/verification/20261124-124017-5580f745722347e8b318f4eda08e1cd7/`.
A second run of the same command passed with the same counts and checks;
its evidence is at
`artifacts/verification/20261124-124341-363187a5ab9b4c70a406d2200ec24f18/`.
Both runs used an uncommitted working tree and predate the final terminal
reader correction. On 2026-11-24, `tests/UiSmoke/WindowAndTerminalSessionsUiSmoke.ps1`
subsequently passed on this Windows desktop after correcting a closed-tab output
completion hang. It checked inspection, output, offsets and followers for both
configured and independent sessions; it does not establish visual color
acceptance or OS-level descendant containment.
After the reader correction, `pwsh -NoProfile -File
tests/UiSmoke/ResetIntegration.ps1` also passed real contextual and external
reset, acceptance IDs, inspection, replay, stale-ID rejection, and an
independent session. It does not prove every reset race.

After the reader correction, the same verification command passed again with
76 Core, 14 Terminal and 1 local command server tests, plus both standalone
checks. Evidence:
`artifacts/verification/20261124-125214-0b52bc8ac72843c79d5cd8eb39387c05/`.
The tested base is `26a05dd` with uncommitted changes.
Subsequently, loopback HTTP 401 tests passed for noninteractive Git fetch and
pull; they do not establish SSH or credential-helper behavior.
`dotnet test tests/DockerinoLamborgino.Terminal.Tests/DockerinoLamborgino.Terminal.Tests.csproj --no-restore --verbosity quiet`
then passed 15 tests, including real ConPTY sessions with child and grandchild
processes: stopping one tree left the other running, and disposing the second
owner stopped its tree. `tests/UiSmoke/IsolatedApplicationShutdownSmoke.ps1`
also passed on the local desktop: confirmed launcher Exit closed an isolated
application and its three-process tree while an independent sentinel survived.
It does not verify all shutdown races or failure injection. The test moves the
cursor and interacts with the desktop; run it only when that is acceptable.
After the version, startup-command, Git and containment test additions,
`scripts/verify-windows.ps1` passed again: 86 Core, 15 Terminal and 1 server
tests, plus both standalone checks. Evidence:
`artifacts/verification/20261124-131727-73dd68ed4902421c8b705168cfa31ed9/`.

On the same environment, `scripts/build-installer.ps1 -Version 1.1.0
-OutputRoot <temporary-directory>` published the self-contained app and CLI and
compiled the real installer with Inno Setup 7.1.1. The compiler listed the
application, CLI, project notices and restored runtime-pack license files as
inputs. Output:
`%TEMP%\opencode\dockerino-110-installer-verify-14b59b3202b945d9a2d835e52a5d1843`.
The published CLI's `--version` printed `1.1.0.0`. This verifies building and
CLI startup, not installing, upgrading, extraction, or license completeness.
After the terminal reader correction, the installer build also succeeded at
`%TEMP%\opencode\dockerino-110-final-0c524f2167104e81be75dc32beca418e`;
the single-file app publish emitted the `IL3000` warning described below.

The framework-dependent single-file `dotnet publish` command from `README.md`
also succeeded, to
`%TEMP%\opencode\dockerino-110-framework-verify-475618dbce3247c687c65ce6bb235bfe`.
It emitted `IL3000` for the `Assembly.Location` fallback. That fallback has
since been isolated to the dotnet-hosted case with a targeted suppression;
both single-file publish variants subsequently succeeded with `IL3000`
treated as an error, and command construction has isolated tests. Execution
and actual sign-in startup of those newer builds have not been verified.

| Gate | Evidence at historical snapshot | Status at snapshot |
|---|---|---|
| Functional regressions (`CFG-025`, `GIT-002`, `GIT-034`, `RUN-014`, `RUN-022`) | Operation-scoped resource validation and selection-consistent Git refresh have deterministic checks. The closed-tab desktop smoke passed for both session types and followers; broader integrated launch acceptance remains open. | Open |
| Output performance (`REL-035`) | [Output benchmark](tests/SessionOutputBenchmark/RESULTS.md) records provisional budgets and comparable measurements. [Idle terminal benchmark](tests/DrainingTerminalIdleBenchmark/README.md) measures 60 ConPTY sessions, but does not isolate reader cost, child CPU, UI or end-to-end performance. | Open |
| Lifecycle and prerequisites (`RUN-007`, `RUN-013`, `RUN-019`, `RUN-030`, `RUN-031`) | Selected-action directory checks and missing PowerShell diagnostics are implemented. New Core reset race and disconnected pipe handler tests do not close integrated races, descendants, shutdown, or missing-tool UI checks. | Open |
| Repeatable verification (`REL-030`, `REL-034`) | On 2026-12-02, [Windows CI run 46833213616](https://github.com/AlvaroGReg/dockerino-lamborgino/actions/runs/46833213616) passed for `8ccc4bed932c71151c3d8184ea302ad11e8a52b5` on `windows-2022` using .NET SDK 11.0.100: 90 Core, 15 Terminal and 1 server tests, plus both standalone checks. Evidence artifact `windows-verification-46833213616-1` expires 2027-01-01. The same command, `pwsh -NoProfile -File scripts/verify-windows.ps1`, passed locally on a clean tree at that revision with Windows 10.0.26300 x64, PowerShell 7.7.0 and .NET SDK 10.0.404; transcript, TRX and coverage: `artifacts/verification/20261202-083824-5390dbdce37a4a75898ea4151f2efa16/`. Interactive and packaging checks remain separate gates. | Verified |
| Desktop acceptance (`UI-*`, `RUN-017`, `RUN-018`) | Dashboard title-bar double-click maximize/restore and state-reflecting control are implemented (`UI-009`); interactive title-bar gesture and visual acceptance remain unverified. Existing smoke scripts and historical reports do not close the outstanding multi-monitor and sign-in checks below. | Open |
| Standalone terminal directory (`RUN-035`) | Default `C:\`, persisted per-user application option, and unavailable-directory diagnostics are implemented; store behavior has automated coverage. On 2026-11-25, `scripts/verify-windows.ps1` passed (90 Core, 15 Terminal, 1 command-server test, sequence checks, Debug/Release builds); evidence: `artifacts/verification/20261125-124001-3377366a90264168adfd50974930d21e/`. Interactive UI acceptance and end-to-end persistence verification remain open. | Open |
| Packaging (`REL-022`, `REL-025`, `REL-027`) | Installer close guidance now explains the detached-Docker boundary. Clean Windows x64, dependencies, PATH, both publish variants, safe interactive/unattended upgrades, uninstall, and persistence remain to verify. | Open |
| Dependency notices (`REL-003`) | The user reported the dependency/license review and notice bundle review completed in depth. See [third-party notices](THIRD-PARTY-NOTICES.md). | Completed, user-reported |
| Documentation and acceptance (`REL-031`, `REL-032`) | The user reported the documentation and status reconciliation completed. Explicit acceptance of the overall release remains dependent on the other open gates. | Reconciliation completed, user-reported |

### Historical baseline status before consolidation

| Area | Implementation | Verification / acceptance | Specification |
|---|---|---|---|
| Terminal integration | Implemented | Phase 1 manual acceptance reported complete on 2026-11-19: prompt, physical keyboard input, resize, and marker file. | [Launches and sessions](specs/launches-and-sessions.md) |
| WPF skeleton and shared backend | Implemented | Skeleton accepted; subsequent UX requirements are defined in the desktop specification. | [Desktop experience](specs/desktop-experience.md) |
| Project registration/configuration | Implemented | Automated verification and user acceptance reported. | [Product/configuration](specs/product-and-configuration.md) |
| Git associations and operations | Implemented, including resource isolation and selection-refresh corrections | Deterministic regressions added; user acceptance and some edge-case verification are outstanding. | [Git](specs/git-repositories.md) |
| Configurable launches and CLI session control | Incremental retained output implemented | Closed-tab output and followers passed the desktop smoke; broader visual/manual acceptance remains open. | [Launches and sessions](specs/launches-and-sessions.md) |
| Dashboard/navigation revisions | Latest requested revision implemented, including terminal-status color indicators and dashboard title-bar controls (`UI-009`) | The terminal lifecycle smoke passed on 2026-11-24; title-bar double-click and state feedback have not had interactive acceptance. Color rendering still needs visual acceptance, and explicit design acceptance was not separately stated. | [Desktop experience](specs/desktop-experience.md) |
| Delivery hardening | Partial | Release checklist and environment-specific checks remain. | [Quality and delivery](specs/quality-and-delivery.md) |

### Previous-release verification status

Testing for previous versions is complete, as confirmed by the user. Historical
per-run logs above are retained as evidence of what was tested at the time, not
as a current list of open work. Version 1.2.0 closure is recorded in the
[completed release](#completed-release-version-120) section. WinGet distribution
remains planned and was not part of this release.

## Change workflow

For any product behavior change:

1. Identify the affected requirement IDs and update the relevant spec before
   implementation.
2. Implement against those requirements and update automated/manual acceptance
   checks.
3. Verify the change; record actual results and remaining gaps here.
4. Update `decisions.md` only when the rationale, selected approach, or
   meaningful alternatives change.
5. Keep `README.md` and code-level READMEs consistent with user-facing and
   implementation-level behavior.

## Historical phase mapping

The earlier phase plan is summarized in the baseline table above. Detailed
requirements formerly duplicated in phase descriptions and MVP checklists now
live in the specs; keep phase/status notes here concise and evidence-based.
