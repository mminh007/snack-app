# Snack Quest (`ms-azure`)

A zero-cost Microsoft Azure learning demo built with **ASP.NET Core (`.NET 10 LTS`) Controller Web API**, **HTML5/CSS3**, **jQuery (`$.get()`)**, and **9 locally saved food illustrations** — designed to deploy to **Azure App Service Free (`F1`)** at **$0/month** via Azure CLI.

## Features

- **Immutable 9-Item Snack Catalog:** 3 **Savory**, 3 **Sweet**, and 3 **Drinks** items stored in-memory (`ImmutableArray<Snack>`) with no database, no login, and no runtime AI API calls.
- **Read-Only HTTP `GET` API:**
  - `GET /api/snacks?category=all|savory|sweet|drinks` — returns filtered snacks and category counts.
  - `GET /api/snacks/surprise?category=...&excludeId=...` — picks a random snack from the active category (avoiding immediate repeats).
  - `GET /health` — liveness probe (`{ "status": "ok" }`).
- **Cream & Orange Card UI:** Responsive rounded cards, category filter pills with live counts, and **Surprise Me!** grid highlight with smooth scroll (plus **Clear**, card-click, or `Esc` to release the highlight).

## Project Layout

```text
├── SnackQuest.sln
├── src/SnackQuest/          # .NET 10 Controller Web API + wwwroot/ frontend & 9 PNG illustrations
├── tests/SnackQuest.Tests/  # xUnit unit + WebApplicationFactory integration tests
├── scripts/
│   ├── deploy-azure.ps1     # Step-by-step $0 Azure App Service F1 Linux CLI deploy
│   └── cleanup-azure.ps1    # Delete Azure resource group cleanly
└── docs/
    ├── README.md
    └── architecture.md      # Living system architecture & contracts
```

## Local Quickstart

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download) (and [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) for cloud deployment).

```powershell
# 1. Run all unit & integration tests
$env:MSBUILDCOPYTASKPARALLELISM = "1"
dotnet test

# 2. Run the app locally
dotnet run --project src/SnackQuest/SnackQuest.csproj
```

*(Note: Setting `MSBUILDCOPYTASKPARALLELISM=1` avoids a `.NET SDK 10.0.116` MSBuild parallel `Copy` task stack overflow on Windows during `dotnet test` and `dotnet publish`; `scripts/deploy-azure.ps1` sets this automatically.)*

## Zero-Cost Azure Deployment (`App Service F1`)

1. Sign in to Azure:
   ```powershell
   az login
   ```
2. Deploy to **App Service Linux Free (`F1`, `$0/month`)**:
   ```powershell
   ./scripts/deploy-azure.ps1 -Location eastus
   ```
   *(Pass `-AppName <unique-name>` if you want a specific `https://<app-name>.azurewebsites.net` hostname.)*
3. Clean up all Azure resources when done:
   ```powershell
   ./scripts/cleanup-azure.ps1
   ```

> **Free Tier (`F1`) Limits:** 60 CPU minutes/day, shared 1 GB RAM, and automatic idle sleep (expect a short cold start after inactivity).

## Documentation

- [Documentation Index](./docs/README.md)
- [System Architecture](./docs/architecture.md)
