# Leave Request Workflow

## Endpoints

Employee role:
- `GET /api/leave/mine` — list the signed-in employee's requests.
- `POST /api/leave` — submit a request. The employee is resolved from the authenticated Identity account; client-supplied employee IDs are not accepted.

HR, Management and Admin roles:
- `GET /api/leave` — list requests for review.
- `PUT /api/leave/{id}/decision` — approve or reject a pending request.

All state-changing requests require `X-CSRF-TOKEN`.

## Initial rules

- Leave types: Annual, Sick, Unpaid and Other.
- Start date cannot be in the past (UTC date basis).
- End date must be on or after start date.
- A single request is limited to 90 calendar days.
- Reason is required (maximum 1000 characters).
- Pending or approved requests cannot overlap for the same employee.
- Only Pending requests can be reviewed.
- Approval checks again for an already approved overlapping request.

## Current limitations

This is a basic request-and-decision workflow, not a complete statutory leave engine. It does not yet calculate working days, weekends, holidays, accruals, leave balances, half-days, carry-forward, probation eligibility, attachments or multi-stage manager/HR approval. Annual leave entitlements and company policy must be configured and validated before payroll integration.

Apply `Database/004_LeaveRequests.sql` only after `hr.Employees` and `hr.AspNetUsers` exist. For EF-managed environments, create and review a migration instead of applying both schema paths. Validate the migration against a backup/non-production database first.
