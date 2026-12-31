# Security, Audit, Notifications and Dashboard

## Persisted audit events

The API audit middleware records write requests under `/api/*` (POST, PUT, PATCH and DELETE), excluding login, bootstrap-admin and CSRF token endpoints. It stores authenticated user ID when available, HTTP method, path, response status and UTC timestamp. Request bodies, passwords and tokens are never stored.

Admin-only:
- `GET /api/admin/audit?page=1&pageSize=100`

Audit persistence failure is logged server-side and does not fail the user's API request. This means monitoring and backup of the audit table are operational requirements.

## In-app notifications

- `GET /api/notifications?unreadOnly=true&page=1&pageSize=50`
- `PUT /api/notifications/{id}/read`

A new leave request notifies HR, Management and Admin accounts. A leave decision notifies the linked employee account. Each user can only view or mark their own notifications as read.

## Dashboard

- `GET /api/dashboard/summary` — HR, Management and Admin summary counts for active/inactive employees, today's recorded attendance and current-month payroll workflow.

## Database scripts

Apply scripts 008 and 009 after the Identity tables exist:
- `Database/008_AuditEvents.sql`
- `Database/009_Notifications.sql`

## Security limitations

This is an initial audit trail, not a tamper-proof compliance archive. Retention, archival, alerting, immutable storage and export controls remain to be designed. MFA, rate limiting, password reset, email verification and external notification delivery are also pending. HTTPS and secure cookies are configured for non-development environments; production must still be deployed behind a correctly configured HTTPS endpoint.
