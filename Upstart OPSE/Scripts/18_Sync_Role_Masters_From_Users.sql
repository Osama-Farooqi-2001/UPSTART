USE [UPSTART]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* =========================================================
   18 — Sync SETUP_VENDOR / MENTOR / MARKETING / COURIOR masters
        from real SETUP_PLATFORM_MASTER + personal + profile data.
        Removes orphan dummy rows (USR-VND-*, USR-MNT-*, etc.).
   ========================================================= */

-- 1) Drop master rows that do not belong to a matching live platform role
DELETE m
FROM dbo.SETUP_VENDOR_MASTER m
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.SETUP_PLATFORM_MASTER p
    WHERE p.UserId = m.USER_ID AND UPPER(p.RoleName) = N'VENDOR');

DELETE m
FROM dbo.SETUP_MENTOR_MASTER m
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.SETUP_PLATFORM_MASTER p
    WHERE p.UserId = m.USER_ID AND UPPER(p.RoleName) = N'MENTOR');

DELETE m
FROM dbo.SETUP_MARKETING_MASTER m
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.SETUP_PLATFORM_MASTER p
    WHERE p.UserId = m.USER_ID AND UPPER(p.RoleName) = N'MARKETING');

DELETE m
FROM dbo.SETUP_COURIOR_MASTER m
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.SETUP_PLATFORM_MASTER p
    WHERE p.UserId = m.USER_ID AND UPPER(p.RoleName) IN (N'COURIER', N'COURIOR'));
GO

-- 2) Upsert vendors from live users
MERGE dbo.SETUP_VENDOR_MASTER AS t
USING (
    SELECT
        p.UserId,
        LEFT(LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N'')))), 200) AS BusinessName,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 500) AS Tagline,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.Category)), N''), N'Retail'), 100) AS PrimaryCategory,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Domain)), N''), 100) AS PrimaryDomain,
        LEFT(NULLIF(LTRIM(RTRIM(pr.NtnNumber)), N''), 50) AS NtnNumber,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerificationStatus)), N''), N'Pending'), 30) AS VerificationStatus,
        ISNULL(pr.AverageRating, 0) AS AverageRating,
        ISNULL(pr.ReviewCount, 0) AS ReviewCount,
        LEFT(NULLIF(LTRIM(RTRIM(pr.ProfileImageUrl)), N''), 500) AS ProfileImageUrl,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(LEFT(u.Address, CHARINDEX(N',', u.Address) - 1)))
                  ELSE NULLIF(LTRIM(RTRIM(u.Address)), N'') END, 100) AS City,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(RIGHT(u.Address, CHARINDEX(N',', REVERSE(u.Address)) - 1)))
                  ELSE N'Pakistan' END, 100) AS Country,
        CAST(CASE WHEN u.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS IsActive,
        CAST(CASE WHEN u.IsActive = 1 AND ISNULL(pr.IsProfileComplete, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsSearchable,
        LEFT(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName, N' ', pr.Category, N' ', pr.Domain, N' ', u.UserName))), 1000) AS SearchKeywords,
        LEFT(LOWER(REPLACE(REPLACE(ISNULL(u.UserName, p.UserId), N'.', N'-'), N' ', N'-')), 200) AS ProfileSlug,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 4000) AS About,
        LEFT(NULLIF(LTRIM(RTRIM(u.Address)), N''), 500) AS BusinessAddress,
        LEFT(NULLIF(LTRIM(RTRIM(pr.CnicDocumentUrl)), N''), 500) AS CnicDocumentUrl,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerifiedByAdminId)), N''), NULLIF(LTRIM(RTRIM(u.VerifiedBy)), N'')), 450) AS VerifiedByAdminId,
        COALESCE(pr.VerifiedAt, u.VerifiedDate) AS VerifiedAt,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(u.UserName)), N''), N'system'), 100) AS CreatedBy
    FROM dbo.SETUP_PLATFORM_MASTER p
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER u ON u.Id = p.UserId
    LEFT JOIN dbo.PLATFORM_USER_PROFILES pr ON pr.UserId = p.UserId
    WHERE UPPER(p.RoleName) = N'VENDOR'
) AS s
ON t.USER_ID = s.UserId
WHEN MATCHED THEN UPDATE SET
    t.BUSINESS_NAME = s.BusinessName,
    t.TAGLINE = s.Tagline,
    t.PRIMARY_CATEGORY = s.PrimaryCategory,
    t.PRIMARY_DOMAIN = s.PrimaryDomain,
    t.NTN_NUMBER = s.NtnNumber,
    t.VERIFICATION_STATUS = s.VerificationStatus,
    t.AVERAGE_RATING = s.AverageRating,
    t.REVIEW_COUNT = s.ReviewCount,
    t.PROFILE_IMAGE_URL = s.ProfileImageUrl,
    t.CITY = s.City,
    t.COUNTRY = s.Country,
    t.IS_ACTIVE = s.IsActive,
    t.IS_SEARCHABLE = s.IsSearchable,
    t.SEARCH_KEYWORDS = s.SearchKeywords,
    t.PROFILE_SLUG = s.ProfileSlug,
    t.ABOUT = s.About,
    t.BUSINESS_ADDRESS = s.BusinessAddress,
    t.CNIC_DOCUMENT_URL = s.CnicDocumentUrl,
    t.VERIFIED_BY_ADMIN_ID = s.VerifiedByAdminId,
    t.VERIFIED_AT = s.VerifiedAt,
    t.MODIFIED_DATE = SYSUTCDATETIME(),
    t.MODIFIED_BY = s.CreatedBy
