IF OBJECT_ID(N'hr.WorkShifts', N'U') IS NULL
BEGIN
    CREATE TABLE hr.WorkShifts
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_WorkShifts PRIMARY KEY,
        Name nvarchar(80) NOT NULL,
        StartTime time(0) NOT NULL,
        EndTime time(0) NOT NULL,
        BreakMinutes int NOT NULL CONSTRAINT DF_WorkShifts_Break DEFAULT 0,
        GraceMinutes int NOT NULL CONSTRAINT DF_WorkShifts_Grace DEFAULT 0,
        IsActive bit NOT NULL CONSTRAINT DF_WorkShifts_IsActive DEFAULT 1,
        CONSTRAINT CK_WorkShifts_Break CHECK (BreakMinutes BETWEEN 0 AND 240),
        CONSTRAINT CK_WorkShifts_Grace CHECK (GraceMinutes BETWEEN 0 AND 120),
        CONSTRAINT CK_WorkShifts_Times CHECK (StartTime <> EndTime)
    );
    CREATE UNIQUE INDEX UX_WorkShifts_Name ON hr.WorkShifts(Name);
END;

IF OBJECT_ID(N'hr.EmployeeShiftAssignments', N'U') IS NULL
BEGIN
    CREATE TABLE hr.EmployeeShiftAssignments
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeShiftAssignments PRIMARY KEY,
        EmployeeId int NOT NULL,
        WorkShiftId int NOT NULL,
        EffectiveFrom date NOT NULL,
        EffectiveTo date NULL,
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_EmployeeShiftAssignments_CreatedUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_EmployeeShiftAssignments_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id),
        CONSTRAINT FK_EmployeeShiftAssignments_WorkShifts FOREIGN KEY (WorkShiftId) REFERENCES hr.WorkShifts(Id),
        CONSTRAINT CK_EmployeeShiftAssignments_Dates CHECK (EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom)
    );
    CREATE INDEX IX_EmployeeShiftAssignments_Employee_Effective
        ON hr.EmployeeShiftAssignments(EmployeeId, EffectiveFrom, EffectiveTo);
END;
