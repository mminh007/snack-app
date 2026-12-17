<#
.SYNOPSIS
One-time $0/month setup for passwordless GitHub Actions + Azure OIDC deployment to App Service Free (F1).

.DESCRIPTION
Keeps scripts/deploy-azure.ps1 untouched and configures Microsoft Entra ID OpenID Connect (OIDC)
so GitHub Actions can deploy Snack Quest to Azure App Service Linux F1 without storing any
static passwords, client secrets, or publish profiles:

1. Verifies Azure CLI login (`az account show`)
2. Ensures Resource Group, App Service Plan (`--sku F1 --is-linux`), and .NET 10 Web App exist ($0)
3. Creates or reuses an Entra ID App Registration + Service Principal (Entra ID Free = $0)
4. Adds a Federated Identity Credential trusting GitHub repo branch (default: mminh007/snack-app:main)
5. Assigns least-privilege RBAC role `Website Contributor` scoped strictly to the Resource Group
6. Prints the 3 GitHub Secrets and 1 GitHub Variable to add in GitHub repository settings

.EXAMPLE
./scripts/setup-github-oidc.ps1 -Location eastus -AppName my-snack-quest-demo
#>
[CmdletBinding()]
param(
    [string]$ResourceGroup = "rg-snack-quest",
    [string]$Location = "eastus",
    [string]$PlanName = "asp-snack-quest-free",
    [string]$AppName = "",
    [string]$GitHubOwner = "mminh007",
    [string]$GitHubRepo = "snack-app",
    [string]$GitHubBranch = "main",
    [string]$EntraAppDisplayName = "snack-quest-github-oidc"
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

Write-Host "Snack Quest — Zero-Cost GitHub Actions + Azure OIDC Setup" -ForegroundColor Yellow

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
    Write-Host "Azure CLI is not signed in. Run 'az login' first, then re-run ./scripts/setup-github-oidc.ps1." -ForegroundColor Red
    exit 1
}

$account = $accountJson | ConvertFrom-Json
$subscriptionId = $account.id
$tenantId = $account.tenantId
Write-Host "    Subscription : $($account.name) ($subscriptionId)" -ForegroundColor Green
Write-Host "    Tenant ID    : $tenantId" -ForegroundColor Green

if ([string]::IsNullOrWhiteSpace($AppName)) {
    $suffix = -join ((48..57 + 97..122) | Get-Random -Count 6 | ForEach-Object { [char]$_ })
    $AppName = "snack-quest-$suffix"
}

Write-Host ""
Write-Host "==> Step 2: Ensure $0 Azure App Service Free (F1) resources exist" -ForegroundColor Cyan
Invoke-AzCommand `
    -DisplayCommand "az group create --name $ResourceGroup --location $Location" `
    -Action { az group create --name $ResourceGroup --location $Location --output none } | Out-Null

Invoke-AzCommand `
    -DisplayCommand "az appservice plan create --name $PlanName --resource-group $ResourceGroup --sku F1 --is-linux" `
    -Action { az appservice plan create --name $PlanName --resource-group $ResourceGroup --sku F1 --is-linux --output none } | Out-Null

Invoke-AzCommand `
    -DisplayCommand "az webapp create --name $AppName --resource-group $ResourceGroup --plan $PlanName --runtime `"DOTNETCORE:10.0`"" `
    -Action { az webapp create --name $AppName --resource-group $ResourceGroup --plan $PlanName --runtime "DOTNETCORE:10.0" --output none } | Out-Null

Write-Host ""
Write-Host "==> Step 3: Create or reuse Microsoft Entra ID App Registration (Free tier = `$0)" -ForegroundColor Cyan
$existingApps = (Invoke-AzCommand `
    -DisplayCommand "az ad app list --display-name $EntraAppDisplayName" `
    -Action { az ad app list --display-name $EntraAppDisplayName --output json }) | ConvertFrom-Json

if ($existingApps -and $existingApps.Count -gt 0) {
    $clientId = $existingApps[0].appId
    $appObjectId = $existingApps[0].id
    Write-Host "    Reusing existing App Registration: $EntraAppDisplayName ($clientId)" -ForegroundColor Green
}
else {
    $createdApp = (Invoke-AzCommand `
        -DisplayCommand "az ad app create --display-name $EntraAppDisplayName" `
        -Action { az ad app create --display-name $EntraAppDisplayName --output json }) | ConvertFrom-Json
    $clientId = $createdApp.appId
    $appObjectId = $createdApp.id
    Write-Host "    Created App Registration: $EntraAppDisplayName ($clientId)" -ForegroundColor Green
}

