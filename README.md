# REPAIRX 0.1 (first slice, WPF app not yet built or run on Windows)
Build on Windows with the .NET 10 SDK:
`dotnet publish src/RepairX.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out`
Or push to GitHub: the workflow builds the exe as a downloadable artifact.

**Works in code:** low disk space, firewall setting, current-user startup entries with missing targets (repair + restore), DISM CheckHealth (run as administrator).
**Admin:** the app never elevates itself; right-click > Run as administrator for DISM.
**Test repairs in a VM first.**

## Architecture
C#/.NET 10, WPF. Target layers: UI (MVVM) → scan/repair services → `IDiagnostic` modules → Windows APIs; SQLite history and local logs.
This slice is one project with code-behind.

## Roadmap
1. Compile and test this slice.
2. Split Core/Windows/App, add MVVM, logging, tests.
3. SFC, services, update, drivers, network, events, disk health.
4. More repairs with backups and verification.
5. Full UI, monitoring, history, PDF/HTML reports.
6. Signed installer, updates, clean-machine testing.
