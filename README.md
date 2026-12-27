# PelletMonitor

PelletMonitor is an Avalonia/.NET application for tracking pellet hopper refills and season consumption.

## Prerequisites

- Windows
- .NET 10 SDK
- For Android builds: the .NET Android workload and Android SDK

The repository pins the SDK through [global.json](global.json).

## Run the desktop app

From the repository root, run:

```powershell
dotnet run --project .\src\PelletMonitor.App\PelletMonitor.App.csproj
```

Restore and build packages are handled automatically by `dotnet run`.

To build or run the desktop project explicitly:

```powershell
dotnet build .\src\PelletMonitor.App\PelletMonitor.App.csproj
dotnet run --project .\src\PelletMonitor.App\PelletMonitor.App.csproj --no-build
```

The app creates and migrates its SQLite database automatically on startup.

If the app closes immediately, rebuild first without `--no-build`:

```powershell
dotnet run --project .\src\PelletMonitor.App\PelletMonitor.App.csproj
```

Startup errors are written to `logs\pellet-monitor-<date>.log` in the repository
root. Do not run `--no-build` unless the desktop project has already been built
after the latest source changes.

## Run tests

```powershell
dotnet test .\tests\PelletMonitor.Domain.Tests\PelletMonitor.Domain.Tests.csproj
dotnet test .\tests\PelletMonitor.Application.Tests\PelletMonitor.Application.Tests.csproj
```

## Data location

Desktop data is stored in:

```text
%LOCALAPPDATA%\PelletMonitor\pellet-monitor.db
```

Application logs are written to the `logs` directory relative to the process working directory.

## Android project

The Android project is located at:

```text
src\PelletMonitor.App.Android\PelletMonitor.App.Android.csproj
```

Install the .NET Android workload and Android SDK before building it.
