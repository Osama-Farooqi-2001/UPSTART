USE [UPSTART]
GO
/*
  Marketing / Courier do not collect a real CNIC.
  Backfill SETUP_USERS_PERSONAL_MASTER.CNIC to the shared placeholder for those roles.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;

DECLARE @Placeholder NVARCHAR(20) = N'00000-0000000-0';

;WITH RoleUsers AS (
    SELECT DISTINCT spm.UserId AS Id
    FROM SETUP_PLATFORM_MASTER spm
    WHERE LOWER(LTRIM(RTRIM(spm.RoleName))) IN (N'marketing', N'courier', N'courior', N'markerting')
)
UPDATE u
SET u.CNIC = @Placeholder
FROM SETUP_USERS_PERSONAL_MASTER u
INNER JOIN RoleUsers r ON r.Id = u.Id
WHERE NULLIF(LTRIM(RTRIM(u.CNIC)), N'') IS NULL
   OR u.CNIC <> @Placeholder;

PRINT CONCAT('Placeholder CNIC applied. Rows affected: ', @@ROWCOUNT);
GO
