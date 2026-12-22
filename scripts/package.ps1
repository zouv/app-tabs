[CmdletBinding()]
param(
    [switch]$SkipInstaller
)
. (Join-Path $PSScriptRoot '_common.ps1')
. (Join-Path $PSScriptRoot 'PackageTransaction.ps1')

# A running instance can lock the build output; list it and ask before force-closing.
Request-CloseRunningAppForPackage

$runtime = 'win-x64'
$version = Get-AppVersion
$dist = Assert-ManagedPath (Join-Path $Root 'dist')
$stageRoot = Assert-ManagedPath (Join-Path $RuntimeDir 'staging')
$staging = Join-Path $stageRoot ('package-' + [Guid]::NewGuid().ToString('N'))
$stageDev = Join-Path $staging 'dev'
$stageRelease = Join-Path $staging 'release'
$devFolder = "$AppName`_${version}`_${runtime}-unpack-debug"
$devSource = Join-Path $staging "source/$devFolder"
$devZip = Join-Path $stageDev "$devFolder.zip"
$releaseUnpack = Join-Path $stageRelease 'unpack'
$releaseZip = Join-Path $stageRelease "$AppName`_${version}`_${runtime}-unpack.zip"
$releaseSetup = Join-Path $stageRelease "$AppName`_${version}`_${runtime}-setup.exe"
$releaseSha = Join-Path $stageRelease 'SHA256SUMS.txt'

