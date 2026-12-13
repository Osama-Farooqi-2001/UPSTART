-- Add profile completion timestamp (safe to re-run).
USE [UPSTART];
GO

IF COL_LENGTH('dbo.PLATFORM_USER_PROFILES', 'ProfileCompletedAt') IS NULL
BEGIN
    ALTER TABLE dbo.PLATFORM_USER_PROFILES
    ADD ProfileCompletedAt datetime2(7) NULL;
END
GO

-- Unique email already enforced by Identity NormalizedEmail index; ensure if missing.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'EmailIndex'
      AND object_id = OBJECT_ID(N'dbo.SETUP_USERS_PERSONAL_MASTER')
)
BEGIN
    CREATE UNIQUE INDEX EmailIndex
        ON dbo.SETUP_USERS_PERSONAL_MASTER (NormalizedEmail)
        WHERE NormalizedEmail IS NOT NULL;
END
GO
