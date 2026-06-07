# BabeMacro Usage Notes

BabeMacro is a .NET 8 WPF desktop automation shell for emulator game clients. It keeps every client isolated by storing a root HWND and a resolved render/client HWND per client, then uses client-area coordinates for capture, macro keys, and click routing.

## Run

```powershell
dotnet run --project src/UI/BabeMacro.UI.csproj
```

Profiles are saved as JSON under:

```text
%APPDATA%\BabeMacro\profiles
```

An example profile is included at `config/sample-profile.json`.

## Basic Flow

1. Start the emulator clients.
2. Open BabeMacro and choose a client tab.
3. Press `Refresh` in `Target Window`.
4. Select the emulator window and press `Bind`.
5. Use `Pick Area` for HP and MP bars. The overlay is positioned over the resolved render/client area, so the picker and sampler share the same coordinate system.
6. Configure HP/MP thresholds, cooldowns, keys, macro slots, and click slots.
7. Press `Start`.
8. Press `Save` to persist the profile.

## Input Modes

- `PostMessage`: default background HWND routing.
- `SendMessage`: synchronous HWND routing.
- `ForegroundSendInput`: compatibility fallback for targets that ignore posted keyboard messages. This mode briefly foregrounds the target and should be used only when required by a specific emulator.

## Capture Notes

Capture uses a single BitBlt into a 32-bit DIB per frame instead of per-pixel `GetPixel` calls. This is fast for normal GDI-visible client surfaces. Some hardware-accelerated emulator renderers intentionally do not expose their back buffer to BitBlt; if a target reports black or stale samples, switch the emulator renderer to a GDI/DX compatibility mode or extend `BabeMacro.Capture` with a Windows Graphics Capture backend.
