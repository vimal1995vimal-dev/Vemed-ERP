# Authentication and first-admin setup

## Implemented endpoints

- `GET /api/auth/csrf-token` — issues an antiforgery cookie and returns the request token.
- `POST /api/auth/login` — email/password login with Identity lockout.
- `POST /api/auth/logout` — signs out the authenticated user.
- `GET /api/auth/me` — returns the current user and assigned roles.
- `POST /api/auth/change-password` — authenticated current-password verification and password update.
- `POST /api/auth/bootstrap-admin` — creates the first Admin only when no Identity users exist and a server-side bootstrap token is configured.

Cookie-authenticated POST requests require the `X-CSRF-TOKEN` header using the token from `/api/auth/csrf-token`. Keep frontend and API under the same site/origin for the pilot where possible.

## Database preparation

1. Configure a private SQL Server connection using the environment variable `ConnectionStrings__VemedDb`. Never commit the real value.
2. Review the EF model and schema before creating the initial migration.
3. From the repository root, run:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add InitialVemedSchema --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api
dotnet ef database update --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api
```

Do not run both an EF-created Employees table and the standalone SQL employee table script against the same database without reconciling the schema. Choose one reviewed migration path. The current DbContext maps Identity and all current ERP entities into the `hr` schema. Commit and review the generated `Migrations` files before applying them. The standalone SQL files under `Database/` are reference/incremental scripts for reconciled legacy databases; do not run them after the full EF migration without reviewing duplicates and drift.

## First Admin bootstrap

Run this only on a trusted, private network during initial setup.

1. Set a long random server-only environment variable named `Bootstrap__Token`.
2. Start the API with the database configured.
3. Fetch an antiforgery token and cookie:

```powershell
$base = "https://YOUR-API-ORIGIN"
$jar = Join-Path $env:TEMP "vemed-cookies.txt"
$csrf = Invoke-RestMethod -Uri "$base/api/auth/csrf-token" -WebSession (New-Object Microsoft.PowerShell.Commands.WebRequestSession)
```

For reliable cookie handling, use a persistent PowerShell web session:

```powershell
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$tokenInfo = Invoke-RestMethod -Uri "$base/api/auth/csrf-token" -WebSession $session
$headers = @{ "X-CSRF-TOKEN" = $tokenInfo.requestToken }
$payload = @{
  token = $env:VEMED_BOOTSTRAP_TOKEN
  email = "admin@example.invalid"
  password = "REPLACE_WITH_A_UNIQUE_STRONG_PASSWORD"
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$base/api/auth/bootstrap-admin" -WebSession $session -Headers $headers -ContentType "application/json" -Body $payload
```

Set `$env:VEMED_BOOTSTRAP_TOKEN` to the same secret value as server `Bootstrap__Token` before running the request. Replace the example email and password. Do not save the command with real secrets in shell history or source control.

4. Immediately remove `Bootstrap__Token` from the server environment and restart the API.
5. Sign in using the newly created Admin account.
6. Verify `GET /api/auth/me` returns the Admin role.

Bootstrap refuses to create another account once any Identity user exists. If the request partially creates the Admin but role setup fails, inspect the database and repair roles manually before retrying.

## Security notes and remaining work

- This is the initial cookie-authentication foundation, not a completed production identity lifecycle.
- Admin user provisioning and persisted API write audit events have initial implementations. Password reset, email verification, MFA, rate limiting, comprehensive auth tests and a hardened recovery process remain pending.
- Configure HTTPS and secure cookie behavior at deployment; do not use plain HTTP on public networks.
- The bootstrap endpoint must remain disabled except during the initial trusted setup.
- Do not expose SQL Server to the internet.
- The UI now includes employee, attendance, leave, shift, payroll, family, bank, document and dashboard foundations. Several workflows still require full UAT and operational integrations before production.
