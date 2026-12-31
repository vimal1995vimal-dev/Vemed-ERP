# Admin User Management

## Endpoints

All endpoints require the Admin role and antiforgery validation for state-changing requests.

- `GET /api/admin/users` — list accounts, assigned roles, lockout status and linked Employee Master record.
- `POST /api/admin/users` — create an account and assign one role.
- `PUT /api/admin/users/{id}/role` — change the account's role.
- `PUT /api/admin/users/{id}/status` — activate or deactivate an account.

Supported roles: Employee, HR, Management and Admin.

When creating an Employee account, an existing active Employee Master record and Employee Code are mandatory. The employee record is linked to the new Identity account through `Employee.UserId`. An Employee account cannot be created as a free-standing account.

The API prevents deactivation of the current Admin account and prevents deactivation or demotion of the last active Admin.

## Database change

After Identity and Employee tables exist, run `Database/003_EmployeeIdentityLink.sql`. It adds a nullable unique UserId and a foreign key to `hr.AspNetUsers`.

For EF-managed environments, create and review an EF migration instead of applying the SQL script blindly. Do not apply both paths twice.

## Frontend

Admin users see the User Management screen after signing in. HR users can import employee Excel files but cannot manage user accounts. Management and Employee roles do not see Admin controls.

## Security / operational notes

- The create-user endpoint accepts a temporary password. Share it only through a secure channel; never put it in email/chat logs or source control.
- Email confirmation and password-reset delivery are not implemented yet.
- MFA, persisted audit events and forced password change on first login remain pending.
- The list endpoint currently returns account email and role metadata to Admin only; further paging and audit history should be added before large-scale operation.
- The current UI/API is still a development foundation and must not be exposed publicly before database migrations, CI, security review and end-to-end tests pass.
