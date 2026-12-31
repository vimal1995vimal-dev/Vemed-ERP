-- Leave request and review workflow.
-- Requires hr.Employees and hr.AspNetUsers to exist.
IF OBJECT_ID(N'hr.LeaveRequests', N'U') IS NULL
BEGIN
    CREATE TABLE hr.LeaveRequests
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LeaveRequests PRIMARY KEY,
        EmployeeId int NOT NULL,
        LeaveType nvarchar(30) NOT NULL,
        StartDate date NOT NULL,
        EndDate date NOT NULL,
        Reason nvarchar(1000) NOT NULL,
        Status nvarchar(20) NOT NULL CONSTRAINT DF_LeaveRequests_Status DEFAULT N'Pending',
        RequestedUtc datetime2 NOT NULL CONSTRAINT DF_LeaveRequests_RequestedUtc DEFAULT SYSUTCDATETIME(),
        ReviewedByUserId nvarchar(450) NULL,
        ReviewedUtc datetime2 NULL,
        ReviewerComment nvarchar(1000) NULL,
        CONSTRAINT FK_LeaveRequests_Employees_EmployeeId
            FOREIGN KEY (EmployeeId) REFERENCES hr.Employees(Id),
        CONSTRAINT FK_LeaveRequests_AspNetUsers_ReviewedByUserId
            FOREIGN KEY (ReviewedByUserId) REFERENCES hr.AspNetUsers(Id),
        CONSTRAINT CK_LeaveRequests_DateRange CHECK (EndDate >= StartDate),
        CONSTRAINT CK_LeaveRequests_Status CHECK (Status IN (N'Pending', N'Approved', N'Rejected')),
        CONSTRAINT CK_LeaveRequests_Type CHECK (LeaveType IN (N'Annual', N'Sick', N'Unpaid', N'Other'))
    );
    CREATE INDEX IX_LeaveRequests_EmployeeId_StartDate_EndDate
        ON hr.LeaveRequests(EmployeeId, StartDate, EndDate);
    CREATE INDEX IX_LeaveRequests_Status_RequestedUtc
        ON hr.LeaveRequests(Status, RequestedUtc);
END;
