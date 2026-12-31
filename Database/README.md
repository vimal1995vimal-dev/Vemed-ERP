# PostgreSQL Database Setup and Migration Strategy

Vemed ERP uses PostgreSQL 16+ with EF Core 8 and the Npgsql provider. The application requires a PostgreSQL connection string at startup.

## New database setup

1. Install PostgreSQL 16 or provision a managed PostgreSQL database.
2. Create a dedicated database and a least-privilege application login. Keep the database on a private network; do not expose port 5432 to the public internet.
3. Configure the server environment variable:

   `ConnectionStrings__VemedDb=Host=127.0.0.1;Port=5432;Database=vemed_erp;Username=vemed_app;Password=<secret>`

4. Install the matching EF CLI if needed:

   `dotnet tool install --global dotnet-ef --version 8.0.11`

5. From the repository root, apply the committed PostgreSQL migrations:

   `dotnet ef database update --project Backend/VemedERP.Api --startup-project Backend/VemedERP.Api`

6. Verify schema `hr`, Identity tables, indexes, foreign keys and numeric/date/time column types in a non-production database. Rehearse backup and restore before importing employee data.

## Migration history and SQL Server compatibility

The previous SQL Server EF migrations were provider-specific (SQL Server identity annotations, nvarchar/bit/datetime2 types and SQL Server filtered-index syntax). They must not be applied to PostgreSQL. The PostgreSQL migration workflow regenerates a fresh initial migration from the current EF model. Existing SQL Server migration files are intentionally removed from the active migration assembly because no production database has been deployed from them.

If any environment has already applied the SQL Server migrations or contains real records, stop before switching it. Take a verified backup and plan a separate data export/import into PostgreSQL; EF migrations do not convert SQL Server data automatically. Do not run standalone SQL Server scripts `001`–`012` against PostgreSQL.

## Secrets and operations

- `ConnectionStrings__VemedDb`: private PostgreSQL connection string.
- `Bootstrap__Token`: one-time first Admin bootstrap token; remove immediately after use.
- `BankData__EncryptionKey`: base64-encoded 32-byte AES-256 key. Back it up in a separate approved secret vault; losing it makes encrypted bank details unrecoverable.

Never store these values in Git, GitHub issues, screenshots or chat logs. Enable PostgreSQL backups, restrict database roles, and test restore regularly.
