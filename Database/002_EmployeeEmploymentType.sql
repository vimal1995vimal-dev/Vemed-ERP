-- Safe incremental schema update for existing Vemed ERP Employee Master.
IF COL_LENGTH(N'hr.Employees', N'EmploymentType') IS NULL
    ALTER TABLE hr.Employees ADD EmploymentType nvarchar(30) NULL;
