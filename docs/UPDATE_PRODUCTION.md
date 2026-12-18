# BabeMacro production update flow

1. Build the release package:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-production-update.ps1 -PackageBaseUrl "https://download.babemacro.com/releases/stable" -ManifestBaseUrl "https://download.babemacro.com/releases/stable"
```

2. Upload these files from `dist` to the same release host:

- `BabeMacro.exe`
- `latest.json`

3. Set the desktop updater manifest source on production machines:

```powershell
setx BABEMACRO_UPDATE_MANIFEST "https://download.babemacro.com/releases/stable/latest.json"
```

4. Before upload, verify local manifest and file hash:

```powershell
Get-Content .\dist\latest.json
Get-FileHash .\dist\BabeMacro.exe -Algorithm SHA256
```

5. The app verifies `sha256`, stages the exe under `%LOCALAPPDATA%\BabeMacro\updates`, then runs the helper installer.

6. Release checklist:

- `latest.json.version` matches `src/UI/BabeMacro.UI.csproj`.
- `latest.json.packageUrl` is HTTPS and points directly to `BabeMacro.exe`.
- `latest.json.sha256` matches the uploaded exe.
- Admin panel and tanitim sitesi were built successfully.
- A diagnostics zip can still be summarized from the admin Operations page.
