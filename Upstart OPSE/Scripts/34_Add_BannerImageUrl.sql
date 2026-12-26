/*
  Profile banner (cover photo) URL on PLATFORM_USER_PROFILES.
  Applied automatically at API startup by ProfileBannerSchemaInstaller. Safe to re-run.
*/
IF COL_LENGTH('dbo.PLATFORM_USER_PROFILES', 'BannerImageUrl') IS NULL
BEGIN
    ALTER TABLE dbo.PLATFORM_USER_PROFILES
        ADD BannerImageUrl NVARCHAR(500) NULL;
END
