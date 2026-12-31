# Vemed ERP

Vemed ERP is an ASP.NET Core 8 + React/Vite + PostgreSQL HR/ERP foundation for a 50–100 employee pilot.

## Repository

- Backend: `Backend/VemedERP.Api` — ASP.NET Core Web API, Identity and PostgreSQL via EF Core.
- Tests: `Backend/VemedERP.Tests` — API ownership, encryption and PostgreSQL schema tests.
- Frontend: `Frontend` — React + Vite, installable PWA shell.
- Database: `Database` — PostgreSQL setup and migration guide.
- Deployment: `Deploy` — Windows pilot publish/run scripts.
- Docs: module and security documentation.

## Implemented foundations

- Identity cookie login/logout, antiforgery token and first Admin bootstrap.
- Admin account creation, role and lockout status management.
- Employee Master and XLSX import.
- Employee self-service profile/contact, family details and encrypted bank details.
- Employee document upload quarantine, HR/Admin scan-review gate.
- Leave application, HR/Management/Admin decision and in-app notifications.
- Daily attendance register and shift master/assignment.
- Salary structure, payroll draft/approval/finalization and finalized payslip data.
- API write audit events and HR dashboard summary.
- Windows pilot publish scripts and shell-only PWA caching.

## Build and test

GitHub Actions runs .NET 8 API restore/build, PostgreSQL migration integration checks, the .NET test project, and React production build with Node 22.

[GitHub Actions](https://github.com/vimal1995vimal-dev/Vemed-ERP/actions)

## Database and configuration

Read [Database/README.md](Database/README.md) before setup. PostgreSQL EF migrations are generated and committed by GitHub Actions when the EF model changes. Apply them to a fresh, backed-up non-production PostgreSQL database first.

Use secure server environment variables:
- `ConnectionStrings__VemedDb` — PostgreSQL connection string.
- `Bootstrap__Token` (one-time; remove after first Admin bootstrap).
- `BankData__EncryptionKey` (base64 32-byte AES-256 key).

Never commit secrets. Keep PostgreSQL on a private network and expose only the HTTPS application endpoint.

## Not yet production-ready

The repository is an integrated development/pilot foundation, not a completed production ERP. Outstanding gates include complete end-to-end and security tests, per-employee attendance/payroll integration, statutory validation, malware scanner integration, encrypted document storage, backup/restore, monitoring, password recovery/MFA, and pilot UAT.

Live eSSL integration is blocked until the exact device model, firmware, official SDK/API documentation and physical device access are available. The original employee attendance workbook is also required before real employee data can be imported.

A Cloudflare Quick Tunnel is a temporary pilot route only, with no SLA. Never expose PostgreSQL publicly.
