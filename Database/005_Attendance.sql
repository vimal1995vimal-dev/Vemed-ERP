-- Daily attendance register with one record per employee per date.
IF OBJECT_ID(N'hr.AttendanceRecords', N'U') IS NULL
BEGIN
    CREATE TABLE hr.AttendanceRecords
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AttendanceRecords PRIMARY KEY,
        EmployeeId int NOT NULL,
        AttendanceDate date NOT NULL,
        InTime time(0) NULL,
        OutTime time(0) NULL,
        Status nvarchar(20) NOT NULL CONSTRAINT DF_AttendanceRecords_Status DEFAULT N'Present',
        Source nvarchar(20) NOT NULL CONSTRAINT DF_AttendanceRecords_Source DEFAULT N'Manual',
        Note nvarchar(500) NULL,
        CreatedByUserId nvarchar(450) NULL,
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_AttendanceRecords_CreatedUtc DEFAULT SYSUTCDATETIME(),
        UpdatedUtc datetime2 NULL,
        CONSTRAINT FK_AttendanceRecords_Employees FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id),
        CONSTRAINT FK_AttendanceRecords_AspNetUsers FOREIGN KEY (CreatedByUserId) REFERENCES hr.AspNetUsers(Id),
        CONSTRAINT CK_AttendanceRecords_Status CHECK (Status IN (N'Present',N'Absent',N'HalfDay',N'Leave',N'Holiday',N'WeeklyOff')),
        CONSTRAINT CK_AttendanceRecords_Time CHECK (InTime IS NULL OR OutTime IS NULL OR OutTime > InTime)
    );
    CREATE UNIQUE INDEX UX_AttendanceRecords_Employee_Date
        ON hr.AttendanceRecords(EmployeeId, AttendanceDate);
    CREATE INDEX IX_AttendanceRecords_Date_Status
        ON hr.AttendanceRecords(AttendanceDate, Status);
END;
