param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$apiProject = Join-Path $repoRoot "Backend\VemedERP.Api\VemedERP.Api.csproj"

if ([string]::IsNullOrWhiteSpace($env:ConnectionStrings__VemedDb)) {
    throw "Set ConnectionStrings__VemedDb to your PostgreSQL connection string before running migrations."
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET 8 SDK is required."
}

Push-Location $repoRoot
try {
    $tool = dotnet tool list --global
    if ($LASTEXITCODE -ne 0) { throw "Unable to inspect global .NET tools." }
    if ($tool -notmatch "dotnet-ef") {
        dotnet tool install --global dotnet-ef --version 8.0.11
        if ($LASTEXITCODE -ne 0) { throw "Unable to install dotnet-ef 8.0.11." }
    }

    dotnet ef database update --project $apiProject --startup-project $apiProject
    if ($LASTEXITCODE -ne 0) { throw "PostgreSQL migration failed. Review the error and database backup before retrying." }
    Write-Host "PostgreSQL schema migrations applied successfully."
}
finally {
    Pop-Location
}