WHEN NOT MATCHED THEN INSERT (
    USER_ID, BUSINESS_NAME, TAGLINE, PRIMARY_CATEGORY, PRIMARY_DOMAIN, NTN_NUMBER,
    VERIFICATION_STATUS, AVERAGE_RATING, REVIEW_COUNT, MIN_ORDER_VALUE,
    PROFILE_IMAGE_URL, CITY, COUNTRY, IS_ACTIVE, IS_SEARCHABLE, SEARCH_KEYWORDS,
    PROFILE_SLUG, ABOUT, BUSINESS_ADDRESS, CNIC_DOCUMENT_URL, VERIFIED_BY_ADMIN_ID,
    VERIFIED_AT, CREATED_DATE, CREATED_BY)
VALUES (
    s.UserId, s.BusinessName, s.Tagline, s.PrimaryCategory, s.PrimaryDomain, s.NtnNumber,
    s.VerificationStatus, s.AverageRating, s.ReviewCount, 0,
    s.ProfileImageUrl, s.City, s.Country, s.IsActive, s.IsSearchable, s.SearchKeywords,
    s.ProfileSlug, s.About, s.BusinessAddress, s.CnicDocumentUrl, s.VerifiedByAdminId,
    s.VerifiedAt, SYSUTCDATETIME(), s.CreatedBy);
GO

-- 3) Upsert mentors
MERGE dbo.SETUP_MENTOR_MASTER AS t
USING (
    SELECT
        p.UserId,
        LEFT(LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N'')))), 200) AS DisplayName,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 500) AS Tagline,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.Category)), N''), N'Mentoring'), 100) AS PrimaryCategory,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Domain)), N''), 100) AS PrimaryDomain,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerificationStatus)), N''), N'Pending'), 30) AS VerificationStatus,
        ISNULL(pr.AverageRating, 0) AS AverageRating,
        ISNULL(pr.ReviewCount, 0) AS ReviewCount,
        ISNULL(pr.HourlyRate, 0) AS HourlyRate,
        LEFT(NULLIF(LTRIM(RTRIM(pr.ProfileImageUrl)), N''), 500) AS ProfileImageUrl,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(LEFT(u.Address, CHARINDEX(N',', u.Address) - 1)))
                  ELSE NULLIF(LTRIM(RTRIM(u.Address)), N'') END, 100) AS City,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(RIGHT(u.Address, CHARINDEX(N',', REVERSE(u.Address)) - 1)))
                  ELSE N'Pakistan' END, 100) AS Country,
        CAST(CASE WHEN u.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS IsActive,
        CAST(CASE WHEN u.IsActive = 1 AND ISNULL(pr.IsProfileComplete, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsSearchable,
        LEFT(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName, N' ', pr.Category, N' ', pr.Domain, N' ', u.UserName))), 1000) AS SearchKeywords,
        LEFT(LOWER(REPLACE(REPLACE(ISNULL(u.UserName, p.UserId), N'.', N'-'), N' ', N'-')), 200) AS ProfileSlug,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 4000) AS About,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Domain)), N''), 1000) AS ExpertiseAreas,
        LEFT(NULLIF(LTRIM(RTRIM(pr.CnicDocumentUrl)), N''), 500) AS CnicDocumentUrl,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerifiedByAdminId)), N''), NULLIF(LTRIM(RTRIM(u.VerifiedBy)), N'')), 450) AS VerifiedByAdminId,
        COALESCE(pr.VerifiedAt, u.VerifiedDate) AS VerifiedAt,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(u.UserName)), N''), N'system'), 100) AS CreatedBy
    FROM dbo.SETUP_PLATFORM_MASTER p
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER u ON u.Id = p.UserId
    LEFT JOIN dbo.PLATFORM_USER_PROFILES pr ON pr.UserId = p.UserId
    WHERE UPPER(p.RoleName) = N'MENTOR'
) AS s
ON t.USER_ID = s.UserId
WHEN MATCHED THEN UPDATE SET
    t.DISPLAY_NAME = s.DisplayName,
    t.TAGLINE = s.Tagline,
    t.PRIMARY_CATEGORY = s.PrimaryCategory,
    t.PRIMARY_DOMAIN = s.PrimaryDomain,
    t.VERIFICATION_STATUS = s.VerificationStatus,
    t.AVERAGE_RATING = s.AverageRating,
    t.REVIEW_COUNT = s.ReviewCount,
    t.HOURLY_RATE = s.HourlyRate,
    t.PROFILE_IMAGE_URL = s.ProfileImageUrl,
    t.CITY = s.City,
    t.COUNTRY = s.Country,
    t.IS_ACTIVE = s.IsActive,
    t.IS_SEARCHABLE = s.IsSearchable,
    t.SEARCH_KEYWORDS = s.SearchKeywords,
    t.PROFILE_SLUG = s.ProfileSlug,
    t.ABOUT = s.About,
    t.EXPERTISE_AREAS = s.ExpertiseAreas,
    t.CNIC_DOCUMENT_URL = s.CnicDocumentUrl,
    t.VERIFIED_BY_ADMIN_ID = s.VerifiedByAdminId,
    t.VERIFIED_AT = s.VerifiedAt,
    t.MODIFIED_DATE = SYSUTCDATETIME(),
    t.MODIFIED_BY = s.CreatedBy
