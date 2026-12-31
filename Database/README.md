# Database Setup and Migration Strategy

The application uses SQL Server and EF Core. The current DbContext includes Identity plus Employee Master, employee links, leave, attendance, shifts, salary structures, payroll, audit, notifications, family details, private document metadata and encrypted bank details.

## Preferred setup for a new database

1. Create an empty SQL Server database and a least-privilege application login.
2. Configure `ConnectionStrings__VemedDb` in the server environment.
3. Install EF CLI matching the application EF Core version:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
```

4. Generate the initial migration from the current model:

```powershell
dotnet ef migrations add InitialVemedSchema --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api
```

5. Review the generated migration carefully, commit the `Migrations` directory, then apply it:

```powershell
dotnet ef database update --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api
```

6. Verify all tables, indexes, foreign keys, defaults and SQL column types. Rehearse backup and restore before importing employee data.

## Existing database / SQL scripts

Files `001`–`012` are standalone bootstrap/incremental SQL references. They are not an automatic migration runner. Do not apply all SQL scripts after running a full EF migration; that can create duplicate indexes or constraints and schema drift. For an existing database, take a backup, compare its schema to the current EF model and apply only reviewed differences.

The Identity tables must use schema `hr`, including `hr.AspNetUsers` and `hr.AspNetRoles`.

## Secret requirements

- `ConnectionStrings__VemedDb`: private SQL Server connection string.
- `Bootstrap__Token`: one-time first Admin bootstrap token; remove immediately after use.
- `BankData__EncryptionKey`: base64-encoded 32-byte AES-256 key. Back it up in a separate approved secret vault. Losing this key makes bank details unrecoverable.

Never store these values in GitHub source files, screenshots, issue comments or chat logs. Never expose SQL Server to the public internet.
