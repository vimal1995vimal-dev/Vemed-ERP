-- Incremental Employee-to-Identity account link.
-- Run after the Identity schema (hr.AspNetUsers) and hr.Employees exist.
IF COL_LENGTH(N'hr.Employees', N'UserId') IS NULL
    ALTER TABLE hr.Employees ADD UserId nvarchar(450) NULL;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Employees_UserId' AND object_id = OBJECT_ID(N'hr.Employees')
)
    CREATE UNIQUE INDEX IX_Employees_UserId
        ON hr.Employees(UserId)
        WHERE UserId IS NOT NULL;

IF OBJECT_ID(N'hr.AspNetUsers', N'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM sys.foreign_keys
       WHERE name = N'FK_Employees_AspNetUsers_UserId'
   )
BEGIN
    ALTER TABLE hr.Employees WITH CHECK
        ADD CONSTRAINT FK_Employees_AspNetUsers_UserId
        FOREIGN KEY (UserId) REFERENCES hr.AspNetUsers(Id);
END;
