/*
  Consolidate IsActive / IsVerified onto SETUP_USERS_PERSONAL_MASTER only.
  Copies values from SETUP_PLATFORM_MASTER, then drops those columns from platform.
*/
USE [UPSTART];
GO

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- 1) Ensure personal master has IsVerified
IF COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'IsVerified') IS NULL
BEGIN
    ALTER TABLE dbo.SETUP_USERS_PERSONAL_MASTER
        ADD IsVerified bit NOT NULL
            CONSTRAINT DF_SETUP_USERS_PERSONAL_MASTER_IsVerified DEFAULT (0);
END
GO

-- 2) Sync flags from platform → personal (platform wins when present)
IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'IsActive') IS NOT NULL
   AND COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'IsActive') IS NOT NULL
BEGIN
    UPDATE u
    SET u.IsActive = p.IsActive
    FROM dbo.SETUP_USERS_PERSONAL_MASTER u
    INNER JOIN dbo.SETUP_PLATFORM_MASTER p ON p.UserId = u.Id;
END
GO

IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'IsVerified') IS NOT NULL
   AND COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'IsVerified') IS NOT NULL
BEGIN
    UPDATE u
    SET u.IsVerified = p.IsVerified
    FROM dbo.SETUP_USERS_PERSONAL_MASTER u
    INNER JOIN dbo.SETUP_PLATFORM_MASTER p ON p.UserId = u.Id;
END
GO

-- Also sync legacy IsProfileVerified column name if present (dynamic SQL — column may not exist)
IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'IsProfileVerified') IS NOT NULL
   AND COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'IsVerified') IS NOT NULL
BEGIN
    EXEC(N'
        UPDATE u
        SET u.IsVerified = p.IsProfileVerified
        FROM dbo.SETUP_USERS_PERSONAL_MASTER u
        INNER JOIN dbo.SETUP_PLATFORM_MASTER p ON p.UserId = u.Id;
    ');
END
GO

-- Align with UserProfiles verification status when profiles say Verified
IF OBJECT_ID(N'dbo.UserProfiles', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'IsVerified') IS NOT NULL
BEGIN
    UPDATE u
    SET u.IsVerified = 1
    FROM dbo.SETUP_USERS_PERSONAL_MASTER u
    INNER JOIN dbo.UserProfiles pr ON pr.UserId = u.Id
    WHERE pr.VerificationStatus = N'Verified';
END
GO

-- 3) Drop platform flag columns (and default constraints if any)
DECLARE @sql nvarchar(max);

IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'IsActive') IS NOT NULL
BEGIN
    SELECT @sql = N'ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP CONSTRAINT ' + QUOTENAME(dc.name)
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SETUP_PLATFORM_MASTER')
      AND c.name = N'IsActive';
    IF @sql IS NOT NULL EXEC sp_executesql @sql;

    ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP COLUMN IsActive;
END
GO

DECLARE @sql nvarchar(max);

IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'IsVerified') IS NOT NULL
BEGIN
    SELECT @sql = N'ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP CONSTRAINT ' + QUOTENAME(dc.name)
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SETUP_PLATFORM_MASTER')
      AND c.name = N'IsVerified';
    IF @sql IS NOT NULL EXEC sp_executesql @sql;

    ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP COLUMN IsVerified;
END
GO

DECLARE @sql nvarchar(max);

IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'IsProfileVerified') IS NOT NULL
BEGIN
    SELECT @sql = N'ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP CONSTRAINT ' + QUOTENAME(dc.name)
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SETUP_PLATFORM_MASTER')
      AND c.name = N'IsProfileVerified';
    IF @sql IS NOT NULL EXEC sp_executesql @sql;

    ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP COLUMN IsProfileVerified;
END
GO

PRINT 'IsActive / IsVerified now live only on SETUP_USERS_PERSONAL_MASTER.';
GO
