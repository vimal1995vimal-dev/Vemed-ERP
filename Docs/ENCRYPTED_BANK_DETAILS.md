# Encrypted Employee Bank Details

Employee endpoints:
- `GET /api/self-service/bank-details` — returns account holder, masked account number and IFSC.
- `PUT /api/self-service/bank-details` — saves account holder, account number and IFSC.

HR/Admin:
- `GET /api/hr/employees/{employeeId}/bank-details` — authorized full bank details for payroll operations.

The API stores only AES-256-GCM ciphertext, nonce and authentication tag. It does not store the account number or IFSC in plaintext. Bank details are not written to audit request bodies or application logs.

## Required secret configuration

Generate a 32-byte key once on a trusted administrator workstation:

```powershell
$key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$key
```

Set the returned value as the server environment variable `BankData__EncryptionKey`. Do not commit it, send it in chat/email, or put it in appsettings.json. Back up the key in an approved encrypted secret vault. Losing or rotating this key without a re-encryption process makes saved bank details unrecoverable.

## Production gate

- Use a dedicated service identity and restrict environment variable access.
- Back up database and encryption key separately, then test restore/decryption.
- Add key rotation and re-encryption tooling before routine rotation.
- Add HR read audit events with employee reference, but never record plaintext bank fields.
- Validate bank account and IFSC data with the employee and bank before payroll transfer.

If the encryption key is absent or invalid, the bank endpoints return service unavailable rather than saving plaintext.
