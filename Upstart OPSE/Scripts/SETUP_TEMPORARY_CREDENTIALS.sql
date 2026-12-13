/*

  One-time temporary credentials (admin create + forgot password OTP).

*/

USE [UPSTART];

GO



IF OBJECT_ID(N'dbo.SETUP_TEMPORARY_CREDENTIALS', N'U') IS NULL

BEGIN

    CREATE TABLE dbo.SETUP_TEMPORARY_CREDENTIALS

    (

        Id                nvarchar(64)  NOT NULL CONSTRAINT PK_SETUP_TEMPORARY_CREDENTIALS PRIMARY KEY,

        UserId            nvarchar(450) NOT NULL,

        Email             nvarchar(256) NOT NULL,

        NormalizedEmail   nvarchar(256) NOT NULL,

        CredentialHash    nvarchar(128) NOT NULL,

        Purpose           nvarchar(40)  NOT NULL, -- AdminCreate | ForgotPassword

        ExpiresAtUtc      datetime2(7)  NOT NULL,

        VerifiedAtUtc     datetime2(7)  NULL,

        ConsumedAtUtc     datetime2(7)  NULL,

        FailedAttempts    int           NOT NULL CONSTRAINT DF_TEMP_CRED_Failed DEFAULT (0),

        CreatedAtUtc      datetime2(7)  NOT NULL,

        ClientIp          nvarchar(64)  NULL

    );



    CREATE INDEX IX_SETUP_TEMPORARY_CREDENTIALS_User

        ON dbo.SETUP_TEMPORARY_CREDENTIALS (UserId);



    CREATE INDEX IX_SETUP_TEMPORARY_CREDENTIALS_Email

        ON dbo.SETUP_TEMPORARY_CREDENTIALS (NormalizedEmail);

END

GO



IF COL_LENGTH(N'dbo.SETUP_TEMPORARY_CREDENTIALS', N'VerifiedAtUtc') IS NULL

    ALTER TABLE dbo.SETUP_TEMPORARY_CREDENTIALS ADD VerifiedAtUtc datetime2(7) NULL;

GO



-- Signup OTP table used by email-verification flow (if missing on this server).

IF OBJECT_ID(N'dbo.SETUP_SIGNUP_EMAIL_OTPS', N'U') IS NULL

BEGIN

    CREATE TABLE dbo.SETUP_SIGNUP_EMAIL_OTPS

    (

        SessionId               nvarchar(64)  NOT NULL CONSTRAINT PK_SETUP_SIGNUP_EMAIL_OTPS PRIMARY KEY,

        UserId                  nvarchar(450) NOT NULL,

        Email                   nvarchar(256) NOT NULL,

        NormalizedEmail         nvarchar(256) NOT NULL,

        OtpHash                 nvarchar(128) NOT NULL,

        ExpiresAtUtc            datetime2(7)  NOT NULL,

        FailedAttempts          int           NOT NULL CONSTRAINT DF_SIGNUP_OTP_Failed DEFAULT (0),

        SendCount               int           NOT NULL CONSTRAINT DF_SIGNUP_OTP_Send DEFAULT (1),

        RateLimitWindowStartUtc datetime2(7)  NOT NULL,

        CreatedAtUtc            datetime2(7)  NOT NULL,

        TempPassword            nvarchar(256) NULL,

        FirstName               nvarchar(50)  NULL,

        RoleName                nvarchar(256) NULL,

        PlatformUserName        nvarchar(256) NULL,

        ClientIp                nvarchar(64)  NULL

    );



    CREATE INDEX IX_SETUP_SIGNUP_EMAIL_OTPS_Email

        ON dbo.SETUP_SIGNUP_EMAIL_OTPS (NormalizedEmail);

END

GO

