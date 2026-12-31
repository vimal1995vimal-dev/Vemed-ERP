# Employee Document Vault

Employee endpoints:
- `GET /api/self-service/documents`
- `POST /api/self-service/documents` (multipart file + documentType)
- `GET /api/self-service/documents/{id}/download` (Clean documents only)
- `DELETE /api/self-service/documents/{id}` (only PendingScan/Rejected uploads)

HR/Admin:
- `GET /api/self-service/documents/review-queue`
- `GET /api/self-service/documents/{id}/quarantine` (retrieve pending file for malware scanning)
- `PUT /api/self-service/documents/{id}/review` with status Clean or Rejected after scanning.

Files are restricted to PDF, PNG and JPG/JPEG, maximum 5 MB. The API checks the extension and basic file signature, generates its own storage key and stores files under `App_Data/PrivateDocuments`, outside the static web root. Pending documents are not downloadable through the employee download endpoint.

## Mandatory operational controls

There is no automated malware scanning integration yet. HR/Admin must scan the quarantined file with approved endpoint protection before marking it Clean. Signature validation is not malware detection. Storage encryption at rest, Windows directory ACLs, backups, retention, legal hold, access monitoring and a dedicated antivirus scanning service remain required before production use. Do not mark files Clean without scanning them.

Apply `Database/011_EmployeeDocuments.sql` after Employee and Identity tables exist.
