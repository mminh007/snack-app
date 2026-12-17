<#
.SYNOPSIS
One-time $0/month setup for Azure Static Web Apps (Free) hosting Snack Quest + .NET 10 Managed Functions.

.DESCRIPTION
Creates a Free-tier Azure Static Web App ($0/month, no App Service F1 quota required)
and prints the deployment token for GitHub Actions (.github/workflows/deploy-azure-swa.yml):

1. Verifies Azure CLI login (`az account show`)
2. Creates Resource Group (`rg-snack-quest-swa`)
3. Creates or reuses Azure Static Web App (`--sku Free`, default region `eastasia`)
4. Retrieves the SWA deployment token (`AZURE_STATIC_WEB_APPS_API_TOKEN`) and default HTTPS hostname

.EXAMPLE
./scripts/setup-azure-swa.ps1 -Location eastasia
#>
[CmdletBinding()]
param(
    [string]$ResourceGroup = "rg-snack-quest-swa",
    [ValidateSet("eastasia", "westeurope", "eastus2", "centralus", "westus2")]
    [string]$Location = "eastasia",
    [string]$AppName = "swa-snack-quest",
    [string]$GitHubOwner = "mminh007",
    [string]$GitHubRepo = "snack-app"
)

$ErrorActionPreference = "Stop"

function Invoke-AzCommand {
    param(
        [string]$DisplayCommand,
        [scriptblock]$Action
    )

    Write-Host "    $DisplayCommand" -ForegroundColor DarkGray
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = & $Action
        $exitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prevEap
    }

    if ($exitCode -ne 0) {
        throw "Azure CLI command failed (exit code ${exitCode}): $DisplayCommand"
    }

    return $output
}

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    Write-Host "Azure CLI ('az') was not found on PATH. Install it first: https://learn.microsoft.com/cli/azure/install-azure-cli" -ForegroundColor Red
    exit 1
}

Write-Host "Snack Quest — Zero-Cost Azure Static Web Apps (Free) Setup" -ForegroundColor Yellow

Write-Host ""
Write-Host "==> Step 1: Verify Azure CLI authentication" -ForegroundColor Cyan
Write-Host "    az account show" -ForegroundColor DarkGray
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
try {
    $accountJson = az account show 2>$null
    $azExitCode = $LASTEXITCODE
}
finally {
    $ErrorActionPreference = $prevEap
}

if ($azExitCode -ne 0) {
    Write-Host "Azure CLI is not signed in. Run 'az login' first, then re-run ./scripts/setup-azure-swa.ps1." -ForegroundColor Red
    exit 1
}

$account = $accountJson | ConvertFrom-Json
Write-Host "    Subscription : $($account.name) ($($account.id))" -ForegroundColor Green

Write-Host ""
Write-Host "==> Step 2: Ensure Resource Group exists" -ForegroundColor Cyan
Invoke-AzCommand `
    -DisplayCommand "az group create --name $ResourceGroup --location $Location" `
    -Action { az group create --name $ResourceGroup --location $Location --output none } | Out-Null

Write-Host ""
Write-Host "==> Step 3: Create or reuse Azure Static Web App (SKU: Free = `$0/month)" -ForegroundColor Cyan
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
try {
    $existingJson = az staticwebapp show --name $AppName --resource-group $ResourceGroup --output json 2>$null
    $showExitCode = $LASTEXITCODE
}
finally {
    $ErrorActionPreference = $prevEap
}

if ($showExitCode -eq 0 -and $existingJson) {
    $swa = $existingJson | ConvertFrom-Json
    Write-Host "    Reusing existing Static Web App: $AppName" -ForegroundColor Green
}
else {
    $swa = (Invoke-AzCommand `
        -DisplayCommand "az staticwebapp create --name $AppName --resource-group $ResourceGroup --location $Location --sku Free" `
        -Action { az staticwebapp create --name $AppName --resource-group $ResourceGroup --location $Location --sku Free --output json }) | ConvertFrom-Json
    Write-Host "    Created Static Web App: $AppName" -ForegroundColor Green
}

Write-Host ""
Write-Host "==> Step 4: Retrieve Static Web Apps deployment token" -ForegroundColor Cyan
$token = (Invoke-AzCommand `
    -DisplayCommand "az staticwebapp secrets list --name $AppName --resource-group $ResourceGroup --query properties.apiKey -o tsv" `
    -Action { az staticwebapp secrets list --name $AppName --resource-group $ResourceGroup --query properties.apiKey -o tsv }) | Out-String
$token = $token.Trim()

$liveUrl = "https://$($swa.defaultHostname)"

Write-Host ""
Write-Host "Azure Static Web App Setup Complete! (SKU: Free = `$0/month)" -ForegroundColor Green
Write-Host "Live URL (after workflow runs): $liveUrl" -ForegroundColor Cyan
Write-Host ""
Write-Host "Add this 1 Repository Secret in GitHub:" -ForegroundColor Yellow
Write-Host "  URL: https://github.com/$GitHubOwner/$GitHubRepo/settings/secrets/actions"
Write-Host "    AZURE_STATIC_WEB_APPS_API_TOKEN = $token"
Write-Host ""
Write-Host "Then push to 'main' or run 'Deploy Snack Quest to Azure Static Web Apps (Free)' in GitHub Actions!" -ForegroundColor Cyan
Write-Host "Remove all SWA resources anytime with: ./scripts/cleanup-azure.ps1 -ResourceGroup $ResourceGroup" -ForegroundColor DarkGray
