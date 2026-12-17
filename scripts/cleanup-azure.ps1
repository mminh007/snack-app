<#
.SYNOPSIS
Delete the Snack Quest Azure Resource Group to remove all deployed demo resources.

.EXAMPLE
./scripts/cleanup-azure.ps1 -ResourceGroup rg-snack-quest
#>
[CmdletBinding()]
param(
    [string]$ResourceGroup = "rg-snack-quest"
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    Write-Host "Azure CLI ('az') was not found on PATH." -ForegroundColor Red
    exit 1
}

Write-Host "==> Verifying Azure CLI login..." -ForegroundColor Cyan
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
try {
    az account show --output none 2>$null
    $azExitCode = $LASTEXITCODE
}
finally {
    $ErrorActionPreference = $prevEap
}

if ($azExitCode -ne 0) {
    Write-Host "Azure CLI is not signed in. Run 'az login' first." -ForegroundColor Red
    exit 1
}

Write-Host "==> Deleting resource group '$ResourceGroup' (confirmation prompt follows)..." -ForegroundColor Yellow
Write-Host "    az group delete --name $ResourceGroup" -ForegroundColor DarkGray
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
try {
    az group delete --name $ResourceGroup
    $deleteExitCode = $LASTEXITCODE
}
finally {
    $ErrorActionPreference = $prevEap
}

if ($deleteExitCode -ne 0) {
    throw "Failed to delete resource group '$ResourceGroup' (exit code $deleteExitCode)."
}
