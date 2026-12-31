# Vemed ERP Master Integration Audit

Audit update: 2026-12-31
Repository: https://github.com/vimal1995vimal-dev/Vemed-ERP
Branch: main

## Integrated source currently present

The main branch now contains a .NET 8 API, React/Vite frontend, SQL Server EF Core model, Identity authentication, Admin account management, employee self-service, leave, attendance, shifts, payroll foundations, notifications, audit, dashboard, family details, document quarantine and encrypted bank detail foundations. Windows pilot scripts and a PWA shell are present.

## Module status

| Module | Current implementation | Status / remaining gate |
|---|---|---|
| Identity and roles | Cookie login/logout, CSRF, bootstrap Admin, role policies | Implemented; password reset, email verification, MFA, rate limiting pending |
| Admin user management | Create account, role change, activate/deactivate, Employee link | Implemented; needs security/UAT and safer account recovery |
| Employee Master | CRUD endpoints, XLSX import, employee-user link | Partial; validation/paging, real workbook import and full UI pending |
| Employee self-service | Own profile/contact, family CRUD | Partial; end-to-end ownership tests and HR workflows needed |
| Bank details | AES-256-GCM encrypted payload | Implemented; key configuration, backup/restore and key rotation validation required |
| Employee documents | Private quarantine upload, basic signature check, HR/Admin review gate | Partial; no automated malware scanner, storage encryption and retention controls pending |
| Leave | Employee request, overlap checks, HR/Management/Admin decisions, notifications | Partial; holiday/working-day accrual rules and multi-stage approvals pending |
| Attendance | Daily manual register and employee self-view | Partial; punch ingestion, shift-aware processor, regularization and biometric sync pending |
| Shifts | Shift master and effective-dated employee assignment | Partial; overnight duration, calendar and overtime rules pending |
| eSSL | No vendor-specific adapter | Blocked: exact model, firmware, official SDK/API and physical machine required |
| Payroll | Salary structures, draft generation, approval, finalization, finalized payslip data | Foundation only; attendance-derived per-employee payable days, statutory calculations, banking, PDF and reconciliation pending |
| Notifications | In-app inbox; leave request/decision events | Partial; email/SMS/push delivery pending |
| Audit | API write event persistence and Admin query | Partial; immutable archive, retention and broader read/security event coverage pending |
| Dashboard | HR counts for employees, attendance, leave, payroll | Partial; analytics, filters and report exports pending |
| PWA | Manifest and shell-only cache | Partial; no offline ERP data or push notifications |
| Deployment | Windows publish/run scripts and loopback pilot design | Not deployed; migration, backup, tunnel, monitoring and UAT pending |
| Database | Initial and incremental EF migrations committed | Pending: review/apply to non-production SQL Server, validate schema and rehearse restore |
| Automated tests | Employee profile and attendance ownership tests | Initial coverage only; controller, security, payroll, leave, integration and browser tests pending |

## Important data and integration boundaries

- No actual employee records have been imported. The original `ATTENDANCE REGISTER.xlsx` bytes are not available in the current repository/project files. Import only after the owner supplies the approved workbook.
- No actual eSSL device is connected. Do not label manual attendance as biometric attendance.
- Statutory deductions in payroll are manual input amounts; no PF/ESI/PT/TDS legal rate engine is implemented. Do not disburse wages from this foundation without professional validation and reconciliation.
- Bank details are encrypted with AES-256-GCM only when a valid 32-byte `BankData__EncryptionKey` is configured. Preserve and back up the key securely.
- Uploaded documents remain in private quarantine. Signature checks are not malware scanning. HR/Admin must scan with approved endpoint protection before marking Clean.
- SQL schema scripts 001–012 are not a migration runner. Use one reviewed EF migration path or manually reconcile a legacy schema; do not blindly apply both.

## Go-live blockers

1. Generate, review and commit the initial EF migration; apply to a backed-up non-production SQL database.
2. Run GitHub Actions to completion and fix all build/test failures.
3. Supply original employee workbook and validate imported employee count/fields with HR.
4. Confirm eSSL model/firmware/SDK and complete physical-device integration test.
5. Complete attendance policy, shift, overtime and leave calendar rules.
6. Replace common payroll batch inputs with per-employee attendance-derived values; validate statutory rules and payroll totals.
7. Configure bank encryption key, private file ACLs, malware scanner, retention and restore.
8. Complete MFA/password recovery, broader authorization tests, rate limiting and operational monitoring.
9. Rehearse backup/restore, deploy on the Windows pilot PC, test HTTPS tunnel, and complete HR/employee UAT.

## Release rule

Do not declare this ERP production-ready or live until all go-live blockers are evidenced as passed. The zero-cost Cloudflare Quick Tunnel is a temporary pilot only, has no SLA, and depends on the PC, power and internet. SQL Server must remain private.
