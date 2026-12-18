param(
    [string]$Runtime = "win-x64",
    [string]$Channel = "local",
    [string]$PackageUrl = "",
    [string]$PackageBaseUrl = "",
    [string]$ManifestBaseUrl = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\UI\BabeMacro.UI.csproj"
$publishDir = Join-Path $root "build\single-file-publish"
$manifestDir = Join-Path $root "build\update"
$distDir = Join-Path $root "dist"
$distExe = Join-Path $distDir "BabeMacro.exe"
$manifestPath = Join-Path $manifestDir "latest.json"
$distManifestPath = Join-Path $distDir "latest.json"

function Assert-UnderRoot {
    param([string]$Path)

    $resolvedRoot = [System.IO.Path]::GetFullPath($root)
    $resolvedPath = [System.IO.Path]::GetFullPath($Path)
    if (-not $resolvedPath.StartsWith($resolvedRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside project root: $resolvedPath"
    }
}

Assert-UnderRoot $publishDir
Assert-UnderRoot $distDir

if (Test-Path $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
New-Item -ItemType Directory -Force -Path $manifestDir | Out-Null
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

dotnet publish $project `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:PublishTrimmed=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $publishDir

$publishedExe = Join-Path $publishDir "BabeMacro.UI.exe"
if (-not (Test-Path $publishedExe)) {
    throw "Published exe was not found: $publishedExe"
}

Copy-Item -LiteralPath $publishedExe -Destination $distExe -Force

$item = Get-Item $distExe
$versionInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($distExe)
$hash = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
$resolvedPackageUrl = if (-not [string]::IsNullOrWhiteSpace($PackageUrl)) {
    $PackageUrl
} elseif (-not [string]::IsNullOrWhiteSpace($PackageBaseUrl)) {
    "$($PackageBaseUrl.TrimEnd('/'))/BabeMacro.exe"
} else {
    $item.FullName
}
$resolvedManifestUrl = if ([string]::IsNullOrWhiteSpace($ManifestBaseUrl)) { "" } else { "$($ManifestBaseUrl.TrimEnd('/'))/latest.json" }
$manifest = [ordered]@{
    version = $versionInfo.ProductVersion.Split("+")[0]
    channel = $Channel
    packageUrl = $resolvedPackageUrl
    manifestUrl = $resolvedManifestUrl
    sha256 = $hash
    sizeBytes = $item.Length
    releasedAtUtc = [DateTimeOffset]::UtcNow.ToString("O")
    notes = @(
        "Admin sales records now track payment references, delivery status, delivery time, customer ledger and pending delivery metrics.",
        "Diagnostics summaries now auto-classify category/severity and generate suggested action plus customer reply text.",
        "Preset Marketplace v3 adds search, source and tag filters with richer Rise/Knight marketplace preset packs.",
        "Setup Wizard v2 adds a full safe setup action for module defaults, template, smart performance, QA refresh and save.",
        "Launcher cards now explain reusable core vs module-specific systems and show planned Metin2/Silkroad expansion cards.",
        "Monitor refresh churn was reduced for smoother client movement and updater now shows compact update history.",
        "Admin user management now supports admin creation, password reset, block/unblock and clearer login errors.",
        "Sales records can generate/copy the delivery message in one flow, and diagnostics summaries support search/filtering.",
        "QA Center v2 adds auto-fix, template save, targetless-client disable, smart performance and template preview actions.",
        "Account updater production details now show manifest source, staging, backup and latest rollback backup information.",
        "Monitor now keeps compact performance history snapshots for risk, average loop, slow clients and running clients.",
        "QA Center, module pack overview, profile templates, QA checklist and test profile export were added.",
        "Performance Advisor v3, diagnostics QA/performance attachments and updater rollback backups were added.",
        "Admin v3 timeline, key batch summary, device reset candidates and sales automation metrics were added.",
        "Marketplace v2 metadata and new SEO/sales pages for purchase, updater diagnostics and game module architecture were added.",
        "Launcher dashboard, onboarding checklist, updater stage text and monitor performance badge were added.",
        "Rise Online Mobile and Knight preset coverage was expanded with faster profile starting points.",
        "Preset marketplace items now expose source/version, and profile backups can be diffed before restore.",
        "Admin sales delivery copy and diagnostics action-plan flows were added.",
        "SEO third package pages were expanded for macro setup, licensing, comparison and performance search intent.",
        "Launcher remembers the last selected game module and module runtime plans prepare the app for more MMORPG targets.",
        "Smart performance optimization, monitor risk score and slow-client overview were added.",
        "Admin sales can auto-generate keys, diagnostics zip summaries now include health score, issues and recommendations.",
        "Preset marketplace catalog foundation, structured SEO data, corrupt profile recovery and production update checklist fixes were added.",
        "Profile Health now has safe one-click auto fixes, client performance presets and filtered monitor views.",
        "Admin Operations can link sales/support records to keys, users and licenses, summarize diagnostics zip files and copy renewal messages.",
        "User preset library, richer updater details and new SEO guide pages for multi-client performance, license renewal and diagnostics support.",
        "Window move preview pause, profile health checks and updateable admin operation records.",
        "Macro package comparison SEO page.",
        "UI Performance Mode, virtualized monitor lists, preset library tab, profile history and client template flow.",
        "Admin sales/support operation records and SEO guide pages.",
        "UI runtime updates are throttled and coalesced to reduce window drag stutter.",
        "Updater download, SHA256 verification and helper-based install flow.",
        "Built-in preset library, setup wizard command and client groups.",
        "Profile backup/restore and monitor profiler metrics."
    )
}

$manifestJson = $manifest | ConvertTo-Json -Depth 6
Set-Content -LiteralPath $manifestPath -Value $manifestJson -Encoding UTF8
Set-Content -LiteralPath $distManifestPath -Value $manifestJson -Encoding UTF8

[pscustomobject]@{
    Exe = $item.FullName
    SizeMB = [math]::Round($item.Length / 1MB, 2)
    Runtime = $Runtime
    Version = $versionInfo.ProductVersion
    Sha256 = $hash
    Manifest = $manifestPath
}
