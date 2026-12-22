# Перенос Users из auction в auth. См. docker/scripts/README.md — порядок шагов.
param(
    [string]$Container = "postgres-sql",
    [string]$User = "testUser",
    [string]$AuthDatabase = "auth"
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$sqlPath = Join-Path $scriptDir "migrate-users.sql"

if (-not (Test-Path $sqlPath)) {
    throw "Не найден $sqlPath"
}

Write-Host "Выполняю migrate-users.sql в базе $AuthDatabase контейнера $Container..."
Get-Content -Raw $sqlPath | docker exec -i $Container psql -U $User -d $AuthDatabase -v ON_ERROR_STOP=1