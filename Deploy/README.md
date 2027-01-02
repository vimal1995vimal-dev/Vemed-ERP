# Windows Pilot Deployment

This is a zero-cost pilot recipe, not a production high-availability deployment.

## Prerequisites

- Windows 10/11 PC with .NET 8 SDK/runtime.
- Node.js 22.12+ and npm for the Vite 8 build.
- PostgreSQL 16+ running locally or on a private network.
- Adequate disk space, Windows updates, endpoint protection and stable power/internet.

## Database gate

Vemed ERP uses PostgreSQL 16+ with EF Core 8/Npgsql. The committed initial PostgreSQL migration is under `Backend/VemedERP.Api/Migrations`.

1. Create a PostgreSQL database and a dedicated least-privilege application login.
2. Set `ConnectionStrings__VemedDb` in the PowerShell process environment to the private PostgreSQL connection string.
3. Review the target database and take a backup before applying schema changes.
4. Run `.DeployApply-PostgreSQL-Migrations.ps1` from repository root.
5. Verify the `hr` schema, Identity tables, indexes and foreign keys, then rehearse backup/restore.

Do not run `Database/001`–`Database/012` SQL files against PostgreSQL; those are legacy SQL Server scripts and are not the active migration path. Do not apply the old SQL Server EF migration history to PostgreSQL. If a previous SQL Server instance contains real data, plan a separately verified export/import; EF migrations do not convert data between providers.

Never expose PostgreSQL port 5432 directly to the public internet.

## Build and publish

From repository root in PowerShell:

```powershell
.\Deploy\Publish-Windows.ps1
```

Configure secrets in the server process environment, not in source control:

- `ConnectionStrings__VemedDb` — private PostgreSQL connection string.
- `Bootstrap__Token` — long random one-time initial Admin bootstrap token.
- `BankData__EncryptionKey` — base64-encoded 32-byte AES-256 key; retain a protected backup.

Then run:

```powershell
.\Deploy\Run-Pilot.ps1
```

The app listens on loopback port 5080 by default. Keep the process running and configure Cloudflare Tunnel to forward HTTPS traffic to `http://127.0.0.1:5080`. The app trusts forwarded headers only from loopback proxies. Keep the tunnel process and ERP process running on the PC.

## Initial Admin

Use the documented `POST /api/auth/bootstrap-admin` flow over HTTPS with the one-time token. Immediately remove `Bootstrap__Token` from the server environment and restart the app. Verify that the endpoint rejects another bootstrap after the first account exists.

## Before inviting employees

- Configure the reviewed PostgreSQL schema and run backup/restore rehearsal.
- Use a dedicated database login with only required permissions.
- Restrict App_Data and database directories with Windows ACLs.
- Configure a real HTTPS origin and the correct `Frontend__Origin` if frontend/API are hosted separately.
- Create Admin, HR and Management accounts; import the actual approved employee workbook.
- Run UAT for role isolation, attendance, leave and payroll.
- Test document quarantine scanning and backup restore.
- Do not enter real bank details or run payroll until encryption, statutory validation and reconciliation are complete.

## Pilot limitations

Cloudflare Quick Tunnel URLs may change, the PC is a single point of failure, and there is no SLA. The app currently has no automated database backup scheduler, disaster recovery, monitoring/alerting or production secrets vault. This setup is not suitable as a permanent public production service.

## Separate Cloudflare Pages frontend and Render API

The Cloudflare Pages workflow builds the React frontend with `VITE_API_BASE_URL`. Set the GitHub Actions repository variable `VITE_API_BASE_URL` to the HTTPS Render API origin when it differs from the default `https://vemed-erp.onrender.com`. Do not put credentials or secrets in this frontend variable.

The API uses credentialed CORS and reads allowed frontend origins from the server environment variable `Frontend__Origins` (comma-separated exact origins, with scheme and no trailing slash), or the single-origin `Frontend__Origin` setting. After the Cloudflare Pages project has been created, add its actual production origin (for example, the exact `https://<project>.pages.dev` origin shown by Cloudflare) to `Frontend__Origins` in the Render service environment. If a custom ERP frontend domain is later configured, include that exact HTTPS origin too. Do not guess the Pages hostname.

The frontend uses cookie authentication and CSRF protection. Verify login, logout, and an authenticated API request from the real frontend origin after configuration. Cross-site cookie restrictions in browsers can affect a frontend on `pages.dev` calling an API on `onrender.com`; a same-site custom-domain arrangement or same-origin reverse proxy may be needed for reliable long-term browser sessions. Do not invite employees or enter production data until this has been tested.

Changing Render environment variables requires a service restart/redeploy. Make this change only after confirming the exact Cloudflare origin and with explicit production-change approval.

