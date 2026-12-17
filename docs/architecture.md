# Architecture — `ms-azure` (`Snack Quest`)

> **Living Architecture Document** — Last Updated: `2026-12-17`  
> Concise high-level overview of system boundaries, module responsibilities, data/execution flows, and key contracts.

---

## 1. System Context & Boundaries

```mermaid
flowchart LR
    Browser["Visitor Browser (HTML/CSS + jQuery $.get)"] -->|"GET / & /images/*.png & /lib/jquery/*"| StaticFiles["ASP.NET Core Static Files (wwwroot)"]
    Browser -->|"GET /api/snacks, /api/snacks/surprise, /health"| Controllers["Controller Web API (.NET 10)"]
    Controllers --> Service["SnackService (ISnackService)"]
    Service --> Catalog["SnackCatalog (ImmutableArray&lt;Snack&gt;, 9 items)"]
```

| Boundary / Interface | Direction | Contract / Protocol |
|---|---|---|
| Browser UI (`GET /`) | Inbound | Static HTML5 + CSS3 + local jQuery 3.7.1 (`$.get()`) |
| `GET /api/snacks?category=...` | Inbound | Read-only JSON: `{ activeCategory, counts: { all, savory, sweet, drinks }, items[] }`; `400` on invalid category |
| `GET /api/snacks/surprise?category=...&excludeId=...` | Inbound | Read-only JSON: `{ activeCategory, snack }`; picks randomly in active category avoiding `excludeId` when pool > 1; `400` on invalid category |
| `GET /health` | Inbound | Liveness check returning `200 OK` `{ "status": "ok" }` |
| Persistence / External AI / Auth | None | Strictly immutable in-memory catalog (`ImmutableArray<Snack>`); zero database, zero login, zero runtime AI API calls |

---

## 2. Module & Directory Map

| Path | Responsibility | Key Entrypoints |
|---|---|---|
| `src/SnackQuest/Program.cs` | DI (`ISnackService` singleton) and HTTP middleware (`UseDefaultFiles`, `UseStaticFiles`, `MapControllers`) | `Program` |
| `src/SnackQuest/Controllers/` | Read-only HTTP `GET` MVC controllers | `SnacksController`, `HealthController` |
| `src/SnackQuest/Models/` | Immutable DTOs & category validation (`all`, `savory`, `sweet`, `drinks`) | `Snack`, `SnackCategory`, `CategoryCounts`, `SnackListResponse`, `SurpriseResponse` |
| `src/SnackQuest/Data/` | Immutable 9-item snack catalog (3 per category) | `SnackCatalog.Items` |
| `src/SnackQuest/Services/` | Category filtering, precomputed counts, repeat-aware random selection | `ISnackService`, `SnackService` |
| `src/SnackQuest/wwwroot/` | Cream-and-orange UI, vendored jQuery, 9 local PNG food illustrations, `staticwebapp.config.json` | `index.html`, `css/styles.css`, `js/app.js`, `images/*.png`, `staticwebapp.config.json` |
| `src/SnackQuest.Functions/` | `.NET 10` Isolated Azure Functions (`dotnet-isolated:10.0`) reusing `ISnackService` for SWA Free hosting | `Program.cs`, `SnackFunctions.cs`, `host.json` |
| `tests/SnackQuest.Tests/` | Unit tests (`SnackService`, `SnackFunctions`) & integration tests (`WebApplicationFactory<Program>`) | `SnackServiceTests.cs`, `SnacksApiTests.cs`, `SnackFunctionsTests.cs` |
| `scripts/` | `$0` Azure App Service (`F1`), OIDC bootstrap, Azure Static Web Apps (`Free`) setup & cleanup | `deploy-azure.ps1`, `setup-github-oidc.ps1`, `setup-azure-swa.ps1`, `cleanup-azure.ps1` |
| `.github/workflows/` | CI/CD workflows for App Service `F1` (OIDC) and Azure Static Web Apps (`Free`) | `deploy-azure.yml`, `deploy-azure-swa.yml` |
| `docs/` | Public technical documentation | `docs/README.md`, `docs/architecture.md` |

---

## 3. Core Data & Execution Flow

1. **Page Load (`GET /`):** ASP.NET Core serves `wwwroot/index.html`, `css/styles.css`, `js/app.js`, and local `jquery-3.7.1.min.js`. `app.js` calls `$.get('/api/snacks', { category: 'all' })`, populates filter badge counts (`All 9`, `Savory 3`, `Sweet 3`, `Drinks 3`), and renders all 9 local food illustration cards.
2. **Category Filtering:** Clicking a category pill increments a monotonic `requestSeq` token (preventing stale async responses), clears any active surprise highlight, and calls `$.get('/api/snacks', { category })`. `SnacksController` delegates to `SnackService.GetSnacks`, which validates/normalizes the category and returns matching items from `SnackCatalog.Items`.
3. **Surprise Me & Release:** Clicking **Surprise Me!** calls `$.get('/api/snacks/surprise', { category, excludeId })`. `SnackService.GetSurprise` picks randomly within the active category (excluding the prior pick when possible), and `app.js` applies `.has-surprise` + `.is-surprised` to highlight the winning card in the grid, scrolls it into view, and shows **Clear** (`#clear-surprise-btn`). Clicking **Clear**, clicking the highlighted card, or pressing `Escape` immediately clears the highlight.

---

## 4. Key Architectural Decisions & Contracts

- **Controller-Based `.NET 10` Web API:** Classic `[ApiController]` + `[HttpGet]` controllers cleanly separate HTTP routing/status handling from domain logic, with non-`GET` methods returning `405 Method Not Allowed`.
- **Strict Immutability & Offline Assets:** Catalog items are sealed C# `record`s stored in `ImmutableArray<Snack>`; all 9 illustrations and jQuery 3.7.1 are checked into `wwwroot/` so runtime has zero external CDN, DB, or AI API dependencies.
- **Zero-Cost Azure Hosting (`F1`) & Passwordless OIDC:** `scripts/deploy-azure.ps1` supports direct terminal zip deploys, while `scripts/setup-github-oidc.ps1` + `.github/workflows/deploy-azure.yml` enable passwordless GitHub Actions OIDC (`Website Contributor` scoped to `rg-snack-quest`) on Entra ID Free + App Service Linux `--sku F1` (`DOTNETCORE:10.0`, `$0/month`).

---

## 5. Build, Test & Verification

- **Run full test suite:** `dotnet test` *(on `.NET SDK 10.0.116` Windows, set `$env:MSBUILDCOPYTASKPARALLELISM = "1"` if MSBuild parallel `Copy` hits a stack overflow)*
- **Run locally:** `dotnet run --project src/SnackQuest/SnackQuest.csproj`
- **Publish check:** `dotnet publish src/SnackQuest/SnackQuest.csproj -c Release -o ./publish`
