# Optional: exposes ONLY the read-only catalog, never the admin or phone API.
param([Parameter(Mandatory=$true)][string]$Hostname)
$ErrorActionPreference = 'Stop'
if ($Hostname -notmatch '^(?=.{1,253}$)[a-zA-Z0-9](?:[a-zA-Z0-9.-]*[a-zA-Z0-9])?\.[a-zA-Z]{2,63}$') { throw 'Enter a DNS hostname only.' }
$ConfigPath = Join-Path $PSScriptRoot 'server\appsettings.json'
$Config = Get-Content $ConfigPath -Raw | ConvertFrom-Json
$Proxy = Join-Path $PSScriptRoot 'public-proxy'
New-Item -ItemType Directory -Force -Path $Proxy | Out-Null
$Caddy = Join-Path $Proxy 'caddy.exe'
$CaddyVersion = '2.11.7'
$CaddyArchiveSha256 = '0a1edc0b799512051c57071ce0e798d3f2cf67dc98171366f1d2b326072e3b06'
$CaddyExeSha256 = '5f93a9bd555f3aac9d33af2756ba14b3519d8cca4ffd55256bdaeab444c9db2a'
$CaddyArchive = Join-Path $Proxy "caddy-$CaddyVersion-windows_amd64.zip"
$CaddyExtract = Join-Path $Proxy "caddy-$CaddyVersion-extract"
function Test-CaddyFileHash([string]$Path, [string]$ExpectedSha256) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -eq $ExpectedSha256
}
try {
    if (-not (Test-CaddyFileHash -Path $Caddy -ExpectedSha256 $CaddyExeSha256)) {
        $CaddyUrl = "https://github.com/caddyserver/caddy/releases/download/v$CaddyVersion/caddy_$($CaddyVersion)_windows_amd64.zip"
        Write-Host "Downloading pinned Caddy $CaddyVersion for Windows x64 from the official GitHub release..."
        Invoke-WebRequest -UseBasicParsing -Uri $CaddyUrl -OutFile $CaddyArchive
        if (-not (Test-CaddyFileHash -Path $CaddyArchive -ExpectedSha256 $CaddyArchiveSha256)) {
            throw 'The downloaded Caddy archive failed SHA-256 verification. No proxy executable was installed.'
        }
        if (Test-Path -LiteralPath $CaddyExtract) { Remove-Item -LiteralPath $CaddyExtract -Recurse -Force }
        Expand-Archive -LiteralPath $CaddyArchive -DestinationPath $CaddyExtract -Force
        $DownloadedCaddy = Join-Path $CaddyExtract 'caddy.exe'
        if (-not (Test-Path -LiteralPath $DownloadedCaddy -PathType Leaf)) {
            throw 'The verified Caddy archive does not contain caddy.exe.'
        }
        if (-not (Test-CaddyFileHash -Path $DownloadedCaddy -ExpectedSha256 $CaddyExeSha256)) {
            throw 'The extracted Caddy executable failed SHA-256 verification. No proxy executable was installed.'
        }
        Stop-ScheduledTask -TaskName 'Home Library Public Catalog' -ErrorAction SilentlyContinue
        try {
            Move-Item -LiteralPath $DownloadedCaddy -Destination $Caddy -Force
        } catch {
            throw 'Could not replace public proxy caddy.exe. Stop the Home Library Public Catalog task and rerun setup.'
        }
    }
} finally {
    if (Test-Path -LiteralPath $CaddyArchive) { Remove-Item -LiteralPath $CaddyArchive -Force }
    if (Test-Path -LiteralPath $CaddyExtract) { Remove-Item -LiteralPath $CaddyExtract -Recurse -Force }
}
$ProxyData = Join-Path $env:ProgramData 'HomeLibraryNative\public-proxy'
New-Item -ItemType Directory -Force -Path $ProxyData | Out-Null
& icacls.exe $ProxyData /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' '*S-1-5-19:(OI)(CI)M' /T | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not secure the public proxy folder.' }
& icacls.exe $Proxy /grant '*S-1-5-19:(OI)(CI)RX' /T | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not grant proxy read/execute access.' }
$Caddyfile = Join-Path $Proxy 'Caddyfile'
@"
{
    admin off
}
${Hostname} {
    reverse_proxy 127.0.0.1:$($Config.Library.CatalogPort)
}
"@ | Set-Content $Caddyfile -Encoding ASCII
$Runner = Join-Path $Proxy 'Run-PublicProxy.ps1'
@'
$ErrorActionPreference = 'Stop'
$env:APPDATA = Join-Path $env:ProgramData 'HomeLibraryNative\public-proxy'
$env:LOCALAPPDATA = $env:APPDATA
& (Join-Path $PSScriptRoot 'caddy.exe') run --config (Join-Path $PSScriptRoot 'Caddyfile') --adapter caddyfile
exit $LASTEXITCODE
'@ | Set-Content $Runner -Encoding UTF8
& $Caddy validate --config $Caddyfile --adapter caddyfile
if ($LASTEXITCODE -ne 0) { throw 'Public proxy configuration is invalid.' }
$Config.Library.PublicCatalogOrigin = "https://${Hostname}"
$Config | ConvertTo-Json -Depth 6 | Set-Content $ConfigPath -Encoding UTF8
$Action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument ('-NoProfile -ExecutionPolicy RemoteSigned -File "' + $Runner + '"')
$Trigger = New-ScheduledTaskTrigger -AtStartup
$Principal = New-ScheduledTaskPrincipal -UserId 'NT AUTHORITY\LOCAL SERVICE' -LogonType ServiceAccount
$Settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) -StartWhenAvailable
Stop-ScheduledTask -TaskName 'Home Library Public Catalog' -ErrorAction SilentlyContinue
Register-ScheduledTask -TaskName 'Home Library Public Catalog' -Action $Action -Trigger $Trigger -Principal $Principal -Settings $Settings -Force | Out-Null
Get-NetFirewallRule -DisplayName 'Home Library public catalog' -ErrorAction SilentlyContinue | Remove-NetFirewallRule
New-NetFirewallRule -DisplayName 'Home Library public catalog' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 80,443 -Program $Caddy -Profile Private,Public | Out-Null
Restart-Service HomeLibraryNative
Start-ScheduledTask -TaskName 'Home Library Public Catalog'
Write-Host "Public origin: https://${Hostname}"
Write-Host 'Forward router TCP 80 and 443 to this computer. Caddy needs these ports available to issue/renew browser-trusted certificates.'
Write-Host 'After HTTPS works from a phone on cellular, use the admin Share catalog QR button. Sharing stays disabled until you explicitly create the link.'
Write-Host 'Native phones continue connecting directly to 7443. Friends see books only; they cannot edit or view borrowers and loans.'
