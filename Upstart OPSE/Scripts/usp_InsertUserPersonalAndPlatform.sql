/*
  Upstart — register a user without IdentitySeeder.

  1) Seeds roles into SETUP_ROLES_MASTER (one-time / idempotent)
  2) Creates usp_InsertUserPersonalAndPlatform
     - INSERT SETUP_USERS_PERSONAL_MASTER
     - INSERT SETUP_USERS_ROLES_MASTER
     - INSERT SETUP_PLATFORM_MASTER

  PasswordHash must be produced by ASP.NET Identity PasswordHasher in C#
  (the proc does not invent a hash).
*/

USE [UPSTART];
GO

/* ---------- seed roles (canonical PascalCase only) ---------- */
MERGE SETUP_ROLES_MASTER AS t
USING (VALUES
    (N'Admin',         N'ADMIN'),
    (N'Entrepreneur',  N'ENTREPRENEUR'),
    (N'Mentor',        N'MENTOR'),
    (N'Vendor',        N'VENDOR'),
    (N'Marketing',     N'MARKETING'),
    (N'Courier',       N'COURIER')
) AS s(Name, NormalizedName)
ON t.NormalizedName = s.NormalizedName
WHEN MATCHED AND (t.Name <> s.Name) THEN
    UPDATE SET Name = s.Name
