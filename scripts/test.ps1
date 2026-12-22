[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug'
)
. (Join-Path $PSScriptRoot '_common.ps1')

Write-Step "build tests ($Configuration)"
Invoke-Tool 'dotnet' @('build', $TestsProj, '-c', $Configuration, '--nologo')
$testExe = Get-ChildItem -LiteralPath (Join-Path $Root "tests/$AppName.Tests/bin/$Configuration") -Filter "$AppName.Tests.exe" -Recurse -File |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $testExe) { throw "Test executable not found under tests/$AppName.Tests/bin/$Configuration" }
Write-Step 'run console assertions'
& $testExe.FullName
if ($LASTEXITCODE -ne 0) { throw "Tests failed with exit code $LASTEXITCODE" }
Write-Ok 'Tests passed.'
