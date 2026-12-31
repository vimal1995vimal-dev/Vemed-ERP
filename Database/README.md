# Database Setup and Migration Strategy

The application uses SQL Server and EF Core. The repository now contains a committed initial migration plus an incremental migration for the optional Employee-to-Identity foreign key.

## New database setup

1. Create an empty SQL Server database and a least-privilege application login.
2. Configure `ConnectionStrings__VemedDb` in the server environment.
3. From the repository root, apply the committed migrations:

```powershell
dotnet ef database update --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api
```

If the EF CLI is not installed, install the matching version:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
```

4. Verify tables, indexes, foreign keys, defaults and SQL column types in a non-production database.
5. Rehearse backup and restore before importing employee data.

## Existing database / SQL scripts

Files `001`–`012` are standalone bootstrap/incremental SQL references, not an automatic migration runner. Do not apply them after running the full EF migrations; that can create duplicate indexes/constraints and schema drift.

For an existing database previously created from the SQL scripts, take a full backup and compare the schema with the EF migration history. Do not simply run `dotnet ef database update` against an unbaselined database containing existing tables. Reconcile or baseline it deliberately first.

Identity tables use schema `hr`, including `hr.AspNetUsers` and `hr.AspNetRoles`.

## Secret requirements

- `ConnectionStrings__VemedDb`: private SQL Server connection string.
- `Bootstrap__Token`: one-time first Admin bootstrap token; remove immediately after use.
- `BankData__EncryptionKey`: base64-encoded 32-byte AES-256 key. Back it up in a separate approved secret vault.

Never store these values in GitHub source files, screenshots, issue comments or chat logs. Never expose SQL Server to the public internet.
