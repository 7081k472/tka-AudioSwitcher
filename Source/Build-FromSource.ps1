#requires -Version 7
# Builds the portable app from the public source: restores the pinned .NET SDK into .tools (checked with its official SHA-512) if needed,
# then publishes a self-contained win-x64 executable to out\Portable. Pass -Verify to run the built-in self-test.
# (The release pipeline with manual, installer and packaging is private and not part of the repository.)
param([string]$Output = (Join-Path $PSScriptRoot 'out'), [switch]$Verify)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Restore-BuildDependencies.ps1')
$local = Join-Path $PSScriptRoot '.tools/dotnet/dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $local) { $local } else { (Get-Command dotnet).Source }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.tools/nuget-packages'
$portable = Join-Path $Output 'Portable'
& $dotnet publish (Join-Path $PSScriptRoot 'AudioSwitcher/AudioSwitcher.csproj') -c Release -r win-x64 --self-contained true -o $portable -p:RuntimeFrameworkVersion=10.0.15 -nologo
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
Copy-Item (Join-Path $PSScriptRoot 'tka-AudioSwitcher.default.json') $portable -Force
Write-Output "Built: $(Join-Path $portable 'tka-AudioSwitcher.exe')"
if ($Verify) {
    $report = Join-Path $Output 'verification'; New-Item -ItemType Directory -Force $report | Out-Null
    $process = Start-Process (Join-Path $portable 'tka-AudioSwitcher.exe') -ArgumentList '--verify', "`"$report`"" -PassThru -Wait
    $result = Get-Content (Join-Path $report 'verification.json') -Raw | ConvertFrom-Json
    Write-Output "Self-test: $(@($result.results | Where-Object passed).Count) of $(@($result.results).Count) passed."
    if ($process.ExitCode -or -not $result.passed) { throw 'Self-test failed' }
}
