param(
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\UI\BabeMacro.UI.csproj"
$publishDir = Join-Path $root "build\single-file-publish"
$distDir = Join-Path $root "dist"
$distExe = Join-Path $distDir "BabeMacro.exe"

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
[pscustomobject]@{
    Exe = $item.FullName
    SizeMB = [math]::Round($item.Length / 1MB, 2)
    Runtime = $Runtime
}
