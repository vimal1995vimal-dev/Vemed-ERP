param(
    [string]$PublishPath = (Join-Path $PSScriptRoot "..\publish\VemedERP"),
    [int]$Port = 5080
)

$ErrorActionPreference = "Stop"
$apiDll = Join-Path $PublishPath "VemedERP.Api.dll"
if (-not (Test-Path $apiDll)) { throw "Published API not found. Run Deploy\Publish-Windows.ps1 first." }
if ([string]::IsNullOrWhiteSpace($env:ConnectionStrings__VemedDb)) {
    throw "Set ConnectionStrings__VemedDb in the process environment before starting."
}

$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "http://127.0.0.1:$Port"
Write-Host "Starting Vemed ERP on loopback port $Port. Keep this window running."
Write-Host "For temporary external pilot access, configure Cloudflare Tunnel to http://127.0.0.1:$Port."
dotnet $apiDll
