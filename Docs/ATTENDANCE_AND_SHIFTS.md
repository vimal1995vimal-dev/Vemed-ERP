# Attendance and Shift Management

## Attendance

- `GET /api/attendance/mine?from=YYYY-MM-DD&to=YYYY-MM-DD` — Employee's own attendance (default recent 31-day range).
- `GET /api/attendance?date=YYYY-MM-DD&page=1&pageSize=50` — HR, Management and Admin daily register.
- `PUT /api/attendance/{employeeId}/{date}` — HR/Admin create or correct a daily attendance record.

One record per employee per date is enforced by a unique database index. Supported statuses are Present, Absent, HalfDay, Leave, Holiday and WeeklyOff. Manual records are explicitly marked Source=Manual.

## Shifts

- `GET /api/shifts` — HR, Management and Admin list active and inactive shifts.
- `POST /api/shifts` — HR/Admin create a shift.
- `POST /api/shifts/assignments` — HR/Admin assign a shift to an employee for an effective date range.
- `GET /api/shifts/mine` — Employee current shift assignment.

The API rejects overlapping assignments and invalid effective date ranges. Overnight shifts are represented by start and end times where end may be earlier than start; the shift duration calculator is not yet implemented.

## Database

Apply `Database/005_Attendance.sql` and `Database/006_Shifts.sql` after Employee Master and Identity tables exist. For EF-managed databases, create and review migrations instead of applying duplicate SQL schema scripts.

## Not yet complete

- eSSL device polling / SDK adapter / sync reconciliation.
- Raw biometric punch ingestion and duplicate punch deduplication.
- Shift-aware late/early calculations, overnight shift duration, break deduction.
- Holiday calendar, weekly-off policy, attendance regularization approval.
- Overtime eligibility, rounding and approval.
- Payroll integration and attendance exception reporting.

Do not treat manual attendance as verified biometric attendance. eSSL live integration remains blocked pending exact device model, firmware, official SDK/API documentation and physical device access.
