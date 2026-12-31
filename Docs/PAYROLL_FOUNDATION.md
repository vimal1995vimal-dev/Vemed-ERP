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

- Payroll UI currently applies a common payable-days and statutory-deduction input to every active employee in a generated batch. It is a starter workflow and must be replaced by per-employee, attendance-derived validated inputs before operational use.
- Attendance-to-payable-days integration is not yet implemented.
- PF/ESI/PT/TDS eligibility, wage ceilings, exemptions, state-specific rules, rounding and effective dates are not automatically calculated.
- No bank disbursement, UTR reconciliation, payslip PDF, payroll reversal, maker-checker separation or immutable audit trail is implemented.
- Salary structure amendment requires closing the previous effective period; automated amendment/version workflow is pending.

Do not use this foundation to calculate or disburse actual wages until statutory configuration is validated by qualified payroll professionals, test cases are signed off, and payroll reconciliation/UAT is complete.