WHEN NOT MATCHED THEN INSERT (
    USER_ID, DISPLAY_NAME, TAGLINE, PRIMARY_CATEGORY, PRIMARY_DOMAIN,
    VERIFICATION_STATUS, AVERAGE_RATING, REVIEW_COUNT, HOURLY_RATE, SESSION_DURATION_MIN,
    PROFILE_IMAGE_URL, CITY, COUNTRY, IS_ACTIVE, IS_SEARCHABLE, SEARCH_KEYWORDS,
    PROFILE_SLUG, ABOUT, EXPERTISE_AREAS, CNIC_DOCUMENT_URL, VERIFIED_BY_ADMIN_ID,
    VERIFIED_AT, CREATED_DATE, CREATED_BY)
VALUES (
    s.UserId, s.DisplayName, s.Tagline, s.PrimaryCategory, s.PrimaryDomain,
    s.VerificationStatus, s.AverageRating, s.ReviewCount, s.HourlyRate, 60,
    s.ProfileImageUrl, s.City, s.Country, s.IsActive, s.IsSearchable, s.SearchKeywords,
    s.ProfileSlug, s.About, s.ExpertiseAreas, s.CnicDocumentUrl, s.VerifiedByAdminId,
    s.VerifiedAt, SYSUTCDATETIME(), s.CreatedBy);
GO

