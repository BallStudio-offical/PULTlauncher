# PULT Launcher

Windows desktop Minecraft launcher built with **C# / WPF (.NET 8)**. The application no longer uses Python.

## Current status
- Native Windows desktop UI: Home, Versions and Settings.
- Loads the official Minecraft release manifest from Mojang.
- Saves selected version and RAM preference in `%APPDATA%/PULTlauncher/settings.json`.
- Microsoft authentication is not implemented yet.
- Game installation and launching remain disabled until the official Microsoft authentication flow is implemented. No account bypass is used.

## Download the EXE
GitHub Actions builds a self-contained Windows x64 single-file executable when app files change.

1. Open the repository's **Actions** tab.
2. Open the latest **Build Windows EXE** run.
3. In **Artifacts**, download `PULTlauncher-windows-x64`.
4. Extract the ZIP and run `PULTlauncher.exe`.

.NET does not need to be installed separately. Build artifacts are retained for 30 days.

## Build locally (optional)
Install the .NET 8 SDK and run:

```powershell
dotnet publish src/PULTlauncher/PULTlauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Roadmap
- [x] C# / WPF desktop foundation
- [x] Official release version catalog
- [x] Local RAM and version settings
- [x] Automated Windows x64 EXE build
- [ ] Isolated game instances and asset download
- [ ] Java detection / management
- [ ] Vanilla, Fabric, Forge, NeoForge and Quilt installers
- [ ] Official Microsoft / Xbox / Minecraft authentication
- [ ] Game launch, logs and JVM arguments

Only official game files and authentication flows will be used.