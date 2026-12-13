/*
  SP_USERS_INSERT_RECORDS — canonical login-related user persistence.

  Replaces the legacy INT/SCOPE_IDENTITY version (incompatible with nvarchar Identity Ids).

  Actions:
    INSERT           — create personal + role link + platform (self-signup or admin)
    UPDATE_PASSWORD  — set PasswordHash / SecurityStamp for an existing user

  Backward-compatible output: SELECT UserId, UserName (and OUTPUT params).
*/
USE [UPSTART];
GO

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_USERS_INSERT_RECORDS
(
    @Action         nvarchar(50)  = N'INSERT',
    @UserId         nvarchar(450) = NULL,
    @FirstName      nvarchar(100) = NULL,
    @MiddleName     nvarchar(100) = NULL,
    @LastName       nvarchar(100) = NULL,
    @Email          nvarchar(256) = NULL,
    @PhoneNumber    nvarchar(max) = NULL,
    @RoleId         nvarchar(450) = NULL,
    @RoleName       nvarchar(100) = NULL,
    @IsSelfSignup   bit           = 1,
    @CreatedBy      nvarchar(100) = NULL,
    @PasswordHash   nvarchar(max) = NULL,
    @CNIC           nvarchar(15)  = NULL,
    @Address        nvarchar(250) = NULL,
    @Address2       nvarchar(250) = NULL,
    @DateOfBirth    datetime2     = NULL,
    @OutUserId      nvarchar(450) = NULL OUTPUT,
    @OutUserName    nvarchar(256) = NULL OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Mode nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@Action, N'INSERT'))));

    BEGIN TRY
        BEGIN TRANSACTION;

        ------------------------------------------------------------
        -- UPDATE_PASSWORD — login-related password persistence
        ------------------------------------------------------------
        IF @Mode = N'UPDATE_PASSWORD'
        BEGIN
            IF NULLIF(LTRIM(RTRIM(@UserId)), '') IS NULL
                THROW 50010, 'UserId is required for UPDATE_PASSWORD.', 1;

            IF NULLIF(LTRIM(RTRIM(@PasswordHash)), '') IS NULL
                THROW 50011, 'PasswordHash is required for UPDATE_PASSWORD.', 1;

            IF NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @UserId)
                THROW 50012, 'User was not found.', 1;

            UPDATE dbo.SETUP_USERS_PERSONAL_MASTER
            SET
                PasswordHash = @PasswordHash,
                SecurityStamp = CONVERT(nvarchar(max), NEWID()),
                ConcurrencyStamp = CONVERT(nvarchar(max), NEWID()),
                ModifiedDate = SYSUTCDATETIME(),
                ModifiedBy = COALESCE(NULLIF(LTRIM(RTRIM(@CreatedBy)), ''), N'SYSTEM')
            WHERE Id = @UserId;

            SET @OutUserId = @UserId;
            SELECT @OutUserName = UserName FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @UserId;

            COMMIT TRANSACTION;

            SELECT @OutUserId AS UserId, @OutUserName AS UserName;
            RETURN;
        END

        ------------------------------------------------------------
        -- INSERT — create Identity-compatible user (+ platform)
        ------------------------------------------------------------
        IF @Mode <> N'INSERT'
            THROW 50013, 'Unsupported @Action. Use INSERT or UPDATE_PASSWORD.', 1;

        IF NULLIF(LTRIM(RTRIM(@FirstName)), '') IS NULL
            OR NULLIF(LTRIM(RTRIM(@LastName)), '') IS NULL
            OR NULLIF(LTRIM(RTRIM(@Email)), '') IS NULL
            OR NULLIF(LTRIM(RTRIM(@RoleId)), '') IS NULL
            OR NULLIF(LTRIM(RTRIM(@RoleName)), '') IS NULL
            THROW 50014, 'FirstName, LastName, Email, RoleId, and RoleName are required for INSERT.', 1;

        ------------------------------------------------------------
        -- Email format (aligned with Upstart.Helpers.EmailValidator)
        ------------------------------------------------------------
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
            THROW 50015, 'Please enter a valid email address (example: name@example.com).', 1;

        DECLARE @CreatedDate datetime2(7) = SYSUTCDATETIME();
        DECLARE @UserName nvarchar(256);
        DECLARE @BaseUserName nvarchar(256);
        DECLARE @Counter int = 1;
        DECLARE @AuditCreatedBy nvarchar(100);
        DECLARE @Stamp nvarchar(max) = CONVERT(nvarchar(max), NEWID());
        DECLARE @SecurityStamp nvarchar(max) = CONVERT(nvarchar(max), NEWID());
        DECLARE @Dob datetime2 = COALESCE(@DateOfBirth, DATEADD(year, -18, CAST(SYSUTCDATETIME() AS date)));
        DECLARE @CnicValue nvarchar(15) = COALESCE(NULLIF(LTRIM(RTRIM(@CNIC)), ''), N'00000-0000000-0');

        IF NULLIF(LTRIM(RTRIM(@UserId)), '') IS NULL
            SET @UserId = CONVERT(nvarchar(450), NEWID());

        IF ISNULL(@IsSelfSignup, 1) = 1
            SET @AuditCreatedBy = N'SELF_SIGNUP';
        ELSE
            SET @AuditCreatedBy = COALESCE(NULLIF(LTRIM(RTRIM(@CreatedBy)), ''), N'SYSTEM');

        -- Username = lower(firstname).lower(lastname); if taken → …1, …2, …
        DECLARE @FirstPart nvarchar(100) = LOWER(LTRIM(RTRIM(ISNULL(@FirstName, N''))));
        DECLARE @LastPart nvarchar(100) = LOWER(LTRIM(RTRIM(ISNULL(@LastName, N''))));

        SET @FirstPart = REPLACE(REPLACE(REPLACE(REPLACE(@FirstPart, N' ', N''), N'-', N''), N'''', N''), N'.', N'');
        SET @LastPart  = REPLACE(REPLACE(REPLACE(REPLACE(@LastPart,  N' ', N''), N'-', N''), N'''', N''), N'.', N'');

        IF @FirstPart = N'' SET @FirstPart = N'user';
        IF @LastPart  = N'' SET @LastPart  = N'account';

        SET @BaseUserName = @FirstPart + N'.' + @LastPart;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.SETUP_USERS_PERSONAL_MASTER WITH (UPDLOCK, HOLDLOCK)
            WHERE NormalizedUserName = UPPER(@BaseUserName)
        )
            SET @UserName = @BaseUserName;
        ELSE
        BEGIN
            SET @Counter = 1;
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

        INSERT INTO dbo.SETUP_USERS_PERSONAL_MASTER
        (
            Id, FirstName, MiddleName, LastName, Email, Address, Address2, CNIC,
            CreatedDate, CreatedBy, IsActive, IsVerified, VerifiedDate, VerifiedBy,
            UserName, NormalizedUserName, NormalizedEmail, EmailConfirmed,
            PasswordHash, SecurityStamp, ConcurrencyStamp,
            PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled,
            LockoutEnd, LockoutEnabled, AccessFailedCount,
            Is_SuperAdmin, DateOfBirth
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
            0,
            NULL,
            NULL,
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
            0,
            @Dob
        );

        IF NOT EXISTS (
            SELECT 1 FROM dbo.SETUP_USERS_ROLES_MASTER
            WHERE UserId = @UserId AND RoleId = @RoleId
        )
        BEGIN
            INSERT INTO dbo.SETUP_USERS_ROLES_MASTER (UserId, RoleId)
            VALUES (@UserId, @RoleId);
        END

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

-- Thin alias so older C# callers of SP_USER_SIGNUP_MASTER_INSERT_SIGNUP still work.
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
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
    @PasswordHash   nvarchar(max) = NULL,
    @CNIC           nvarchar(15) = NULL,
    @Address        nvarchar(250) = NULL,
    @Address2       nvarchar(250) = NULL,
    @DateOfBirth    datetime2 = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.SP_USERS_INSERT_RECORDS
        @Action = N'INSERT',
        @UserId = @UserId,
        @FirstName = @FirstName,
        @MiddleName = @MiddleName,
        @LastName = @LastName,
        @Email = @Email,
        @PhoneNumber = @PhoneNumber,
        @RoleId = @RoleId,
        @RoleName = @RoleName,
        @IsSelfSignup = @IsSelfSignup,
        @CreatedBy = @CreatedBy,
        @PasswordHash = @PasswordHash,
        @CNIC = @CNIC,
        @Address = @Address,
        @Address2 = @Address2,
        @DateOfBirth = @DateOfBirth,
        @OutUserId = @OutUserId OUTPUT,
        @OutUserName = @OutUserName OUTPUT;
END
GO
