<p align="center">
  <img src="assets/dockerino-lamborgino-icon.svg" alt="Dockerino Lamborgino icon" width="128">
</p>

# Dockerino Lamborgino

Dockerino Lamborgino is a Windows application for configuring and running local
development projects.

- Register projects and define launch actions containing one or more processes.
- Run actions in integrated terminals and manage their sessions from the dashboard.
- Associate Git repositories to inspect branches, switch branches, fetch, and
  fast-forward pull.
- Customize the font and colors used by new terminals.

The application runs only the configured action you select. It does not discover
projects or install dependencies automatically.

## Requirements

- Windows.
- PowerShell 7 for terminal sessions.
- Git for repository features.

## Installation

### GitHub Releases

Download and run the Windows x64 installer from
[GitHub Releases](https://github.com/AlvaroGReg/dockerino-lamborgino/releases).

### WinGet

The planned installation command is:

```powershell
winget install --id AlvaroGReg.DockerinoLamborgino --exact
```

WinGet installation is not available yet. Only version 1.1.0 has been submitted,
and it is awaiting moderator acceptance; the command will not work until the
package is accepted and published.

## Development

To develop features or fix bugs, install the .NET 10 SDK, PowerShell 7, and Git.
Clone the repository and run these commands from its root:

```powershell
git clone https://github.com/AlvaroGReg/dockerino-lamborgino.git
cd dockerino-lamborgino
dotnet restore DockerinoLamborgino.sln
dotnet build DockerinoLamborgino.sln -c Debug
dotnet run --project .\src\DockerinoLamborgino.App\DockerinoLamborgino.App.csproj
```

To run the automated tests:

```powershell
dotnet test DockerinoLamborgino.sln
```

The application starts with a floating launcher. Open it to access the dashboard.
To see the CLI commands:

```powershell
dotnet run --project .\src\DockerinoLamborgino.Cli\DockerinoLamborgino.Cli.csproj -- --help
```

## Use the application

1. Add a project and configure its actions in
   **Project instructions & configuration…**.
2. Add any Git repositories you want to manage.
3. Select an action in the dashboard to run it.
4. Open **Application options** to configure general settings and the appearance
   of new terminals.

Projects and preferences are stored for the current Windows user. Active sessions
last only while the application is running. Stopping a terminal does not stop
Docker containers started separately.

## License

This project is licensed under the [Blue Oak Model License 1.0.0](LICENSE.md).
See [third-party notices](THIRD-PARTY-NOTICES.md) for licenses of external
components.
