# Leave Request Workflow

## API and access

Employee:
- `GET /api/leave/mine` — list the signed-in employee's requests.
- `POST /api/leave` — submit a request. Employee identity is resolved from the authenticated account; a client-supplied employee ID is not accepted.

Manager, HR and SuperAdmin:
- `GET /api/leave` — managers see only requests from their direct reports awaiting manager review; HR and SuperAdmin see requests beyond the manager-review stage.
- `PUT /api/leave/{id}/decision` — submit an approval or rejection at the stage the caller is authorized to review.

All state-changing requests require the antiforgery token (`X-CSRF-TOKEN`).

## Implemented rules

- Allowed leave types: PL, CL, SL, C-off and LWP.
- Start date cannot be earlier than the current UTC date.
- End date must be on or after start date.
- A single request is limited to 90 calendar days.
- Reason is required (maximum 1000 characters).
- Pending manager, pending HR, legacy Pending and Approved requests cannot overlap for the same employee.
- Only requests awaiting the caller's review stage can be decided.
- Approval checks again for an already-approved overlapping request.
- An employee with an active reporting manager account enters `PendingManager`; manager approval moves the request to `PendingHR`.
- If no active manager account is linked, the request goes directly to `PendingHR`.
- HR or SuperAdmin makes the final leave decision. A manager can reject at manager review or forward the request to HR.
- Notifications are created for the manager, HR/SuperAdmin reviewers and employee at the relevant stages.

## Current limitations

This is not yet a complete leave-balance or statutory leave engine. It does not calculate working days, weekends, holidays, accruals, balances, half-days, carry-forward, probation eligibility, attachments or payroll payable days. The API currently validates request dates as calendar dates, not working days. Paid/unpaid treatment and company entitlements must be approved before payroll integration.

The current date validation uses UTC date. Review the India business-timezone boundary before relying on same-day leave submissions.

For EF-managed environments, create and review EF migrations rather than applying duplicate SQL schema scripts. Validate migrations against a backup/non-production database first.
