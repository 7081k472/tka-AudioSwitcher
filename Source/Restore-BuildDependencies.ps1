$ErrorActionPreference = 'Stop'
$spec = Get-Content (Join-Path $PSScriptRoot 'BuildDependencies.json') -Raw | ConvertFrom-Json
$localSdk = Join-Path $PSScriptRoot '.tools/dotnet/dotnet.exe'
$installed = Get-Command dotnet -ErrorAction SilentlyContinue
if ($installed) {
    $found = & $installed.Source --list-sdks
    if ($found -match "^$([regex]::Escape($spec.SdkVersion)) ") { Write-Output "Installed SDK $($spec.SdkVersion) available. global.json selects it."; return }
}
if (Test-Path -LiteralPath $localSdk) { Write-Output "Local SDK: $localSdk"; return }
$metadata = Invoke-RestMethod $spec.SdkMetadataUrl
$sdkEntries = @($metadata.releases | ForEach-Object { $_.sdks; $_.sdk }) | Where-Object { $_.version -eq $spec.SdkVersion }
$file = @($sdkEntries | ForEach-Object files | Where-Object { $_.rid -eq 'win-x64' -and $_.name -match '\.zip$' }) | Select-Object -First 1
if (-not $file -or $file.url -notmatch '^https://(builds\.dotnet\.microsoft\.com|download\.visualstudio\.microsoft\.com)/' -or $file.hash -notmatch '^[a-fA-F0-9]{128}$') { throw 'Exact SDK with official SHA-512 not found.' }
$tools = Join-Path $PSScriptRoot '.tools'; New-Item -ItemType Directory -Path $tools -Force | Out-Null
$archive = Join-Path $tools "dotnet-sdk-$($spec.SdkVersion)-win-x64.zip"
if (-not (Test-Path -LiteralPath $archive)) { Invoke-WebRequest $file.url -OutFile $archive }
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA512).Hash -ne $file.hash) { throw 'SDK checksum mismatch; downloaded file retained for diagnosis.' }
Expand-Archive -LiteralPath $archive -DestinationPath (Join-Path $tools 'dotnet')
$file | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $tools 'sdk-download-evidence.json') -Encoding utf8
Write-Output "SDK extracted locally: $localSdk"