WHEN NOT MATCHED THEN
    INSERT (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (CONVERT(nvarchar(450), NEWID()), s.Name, s.NormalizedName, CONVERT(nvarchar(max), NEWID()));
GO

/* ---------- registration procedure ---------- */
CREATE OR ALTER PROCEDURE dbo.usp_InsertUserPersonalAndPlatform
    @UserId             nvarchar(450) = NULL,   -- optional; proc generates one if null
    @UserName           nvarchar(256),
    @Email              nvarchar(256),
    @PasswordHash       nvarchar(max),          -- from Identity PasswordHasher in C#
    @FirstName          nvarchar(50),
    @MiddleName         nvarchar(50)  = NULL,
    @LastName           nvarchar(50),
    @CNIC               nvarchar(15),
    @Address            nvarchar(250) = NULL,
    @Address2           nvarchar(250) = NULL,
    @DateOfBirth        datetime2,
    @RoleName           nvarchar(256),          -- e.g. vendor / mentor / entrepreneure
    @CreatedBy          nvarchar(100) = NULL,
    @OutUserId          nvarchar(450) OUTPUT,
    @OutRoleId          nvarchar(450) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NormalizedUserName nvarchar(256) = UPPER(LTRIM(RTRIM(@UserName)));
    DECLARE @NormalizedEmail    nvarchar(256) = UPPER(LTRIM(RTRIM(@Email)));
    DECLARE @RoleId             nvarchar(450);
    DECLARE @Now                datetime2 = SYSUTCDATETIME();
    DECLARE @Stamp              nvarchar(max) = CONVERT(nvarchar(max), NEWID());
    DECLARE @SecurityStamp      nvarchar(max) = CONVERT(nvarchar(max), NEWID());

    -- resolve role from SETUP_ROLES_MASTER (canonical PascalCase / legacy aliases)
    DECLARE @WantedNorm nvarchar(256) =
        CASE LOWER(LTRIM(RTRIM(@RoleName)))
            WHEN N'admin' THEN N'ADMIN'
            WHEN N'entrepreneur' THEN N'ENTREPRENEUR'
            WHEN N'entrepreneure' THEN N'ENTREPRENEUR'
            WHEN N'mentor' THEN N'MENTOR'
            WHEN N'vendor' THEN N'VENDOR'
            WHEN N'marketing' THEN N'MARKETING'
            WHEN N'markerting' THEN N'MARKETING'
            WHEN N'courier' THEN N'COURIER'
            WHEN N'courior' THEN N'COURIER'
            ELSE UPPER(LTRIM(RTRIM(@RoleName)))
        END;

    SELECT TOP (1) @RoleId = Id
    FROM SETUP_ROLES_MASTER
    WHERE NormalizedName = @WantedNorm;

    IF @RoleId IS NULL
    BEGIN
        RAISERROR('Role "%s" was not found in SETUP_ROLES_MASTER. Run Scripts/Standardize_SETUP_ROLES_MASTER.sql first.', 16, 1, @RoleName);
        RETURN;
    END

    -- email format (aligned with Upstart.Helpers.EmailValidator / SP_USERS_INSERT_RECORDS)
    DECLARE @EmailTrim nvarchar(256) = LTRIM(RTRIM(@Email));
    IF LEN(@EmailTrim) < 6
       OR LEN(@EmailTrim) > 256
       OR CHARINDEX(N' ', @EmailTrim) > 0
       OR CHARINDEX(N'@@', @EmailTrim) > 0
       OR CHARINDEX(N'..', @EmailTrim) > 0
       OR @EmailTrim NOT LIKE N'%_@_%._%'
       OR LEFT(@EmailTrim, 1) IN (N'@', N'.')
       OR RIGHT(@EmailTrim, 1) IN (N'@', N'.')
       OR LEN(@EmailTrim) - LEN(REPLACE(@EmailTrim, N'@', N'')) <> 1
    BEGIN
        RAISERROR('Please enter a valid email address (example: name@example.com).', 16, 1);
        RETURN;
    END

    -- uniqueness checks
    IF EXISTS (SELECT 1 FROM SETUP_USERS_PERSONAL_MASTER WHERE NormalizedUserName = @NormalizedUserName)
    BEGIN
        RAISERROR('Username is already taken.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM SETUP_USERS_PERSONAL_MASTER WHERE NormalizedEmail = @NormalizedEmail)
    BEGIN
        RAISERROR('Email is already registered.', 16, 1);
        RETURN;
    END

    IF @UserId IS NULL OR LTRIM(RTRIM(@UserId)) = N''
        SET @UserId = CONVERT(nvarchar(450), NEWID());

    IF @CreatedBy IS NULL OR LTRIM(RTRIM(@CreatedBy)) = N''
        SET @CreatedBy = @UserName;

    BEGIN TRY
        BEGIN TRAN;

        -- 1) personal / identity user row
        INSERT INTO SETUP_USERS_PERSONAL_MASTER
        (
            Id, FirstName, MiddleName, LastName, Email, Address, Address2, CNIC,
            CreatedDate, CreatedBy, ModifiedDate, ModifiedBy, IsActive,
            UserName, NormalizedUserName, NormalizedEmail, EmailConfirmed,
            PasswordHash, SecurityStamp, ConcurrencyStamp,
            PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled,
            LockoutEnd, LockoutEnabled, AccessFailedCount,
            IsSuperAdmin, IsVerified, VerifiedDate, VerifiedBy, DateOfBirth
        )
        VALUES
        (
            @UserId, @FirstName, @MiddleName, @LastName, LTRIM(RTRIM(@Email)),
            @Address, @Address2, @CNIC,
            @Now, @CreatedBy, NULL, NULL, 1,
            LTRIM(RTRIM(@UserName)), @NormalizedUserName, @NormalizedEmail, 1,
            @PasswordHash, @SecurityStamp, @Stamp,
            NULL, 0, 0,
            NULL, 1, 0,
            0, 0, NULL, NULL, @DateOfBirth
        );

        -- 2) user ↔ role link (Identity needs this for login role claims)
        IF NOT EXISTS (
            SELECT 1 FROM SETUP_USERS_ROLES_MASTER
            WHERE UserId = @UserId AND RoleId = @RoleId
        )
        BEGIN
            INSERT INTO SETUP_USERS_ROLES_MASTER (UserId, RoleId)
            VALUES (@UserId, @RoleId);
        END

        -- 3) platform master row
        IF NOT EXISTS (SELECT 1 FROM SETUP_PLATFORM_MASTER WHERE UserId = @UserId)
        BEGIN
            INSERT INTO SETUP_PLATFORM_MASTER
            (
                UserId, UserName, RoleId, RoleName,
                CreatedDate, CreatedBy, ConcurrencyStamp
            )
            VALUES
            (
                @UserId, LTRIM(RTRIM(@UserName)), @RoleId, LTRIM(RTRIM(@RoleName)),
                @Now, @CreatedBy, @Stamp
            );
        END

        COMMIT TRAN;

        SET @OutUserId = @UserId;
        SET @OutRoleId = @RoleId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        DECLARE @Err nvarchar(4000) = ERROR_MESSAGE();
        RAISERROR(@Err, 16, 1);
    END CATCH
END
GO
