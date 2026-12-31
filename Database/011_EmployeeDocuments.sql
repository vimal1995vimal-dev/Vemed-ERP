IF OBJECT_ID(N'hr.EmployeeDocuments', N'U') IS NULL
BEGIN
    CREATE TABLE hr.EmployeeDocuments
    (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeDocuments PRIMARY KEY,
        EmployeeId int NOT NULL,
        DocumentType nvarchar(40) NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StorageKey nvarchar(80) NOT NULL,
        ContentType nvarchar(100) NOT NULL,
        SizeBytes bigint NOT NULL,
        ScanStatus nvarchar(20) NOT NULL CONSTRAINT DF_EmployeeDocuments_ScanStatus DEFAULT N'PendingScan',
        ReviewedByUserId nvarchar(450) NULL,
        UploadedUtc datetime2 NOT NULL CONSTRAINT DF_EmployeeDocuments_UploadedUtc DEFAULT SYSUTCDATETIME(),
        ReviewedUtc datetime2 NULL,
        CONSTRAINT FK_EmployeeDocuments_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id) ON DELETE CASCADE,
        CONSTRAINT FK_EmployeeDocuments_AspNetUsers FOREIGN KEY (ReviewedByUserId) REFERENCES hr.AspNetUsers(Id),
        CONSTRAINT UQ_EmployeeDocuments_StorageKey UNIQUE (StorageKey),
        CONSTRAINT CK_EmployeeDocuments_Size CHECK (SizeBytes BETWEEN 1 AND 5242880),
        CONSTRAINT CK_EmployeeDocuments_ScanStatus CHECK (ScanStatus IN (N'PendingScan',N'Clean',N'Rejected')),
        CONSTRAINT CK_EmployeeDocuments_Type CHECK (DocumentType IN (N'Identity',N'Address',N'Education',N'BankProof',N'Other'))
    );
    CREATE INDEX IX_EmployeeDocuments_EmployeeId_UploadedUtc ON hr.EmployeeDocuments(EmployeeId, UploadedUtc);
    CREATE INDEX IX_EmployeeDocuments_ScanStatus ON hr.EmployeeDocuments(ScanStatus);
END;
