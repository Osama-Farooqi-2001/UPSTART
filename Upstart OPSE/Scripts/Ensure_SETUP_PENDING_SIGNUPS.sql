-- Ensure pending-signup table exists (OTP-before-user-create flow).
USE [UPSTART];
GO

IF OBJECT_ID(N'dbo.SETUP_PENDING_SIGNUPS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SETUP_PENDING_SIGNUPS
    (
        SessionId            nvarchar(64)  NOT NULL CONSTRAINT PK_SETUP_PENDING_SIGNUPS PRIMARY KEY,
        NormalizedEmail      nvarchar(256) NOT NULL,
        Email                nvarchar(256) NOT NULL,
        PayloadJson          nvarchar(max) NOT NULL,
        OtpHash              nvarchar(128) NOT NULL,
        ExpiresAt            datetime2(7)  NOT NULL,
        FailedAttempts       int           NOT NULL CONSTRAINT DF_PENDING_FAILED DEFAULT (0),
        OtpSendCount         int           NOT NULL CONSTRAINT DF_PENDING_OTP DEFAULT (1),
        RateLimitWindowStart datetime2(7)  NOT NULL,
        CreatedAt            datetime2(7)  NOT NULL,
        ClientIp             nvarchar(64)  NULL
    );

    CREATE INDEX IX_SETUP_PENDING_SIGNUPS_Email
        ON dbo.SETUP_PENDING_SIGNUPS (NormalizedEmail);
END
GO
