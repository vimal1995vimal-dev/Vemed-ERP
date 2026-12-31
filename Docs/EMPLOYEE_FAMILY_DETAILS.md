# Employee Family Details

Employee-only endpoints:
- `GET /api/self-service/family`
- `POST /api/self-service/family`
- `PUT /api/self-service/family/{id}`
- `DELETE /api/self-service/family/{id}`

All operations resolve the employee from the authenticated Identity account and filter records by that employee ID. Clients cannot specify an employee ID. The initial fields are name, relationship, date of birth, phone and emergency-contact flag.

Apply `Database/010_EmployeeDependents.sql` after the Employee Master table exists.

This module stores personal family information. Limit production access to the employee's own account and authorized HR roles only after a separate HR review screen, retention policy and audit review are implemented. No family documents are uploaded or stored by this module.
