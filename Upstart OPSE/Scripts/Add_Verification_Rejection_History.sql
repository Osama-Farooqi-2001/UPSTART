/*

  Rejection history + integrity for IsRejected / IsVerified.

  IsRejected already exists on SETUP_PLATFORM_MASTER (BIT NOT NULL DEFAULT 0).

*/

USE [UPSTART];

GO



SET ANSI_NULLS ON;

GO

SET QUOTED_IDENTIFIER ON;

GO



IF OBJECT_ID(N'dbo.PLATFORM_VERIFICATION_REJECTIONS', N'U') IS NULL

BEGIN

    CREATE TABLE dbo.PLATFORM_VERIFICATION_REJECTIONS

    (

        Id nvarchar(64) NOT NULL,

        UserId nvarchar(450) NOT NULL,

        Reason nvarchar(2000) NOT NULL,

        RejectedBy nvarchar(450) NOT NULL,

        RejectedAtUtc datetime2(7) NOT NULL,

        CnicDocumentUrl nvarchar(500) NULL,

        PreviousProfileStatus nvarchar(50) NULL,

        CONSTRAINT PK_PLATFORM_VERIFICATION_REJECTIONS PRIMARY KEY CLUSTERED (Id ASC)

    );



    CREATE NONCLUSTERED INDEX IX_PLATFORM_VERIFICATION_REJECTIONS_UserId_RejectedAt

        ON dbo.PLATFORM_VERIFICATION_REJECTIONS (UserId ASC, RejectedAtUtc DESC);

END

GO



-- Clear inconsistent pairs if any appear later (none currently).

UPDATE u

SET u.IsVerified = 0,

    u.VerifiedDate = NULL,

    u.VerifiedBy = NULL

FROM dbo.SETUP_USERS_PERSONAL_MASTER u

INNER JOIN dbo.SETUP_PLATFORM_MASTER p ON p.UserId = u.Id

WHERE p.IsRejected = 1 AND u.IsVerified = 1;

GO



PRINT 'PLATFORM_VERIFICATION_REJECTIONS ready; IsRejected integrity applied.';

GO

