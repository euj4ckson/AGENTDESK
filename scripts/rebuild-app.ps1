param(
    [switch]$Run
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$runningApp = Get-Process PCHomeAgent.App -ErrorAction SilentlyContinue

if ($null -ne $runningApp) {
    Write-Host "Encerrando instancia em execucao do PCHomeAgent.App..."
    $runningApp | Stop-Process -Force
    Start-Sleep -Milliseconds 500
}

Write-Host "Compilando solucao..."
dotnet build (Join-Path $repoRoot "PCHomeAgent.sln")

if (-not $Run) {
    return
}

Write-Host "Iniciando app..."
dotnet run --project (Join-Path $repoRoot "src\PCHomeAgent.App\PCHomeAgent.App.csproj")
