<#
.SYNOPSIS
Deploy Snack Quest to Azure App Service Linux Free (F1) at $0/month using Azure CLI.

.DESCRIPTION
Step-by-step zero-cost Azure deployment script for learning Microsoft Azure:
1. Verifies Azure CLI login (`az account show`)
2. Creates a Resource Group (`az group create`)
3. Creates a Free Linux App Service Plan (`az appservice plan create --sku F1 --is-linux`)
4. Creates a .NET 10 Web App (`az webapp create --runtime "DOTNETCORE:10.0"`)
5. Publishes Release artifacts (`dotnet publish`) and packages a Linux-compatible zip (forward-slash entries)
6. Deploys the zip (`az webapp deploy --type zip`)
7. Probes `/health` and prints the live HTTPS URL plus F1 free-tier reminders

.EXAMPLE
./scripts/deploy-azure.ps1 -Location southeastasia -AppName my-snack-quest-demo
#>
[CmdletBinding()]
param(
    [string]$ResourceGroup = "rg-snack-quest",
    [string]$Location = "eastus",
    [string]$PlanName = "asp-snack-quest-free",
    [string]$AppName = ""
)

$ErrorActionPreference = "Stop"

function Invoke-Step {
    param(
        [string]$Title,
        [string]$DisplayCommand,
        [scriptblock]$Action
    )

    Write-Host ""
    Write-Host "==> $Title" -ForegroundColor Cyan
    Write-Host "    $DisplayCommand" -ForegroundColor DarkGray
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        & $Action
        $exitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prevEap
    }
    if ($exitCode -ne 0) {
        throw "Command failed with exit code ${exitCode}: $DisplayCommand"
    }
}

function New-UnixPathZip {
    param(
        [string]$SourceDir,
        [string]$DestinationZip
    )

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    $resolvedRoot = (Resolve-Path $SourceDir).Path.TrimEnd('\', '/')
    $archive = [System.IO.Compression.ZipFile]::Open($DestinationZip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = Get-ChildItem -Path $resolvedRoot -File -Recurse
        foreach ($file in $files) {
            $relative = $file.FullName.Substring($resolvedRoot.Length + 1).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive,
                $file.FullName,
                $relative,
                [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }
}

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    Write-Host "Azure CLI ('az') was not found on PATH. Install it first: https://learn.microsoft.com/cli/azure/install-azure-cli" -ForegroundColor Red
    exit 1
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host ".NET SDK ('dotnet') was not found on PATH." -ForegroundColor Red
    exit 1
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$projectPath = Join-Path $repoRoot "src/SnackQuest/SnackQuest.csproj"
$publishDir = Join-Path $repoRoot "publish"
$zipPath = Join-Path $repoRoot "snack-quest-publish.zip"

if ([string]::IsNullOrWhiteSpace($AppName)) {
    $suffix = -join ((48..57 + 97..122) | Get-Random -Count 6 | ForEach-Object { [char]$_ })
    $AppName = "snack-quest-$suffix"
}

Write-Host "Snack Quest — Zero-Cost Azure App Service (F1) Deploy" -ForegroundColor Yellow
Write-Host "Resource Group : $ResourceGroup ($Location)"
Write-Host "App Service    : $PlanName (SKU: F1 Free Linux)"
Write-Host "Web App Name   : $AppName (Runtime: DOTNETCORE:10.0)"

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
    Write-Host "Azure CLI is not signed in. Run 'az login' first, then re-run ./scripts/deploy-azure.ps1." -ForegroundColor Red
    exit 1
}

$account = $accountJson | ConvertFrom-Json
Write-Host "    Signed in to subscription: $($account.name) ($($account.id))" -ForegroundColor Green

Invoke-Step `
    -Title "Step 2: Create Resource Group" `
    -DisplayCommand "az group create --name $ResourceGroup --location $Location" `
    -Action { az group create --name $ResourceGroup --location $Location --output none }

Invoke-Step `
    -Title "Step 3: Create Free Linux App Service Plan (F1 = `$0/month)" `
    -DisplayCommand "az appservice plan create --name $PlanName --resource-group $ResourceGroup --sku F1 --is-linux" `
    -Action { az appservice plan create --name $PlanName --resource-group $ResourceGroup --sku F1 --is-linux --output none }

Invoke-Step `
    -Title "Step 4: Create .NET 10 Web App" `
    -DisplayCommand "az webapp create --name $AppName --resource-group $ResourceGroup --plan $PlanName --runtime `"DOTNETCORE:10.0`"" `
    -Action { az webapp create --name $AppName --resource-group $ResourceGroup --plan $PlanName --runtime "DOTNETCORE:10.0" --output none }

try {
    if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }
    if (Test-Path $zipPath) { Remove-Item -Force $zipPath }

    Invoke-Step `
        -Title "Step 5: Publish .NET 10 Release build" `
        -DisplayCommand "dotnet publish `"$projectPath`" -c Release -o `"$publishDir`"" `
        -Action {
            # Guard against .NET 10.0.116 MSBuild parallel Copy StackOverflowException on Windows
            $env:MSBUILDCOPYTASKPARALLELISM = "1"
            dotnet publish $projectPath -c Release -o $publishDir
        }

    Write-Host ""
    Write-Host "==> Step 6: Package Linux-compatible zip archive (forward-slash paths)" -ForegroundColor Cyan
    Write-Host "    New-UnixPathZip -SourceDir `"$publishDir`" -DestinationZip `"$zipPath`"" -ForegroundColor DarkGray
    New-UnixPathZip -SourceDir $publishDir -DestinationZip $zipPath

    Invoke-Step `
        -Title "Step 7: Deploy zip package to Azure App Service" `
        -DisplayCommand "az webapp deploy --resource-group $ResourceGroup --name $AppName --src-path `"$zipPath`" --type zip" `
        -Action { az webapp deploy --resource-group $ResourceGroup --name $AppName --src-path $zipPath --type zip --output none }
}
finally {
    if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }
    if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
}

$liveUrl = "https://$AppName.azurewebsites.net"
$healthUrl = "$liveUrl/health"

Write-Host ""
Write-Host "==> Step 8: Probe /health endpoint (allowing F1 cold-start grace)" -ForegroundColor Cyan
Write-Host "    GET $healthUrl" -ForegroundColor DarkGray

$healthy = $false
for ($attempt = 1; $attempt -le 5; $attempt++) {
    try {
        $resp = Invoke-RestMethod -Uri $healthUrl -TimeoutSec 20
        if ($resp.status -eq "ok") {
            $healthy = $true
            break
        }
    }
    catch {
        Write-Host "    Attempt $attempt/5 waiting for F1 cold start..." -ForegroundColor DarkYellow
    }
    Start-Sleep -Seconds 6
}

Write-Host ""
if ($healthy) {
    Write-Host "Deployment verified! Open: $liveUrl" -ForegroundColor Green
}
else {
    Write-Host "Deployment finished, but /health is still warming up. Open in a browser shortly: $liveUrl" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "F1 Free Tier Reminders (`$0/month):" -ForegroundColor Yellow
Write-Host "  - 60 CPU minutes/day quota and shared 1 GB RAM; app sleeps when idle (cold start on next visit)."
Write-Host "  - Remove all created resources anytime with: ./scripts/cleanup-azure.ps1 -ResourceGroup $ResourceGroup"
