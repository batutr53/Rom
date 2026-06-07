# Code signing placeholder

Release builds should sign the desktop executable and DLLs after publish and before integrity manifest generation.

Required secure inputs:

- Code signing certificate from your certificate provider or HSM.
- Timestamp server URL.
- CI secret or HSM access policy; never commit certificate private keys.

Example shape:

```powershell
signtool sign /fd SHA256 /tr "https://timestamp.example.com" /td SHA256 /a .\publish\MacroApp.Desktop.exe
```

Run `scripts/generate-integrity-manifest.ps1` after signing so the server-approved hashes match the final binaries.
