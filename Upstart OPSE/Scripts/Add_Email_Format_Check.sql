-- Database-level email format guard on personal master.
-- Safe to re-run. Skips if invalid existing rows would block the constraint.

USE [UPSTART];
GO

IF COL_LENGTH('dbo.SETUP_USERS_PERSONAL_MASTER', 'Email') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = N'CK_SETUP_USERS_PERSONAL_MASTER_EmailFormat'
          AND parent_object_id = OBJECT_ID(N'dbo.SETUP_USERS_PERSONAL_MASTER')
   )
BEGIN
    -- Only add when every current email already matches the rule.
    IF NOT EXISTS (
        SELECT 1
        FROM dbo.SETUP_USERS_PERSONAL_MASTER
        WHERE Email IS NULL
           OR LEN(LTRIM(RTRIM(Email))) < 6
           OR LEN(LTRIM(RTRIM(Email))) > 256
           OR CHARINDEX(N' ', Email) > 0
           OR CHARINDEX(N'@@', Email) > 0
           OR Email NOT LIKE N'%_@_%._%'
    )
    BEGIN
        ALTER TABLE dbo.SETUP_USERS_PERSONAL_MASTER WITH NOCHECK
        ADD CONSTRAINT CK_SETUP_USERS_PERSONAL_MASTER_EmailFormat
        CHECK (
            Email LIKE N'%_@_%._%'
            AND CHARINDEX(N' ', Email) = 0
            AND CHARINDEX(N'@@', Email) = 0
            AND LEN(Email) BETWEEN 6 AND 256
        );
    END
END
GO
