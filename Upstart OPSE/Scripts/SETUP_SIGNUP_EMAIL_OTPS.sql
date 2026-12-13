/*
  Signup email OTPs — replaces SETUP_PENDING_SIGNUPS holding pattern.
  User is created in masters on register; this table only stores the OTP
  until email verification succeeds (row is then deleted).
*/
USE [UPSTART];
GO

IF OBJECT_ID(N'dbo.SETUP_SIGNUP_EMAIL_OTPS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SETUP_SIGNUP_EMAIL_OTPS
    (
        SessionId              nvarchar(64)  NOT NULL CONSTRAINT PK_SETUP_SIGNUP_EMAIL_OTPS PRIMARY KEY,
        UserId                 nvarchar(450) NOT NULL,
        Email                  nvarchar(256) NOT NULL,
        NormalizedEmail        nvarchar(256) NOT NULL,
        OtpHash                nvarchar(128) NOT NULL,
        ExpiresAtUtc           datetime2(7)  NOT NULL,
        FailedAttempts         int           NOT NULL CONSTRAINT DF_SIGNUP_OTP_Failed DEFAULT (0),
        SendCount              int           NOT NULL CONSTRAINT DF_SIGNUP_OTP_Send DEFAULT (1),
        RateLimitWindowStartUtc datetime2(7) NOT NULL,
        CreatedAtUtc           datetime2(7)  NOT NULL,
        TempPassword           nvarchar(256) NULL,
        FirstName              nvarchar(50)  NULL,
        RoleName               nvarchar(256) NULL,
        PlatformUserName       nvarchar(256) NULL,
        ClientIp               nvarchar(64)  NULL
    );

    CREATE INDEX IX_SETUP_SIGNUP_EMAIL_OTPS_Email
        ON dbo.SETUP_SIGNUP_EMAIL_OTPS (NormalizedEmail);

    CREATE INDEX IX_SETUP_SIGNUP_EMAIL_OTPS_UserId
        ON dbo.SETUP_SIGNUP_EMAIL_OTPS (UserId);
END
GO

-- Clear leftover pending signups so that table is empty going forward.
IF OBJECT_ID(N'dbo.SETUP_PENDING_SIGNUPS', N'U') IS NOT NULL
    DELETE FROM dbo.SETUP_PENDING_SIGNUPS;
GO
