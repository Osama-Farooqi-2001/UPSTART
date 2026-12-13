-- Optional CNIC back document path on PLATFORM_USER_PROFILES.
-- Safe to re-run.

IF COL_LENGTH('dbo.PLATFORM_USER_PROFILES', 'CnicBackDocumentUrl') IS NULL
BEGIN
    ALTER TABLE dbo.PLATFORM_USER_PROFILES
        ADD CnicBackDocumentUrl NVARCHAR(500) NULL;
END
GO
