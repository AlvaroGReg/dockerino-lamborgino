---
name: dockerino-installer-winget
description: Build and verify Dockerino Lamborgino Windows installers, prepare versioned release artifacts, and prepare or submit WinGet manifests and upgrades. Use when asked to package, release, or distribute this project through WinGet.
---

# Dockerino Lamborgino installer and WinGet

Use this skill for this repository's Windows x64 release packaging. Run commands
from the repository root in PowerShell. Before acting, read `README.md`,
`specs/quality-and-delivery.md` (REL-025–REL-027), and the release acceptance
ledger in `plan.md`; inspect the current scripts and installer because their
behavior may have changed.

## Status and boundaries

- The Inno Setup installer and local build scripts exist, but full installation,
  upgrade, uninstall, dependency, and clean-machine acceptance remain open.
  The initial WinGet submission for `1.1.0` is pending review in
  [PR #487967](https://github.com/microsoft/winget-pkgs/pull/487967); no accepted
  package is available yet. Check `plan.md` for current status and evidence.
- The package identifier is `AlvaroGReg.DockerinoLamborgino`. Check the catalog,
  repository history, and open pull requests before preparing a submission or
  update; do not assume a package is accepted because a PR exists.
- Building locally is distinct from publishing. Do not create a public release,
  upload assets, submit a pull request, or install software without the user's
  authorization. Follow applicable instructions for staging, commits and pushes.
  Never replace a released asset: a changed binary invalidates its manifest hash.
- Do not close the running application or its managed sessions without explicit
  authorization. Closing it stops managed sessions, but not detached Docker
  containers. Use an isolated Windows VM or Sandbox for installation tests;
  never remove existing user configuration to prepare a test.

## Build the installer

Requirements: Windows, .NET 10 SDK and Inno Setup 7 (`ISCC.exe`). Git and
PowerShell 7 are external application dependencies, not bundled by the
installer. Choose a version and source revision explicitly; inspect the working
tree and disclose uncommitted changes included in the build. Run the applicable
build and test commands in `README.md` and the checks in `tests/README.md`.

```powershell
.\scripts\build-installer.ps1 -Version 1.2.3
```

Replace `1.2.3` with the intended version; it is an example, not a release
decision. The script accepts three numeric components and an optional
prerelease suffix. Verify separately that the chosen version is accepted by
Inno Setup and the current WinGet schema and policies. Use `-Compiler
<path-to-ISCC.exe>` if discovery fails. `-OutputRoot <new-directory>` changes
the output location. The output directory must not already exist; do not delete
or overwrite previous artifacts to rerun a build.

The default output is `artifacts\release\<version>`:

- `app` and `cli`: separate self-contained, single-file `win-x64` publishes.
- `licenses`: notices copied from the restored .NET runtime packs.
- `installer\DockerinoLamborgino-Setup-<version>-win-x64.exe`: unsigned
  installer containing app, CLI, `dockerino.cmd`, and license notices.

The installer is per-user by default, installs under
`%LOCALAPPDATA%\Programs\DockerinoLamborgino`, and adds its directory to the
user PATH. The installer contains running-app guards; their complete behavior
must be tested rather than assumed. ARM64 packaging is deferred.

Record the exact artifact and hash after any signing step (the existing script
does not sign), and again after downloading the publicly hosted file:

```powershell
$installer = ".\artifacts\release\1.2.3\installer\DockerinoLamborgino-Setup-1.2.3-win-x64.exe"
Get-FileHash -LiteralPath $installer -Algorithm SHA256
```

## Release verification

Follow the current acceptance ledger, `tests/README.md`, and REL-025–REL-027.
Record revision, version, Windows and tool versions, commands, results, and
remaining gaps. In particular:

1. On a representative clean Windows x64 environment, install interactively and
   unattended. Check Windows trust warnings for the unsigned installer, bundled
   notices, application launch, and `dockerino --help` in a new terminal.
   Verify app/CLI communication and paths containing spaces.
2. Verify Git and PowerShell behavior when absent and present, including
   portable installations. Direct installation does not install them. Check
   WinGet dependency detection and installation separately.
3. Upgrade from an earlier version with saved project configuration and dashboard
   ordering; confirm persistence and app/CLI interoperability. Test unattended
   upgrade with the app stopped. Test interactive and unattended upgrade with
   the app running: it must fail safely or request closure as appropriate,
   without terminating the app or hanging for input.
4. Verify uninstall, PATH cleanup, and preservation of user data. Check failure
   cases and capture logs/exit codes. A successful build, one smoke test, or a
   prior screenshot does not establish full acceptance.

If a gate fails or cannot be run, report it as open and do not claim readiness.

## Prepare a WinGet submission

Only proceed to publication when requested and the applicable release gates are
met. Check the latest [manifest documentation](https://learn.microsoft.com/en-us/windows/package-manager/package/manifest),
[submission process](https://learn.microsoft.com/en-us/windows/package-manager/package/repository),
and [community repository](https://github.com/microsoft/winget-pkgs) policies.
Do not assume the proposed identifier, schema version, or release URL is already
accepted.

1. Publish the exact verified installer as a versioned, publicly accessible HTTPS
   asset from the publisher's release location, if authorized. Download it again
   and compare SHA256 with the local final artifact. Use that immutable URL and
   hash in the manifest; do not invent a tag or URL.
2. Use `wingetcreate new` for an initial manifest, or prepare the YAML manually.
   For an existing package use the current WinGetCreate update workflow or copy
   its accepted manifests into a new version directory and update them. Inspect
   generated files rather than accepting inferred metadata blindly. Do not opt
   into automatic submission without authorization.
3. For the proposed identifier, the expected community-repository directory is
   `manifests/a/AlvaroGReg/DockerinoLamborgino/<version>/`. The identifier and
   version must match across the directory and all manifests. Use the current
   community schema and conventions, typically a version file, default-locale
   file, and installer file. The reviewer for the initial submission requested
   schema `1.28.0`; use that for this package unless repository requirements
   change. Set both each file's `$schema` URL and `ManifestVersion` to the
   required value in every manifest. If a reviewer requests a schema update,
   update all three files together; do not confuse the schema version with the
   application `PackageVersion`.
4. Describe the actual installer: `InstallerType: inno`, `Architecture: x64`,
   user scope, the exact asset URL and SHA256, and truthful publisher, package,
   license and version metadata. Inno's default silent switches are supported
   by WinGet; validate their behavior against this installer. Do not advertise
   ARM64 or signing without evidence. If specifying an uninstall product code,
   verify it from the installed application rather than guessing it. For each
   new application release, retain prior version directories and create a new
   one; update the version, immutable installer URL, verified SHA256, and
   version-specific metadata such as `LicenseUrl` where applicable.
5. Declare `Microsoft.PowerShell` and `Git.Git` as WinGet package dependencies
   using the current installer schema; verify identifiers, dependency detection,
   and installation behavior on clean and preconfigured environments. A
   dependency declaration does not prove a portable executable will be detected.
6. Validate and test the actual manifest directory:

   ```powershell
   winget validate <path-to-version-manifest-directory>
   winget install --manifest <path-to-version-manifest-directory>
   ```

   Local manifest installation changes the test machine and may require the
   appropriate WinGet local-manifest setting. Use an isolated test environment,
   test silent install, upgrade, dependencies and uninstall, and record results.
   Microsoft's `Tools\SandboxTest.ps1` in `winget-pkgs` is another test option.
   A successful validation can still report dependencies it could not validate;
   record that warning separately and do not claim dependency behavior was
   verified from manifest validation alone.

## Submit and verify

With explicit authorization, follow the current `winget-pkgs` fork, branch and
pull-request process for one package version. Respect the user's Git
authorization requirements. Monitor automated checks and reviewer feedback;
fix failures with evidence and report the PR URL and status. A submitted or
merged PR is not proof the package is already available in the catalog.

After acceptance and catalog propagation, verify from an isolated Windows
environment using the exact accepted ID:

```powershell
winget show --id AlvaroGReg.DockerinoLamborgino --exact --source winget
winget show --id AlvaroGReg.DockerinoLamborgino --exact --source winget --versions
winget install --id AlvaroGReg.DockerinoLamborgino --exact --source winget
winget upgrade --id AlvaroGReg.DockerinoLamborgino --exact --source winget
```

Test upgrade only from an installed older version, and uninstall only the
isolated test installation. Record observed version, dependency behavior and
results; distinguish published, pending review, and unavailable states.
