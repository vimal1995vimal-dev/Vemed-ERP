IF OBJECT_ID(N'hr.UserNotifications', N'U') IS NULL
BEGIN
    CREATE TABLE hr.UserNotifications
    (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserNotifications PRIMARY KEY,
        UserId nvarchar(450) NOT NULL,
        Title nvarchar(120) NOT NULL,
        Message nvarchar(1000) NOT NULL,
        Link nvarchar(300) NULL,
        CreatedUtc datetime2 NOT NULL CONSTRAINT DF_UserNotifications_CreatedUtc DEFAULT SYSUTCDATETIME(),
        ReadUtc datetime2 NULL,
        CONSTRAINT FK_UserNotifications_AspNetUsers FOREIGN KEY (UserId) REFERENCES hr.AspNetUsers(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_UserNotifications_UserId_CreatedUtc ON hr.UserNotifications(UserId, CreatedUtc DESC);
END;
