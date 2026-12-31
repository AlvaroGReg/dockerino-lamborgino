# Desktop experience specification

**Baseline:** latest requested dashboard/navigation revision, project/action
ordering, quick-launch, application startup option, dashboard-column collapse
controls, and project-status presentation are implemented. Terminal appearance
options are planned, not implemented. Some visual/manual acceptance evidence is
still outstanding.

## 1. Window roles and navigation

- **UI-001 — Floating launcher (Implemented).** Show a compact semicircular
  launcher attached to a screen edge and above other windows. It is a persistent
  way to return to the dashboard and offers application exit. The launcher
  must not appear in Alt+Tab; the dashboard remains independently selectable.
- **UI-002 — Launcher placement (Implemented; acceptance to verify).** The
  launcher can be dragged along and between monitor edges, remembers its
  location across app sessions, and avoids the taskbar by using the usable
  display work area. The default is top-center of the primary display.
- **UI-003 — Click versus drag (Implemented).** Distinguish a click that opens
  or activates the dashboard from a drag that moves the launcher, using standard
  pointer behavior.
- **UI-004 — Dashboard window (Implemented).** The dashboard is a normal
  application window: it may be covered, minimized, or hidden when another app
  takes focus. Closing/hiding the dashboard does not exit the app or stop
  sessions.
- **UI-005 — Dashboard layout (Implemented).** The dashboard provides a
  project-list column and selected-project tools column. The saved-project list
  is available from the initial view. The terminal panel appears after a launch
  or opening a new terminal; it is not shown as an empty terminal beforehand.
- **UI-006 — Terminal tabs (Implemented).** Sessions appear in closable tabs.
  Closing a tab stops that session. A final add-tab control opens a new
  terminal. Switching dashboard views or hiding the dashboard does not destroy
  active sessions.
- **UI-007 — Exit confirmation (Implemented).** Application exit is offered
  from the floating launcher, not the dashboard close button. Warn and request
  confirmation before terminating active terminal sessions.
- **UI-008 — No touch contract (Implemented).** Touch-specific interactions
  are out of scope.
- **UI-009 — Dashboard window controls (Implemented).** Dragging an unused
  portion of the dashboard title bar moves the window. Double-clicking it
  toggles between maximized and normal size. The minimize and maximize/restore
  controls perform their named actions, and the latter reflects the current
  window state. The dashboard hide control continues to hide the dashboard
  without exiting the application.
- **UI-024 — Floating launcher controls (Implemented; user-reported accepted; detailed scenario evidence not recorded).**
  Remove the decorative application icon from the floating launcher. On pointer
  hover, show the exit control and a hand cursor; when at least one terminal is
  starting or running, also show a STOP control. Draw both controls as
  same-sized white vector icons, with STOP on the left and exit on the right.
  Give either icon a subtle white glow on hover. Activating STOP asks for
  confirmation before closing the currently starting or running terminal
  sessions. Cancelling leaves those sessions unchanged. Completed and failed
  sessions are not targeted.

## 2. Dashboard presentation

- **UI-010 — Project rows (Implemented).** Project-list rows show the project
  name and reorder handle, not the project directory path.
- **UI-011 — Persistent order (Implemented).** Users can drag projects to
  reorder them. Persist ordering independently of project configuration and
  restore it after restart.
- **UI-012 — Per-project action order (Implemented).** Users can reorder
  actions independently for each project. Ordering changes presentation only;
  it does not change configuration or execution.
- **UI-013 — Quick launch (Implemented).** An action marked `isQuickLaunch`
  shows a play shortcut in the project row. It invokes the same saved action;
  no command or execution behavior is changed.
- **UI-014 — Action meaning (Implemented).** Display action names, color values,
  and configured descriptions. Names and descriptions must convey meaning;
  colors have no fixed semantic meaning.
- **UI-015 — Project status summary (Implemented).** A project row shows the most
  severe current terminal status or unacknowledged configured-command failure
  among sessions launched by that project:
  error takes precedence over loading. Sessions opened with **New terminal**
  have no project association and are excluded. Clear the project indicator
  when none of its sessions is loading, failed, or has an unacknowledged
  configured-command failure. Loading is amber and error
  is red; the indicator has an accessible tooltip.
