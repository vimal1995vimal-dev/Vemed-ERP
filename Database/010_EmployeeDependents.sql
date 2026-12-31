IF OBJECT_ID(N'hr.EmployeeDependents', N'U') IS NULL
BEGIN
    CREATE TABLE hr.EmployeeDependents
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeDependents PRIMARY KEY,
        EmployeeId int NOT NULL,
        FullName nvarchar(160) NOT NULL,
        Relationship nvarchar(40) NOT NULL,
        DateOfBirth date NULL,
        Phone nvarchar(30) NULL,
        IsEmergencyContact bit NOT NULL CONSTRAINT DF_EmployeeDependents_Emergency DEFAULT 0,
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_EmployeeDependents_CreatedUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_EmployeeDependents_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id) ON DELETE CASCADE,
        CONSTRAINT CK_EmployeeDependents_Dob CHECK (DateOfBirth IS NULL OR DateOfBirth <= CONVERT(date, SYSUTCDATETIME()))
    );
    CREATE INDEX IX_EmployeeDependents_EmployeeId ON hr.EmployeeDependents(EmployeeId);
END;
