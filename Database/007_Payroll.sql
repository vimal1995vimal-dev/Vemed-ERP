IF OBJECT_ID(N'hr.SalaryStructures', N'U') IS NULL
BEGIN
    CREATE TABLE hr.SalaryStructures
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SalaryStructures PRIMARY KEY,
        EmployeeId int NOT NULL,
        EffectiveFrom date NOT NULL,
        EffectiveTo date NULL,
        BasicMonthly decimal(18,2) NOT NULL,
        HraMonthly decimal(18,2) NOT NULL,
        OtherAllowancesMonthly decimal(18,2) NOT NULL CONSTRAINT DF_SalaryStructures_Allowances DEFAULT 0,
        OtherDeductionsMonthly decimal(18,2) NOT NULL CONSTRAINT DF_SalaryStructures_Deductions DEFAULT 0,
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_SalaryStructures_CreatedUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_SalaryStructures_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id),
        CONSTRAINT CK_SalaryStructures_Dates CHECK (EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom),
        CONSTRAINT CK_SalaryStructures_Amounts CHECK (BasicMonthly >= 0 AND HraMonthly >= 0 AND OtherAllowancesMonthly >= 0 AND OtherDeductionsMonthly >= 0)
    );
    CREATE INDEX IX_SalaryStructures_Employee_Effective ON hr.SalaryStructures(EmployeeId, EffectiveFrom, EffectiveTo);
END;

IF OBJECT_ID(N'hr.PayrollEntries', N'U') IS NULL
BEGIN
    CREATE TABLE hr.PayrollEntries
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PayrollEntries PRIMARY KEY,
        EmployeeId int NOT NULL,
        PayrollYear int NOT NULL,
        PayrollMonth int NOT NULL,
        CalendarDays int NOT NULL,
        PayableDays decimal(18,2) NOT NULL,
        BasicPay decimal(18,2) NOT NULL,
        HraPay decimal(18,2) NOT NULL,
        OtherAllowances decimal(18,2) NOT NULL,
        OtherDeductions decimal(18,2) NOT NULL,
        PfDeduction decimal(18,2) NOT NULL,
        EsiDeduction decimal(18,2) NOT NULL,
        ProfessionalTax decimal(18,2) NOT NULL,
        TdsDeduction decimal(18,2) NOT NULL,
        GrossPay decimal(18,2) NOT NULL,
        TotalDeductions decimal(18,2) NOT NULL,
        NetPay decimal(18,2) NOT NULL,
        Status nvarchar(20) NOT NULL CONSTRAINT DF_PayrollEntries_Status DEFAULT N'Draft',
        ReviewedByUserId nvarchar(450) NULL,
        ReviewedUtc datetime2 NULL,
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_PayrollEntries_CreatedUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_PayrollEntries_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id),
        CONSTRAINT FK_PayrollEntries_AspNetUsers FOREIGN KEY (ReviewedByUserId) REFERENCES hr.AspNetUsers(Id),
        CONSTRAINT CK_PayrollEntries_Period CHECK (PayrollYear BETWEEN 2000 AND 2100 AND PayrollMonth BETWEEN 1 AND 12),
        CONSTRAINT CK_PayrollEntries_Days CHECK (CalendarDays BETWEEN 28 AND 31 AND PayableDays >= 0 AND PayableDays <= CalendarDays),
        CONSTRAINT CK_PayrollEntries_Amounts CHECK (GrossPay >= 0 AND TotalDeductions >= 0 AND NetPay >= 0),
        CONSTRAINT CK_PayrollEntries_Status CHECK (Status IN (N'Draft',N'Approved',N'Finalized'))
    );
    CREATE UNIQUE INDEX UX_PayrollEntries_Employee_Period ON hr.PayrollEntries(EmployeeId, PayrollYear, PayrollMonth);
    CREATE INDEX IX_PayrollEntries_Period_Status ON hr.PayrollEntries(PayrollYear, PayrollMonth, Status);
END;
