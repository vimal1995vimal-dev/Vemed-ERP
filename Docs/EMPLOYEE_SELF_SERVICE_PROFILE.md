# Employee Self-Service Profile

## Available API

Both endpoints require an authenticated account with the Employee role. The employee is resolved from the authenticated Identity user ID and the Employee Master `UserId` link; the client cannot submit another employee ID.

- `GET /api/self-service/profile` — returns the signed-in employee's active Employee Master profile.
- `PUT /api/self-service/profile/contact` — updates only the signed-in employee's phone number.

The profile response contains employee code, name, department, designation, employment type, email, phone and joining date. It does not return internal Identity user IDs or administrative fields.

## Access and data rules

- The linked Employee Master record must be active.
- If no active record is linked, the API returns 404 and directs the employee to contact HR.
- State-changing requests require the antiforgery token in `X-CSRF-TOKEN`.
- The employee cannot choose an Employee Code or another employee's ID in the request.
- Only the phone number is editable in this initial release. HR remains responsible for Employee Master identity and employment fields.

## Not yet implemented

Bank details, family/dependent details, identity documents, payslips, attendance, leave requests and document storage are not part of this release. Bank and identity data require an encryption-at-rest and access/audit design before collection. Document uploads additionally need private storage, file-type/content validation, size limits, malware scanning and retention controls.

This is a development increment, not a production deployment. Test with non-production accounts after the database schema and Employee.UserId link have been applied.
