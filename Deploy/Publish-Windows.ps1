param(
    [string]$Configuration = "Release",
    [string]$OutputPath = (Join-Path $PSScriptRoot "..\publish\VemedERP")
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$frontend = Join-Path $repoRoot "Frontend"
$apiProject = Join-Path $repoRoot "Backend\VemedERP.Api\VemedERP.Api.csproj"
$wwwroot = Join-Path $repoRoot "Backend\VemedERP.Api\wwwroot"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw ".NET 8 SDK is required." }
if (-not (Get-Command npm -ErrorAction SilentlyContinue)) { throw "Node.js and npm are required." }
$nodeVersion = [version](node -p "process.versions.node")
if ($nodeVersion -lt [version]"22.12.0") { throw "Node.js 22.12.0 or later is required for the Vite 8 toolchain." }

Push-Location $frontend
try {
    if (Test-Path "package-lock.json") { npm ci } else { npm install }
    if ($LASTEXITCODE -ne 0) { throw "Frontend dependency installation failed." }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "Frontend build failed." }
}
finally { Pop-Location }

New-Item -ItemType Directory -Force -Path $wwwroot | Out-Null
Get-ChildItem -Force $wwwroot | Remove-Item -Recurse -Force
Copy-Item -Path (Join-Path $frontend "dist\*") -Destination $wwwroot -Recurse -Force

dotnet restore $apiProject
if ($LASTEXITCODE -ne 0) { throw ".NET restore failed." }
dotnet publish $apiProject -c $Configuration -o $OutputPath --no-restore
if ($LASTEXITCODE -ne 0) { throw ".NET publish failed." }

Write-Host "Publish completed: $OutputPath"
Write-Host "Before starting: configure ConnectionStrings__VemedDb and Bootstrap__Token as secure environment variables."
Write-Host "Do not commit production secrets or expose PostgreSQL port 5432 to the internet."
