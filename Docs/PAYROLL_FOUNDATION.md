# Payroll Foundation and Controls

## API

HR/Admin:
- `POST /api/payroll/salary-structures` — add an effective-dated monthly salary structure.
- `POST /api/payroll/{year}/{month}/generate` — create Draft payroll snapshots from selected employee inputs and salary structures.

HR, Management, Admin:
- `GET /api/payroll/{year}/{month}` — view period payroll register.

Management/Admin:
- `PUT /api/payroll/{id}/approve` — approve a Draft entry.

Admin:
- `PUT /api/payroll/{id}/finalize` — finalize an Approved entry.

Employee:
- `GET /api/payroll/mine` — view only own Finalized payslips.

## Calculation currently implemented

Monthly fixed earnings are prorated by the supplied payable days divided by calendar days in the month. Basic, HRA, other allowances and fixed other deductions are snapshotted into each payroll entry. PF, ESI, professional tax and TDS are supplied as explicit amounts by the authorized HR operator; the API does not infer statutory rates.

## Critical limitations before real payroll

- Payroll UI accepts payable days and PF/ESI/PT/TDS amounts per employee; these are manual inputs and are not automatically derived from attendance.
- `GET /api/payroll/{year}/{month}/attendance-summary` provides an advisory employee-wise attendance summary and approved leave-day breakdown (Annual, Sick, Unpaid, Other). It does not decide paid/unpaid treatment or calculate payable days.
- Draft generation requires HR to explicitly confirm that attendance, missing days and approved leave were reviewed for the payroll month. This is a review acknowledgement, not an automated correctness guarantee.
- PF/ESI/PT/TDS eligibility, wage ceilings, exemptions, state-specific rules, rounding and effective dates are not automatically calculated.
- No bank disbursement, UTR reconciliation, payslip PDF, payroll reversal, maker-checker separation or immutable audit trail is implemented.
- Salary structure amendment requires closing the previous effective period; automated amendment/version workflow is pending.

Do not use this foundation to calculate or disburse actual wages until statutory configuration is validated by qualified payroll professionals, test cases are signed off, and payroll reconciliation/UAT is complete.
