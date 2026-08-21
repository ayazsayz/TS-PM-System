# CI/CD — GitHub Actions → MonsterASP.NET (three sites)

Each app is built **on GitHub** (so `npm` and the RID-flattened `dotnet publish` both run
correctly) and deployed to its **own MonsterASP site**:

| App | Workflow | MonsterASP site | Deploy method | Runner |
|-----|----------|-----------------|---------------|--------|
| .NET API | `deploy-backend.yml` | API site | Web Deploy (MSDeploy) | windows |
| Main SPA (`app/`) | `deploy-app.yml` | app site | FTP | ubuntu |
| SuperAdmin SPA (`admin-portal/`) | `deploy-admin.yml` | admin site | FTP | ubuntu |

Both SPAs call the API **cross-origin**, so the backend enables CORS for their URLs (injected at
deploy time — see below). All three share the **one** MSSQL database.

Each workflow triggers on push to **`uat`** touching that app's folder, and can be run manually
(**Actions → pick workflow → Run workflow**).

---

## 1. Create in MonsterASP

- **3 sites** — one each for API, app, admin (note each site's URL).
- **1 MSSQL database** (used by the API).
- For the **API site**: activate the **WebDeploy** account and open its publish profile — you need
  `publishUrl`, `msdeploySite`, `userName`, `userPWD`.
- For the **app** and **admin** sites: note the **FTP** host, username, password.

## 2. Add GitHub repository **Secrets**

`Settings → Secrets and variables → Actions → Secrets`:

| Secret | Value (from MonsterASP) |
|--------|--------------------------|
| `BACKEND_MSDEPLOY_HOST` | API site `publishUrl`, e.g. `site86601.siteasp.net` |
| `BACKEND_MSDEPLOY_SITE` | API site `msdeploySite`, e.g. `site86601` |
| `BACKEND_MSDEPLOY_USER` | WebDeploy `userName` |
| `BACKEND_MSDEPLOY_PASSWORD` | WebDeploy `userPWD` |
| `BACKEND_CONNECTION_STRING` | MSSQL connection string (`Server=…;Database=…;User Id=…;Password=…;TrustServerCertificate=True;Encrypt=False;`) |
| `BACKEND_JWT_KEY` | a long random secret (≥ 32 bytes) |
| `APP_FTP_SERVER` | app site FTP host |
| `APP_FTP_USER` / `APP_FTP_PASSWORD` | app site FTP login |
| `ADMIN_FTP_SERVER` | admin site FTP host |
| `ADMIN_FTP_USER` / `ADMIN_FTP_PASSWORD` | admin site FTP login |

## 3. Add GitHub repository **Variables**

`Settings → Secrets and variables → Actions → Variables` (these are public URLs, not secrets):

| Variable | Value |
|----------|-------|
| `BACKEND_API_URL` | Public base URL of the **API** site, e.g. `https://tspm-api.runasp.net` (no trailing slash). Both SPAs are built against this. |
| `APP_ORIGIN` | Public URL of the **app** site, e.g. `https://tspm.runasp.net` (backend CORS) |
| `ADMIN_ORIGIN` | Public URL of the **admin** site, e.g. `https://tspm-admin.runasp.net` (backend CORS) |
| `APP_FTP_DIR` *(optional)* | Remote dir for the app site, default `/wwwroot/` |
| `ADMIN_FTP_DIR` *(optional)* | Remote dir for the admin site, default `/wwwroot/` |

Generate the JWT key locally:

```powershell
[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Max 256 }))
```

---

## How it works

**Backend** — publishes `-r win-x64 --self-contained false` (flattens `Microsoft.Data.SqlClient`
so it loads on the host), writes `BACKEND_CONNECTION_STRING`, `BACKEND_JWT_KEY`, and the two CORS
origins into `appsettings.Production.json` at deploy time (secrets never live in the repo or on the
server), then Web-Deploys with app-offline so locked DLLs don't block the upload. The schema is
migrated automatically on first boot.

**Front-ends** — `npm ci && npm run build` with `VITE_API_URL` = `BACKEND_API_URL`, then the `dist/`
is FTP-mirrored to the site (clean deploy — stale files removed).

## First run / notes

- The API auto-migrates and seeds the admin on first request. The seed admin defaults come from the
  committed `appsettings.json` (`admin@etech.io`); change the password on first login, or override
  `Seed:*` in `BACKEND_CONNECTION_STRING`'s file if you prefer.
- Enable **Let's Encrypt HTTPS** on all three sites (bearer tokens require HTTPS).
- If the API app pool is **32-bit**, change `-r win-x64` to `win-x86` in `deploy-backend.yml`.
- If a front-end shows requests to its own origin instead of the API, `BACKEND_API_URL` wasn't set
  when it built — set the variable and re-run the workflow.