-- 4) Upsert marketing
MERGE dbo.SETUP_MARKETING_MASTER AS t
USING (
    SELECT
        p.UserId,
        LEFT(LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N'')))), 200) AS AgencyName,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 500) AS Tagline,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.Category)), N''), N'Marketing'), 100) AS PrimaryCategory,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Domain)), N''), 100) AS PrimaryDomain,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerificationStatus)), N''), N'Pending'), 30) AS VerificationStatus,
        ISNULL(pr.AverageRating, 0) AS AverageRating,
        ISNULL(pr.ReviewCount, 0) AS ReviewCount,
        LEFT(NULLIF(LTRIM(RTRIM(pr.ProfileImageUrl)), N''), 500) AS ProfileImageUrl,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(LEFT(u.Address, CHARINDEX(N',', u.Address) - 1)))
                  ELSE NULLIF(LTRIM(RTRIM(u.Address)), N'') END, 100) AS City,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(RIGHT(u.Address, CHARINDEX(N',', REVERSE(u.Address)) - 1)))
                  ELSE N'Pakistan' END, 100) AS Country,
        CAST(CASE WHEN u.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS IsActive,
        CAST(CASE WHEN u.IsActive = 1 AND ISNULL(pr.IsProfileComplete, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsSearchable,
        LEFT(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName, N' ', pr.Category, N' ', pr.Domain, N' ', u.UserName))), 1000) AS SearchKeywords,
        LEFT(LOWER(REPLACE(REPLACE(ISNULL(u.UserName, p.UserId), N'.', N'-'), N' ', N'-')), 200) AS ProfileSlug,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 4000) AS About,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Domain)), N''), 500) AS TargetIndustries,
        LEFT(NULLIF(LTRIM(RTRIM(pr.CnicDocumentUrl)), N''), 500) AS CnicDocumentUrl,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerifiedByAdminId)), N''), NULLIF(LTRIM(RTRIM(u.VerifiedBy)), N'')), 450) AS VerifiedByAdminId,
        COALESCE(pr.VerifiedAt, u.VerifiedDate) AS VerifiedAt,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(u.UserName)), N''), N'system'), 100) AS CreatedBy
    FROM dbo.SETUP_PLATFORM_MASTER p
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER u ON u.Id = p.UserId
    LEFT JOIN dbo.PLATFORM_USER_PROFILES pr ON pr.UserId = p.UserId
    WHERE UPPER(p.RoleName) = N'MARKETING'
) AS s
ON t.USER_ID = s.UserId
WHEN MATCHED THEN UPDATE SET
    t.AGENCY_NAME = s.AgencyName,
    t.TAGLINE = s.Tagline,
    t.PRIMARY_CATEGORY = s.PrimaryCategory,
    t.PRIMARY_DOMAIN = s.PrimaryDomain,
    t.VERIFICATION_STATUS = s.VerificationStatus,
    t.AVERAGE_RATING = s.AverageRating,
    t.REVIEW_COUNT = s.ReviewCount,
    t.PROFILE_IMAGE_URL = s.ProfileImageUrl,
    t.CITY = s.City,
    t.COUNTRY = s.Country,
    t.IS_ACTIVE = s.IsActive,
    t.IS_SEARCHABLE = s.IsSearchable,
    t.SEARCH_KEYWORDS = s.SearchKeywords,
    t.PROFILE_SLUG = s.ProfileSlug,
    t.ABOUT = s.About,
    t.TARGET_INDUSTRIES = s.TargetIndustries,
    t.CNIC_DOCUMENT_URL = s.CnicDocumentUrl,
    t.VERIFIED_BY_ADMIN_ID = s.VerifiedByAdminId,
    t.VERIFIED_AT = s.VerifiedAt,
    t.MODIFIED_DATE = SYSUTCDATETIME(),
    t.MODIFIED_BY = s.CreatedBy
WHEN NOT MATCHED THEN INSERT (
    USER_ID, AGENCY_NAME, TAGLINE, PRIMARY_CATEGORY, PRIMARY_DOMAIN,
    VERIFICATION_STATUS, AVERAGE_RATING, REVIEW_COUNT, STARTING_PRICE,
    PROFILE_IMAGE_URL, CITY, COUNTRY, IS_ACTIVE, IS_SEARCHABLE, SEARCH_KEYWORDS,
    PROFILE_SLUG, ABOUT, TARGET_INDUSTRIES, CNIC_DOCUMENT_URL, VERIFIED_BY_ADMIN_ID,
    VERIFIED_AT, CREATED_DATE, CREATED_BY)
VALUES (
    s.UserId, s.AgencyName, s.Tagline, s.PrimaryCategory, s.PrimaryDomain,
    s.VerificationStatus, s.AverageRating, s.ReviewCount, 0,
    s.ProfileImageUrl, s.City, s.Country, s.IsActive, s.IsSearchable, s.SearchKeywords,
    s.ProfileSlug, s.About, s.TargetIndustries, s.CnicDocumentUrl, s.VerifiedByAdminId,
    s.VerifiedAt, SYSUTCDATETIME(), s.CreatedBy);
GO

