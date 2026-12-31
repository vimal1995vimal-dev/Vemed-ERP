IF OBJECT_ID(N'hr.EmployeeBankDetails', N'U') IS NULL
BEGIN
    CREATE TABLE hr.EmployeeBankDetails
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeBankDetails PRIMARY KEY,
        EmployeeId int NOT NULL,
        CipherText nvarchar(2048) NOT NULL,
        Nonce nvarchar(64) NOT NULL,
        AuthTag nvarchar(64) NOT NULL,
        UpdatedUtc datetime2 NOT NULL CONSTRAINT DF_EmployeeBankDetails_UpdatedUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_EmployeeBankDetails_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id) ON DELETE CASCADE,
        CONSTRAINT UQ_EmployeeBankDetails_EmployeeId UNIQUE (EmployeeId)
    );
END;
