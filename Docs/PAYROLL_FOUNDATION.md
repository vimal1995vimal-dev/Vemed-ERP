# Payroll Foundation and Controls

## API and access

HR/Admin/SuperAdmin:
- `POST /api/payroll/salary-structures` — add an effective-dated monthly salary structure.
- `POST /api/payroll/{year}/{month}/generate` — create Draft payroll snapshots from selected employee inputs and salary structures. HR must set the attendance-reviewed acknowledgement.

HR, Management, Admin and SuperAdmin:
- `GET /api/payroll/{year}/{month}` — view the period payroll register.
- `GET /api/payroll/{year}/{month}/attendance-summary` — view advisory attendance and approved leave totals.

HR/Admin/SuperAdmin:
- `PUT /api/payroll/{id}/hr-review` — move a Draft entry to HRReviewed.

Management or SuperAdmin:
- `PUT /api/payroll/{id}/approve` — approve an HRReviewed entry.

Admin or SuperAdmin:
- `PUT /api/payroll/{id}/finalize` — finalize an Approved entry.

Employee:
- `GET /api/payroll/mine` — view only the signed-in employee's Finalized payslips.

All state-changing requests require the antiforgery token (`X-CSRF-TOKEN`).

## Approval sequence

1. HR generates Draft payroll after reviewing attendance and approved leave.
2. HR reviews the Draft; status becomes `HRReviewed`.
3. Management or SuperAdmin approves; status becomes `Approved`.
4. Admin or SuperAdmin finalizes; status becomes `Finalized`.
5. Employee can view only Finalized payslips.

## Calculation currently implemented

Monthly fixed earnings and fixed other deductions are prorated by supplied payable days divided by calendar days in the month. Basic, HRA, other allowances and fixed other deductions are snapshotted into each payroll entry. PF, ESI, professional tax and TDS are supplied as explicit amounts by the authorized HR operator; the API does not infer statutory rates.

## Critical limitations before real payroll

- Payable days and PF/ESI/PT/TDS amounts are manual inputs; payable days are not automatically derived from attendance.
- Attendance summary provides Present, HalfDay, Absent, Leave, Holiday, WeeklyOff, missing-day and worked-day-equivalent counts, plus approved PL, CL, SL, C-off and LWP calendar-day totals. It does not decide paid/unpaid treatment or calculate payable days.
- The attendance-reviewed flag is an HR acknowledgement, not an automated correctness guarantee.
- PL/CL/SL/C-off paid treatment and LWP deduction policy have not been confirmed; do not assume them in calculation logic.
- PF/ESI/PT/TDS eligibility, wage ceilings, exemptions, state-specific rules, rounding and effective dates are not automatically calculated.
- No bank disbursement, UTR reconciliation, payslip PDF, payroll reversal, maker-checker separation or immutable audit trail is implemented.
- Salary structure amendment requires closing the previous effective period; automated amendment/version workflow is pending.
- Payroll period dates use calendar days; attendance/leave working-day policy and weekly-off rules still need formal configuration.

Do not use this foundation to calculate or disburse actual wages until company policy and statutory configuration are validated, test cases are signed off, and payroll reconciliation/UAT is complete.
