#requires -Version 7
# Builds the portable app from this repository: restores the pinned .NET SDK (checked with its official SHA-512) if needed,
# then publishes a self-contained win-x64 executable to artifacts/Portable. Pass -Verify to run the built-in self-test.
param([string]$Output = (Join-Path $PSScriptRoot 'artifacts'), [switch]$Verify)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'Source'
& (Join-Path $source 'Restore-BuildDependencies.ps1')
$local = Join-Path $source 'Tools/dotnet/dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $local) { $local } else { (Get-Command dotnet).Source }
$portable = Join-Path $Output 'Portable'
& $dotnet publish (Join-Path $source 'AudioSwitcher/AudioSwitcher.csproj') -c Release -o $portable -nologo
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
Copy-Item (Join-Path $source 'tka-AudioSwitcher.default.json') $portable -Force
Write-Output "Built: $(Join-Path $portable 'tka-AudioSwitcher.exe')"
if ($Verify) {
    $report = Join-Path $Output 'verification'; New-Item -ItemType Directory -Force $report | Out-Null
    $process = Start-Process (Join-Path $portable 'tka-AudioSwitcher.exe') -ArgumentList '--verify', "`"$report`"" -PassThru -Wait
    $result = Get-Content (Join-Path $report 'verification.json') -Raw | ConvertFrom-Json
    Write-Output "Self-test: $(@($result.results | Where-Object passed).Count) of $(@($result.results).Count) passed."
    if ($process.ExitCode -or -not $result.passed) { throw 'Self-test failed' }
}
