IF SCHEMA_ID(N'hr') IS NULL EXEC(N'CREATE SCHEMA hr');
IF OBJECT_ID(N'hr.Employees', N'U') IS NULL
BEGIN
    CREATE TABLE hr.Employees (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Employees PRIMARY KEY,
        EmployeeCode nvarchar(30) NOT NULL,
        FullName nvarchar(160) NOT NULL,
        Department nvarchar(100) NULL,
        Designation nvarchar(100) NULL,
        Email nvarchar(254) NULL,
        Phone nvarchar(30) NULL,
        JoiningDate date NULL,
        IsActive bit NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT(1),
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_Employees_CreatedUtc DEFAULT(SYSUTCDATETIME())
    );
    CREATE UNIQUE INDEX UX_Employees_EmployeeCode ON hr.Employees(EmployeeCode);
END;