function Get-Sha256([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Write-BuildInfo([string]$Directory, [string]$Mode) {
    $sdk = (& dotnet --version 2>$null | Select-Object -First 1)
    $lines = @(
        "Product: $AppName"
        "Version: $version"
        "Runtime: $runtime"
        "Mode: $Mode"
        "Deployment: framework-dependent"
        "Built: $((Get-Date).ToUniversalTime().ToString('o'))"
        "Git: $(Get-GitSha)"
        ".NET SDK: $sdk"
    )
    Write-Utf8File (Join-Path $Directory 'build-info.txt') (($lines -join "`n") + "`n")
}

function Write-ReadmeText([string]$Directory, [string]$Mode) {
    $lines = @(
        "$AppName $version ($runtime)"
        "=================================="
        ""
        "$Mode portable build: double-click $AppName.exe."
        "Requires Windows 10 / 11 x64 and the matching .NET runtime"
        "(net48: .NET Framework 4.8; net8+: .NET Desktop Runtime)."
        ""
        "Move or copy the WHOLE folder; do not move the exe by itself."
        "See README.md for usage."
    )
    Write-Utf8File (Join-Path $Directory 'README.txt') (($lines -join "`n") + "`n")
}

function New-Zip([string]$Source, [string]$ZipPath, [string]$Prefix) {
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (Test-Path -LiteralPath $ZipPath) { Remove-Item -LiteralPath $ZipPath -Force }
    $archive = [IO.Compression.ZipFile]::Open($ZipPath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $base = [IO.Path]::GetFullPath($Source).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        foreach ($file in Get-ChildItem -LiteralPath $Source -Recurse -File) {
            $relative = $file.FullName.Substring($base.Length).Replace('\', '/')
            $entry = if ([string]::IsNullOrEmpty($Prefix)) { $relative } else { "$Prefix/$relative" }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry) | Out-Null
        }
    }
    finally { $archive.Dispose() }
}

function Write-Manifest([string]$Directory) {
    $manifestPath = Join-Path $Directory 'unpack-manifest.json'
    $base = [IO.Path]::GetFullPath($Directory).TrimEnd('\') + '\'
    $manifestFull = [IO.Path]::GetFullPath($manifestPath)
    $files = @(Get-ChildItem -LiteralPath $Directory -Recurse -File |
        Where-Object { -not [string]::Equals($_.FullName, $manifestFull, [StringComparison]::OrdinalIgnoreCase) } |
        Sort-Object FullName)
    $entries = @(foreach ($file in $files) {
        [ordered]@{
            path = $file.FullName.Substring($base.Length).Replace('\', '/')
            size = $file.Length
            sha256 = Get-Sha256 $file.FullName
        }
    })
    $manifest = [ordered]@{
        format = 1
        product = $AppName
        version = $version
        mode = 'Release'
        platform = $runtime
        createdAt = (Get-Date).ToUniversalTime().ToString('o')
        files = $entries
    }
    $json = $manifest | ConvertTo-Json -Depth 5
    Write-Utf8File $manifestPath ($json + "`n")
}

function Test-PackageContents([string]$Directory, [bool]$AllowSymbols) {
    foreach ($required in @("$AppName.exe", "$AppName.Core.dll", 'build-info.txt')) {
        if (-not (Test-Path -LiteralPath (Join-Path $Directory $required))) {
            throw "Package incomplete, missing: $required"
        }
    }
    $base = [IO.Path]::GetFullPath($Directory).TrimEnd('\') + '\'
    $forbidden = @(Get-ChildItem -LiteralPath $Directory -Recurse -Force -File |
        Where-Object { $_.FullName.Substring($base.Length).Replace('\', '/') -match '(^|/)(\.env|node_modules|\.git|\.runtime)(/|$)' })
    if ($forbidden.Count -gt 0) { throw "Disallowed package content: $($forbidden[0].Name)" }
    if (-not $AllowSymbols) {
        $symbols = @(Get-ChildItem -LiteralPath $Directory -Recurse -File -Filter '*.pdb')
        if ($symbols.Count -gt 0) { throw "Release package contains symbols: $($symbols[0].Name)" }
    }
}

function Invoke-PackageExtra([string]$Directory, [string]$Mode) {
    $hook = Join-Path $PSScriptRoot 'package-extra.ps1'
    if (Test-Path -LiteralPath $hook -PathType Leaf) {
        & $hook -Directory $Directory -Mode $Mode -Root $Root -AppName $AppName
    }
}

$lock = $null
try {
    New-Item -ItemType Directory -Force -Path $stageRoot | Out-Null
    $lockPath = Join-Path $stageRoot 'package.lock'
    try { $lock = [IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None') }
    catch { throw "Another packaging run holds $lockPath. Wait for it to finish." }

    New-Item -ItemType Directory -Force -Path $devSource, $releaseUnpack, $stageDev | Out-Null

    Write-Step '[1/7] Debug publish'
    Invoke-Tool 'dotnet' @('publish', $DesktopProj, '-c', 'Debug', '-o', $devSource, '--nologo')
    foreach ($extra in @('LICENSE', 'README.md')) {
        $path = Join-Path $Root $extra
        if (Test-Path -LiteralPath $path -PathType Leaf) { Copy-Item -LiteralPath $path -Destination $devSource -Force }
    }
    Write-BuildInfo $devSource 'Debug'
    Write-ReadmeText $devSource 'Debug'
    Invoke-PackageExtra $devSource 'Debug'
    Test-PackageContents $devSource $true

    Write-Step '[2/7] Release publish'
    Invoke-Tool 'dotnet' @('publish', $DesktopProj, '-c', 'Release', '-o', $releaseUnpack, '--nologo')
    Get-ChildItem -LiteralPath $releaseUnpack -Recurse -File -Filter '*.pdb' | Remove-Item -Force
    foreach ($extra in @('LICENSE', 'README.md')) {
        $path = Join-Path $Root $extra
        if (Test-Path -LiteralPath $path -PathType Leaf) { Copy-Item -LiteralPath $path -Destination $releaseUnpack -Force }
    }
    Write-BuildInfo $releaseUnpack 'Release'
    Write-ReadmeText $releaseUnpack 'Release'
    Invoke-PackageExtra $releaseUnpack 'Release'
    Test-PackageContents $releaseUnpack $false

    Write-Step '[3/7] Installer'
    if ($SkipInstaller) { Write-Info 'Installer skipped (-SkipInstaller).' }
    else {
        $iscc = Get-IsccPath
        if (-not $iscc) {
            Write-Warn 'Inno Setup (ISCC.exe) not found: skipping setup.exe, the zip is still produced. Install Inno Setup 6 or set the ISCC env var.'
        }
        else {
            $iss = Join-Path $Root "installer/$AppName.iss"
            Invoke-Tool $iscc @("/DMyAppVersion=$version", "/DMySourceDir=$releaseUnpack", "/DMyOutputDir=$stageRelease", $iss)
            if (-not (Test-Path -LiteralPath $releaseSetup -PathType Leaf)) {
                throw "Installer output missing: $releaseSetup"
            }
        }
    }

    Write-Step '[4/7] Manifest'
    Write-Manifest $releaseUnpack

    Write-Step '[5/7] Zip'
    New-Zip $devSource $devZip $devFolder
    New-Zip $releaseUnpack $releaseZip ''
    Test-PackageZip $devSource $devZip $devFolder
    Test-PackageZip $releaseUnpack $releaseZip ''

    Write-Step '[6/7] SHA256'
    $lines = @("$(Get-Sha256 $releaseZip) *$(Split-Path -Leaf $releaseZip)")
    if (Test-Path -LiteralPath $releaseSetup -PathType Leaf) {
        $lines += "$(Get-Sha256 $releaseSetup) *$(Split-Path -Leaf $releaseSetup)"
    }
    $lines += "$(Get-Sha256 $devZip) *$(Split-Path -Leaf $devZip)"
    $lines | Set-Content -LiteralPath $releaseSha -Encoding ASCII

    Write-Step '[7/7] Publish'
    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    Publish-PackageSet $Root $staging $dist
    Remove-ManagedPath $staging

    Write-Ok "Packaged $AppName $version"
    Write-Info "  dev     : $(Join-Path $dist ("dev/" + (Split-Path -Leaf $devZip)))"
    Write-Info "  unpack  : $(Join-Path $dist 'release/unpack')"
    Write-Info "  release : $(Join-Path $dist ("release/" + (Split-Path -Leaf $releaseZip)))"
    if (Test-Path -LiteralPath (Join-Path $dist "release/$(Split-Path -Leaf $releaseSetup)") -PathType Leaf) {
        Write-Info "  setup   : $(Join-Path $dist ("release/" + (Split-Path -Leaf $releaseSetup)))"
    }
    Write-Info "  sha256  : $(Join-Path $dist 'release/SHA256SUMS.txt')"
}
catch {
    Write-Host "[fail] Packaging failed; staging kept for inspection: $staging" -ForegroundColor Red
    throw
}
finally {
    if ($lock) { $lock.Dispose() }
}
