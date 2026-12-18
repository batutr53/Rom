param(
    [Parameter(Mandatory = $true)]
    [string]$PackageBaseUrl,
    [string]$ManifestBaseUrl = "",
    [string]$Runtime = "win-x64",
    [string]$Channel = "stable"
)

$ErrorActionPreference = "Stop"
$script = Join-Path $PSScriptRoot "publish-single-exe.ps1"

& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $script `
    -Runtime $Runtime `
    -Channel $Channel `
    -PackageBaseUrl $PackageBaseUrl `
    -ManifestBaseUrl $ManifestBaseUrl

Write-Host "Upload dist/BabeMacro.exe and dist/latest.json to your release host." -ForegroundColor Green