-- 5) Upsert couriers (table spelling: COURIOR)
MERGE dbo.SETUP_COURIOR_MASTER AS t
USING (
    SELECT
        p.UserId,
        LEFT(LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N'')))), 200) AS BusinessName,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 500) AS Tagline,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.Category)), N''), N'Courier'), 100) AS PrimaryCategory,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Domain)), N''), 100) AS PrimaryDomain,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerificationStatus)), N''), N'Pending'), 30) AS VerificationStatus,
        ISNULL(pr.AverageRating, 0) AS AverageRating,
        ISNULL(pr.ReviewCount, 0) AS ReviewCount,
        LEFT(NULLIF(LTRIM(RTRIM(pr.ProfileImageUrl)), N''), 500) AS ProfileImageUrl,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(LEFT(u.Address, CHARINDEX(N',', u.Address) - 1)))
                  ELSE NULLIF(LTRIM(RTRIM(u.Address)), N'') END, 100) AS City,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(RIGHT(u.Address, CHARINDEX(N',', REVERSE(u.Address)) - 1)))
                  ELSE N'Pakistan' END, 100) AS Country,
        CAST(CASE WHEN u.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS IsActive,
        CAST(CASE WHEN u.IsActive = 1 AND ISNULL(pr.IsProfileComplete, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsSearchable,
        LEFT(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName, N' ', pr.Category, N' ', pr.Domain, N' ', u.UserName))), 1000) AS SearchKeywords,
        LEFT(LOWER(REPLACE(REPLACE(ISNULL(u.UserName, p.UserId), N'.', N'-'), N' ', N'-')), 200) AS ProfileSlug,
        LEFT(NULLIF(LTRIM(RTRIM(pr.Bio)), N''), 4000) AS About,
        LEFT(CASE WHEN CHARINDEX(N',', ISNULL(u.Address, N'')) > 0
                  THEN LTRIM(RTRIM(LEFT(u.Address, CHARINDEX(N',', u.Address) - 1)))
                  ELSE NULLIF(LTRIM(RTRIM(u.Address)), N'') END, 1000) AS CoverageCities,
        LEFT(NULLIF(LTRIM(RTRIM(pr.CnicDocumentUrl)), N''), 500) AS CnicDocumentUrl,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(pr.VerifiedByAdminId)), N''), NULLIF(LTRIM(RTRIM(u.VerifiedBy)), N'')), 450) AS VerifiedByAdminId,
        COALESCE(pr.VerifiedAt, u.VerifiedDate) AS VerifiedAt,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(u.UserName)), N''), N'system'), 100) AS CreatedBy
    FROM dbo.SETUP_PLATFORM_MASTER p
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER u ON u.Id = p.UserId
    LEFT JOIN dbo.PLATFORM_USER_PROFILES pr ON pr.UserId = p.UserId
    WHERE UPPER(p.RoleName) IN (N'COURIER', N'COURIOR')
) AS s
ON t.USER_ID = s.UserId
WHEN MATCHED THEN UPDATE SET
    t.BUSINESS_NAME = s.BusinessName,
    t.TAGLINE = s.Tagline,
    t.PRIMARY_CATEGORY = s.PrimaryCategory,
    t.PRIMARY_DOMAIN = s.PrimaryDomain,
    t.VERIFICATION_STATUS = s.VerificationStatus,
    t.AVERAGE_RATING = s.AverageRating,
    t.REVIEW_COUNT = s.ReviewCount,
    t.PROFILE_IMAGE_URL = s.ProfileImageUrl,
    t.CITY = s.City,
    t.COUNTRY = s.Country,
    t.IS_ACTIVE = s.IsActive,
    t.IS_SEARCHABLE = s.IsSearchable,
    t.SEARCH_KEYWORDS = s.SearchKeywords,
    t.PROFILE_SLUG = s.ProfileSlug,
    t.ABOUT = s.About,
    t.COVERAGE_CITIES = s.CoverageCities,
    t.CNIC_DOCUMENT_URL = s.CnicDocumentUrl,
    t.VERIFIED_BY_ADMIN_ID = s.VerifiedByAdminId,
    t.VERIFIED_AT = s.VerifiedAt,
    t.MODIFIED_DATE = SYSUTCDATETIME(),
    t.MODIFIED_BY = s.CreatedBy
WHEN NOT MATCHED THEN INSERT (
    USER_ID, BUSINESS_NAME, TAGLINE, PRIMARY_CATEGORY, PRIMARY_DOMAIN,
    VERIFICATION_STATUS, AVERAGE_RATING, REVIEW_COUNT, BASE_DELIVERY_FEE,
    PROFILE_IMAGE_URL, CITY, COUNTRY, IS_ACTIVE, IS_SEARCHABLE, SEARCH_KEYWORDS,
    PROFILE_SLUG, ABOUT, COVERAGE_CITIES, CNIC_DOCUMENT_URL, VERIFIED_BY_ADMIN_ID,
    VERIFIED_AT, CREATED_DATE, CREATED_BY)
VALUES (
    s.UserId, s.BusinessName, s.Tagline, s.PrimaryCategory, s.PrimaryDomain,
    s.VerificationStatus, s.AverageRating, s.ReviewCount, 0,
    s.ProfileImageUrl, s.City, s.Country, s.IsActive, s.IsSearchable, s.SearchKeywords,
    s.ProfileSlug, s.About, s.CoverageCities, s.CnicDocumentUrl, s.VerifiedByAdminId,
    s.VerifiedAt, SYSUTCDATETIME(), s.CreatedBy);
GO

PRINT '18_Sync_Role_Masters_From_Users done';
GO
