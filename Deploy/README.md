# Windows Pilot Deployment

This is a zero-cost pilot recipe, not a production high-availability deployment.

## Prerequisites

- Windows 10/11 PC with supported .NET 8 Hosting Bundle/runtime.
- Node.js 22.12+ and npm for the Vite 8 build.
- SQL Server Express or another supported SQL Server instance on the private network.
- Adequate disk space, Windows updates, endpoint protection and stable power/internet.

## Database gate

The repository contains committed initial and incremental EF Core migrations under Backend/VemedERP.Api/Migrations. Review them, apply to a backed-up non-production SQL Server database, verify the schema and rehearse restore before pilot data is loaded.

For a new empty database, run dotnet ef database update --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api. Do not run SQL scripts 001–012 after the full EF migrations. For an existing database, reconcile or baseline the schema deliberately before applying migrations. Identity tables use schema hr. Never expose SQL Server directly to the public internet.

## Build and publish

From repository root in PowerShell:

```powershell
.\Deploy\Publish-Windows.ps1
```

Configure secrets in the server process environment, not in source control:

- `ConnectionStrings__VemedDb` — private SQL Server connection string.
- `Bootstrap__Token` — long random one-time initial Admin bootstrap token.

Then run:

```powershell
.\Deploy\Run-Pilot.ps1
```

The app listens on loopback port 5080 by default. Keep the process running and configure Cloudflare Tunnel to forward HTTPS traffic to `http://127.0.0.1:5080`. The app trusts forwarded headers only from loopback proxies. Keep the tunnel process and ERP process running on the PC.

## Initial Admin

Use the documented `POST /api/auth/bootstrap-admin` flow over HTTPS with the one-time token. Immediately remove `Bootstrap__Token` from the server environment and restart the app. Verify that the endpoint rejects another bootstrap after the first account exists.

## Before inviting employees

- Configure the reviewed DB schema and run backup/restore rehearsal.
- Use a strong SQL login with only required permissions.
- Restrict App_Data and database directories with Windows ACLs.
- Configure a real HTTPS origin and the correct `Frontend__Origin` if frontend/API are hosted separately.
- Create Admin, HR and Management accounts; import the actual approved employee workbook.
- Run UAT for role isolation, attendance, leave and payroll.
- Test document quarantine scanning and backup restore.
- Do not enter real bank details or run payroll until encryption, statutory validation and reconciliation are complete.

## Pilot limitations

Cloudflare Quick Tunnel URLs may change, the PC is a single point of failure, and there is no SLA. The app currently has no automated database backup scheduler, disaster recovery, monitoring/alerting or production secrets vault. This setup is not suitable as a permanent public production service.
