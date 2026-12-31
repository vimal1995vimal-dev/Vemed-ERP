# Employee Master API (starter)

- GET /api/employees — list employee records
- GET /api/employees/{id} — get one employee
- POST /api/employees — create employee
- PUT /api/employees/{id} — update employee

Run `Database/001_EmployeeMaster.sql` against the configured SQL Server database.

**Important:** this is an integration foundation only. Endpoints are not yet protected by Identity/RBAC, do not expose them to the public internet, and do not use real employee personal data until authentication, authorization, audit logging, validation, and privacy controls are implemented. No EF migration or production database deployment is included.
