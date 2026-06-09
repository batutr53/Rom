param(
    [string]$ManifestUrl = $env:BABEMACRO_UPDATE_MANIFEST,
    [switch]$SkipUpdateCheck
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$localManifest = Join-Path $root "build\update\latest.json"
$uiProject = Join-Path $root "src\UI\BabeMacro.UI.csproj"
$stagingRoot = Join-Path $root "build\updates\staged"

function Get-LocalVersion {
    $projectText = Get-Content -LiteralPath $uiProject -Raw
    $match = [regex]::Match($projectText, "<Version>(?<version>[^<]+)</Version>")
    if ($match.Success) {
        return [version]$match.Groups["version"].Value
    }

    return [version]"1.0.0"
}

function Get-Manifest {
    param([string]$Source)

    if ([string]::IsNullOrWhiteSpace($Source)) {
        $Source = $localManifest
    }

    if ($Source -match "^https://") {
        return Invoke-RestMethod -Uri $Source -TimeoutSec 12
    }

    return Get-Content -LiteralPath $Source -Raw | ConvertFrom-Json
}

function Save-UpdatePackage {
    param($Manifest)

    if ([string]::IsNullOrWhiteSpace($Manifest.packageUrl)) {
        Write-Host "Yeni surum bilgisi var ama packageUrl bos. Indirme atlandi."
        return
    }

    if ($Manifest.packageUrl -notmatch "^https://") {
        Write-Host "packageUrl HTTPS degil. Guvenlik icin indirme atlandi."
        return
    }

    New-Item -ItemType Directory -Force -Path $stagingRoot | Out-Null
    $fileName = "BabeMacro-$($Manifest.version).zip"
    $target = Join-Path $stagingRoot $fileName
    Invoke-WebRequest -Uri $Manifest.packageUrl -OutFile $target -TimeoutSec 60

    if (-not [string]::IsNullOrWhiteSpace($Manifest.sha256)) {
        $actual = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $Manifest.sha256.ToLowerInvariant()) {
            Remove-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue
            throw "Update hash mismatch. Expected $($Manifest.sha256), got $actual."
        }
    }

    Write-Host "Update paketi indirildi: $target"
}

if (-not $SkipUpdateCheck) {
    try {
        $manifest = Get-Manifest -Source $ManifestUrl
        $localVersion = Get-LocalVersion
        $remoteVersion = [version]$manifest.version

        if ($remoteVersion -gt $localVersion) {
            Write-Host "Yeni BabeMacro surumu bulundu: $remoteVersion (lokal: $localVersion)"
            Save-UpdatePackage -Manifest $manifest
        }
        else {
            Write-Host "BabeMacro guncel: $localVersion"
        }
    }
    catch {
        Write-Host "Update kontrolu gecildi: $($_.Exception.Message)"
    }
}

& (Join-Path $root "scripts\start-local.ps1")
