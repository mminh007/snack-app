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

Write-Host "==> Verifying Azure CLI login..." -ForegroundColor Cyan
az account show --output none
if ($LASTEXITCODE -ne 0) {
    Write-Error "Azure CLI is not signed in. Run 'az login' first."
    exit 1
}

Write-Host "==> Deleting resource group '$ResourceGroup' (confirmation prompt follows)..." -ForegroundColor Yellow
Write-Host "    az group delete --name $ResourceGroup" -ForegroundColor DarkGray
az group delete --name $ResourceGroup
