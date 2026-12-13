/*
  Standardize SETUP_ROLES_MASTER to canonical PascalCase names only:
    Admin, Entrepreneur, Mentor, Vendor, Marketing, Courier

  - Creates/updates canonical rows
  - Remaps users + platform rows off legacy/misspelled/casing duplicates
  - Deletes non-canonical role rows
  - Adds a trigger that blocks future non-canonical inserts/updates
*/
USE [UPSTART];
GO

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

/* ---------- 1) Ensure canonical roles exist ---------- */
MERGE dbo.SETUP_ROLES_MASTER AS t
USING (VALUES
    (N'Admin',         N'ADMIN'),
    (N'Entrepreneur',  N'ENTREPRENEUR'),
    (N'Mentor',        N'MENTOR'),
    (N'Vendor',        N'VENDOR'),
    (N'Marketing',     N'MARKETING'),
    (N'Courier',       N'COURIER')
) AS s(Name, NormalizedName)
ON t.NormalizedName = s.NormalizedName
WHEN MATCHED THEN
    UPDATE SET Name = s.Name
WHEN NOT MATCHED THEN
    INSERT (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (CONVERT(nvarchar(450), NEWID()), s.Name, s.NormalizedName, CONVERT(nvarchar(max), NEWID()));
GO

/* ---------- 2) Map any role name → canonical NormalizedName ---------- */
IF OBJECT_ID(N'tempdb..#RoleMap') IS NOT NULL DROP TABLE #RoleMap;
CREATE TABLE #RoleMap
(
    SourceRoleId       nvarchar(450) NOT NULL,
    CanonicalRoleId    nvarchar(450) NOT NULL,
    CanonicalName      nvarchar(256) NOT NULL,
    CanonicalNormalized nvarchar(256) NOT NULL
);

INSERT INTO #RoleMap (SourceRoleId, CanonicalRoleId, CanonicalName, CanonicalNormalized)
SELECT
    r.Id,
    c.Id,
    c.Name,
    c.NormalizedName
FROM dbo.SETUP_ROLES_MASTER r
CROSS APPLY
(
    SELECT
        CASE LOWER(LTRIM(RTRIM(ISNULL(r.Name, N''))))
            WHEN N'admin' THEN N'ADMIN'
            WHEN N'entrepreneur' THEN N'ENTREPRENEUR'
            WHEN N'entrepreneure' THEN N'ENTREPRENEUR'
            WHEN N'mentor' THEN N'MENTOR'
            WHEN N'vendor' THEN N'VENDOR'
            WHEN N'marketing' THEN N'MARKETING'
            WHEN N'markerting' THEN N'MARKETING'
            WHEN N'courier' THEN N'COURIER'
            WHEN N'courior' THEN N'COURIOR' -- legacy misspelling → still map below
            ELSE UPPER(LTRIM(RTRIM(ISNULL(r.NormalizedName, r.Name))))
        END AS WantedNorm
) w
INNER JOIN dbo.SETUP_ROLES_MASTER c
    ON c.NormalizedName =
        CASE w.WantedNorm
            WHEN N'COURIOR' THEN N'COURIER'
            WHEN N'ENTREPRENEURE' THEN N'ENTREPRENEUR'
            WHEN N'MARKERTING' THEN N'MARKETING'
            ELSE w.WantedNorm
        END;
GO

/* ---------- 3) Remap user↔role links ---------- */
UPDATE ur
SET ur.RoleId = m.CanonicalRoleId
FROM dbo.SETUP_USERS_ROLES_MASTER ur
INNER JOIN #RoleMap m ON m.SourceRoleId = ur.RoleId
WHERE ur.RoleId <> m.CanonicalRoleId
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.SETUP_USERS_ROLES_MASTER x
      WHERE x.UserId = ur.UserId AND x.RoleId = m.CanonicalRoleId
  );
GO

-- Drop duplicate links left on old role ids
DELETE ur
FROM dbo.SETUP_USERS_ROLES_MASTER ur
INNER JOIN #RoleMap m ON m.SourceRoleId = ur.RoleId
WHERE ur.RoleId <> m.CanonicalRoleId;
GO

/* ---------- 4) Remap platform RoleId + RoleName ---------- */
UPDATE p
SET
    p.RoleId = m.CanonicalRoleId,
    p.RoleName = m.CanonicalName
FROM dbo.SETUP_PLATFORM_MASTER p
INNER JOIN #RoleMap m ON m.SourceRoleId = p.RoleId;
GO

-- Also fix RoleName when RoleId already canonical but Name casing drifted
UPDATE p
SET p.RoleName = r.Name
FROM dbo.SETUP_PLATFORM_MASTER p
INNER JOIN dbo.SETUP_ROLES_MASTER r ON r.Id = p.RoleId
WHERE p.RoleName <> r.Name;
GO

/* ---------- 5) Remap role claims if present ---------- */
IF OBJECT_ID(N'dbo.SETUP_USER_ROLE_CLAIMS', N'U') IS NOT NULL
BEGIN
    UPDATE rc
    SET rc.RoleId = m.CanonicalRoleId
    FROM dbo.SETUP_USER_ROLE_CLAIMS rc
    INNER JOIN #RoleMap m ON m.SourceRoleId = rc.RoleId
    WHERE rc.RoleId <> m.CanonicalRoleId;
END
GO

/* ---------- 6) Delete non-canonical role rows ---------- */
DELETE r
FROM dbo.SETUP_ROLES_MASTER r
WHERE r.NormalizedName NOT IN
(
    N'ADMIN', N'ENTREPRENEUR', N'MENTOR', N'VENDOR', N'MARKETING', N'COURIER'
);
GO

/* Force canonical Name spelling on remaining rows */
UPDATE dbo.SETUP_ROLES_MASTER
SET Name = CASE NormalizedName
    WHEN N'ADMIN' THEN N'Admin'
    WHEN N'ENTREPRENEUR' THEN N'Entrepreneur'
    WHEN N'MENTOR' THEN N'Mentor'
    WHEN N'VENDOR' THEN N'Vendor'
    WHEN N'MARKETING' THEN N'Marketing'
    WHEN N'COURIER' THEN N'Courier'
    ELSE Name
END;
GO

IF OBJECT_ID(N'tempdb..#RoleMap') IS NOT NULL DROP TABLE #RoleMap;
GO

/* ---------- 7) Trigger: reject future non-canonical role writes ---------- */
IF OBJECT_ID(N'dbo.trg_SETUP_ROLES_MASTER_CanonicalOnly', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SETUP_ROLES_MASTER_CanonicalOnly;
GO

CREATE TRIGGER dbo.trg_SETUP_ROLES_MASTER_CanonicalOnly
ON dbo.SETUP_ROLES_MASTER
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM inserted i
        WHERE i.Name NOT IN (N'Admin', N'Entrepreneur', N'Mentor', N'Vendor', N'Marketing', N'Courier')
           OR i.NormalizedName NOT IN (N'ADMIN', N'ENTREPRENEUR', N'MENTOR', N'VENDOR', N'MARKETING', N'COURIER')
           OR UPPER(i.Name) <> i.NormalizedName
    )
    BEGIN
        THROW 51001, 'SETUP_ROLES_MASTER only allows canonical PascalCase roles: Admin, Entrepreneur, Mentor, Vendor, Marketing, Courier.', 1;
    END
END
GO

PRINT 'SETUP_ROLES_MASTER standardized to canonical PascalCase roles.';
GO