Write-Host ""
Write-Host "==> Step 4: Ensure Service Principal exists" -ForegroundColor Cyan
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
try {
    $spJson = az ad sp show --id $clientId 2>$null
    $spExitCode = $LASTEXITCODE
}
finally {
    $ErrorActionPreference = $prevEap
}

if ($spExitCode -eq 0 -and $spJson) {
    $sp = $spJson | ConvertFrom-Json
    Write-Host "    Reusing existing Service Principal: $($sp.id)" -ForegroundColor Green
}
else {
    $sp = (Invoke-AzCommand `
        -DisplayCommand "az ad sp create --id $clientId" `
        -Action { az ad sp create --id $clientId --output json }) | ConvertFrom-Json
    Write-Host "    Created Service Principal: $($sp.id)" -ForegroundColor Green
}

Write-Host ""
Write-Host "==> Step 5: Configure OIDC Federated Identity Credential for GitHub Actions" -ForegroundColor Cyan
$credentialName = "github-$GitHubBranch-deploy"
$subject = "repo:${GitHubOwner}/${GitHubRepo}:ref:refs/heads/${GitHubBranch}"

$existingCreds = (Invoke-AzCommand `
    -DisplayCommand "az ad app federated-credential list --id $appObjectId" `
    -Action { az ad app federated-credential list --id $appObjectId --output json }) | ConvertFrom-Json

$hasCred = $false
if ($existingCreds) {
    $hasCred = @($existingCreds | Where-Object { $_.name -eq $credentialName -or $_.subject -eq $subject }).Count -gt 0
}

if ($hasCred) {
    Write-Host "    Federated credential already exists for subject: $subject" -ForegroundColor Green
}
else {
    $credPayload = @{
        name        = $credentialName
        issuer      = "https://token.actions.githubusercontent.com"
        subject     = $subject
        description = "Allow GitHub Actions on ${GitHubOwner}/${GitHubRepo} (${GitHubBranch}) to deploy Snack Quest via OIDC"
        audiences   = @("api://AzureADTokenExchange")
    } | ConvertTo-Json -Depth 4

    $tempCredFile = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "snack-quest-oidc-cred-$([guid]::NewGuid().ToString('N')).json")
    try {
        [System.IO.File]::WriteAllText($tempCredFile, $credPayload, (New-Object System.Text.UTF8Encoding($false)))
        Invoke-AzCommand `
            -DisplayCommand "az ad app federated-credential create --id $appObjectId --parameters @$tempCredFile" `
            -Action { az ad app federated-credential create --id $appObjectId --parameters "@$tempCredFile" --output none } | Out-Null
        Write-Host "    Created federated credential for subject: $subject" -ForegroundColor Green
    }
    finally {
        if (Test-Path $tempCredFile) { Remove-Item -Force $tempCredFile }
    }
}

Write-Host ""
Write-Host "==> Step 6: Assign least-privilege RBAC role (Website Contributor on Resource Group)" -ForegroundColor Cyan
$rgScope = "/subscriptions/$subscriptionId/resourceGroups/$ResourceGroup"
Invoke-AzCommand `
    -DisplayCommand "az role assignment create --assignee-object-id $($sp.id) --assignee-principal-type ServicePrincipal --role `"Website Contributor`" --scope $rgScope" `
    -Action {
        az role assignment create `
            --assignee-object-id $sp.id `
            --assignee-principal-type ServicePrincipal `
            --role "Website Contributor" `
            --scope $rgScope `
            --output none
    } | Out-Null

Write-Host ""
Write-Host "OIDC Setup Complete! (Total Azure cost: `$0/month on F1 + Entra ID Free)" -ForegroundColor Green
Write-Host ""
Write-Host "Add these 3 Repository Secrets in GitHub:" -ForegroundColor Yellow
Write-Host "  URL: https://github.com/$GitHubOwner/$GitHubRepo/settings/secrets/actions"
Write-Host "    AZURE_CLIENT_ID       = $clientId"
Write-Host "    AZURE_TENANT_ID       = $tenantId"
Write-Host "    AZURE_SUBSCRIPTION_ID = $subscriptionId"
Write-Host ""
Write-Host "Add this 1 Repository Variable in GitHub (Variables tab):" -ForegroundColor Yellow
Write-Host "  URL: https://github.com/$GitHubOwner/$GitHubRepo/settings/variables/actions"
Write-Host "    AZURE_WEBAPP_NAME     = $AppName"
Write-Host ""
Write-Host "Then push to '$GitHubBranch' or trigger 'Deploy Snack Quest to Azure (F1 OIDC)' in GitHub Actions!" -ForegroundColor Cyan
Write-Host "Target URL after deploy: https://$AppName.azurewebsites.net" -ForegroundColor Cyan
