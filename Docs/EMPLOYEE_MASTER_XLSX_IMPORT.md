# Employee Master Excel Import

## Endpoint
`POST /api/employees/import/xlsx`

- Requires an authenticated user in the **HR** or **Admin** role.
- Content type: `multipart/form-data`
- Form field: `file`
- Accepts `.xlsx` only; maximum size is 5 MB.
- Uses the first worksheet and the first non-empty row as headers.

## Supported columns
The current attendance register layout is supported:

| Excel heading | Employee Master field |
|---|---|
| `E.CODE` | `EmployeeCode` (required) |
| `NAME` | `FullName` (required) |
| `DATE OF JOINIG` | `JoiningDate` (optional; the source spelling is accepted) |
| `DATE OF JOINING` | `JoiningDate` (optional) |
| `DEPARTMENT` | `Department` |
| `DESIGNATION` | `Designation` |
| `SR NO.` | Not imported |

## Import behavior
- New employee codes create active Employee Master records.
- Existing employee codes are updated; blank optional cells do not erase existing department/designation/joining date.
- Duplicate employee codes inside the same workbook are reported as row errors.
- Rows missing employee code or name, and invalid joining dates, are reported and skipped.
- The API returns counts for created, updated, skipped rows and row-level errors.
- Employee data is sent to the API at runtime; no employee records or workbook are committed to GitHub.

## Important
This endpoint is an import implementation, not proof that the 41 employee records have already been imported. The original `ATTENDANCE REGISTER.xlsx` row values were not available in the current working session. Upload the workbook through the authenticated HR screen/API after deploying this commit. Do not upload employee personal data to the public GitHub repository.

Before production use, add audit logging for each import, enforce a stricter workbook template/column length validation, and run the import against a backup/staging database first.
