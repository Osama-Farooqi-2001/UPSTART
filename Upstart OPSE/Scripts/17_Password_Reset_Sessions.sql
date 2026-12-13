USE [UPSTART]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* =========================================================
   17 — Password reset sessions (matches Entities/PasswordResetSession.cs)
   ========================================================= */

IF OBJECT_ID(N'dbo.SETUP_PASSWORD_RESET_SESSIONS', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_PASSWORD_RESET_SESSIONS](
    [SessionId] [nvarchar](64) NOT NULL,
    [UserId] [nvarchar](450) NOT NULL,
    [Email] [nvarchar](256) NOT NULL,
    [NormalizedEmail] [nvarchar](256) NOT NULL,
    [OtpHash] [nvarchar](128) NOT NULL,
    [OtpExpiresAt] [datetime2](7) NOT NULL,
    [FailedAttempts] [int] NOT NULL CONSTRAINT [DF_SETUP_PASSWORD_RESET_SESSIONS_FailedAttempts] DEFAULT ((0)),
    [ResetToken] [nvarchar](128) NULL,
    [ResetTokenExpiresAt] [datetime2](7) NULL,
    [CreatedAt] [datetime2](7) NOT NULL CONSTRAINT [DF_SETUP_PASSWORD_RESET_SESSIONS_CreatedAt] DEFAULT (sysutcdatetime()),
    CONSTRAINT [PK_SETUP_PASSWORD_RESET_SESSIONS] PRIMARY KEY CLUSTERED ([SessionId] ASC)
);
GO

PRINT '17_Password_Reset_Sessions done';
GO
