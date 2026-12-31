# Authentication and authorization foundation

- ASP.NET Core Identity EF Core tables are mapped into the `hr` schema.
- Password policy: minimum 12 characters, upper/lowercase, digit and non-alphanumeric.
- Lockout: 5 failed attempts for 15 minutes.
- Roles: Employee, HR, Management, Admin.
- Employee list/detail: HR, Management, Admin.
- Employee create/update: HR, Admin.
- Authentication middleware and cookie scheme are enabled.

## Important setup gap
This commit does **not** expose public registration or a login UI/API, and it does not provision the first administrator. Do not expose the service as a usable public ERP yet. A controlled first-admin bootstrap, login/logout endpoints, antiforgery protection for cookie-authenticated state changes, MFA, role assignment workflow, audit events, and EF migrations are still required. The existing employee endpoints now deny anonymous requests.

Run EF migrations only after reviewing the schema and configuring a secure SQL Server connection.
