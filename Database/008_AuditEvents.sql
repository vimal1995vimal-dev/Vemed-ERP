IF OBJECT_ID(N'hr.AuditEvents', N'U') IS NULL
BEGIN
    CREATE TABLE hr.AuditEvents
    (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditEvents PRIMARY KEY,
        UserId nvarchar(450) NULL,
        Action nvarchar(80) NOT NULL,
        Path nvarchar(500) NOT NULL,
        HttpMethod nvarchar(10) NOT NULL,
        StatusCode int NOT NULL,
        OccurredUtc datetime2 NOT NULL CONSTRAINT DF_AuditEvents_OccurredUtc DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_AuditEvents_OccurredUtc ON hr.AuditEvents(OccurredUtc DESC);
    CREATE INDEX IX_AuditEvents_UserId ON hr.AuditEvents(UserId);
END;
