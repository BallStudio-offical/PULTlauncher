# PULT Launcher

A Windows-first Minecraft launcher project built with Python and PySide6.

## Current status

This is the first UI foundation:
- Dark PULT desktop interface with Home, Versions and Settings pages.
- Fetches the official Minecraft release list from Mojang's version manifest.
- Saves selected version and RAM preference locally.
- No account authentication is implemented yet.
- Game installation and launching are intentionally not enabled until the official Microsoft authentication flow is added. The launcher will not bypass Minecraft account authentication.

## Run on Windows 10/11

1. Install Python 3.11 or newer.
2. Open this folder in Terminal.
3. Create and activate a virtual environment:

```powershell
py -3 -m venv .venv
.venv\Scripts\Activate.ps1
```

4. Install dependencies:

```powershell
python -m pip install -r requirements.txt
```

5. Start PULT Launcher:

```powershell
python main.py
```

## Project direction

Planned: isolated game instances, Vanilla/Fabric/Forge/NeoForge profile management, Java detection, JVM/RAM settings, logs, and Microsoft OAuth using the official account flow.