- **UI-016 — Floating launcher status summary (Implemented).** The floating launcher
  shows the most severe current terminal status or unacknowledged configured-command
  failure across all sessions: error takes precedence over loading. Clear the
  indicator when no session is loading, failed, or has an unacknowledged
  configured-command failure. Loading is amber and error is red; the launcher exposes
  the state through its tooltip and accessible name.
- **UI-017 — Project running-session summary (Implemented).** In addition to its
  existing error/loading status, a project row shows a green indicator when at
  least one associated terminal is running and none has a higher-priority error
  or loading status. Error takes precedence over loading, which takes precedence
  over running. New-terminal sessions without a project association are excluded.
  Place the status indicator before the project name so the name can be
  ellipsized when the row cannot fit the name, indicator, and row actions on one
  line. Provide an accessible tooltip for the state.
- **UI-018 — Collapsible dashboard columns (Implemented; acceptance to verify).**
  Provide compact icon controls for both the project-list and project-tools
  columns. Collapsing project tools hides that column and leaves a restore
  control in the project-list header. Collapsing the project list hides its
  contents but leaves a narrow rail with a visible restore control.
- **UI-019 — Project folders (Implemented; interactive acceptance open).** Allow projects to be grouped in
  expandable and collapsible folders in the project-list column. Folders have
  one level only: they cannot contain other folders. A folder can contain
  multiple projects; a project belongs to at most one folder or remains at the
  top level.
  - Users can create and rename folders, drag projects into and between folders
    or back to the top level, and reorder projects within folders. Top-level
    folders and ungrouped projects can be mixed and reordered freely.
  - Deleting a folder preserves its projects and returns them to the top level.
    Dragging over a closed folder or dropping a project into it must not open it;
    placing a project at a specific position inside requires opening it first.
  - Persist folder names, membership, ordering and expanded/collapsed state
    across restarts as local presentation settings independent of project
    configuration. These are visual groups: they do not create filesystem
    directories or move project files.
  - Show at most one status indicator per folder, whether expanded or
    collapsed, summarizing the most severe current status of its projects:
    error takes precedence over loading, which takes precedence over running.
    Show no indicator when none of the contained projects has one. Apply the
    project status semantics in `UI-015` and `UI-017`.

## 3. Application options and CLI activation

- **UI-020 — Windows sign-in startup (Implemented).** Provide an
  application-level option accessible from the bottom of the dashboard's
  project-list column, under the **System** tab in **Application options**.
  The new-terminal working directory is also on this tab. When enabled,
  start the application for the current Windows user's sign-in only. Do not
  select a project or launch actions/processes automatically.
- **UI-021 — Setting scope (Implemented).** The startup option is independent
  of project configuration and applies to the current Windows user.
- **UI-022 — Dashboard activation by CLI (Implemented).** Provide a CLI
  equivalent to opening/activating the dashboard. Floating launcher placement
  and application exit do not require CLI operations.
- **UI-023 — Terminal appearance options (Implemented; user reports manual whole-app testing and accepts for 1.3.0 closure; per-scenario evidence not recorded).** Provide terminal
  appearance controls in **Application options** and persist them for the
  current Windows user. Place these controls on a separate **Themes** tab.
  Offer the **Predeterminado**, **Texto grande**, **Alto
  contraste**, and **Oscuro suave** presets, with **Oscuro suave** selected for
  a first installation and used to recover invalid appearance settings.
  **Predeterminado** represents the pre-feature terminal appearance. Allow
  choosing an installed font family, with each option showing its name in the
  interface font and the sample `Dockerino-Lamborgino123!` in that family;
  selecting a font size from 10 through 28
  in steps of one, and customizing foreground and background colors through a
  `#RRGGBB` text field or clickable color swatch that opens a color picker. Do
  not reject custom colors
  based on contrast. Preserve settings outside the appearance group when
  appearance data is invalid. The existing **Save** and **Cancel** actions
  govern persistence: cancel discards edits; save persists them. Saved
  appearance applies to terminal sessions opened after saving, not sessions
  already open. If a previously saved font is unavailable, use the
  **Oscuro suave** font and show a useful warning. Editing a field changes the
  selection to **Personalizado**; selecting a preset restores its values.

