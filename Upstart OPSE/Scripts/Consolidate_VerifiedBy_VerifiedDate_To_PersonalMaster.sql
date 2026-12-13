/*

  Move VerifiedBy / VerifiedDate onto SETUP_USERS_PERSONAL_MASTER only.

  Copies values from SETUP_PLATFORM_MASTER (VERIFIEDBY / VERIFIEDDATE), then drops those columns from platform.

*/

USE [UPSTART];

GO



SET ANSI_NULLS ON;

GO

SET QUOTED_IDENTIFIER ON;

GO



-- 1) Ensure personal master has VerifiedDate / VerifiedBy

IF COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'VerifiedDate') IS NULL

BEGIN

    ALTER TABLE dbo.SETUP_USERS_PERSONAL_MASTER

        ADD VerifiedDate datetime2(7) NULL;

END

GO



IF COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'VerifiedBy') IS NULL

BEGIN

    ALTER TABLE dbo.SETUP_USERS_PERSONAL_MASTER

        ADD VerifiedBy nvarchar(450) NULL;

END

GO



-- 2) Sync from platform → personal (platform wins when present)

IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'VERIFIEDDATE') IS NOT NULL

   AND COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'VerifiedDate') IS NOT NULL

BEGIN

    EXEC(N'

        UPDATE u

        SET u.VerifiedDate = COALESCE(p.VERIFIEDDATE, u.VerifiedDate)

        FROM dbo.SETUP_USERS_PERSONAL_MASTER u

        INNER JOIN dbo.SETUP_PLATFORM_MASTER p ON p.UserId = u.Id

        WHERE p.VERIFIEDDATE IS NOT NULL;

    ');

END

GO



IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'VERIFIEDBY') IS NOT NULL

   AND COL_LENGTH(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'VerifiedBy') IS NOT NULL

BEGIN

    EXEC(N'

        UPDATE u

        SET u.VerifiedBy = COALESCE(NULLIF(LTRIM(RTRIM(p.VERIFIEDBY)), ''''), u.VerifiedBy)

        FROM dbo.SETUP_USERS_PERSONAL_MASTER u

        INNER JOIN dbo.SETUP_PLATFORM_MASTER p ON p.UserId = u.Id

        WHERE NULLIF(LTRIM(RTRIM(p.VERIFIEDBY)), '''') IS NOT NULL;

    ');

END

GO



-- Also sync from UserProfiles when personal columns are still empty

IF OBJECT_ID(N'dbo.UserProfiles', N'U') IS NOT NULL

BEGIN

    UPDATE u

    SET

        u.VerifiedDate = COALESCE(u.VerifiedDate, pr.VerifiedAt),

        u.VerifiedBy = COALESCE(u.VerifiedBy, pr.VerifiedByAdminId)

    FROM dbo.SETUP_USERS_PERSONAL_MASTER u

    INNER JOIN dbo.UserProfiles pr ON pr.UserId = u.Id

    WHERE pr.VerificationStatus = N'Verified'

      AND (u.VerifiedDate IS NULL OR u.VerifiedBy IS NULL);

END

GO



-- 3) Drop platform columns

DECLARE @sql nvarchar(max);



IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'VERIFIEDDATE') IS NOT NULL

BEGIN

    SELECT @sql = N'ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP CONSTRAINT ' + QUOTENAME(dc.name)

    FROM sys.default_constraints dc

    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id

    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SETUP_PLATFORM_MASTER')

      AND c.name = N'VERIFIEDDATE';

    IF @sql IS NOT NULL EXEC sp_executesql @sql;



    ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP COLUMN VERIFIEDDATE;

END

GO



DECLARE @sql nvarchar(max);



IF COL_LENGTH(N'dbo.SETUP_PLATFORM_MASTER', N'VERIFIEDBY') IS NOT NULL

BEGIN

    SELECT @sql = N'ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP CONSTRAINT ' + QUOTENAME(dc.name)

    FROM sys.default_constraints dc

    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id

    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SETUP_PLATFORM_MASTER')

      AND c.name = N'VERIFIEDBY';

    IF @sql IS NOT NULL EXEC sp_executesql @sql;



    ALTER TABLE dbo.SETUP_PLATFORM_MASTER DROP COLUMN VERIFIEDBY;

END

GO



PRINT 'VerifiedBy / VerifiedDate now live only on SETUP_USERS_PERSONAL_MASTER.';

GO

