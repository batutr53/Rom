param(
    [switch]$SkipDesktop
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

$env:MACRO_LICENSE_PEPPER = if ($env:MACRO_LICENSE_PEPPER) { $env:MACRO_LICENSE_PEPPER } else { "babemacro-local-pepper-2026-06-07-change-before-production" }
$env:MACRO_LICENSE_JWT_SIGNING_KEY = if ($env:MACRO_LICENSE_JWT_SIGNING_KEY) { $env:MACRO_LICENSE_JWT_SIGNING_KEY } else { "babemacro-local-jwt-signing-key-2026-06-07-minimum-sixty-four-characters" }
$env:MACRO_LICENSE_BOOTSTRAP_ADMIN_EMAIL = if ($env:MACRO_LICENSE_BOOTSTRAP_ADMIN_EMAIL) { $env:MACRO_LICENSE_BOOTSTRAP_ADMIN_EMAIL } else { "prest121@babemacro.local" }
$env:MACRO_LICENSE_BOOTSTRAP_ADMIN_PASSWORD = if ($env:MACRO_LICENSE_BOOTSTRAP_ADMIN_PASSWORD) { $env:MACRO_LICENSE_BOOTSTRAP_ADMIN_PASSWORD } else { "12131213" }
$env:MACRO_LICENSE_BOOTSTRAP_ADMIN_RESET_PASSWORD = if ($env:MACRO_LICENSE_BOOTSTRAP_ADMIN_RESET_PASSWORD) { $env:MACRO_LICENSE_BOOTSTRAP_ADMIN_RESET_PASSWORD } else { "true" }
$env:BABEMACRO_LICENSE_API_URL = "http://localhost:5276"

function Stop-BabeMacroProcess {
    param([string]$Pattern)

    $processes = Get-CimInstance Win32_Process | Where-Object {
        $_.CommandLine -like $Pattern -or $_.ExecutablePath -like $Pattern
    }

    foreach ($process in $processes) {
        Stop-Process -Id $process.ProcessId -Force -ErrorAction SilentlyContinue
    }
}

Stop-BabeMacroProcess "*$root\src\MacroLicense.Api*"
Stop-BabeMacroProcess "*$root\web\admin*"
Stop-BabeMacroProcess "*$root\web\site*"
Stop-BabeMacroProcess "*$root\src\UI\bin\Debug\net8.0-windows\BabeMacro.UI.exe*"
Stop-BabeMacroProcess "*$root\dist\BabeMacro.exe*"
Start-Sleep -Seconds 2

Start-Process -FilePath "dotnet" `
    -ArgumentList @("run", "--no-launch-profile", "--project", "$root\src\MacroLicense.Api\MacroLicense.Api.csproj", "--urls", "http://localhost:5276") `
    -WorkingDirectory $root `
    -WindowStyle Hidden `
    -RedirectStandardOutput "$root\license-api.out.log" `
    -RedirectStandardError "$root\license-api.err.log"

Start-Process -FilePath "npm.cmd" `
    -ArgumentList @("run", "preview") `
    -WorkingDirectory "$root\web\admin" `
    -WindowStyle Hidden `
    -RedirectStandardOutput "$root\admin-dev.out.log" `
    -RedirectStandardError "$root\admin-dev.err.log"

Start-Process -FilePath "npm.cmd" `
    -ArgumentList @("run", "start") `
    -WorkingDirectory "$root\web\site" `
    -WindowStyle Hidden `
    -RedirectStandardOutput "$root\site-prod.out.log" `
    -RedirectStandardError "$root\site-prod.err.log"

if (-not $SkipDesktop) {
    Start-Sleep -Seconds 5
    Start-Process -FilePath "$root\dist\BabeMacro.exe" `
        -WorkingDirectory $root `
        -RedirectStandardOutput "$root\babemacro-run.out.log" `
        -RedirectStandardError "$root\babemacro-run.err.log"
}

Start-Sleep -Seconds 2
Get-CimInstance Win32_Process | Where-Object {
    ($_.Name -in @("dotnet.exe", "MacroLicense.Api.exe", "node.exe", "BabeMacro.UI.exe", "BabeMacro.exe")) -and (
        $_.CommandLine -like "*$root\src\MacroLicense.Api*" -or
        $_.CommandLine -like "*$root\web\admin*" -or
        $_.CommandLine -like "*$root\web\site*" -or
        $_.Name -eq "BabeMacro.UI.exe" -or
        $_.Name -eq "BabeMacro.exe"
    )
} | Select-Object ProcessId, Name, CommandLine