## 4. Acceptance scenarios

1. Verify launcher default placement, all four edges, multiple monitors,
   taskbar-safe position, remembered location, and click-versus-drag behavior.
2. Verify dashboard can be covered/minimized/closed without terminating the
   app or sessions; click launcher to restore/activate it.
3. Verify initial view exposes projects and selected-project tools; no empty
   terminal appears until requested.
4. Open multiple sessions, switch/close tabs, add a terminal, hide/restore the
   dashboard, and verify only an explicitly closed session is stopped.
5. Exit with and without active sessions; verify confirmation only when
   sessions will be terminated and confirm/cancel outcomes.
6. Reorder projects and actions, restart, and verify each order persists and
   action order is scoped to its project.
7. Verify quick-launch starts exactly the configured action.
8. Toggle Windows sign-in startup and verify it starts only the app, with no
   selected project or launch action.
9. Invoke dashboard open/activation through CLI while app is running and while
   it is not running.
10. Verify project rows summarize only their own launch-created terminal
    sessions, while the floating launcher summarizes all sessions, including
    unassociated terminals. Verify error takes precedence over loading and
    indicators clear when the corresponding sessions are no longer loading or
    failed and have no unacknowledged configured-command failure. Verify that
    acknowledging one command failure does not hide another error.
11. Verify an associated running terminal gives its project row a green status
    indicator when no higher-priority status applies; verify precedence,
    unassociated-terminal exclusion, accessible tooltip, and name truncation
    when the row is constrained.
12. Collapse and restore each dashboard column. Verify the project-tools column
    disappears when collapsed and the project-list column retains a visible
    restore control.
13. Drag the dashboard title bar to move the window; double-click it to
     maximize, then double-click again to restore. Verify the maximize/restore
     control's accessible name and symbol follow the window state, and verify
     minimize and hide retain their distinct behavior.
14. Verify Alt+Tab excludes the floating launcher while the visible dashboard
    remains selectable, and that clicking the launcher still opens the dashboard.
15. Verify folder creation, renaming and deletion
    without deleting projects; move projects into, between and out of folders;
    and reorder both folder contents and mixed top-level folders and projects.
    Verify folders cannot be nested and projects appear in at most one folder.
    Drag over and drop into a closed folder and verify it stays closed.
    Restart and verify names, membership, order and expanded states are restored.
    For open and closed folders, verify a single indicator follows error >
    loading > running precedence and clears when no contained project has a
    status.
16. **UI-023:** open **Application options** and verify all four appearance
    presets, installed-font selection, font sizes 10 through 28, and foreground
    and background text fields and clickable color swatches. Verify valid colors
    can be entered either as hex or through the picker, and low-contrast colors
    can be saved.
    Verify **Cancel** discards edits and **Save** persists them. Restart the
    app and verify the saved selection is restored. With a terminal open, save
    different appearance settings and verify the existing terminal is unchanged
    while a subsequently opened standalone terminal and configured-launch
    terminal use the new settings. Verify a missing stored font or invalid
     appearance falls back to **Oscuro suave**, reports a warning, and leaves
     working-directory and Windows-startup options intact.
17. **UI-024 / RUN-038:** hover over the launcher with no active sessions and
    verify the centered exit control and hand cursor. Start one or more
    sessions; verify STOP appears to the left of exit and both controls glow
    lightly on hover. Cancel STOP and verify no session/tab changes. Confirm
    STOP and verify starting/running sessions are stopped and closed while
    completed/failed sessions and unrelated processes are left alone.

## 5. Verification references and gaps

Window/session smoke coverage is in
`tests/UiSmoke/WindowAndTerminalSessionsUiSmoke.ps1`. Project-folder persistence
and layout behavior are covered by
`tests/DockerinoLamborgino.Core.Tests/ProjectLayoutTests.cs`; an interactive
folder smoke test is available at `tests/UiSmoke/ProjectFoldersUiSmoke.ps1`.
Although the user confirmed overall 1.2.0 testing completion, this specific
script's execution is not independently documented. The release record and
evidence limits belong in `plan.md`.
