/*
  Aligns SP_USER_SIGNUP_MASTER_INSERT_SIGNUP with the live UPSTART schema
  and adds optional Identity fields (password hash, CNIC, DOB, address).
  Existing parameter order is preserved; new params are appended with defaults.
*/

USE [UPSTART];
GO

CREATE OR ALTER PROCEDURE dbo.SP_USER_SIGNUP_MASTER_INSERT_SIGNUP
(
    @UserId         nvarchar(450) = NULL,
    @FirstName      nvarchar(50),
    @MiddleName     nvarchar(50) = NULL,
    @LastName       nvarchar(50),
    @Email          nvarchar(256),
    @PhoneNumber    nvarchar(max) = NULL,
    @RoleId         nvarchar(450),
    @RoleName       nvarchar(256),
    @IsSelfSignup   bit = 1,
    @CreatedBy      nvarchar(100) = NULL,
    @OutUserId      nvarchar(450) OUTPUT,
    @OutUserName    nvarchar(256) OUTPUT,
    -- optional extras used after email OTP verification
    @PasswordHash   nvarchar(max) = NULL,
    @CNIC           nvarchar(15) = NULL,
    @Address        nvarchar(250) = NULL,
    @Address2       nvarchar(250) = NULL,
    @DateOfBirth    datetime2 = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @CreatedDate datetime2(7) = SYSUTCDATETIME();
        DECLARE @UserName nvarchar(256);
        DECLARE @BaseUserName nvarchar(256);
        DECLARE @Counter int = 1;
        DECLARE @AuditCreatedBy nvarchar(100);
        DECLARE @Stamp nvarchar(max) = CONVERT(nvarchar(max), NEWID());
        DECLARE @SecurityStamp nvarchar(max) = CONVERT(nvarchar(max), NEWID());
        DECLARE @Dob datetime2 = COALESCE(@DateOfBirth, '1900-01-01');
        DECLARE @CnicValue nvarchar(15) = COALESCE(NULLIF(LTRIM(RTRIM(@CNIC)), ''), N'00000-0000000-0');

        ------------------------------------------------------------
        -- USER ID
        ------------------------------------------------------------
        IF NULLIF(LTRIM(RTRIM(@UserId)), '') IS NULL
            SET @UserId = CONVERT(nvarchar(450), NEWID());

        ------------------------------------------------------------
        -- CREATED BY
        ------------------------------------------------------------
        IF ISNULL(@IsSelfSignup, 1) = 1
            SET @AuditCreatedBy = N'SELF_SIGNUP';
        ELSE
            SET @AuditCreatedBy = COALESCE(NULLIF(LTRIM(RTRIM(@CreatedBy)), ''), N'SYSTEM');

        ------------------------------------------------------------
        -- BASE USERNAME = firstname.lastname (+ counter if taken)
        ------------------------------------------------------------
        SET @BaseUserName =
            LOWER(LTRIM(RTRIM(@FirstName)) + N'.' + LTRIM(RTRIM(@LastName)));

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.SETUP_USERS_PERSONAL_MASTER WITH (UPDLOCK, HOLDLOCK)
            WHERE NormalizedUserName = UPPER(@BaseUserName)
        )
            SET @UserName = @BaseUserName;
        ELSE
        BEGIN
            SET @UserName = @BaseUserName + CAST(@Counter AS nvarchar(20));
            WHILE EXISTS
            (
                SELECT 1
                FROM dbo.SETUP_USERS_PERSONAL_MASTER WITH (UPDLOCK, HOLDLOCK)
                WHERE NormalizedUserName = UPPER(@UserName)
            )
            BEGIN
                SET @Counter += 1;
                SET @UserName = @BaseUserName + CAST(@Counter AS nvarchar(20));
            END
        END

        IF EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @UserId)
            THROW 50001, 'User ID already exists.', 1;

        IF EXISTS
        (
            SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER
            WHERE NormalizedEmail = UPPER(LTRIM(RTRIM(@Email)))
        )
            THROW 50002, 'Email already exists.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.SETUP_ROLES_MASTER WHERE Id = @RoleId)
            THROW 50003, 'Role ID was not found in SETUP_ROLES_MASTER.', 1;

        ------------------------------------------------------------
        -- INSERT PERSONAL MASTER (Identity-compatible row)
        ------------------------------------------------------------
        INSERT INTO dbo.SETUP_USERS_PERSONAL_MASTER
        (
            Id, FirstName, MiddleName, LastName, Email, Address, Address2, CNIC,
            CreatedDate, CreatedBy, IsActive,
            UserName, NormalizedUserName, NormalizedEmail, EmailConfirmed,
            PasswordHash, SecurityStamp, ConcurrencyStamp,
            PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled,
            LockoutEnd, LockoutEnabled, AccessFailedCount,
            IsSuperAdmin, IsVerified, VerifiedDate, VerifiedBy, DateOfBirth
        )
        VALUES
        (
            @UserId,
            LTRIM(RTRIM(@FirstName)),
            NULLIF(LTRIM(RTRIM(@MiddleName)), ''),
            LTRIM(RTRIM(@LastName)),
            LTRIM(RTRIM(@Email)),
            NULLIF(LTRIM(RTRIM(@Address)), ''),
            NULLIF(LTRIM(RTRIM(@Address2)), ''),
            @CnicValue,
            @CreatedDate,
            @AuditCreatedBy,
            1,
            @UserName,
            UPPER(@UserName),
            UPPER(LTRIM(RTRIM(@Email))),
            1,
            @PasswordHash,
            @SecurityStamp,
            @Stamp,
            @PhoneNumber,
            0, 0,
            NULL, 1, 0,
            0, 0, NULL, NULL,
            @Dob
        );

        ------------------------------------------------------------
        -- USER ↔ ROLE (needed for ASP.NET Identity role lookup)
        ------------------------------------------------------------
        IF NOT EXISTS (
            SELECT 1 FROM dbo.SETUP_USERS_ROLES_MASTER
            WHERE UserId = @UserId AND RoleId = @RoleId
        )
        BEGIN
            INSERT INTO dbo.SETUP_USERS_ROLES_MASTER (UserId, RoleId)
            VALUES (@UserId, @RoleId);
        END

        ------------------------------------------------------------
        -- INSERT PLATFORM MASTER
        ------------------------------------------------------------
        INSERT INTO dbo.SETUP_PLATFORM_MASTER
        (
            UserId, UserName, RoleId, RoleName,
            CreatedDate, CreatedBy, ConcurrencyStamp
        )
        VALUES
        (
            @UserId, @UserName, @RoleId, @RoleName,
            @CreatedDate, @AuditCreatedBy, @Stamp
        );

        SET @OutUserId = @UserId;
        SET @OutUserName = @UserName;

        COMMIT TRANSACTION;

        SELECT
            @UserId AS UserId,
            @UserName AS UserName,
            @RoleId AS RoleId,
            @RoleName AS RoleName,
            @AuditCreatedBy AS CreatedBy,
            @CreatedDate AS CreatedDate;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
