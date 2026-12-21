-- Mentor session report stored procedures for UPSTART.
-- Safe to re-run (CREATE OR ALTER).
USE [UPSTART];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_REPORT_MENTOR_SESSIONS
(
    @MentorUserName NVARCHAR(256),
    @FromDate       DATE = NULL,
    @ToDate         DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NULLIF(LTRIM(RTRIM(@MentorUserName)), N'') IS NULL
    BEGIN
        RAISERROR('Mentor username is required.', 16, 1);
        RETURN;
    END

    IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
    BEGIN
        RAISERROR('FromDate cannot be later than ToDate.', 16, 1);
        RETURN;
    END

    SELECT
        PMB.Id                                               AS SessionId,
        SUPM.UserName                                        AS MentorUserName,
        SUPM2.UserName                                       AS EntrepreneurUserName,
        SUPM2.FirstName + ' ' + SUPM2.LastName               AS EntrepreneurName,
        SUPM2.Email                                          AS EntrepreneurEmail,
        PMB.ScheduledAt                                      AS SessionDateTime,
        CAST(PMB.ScheduledAt AS DATE)                        AS SessionDate,
        PMB.Status                                           AS SessionStatus,
        PMB.Notes                                            AS SessionNotes,
        PMB.CreatedAt                                        AS BookedOn
    FROM dbo.PLATFORM_MENTOR_BOOKINGS AS PMB
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER SUPM ON SUPM.Id = PMB.MentorUserId
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER SUPM2 ON SUPM2.Id = PMB.EntrepreneurUserId
    WHERE SUPM.UserName = LTRIM(RTRIM(@MentorUserName))
      AND (@FromDate IS NULL OR CAST(PMB.ScheduledAt AS DATE) >= @FromDate)
      AND (@ToDate   IS NULL OR CAST(PMB.ScheduledAt AS DATE) <= @ToDate)
    ORDER BY PMB.ScheduledAt;
END
GO

CREATE OR ALTER PROCEDURE dbo.SP_REPORT_MENTOR_UPCOMING_SESSIONS
(
    @MentorUserName NVARCHAR(256),
    @FromDate       DATE = NULL,
    @ToDate         DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NULLIF(LTRIM(RTRIM(@MentorUserName)), N'') IS NULL
    BEGIN
        RAISERROR('Mentor username is required.', 16, 1);
        RETURN;
    END

    IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
    BEGIN
        RAISERROR('FromDate cannot be later than ToDate.', 16, 1);
        RETURN;
    END

    SELECT
        SUPM.UserName                                           AS MentorUserName,
        SUPM2.UserName                                          AS EntrepreneurUserName,
        SUPM2.FirstName + ' ' + SUPM2.LastName                  AS EntrepreneurName,
        SUPM2.Email                                             AS EntrepreneurEmail,
        PMB.ScheduledAt                                         AS SessionDateTime,
        CAST(PMB.ScheduledAt AS DATE)                           AS SessionDate,
        PMB.Status                                              AS SessionStatus,
        PMB.Notes                                               AS SessionNotes,
        PMB.CreatedAt                                           AS BookedOn
    FROM dbo.PLATFORM_MENTOR_BOOKINGS AS PMB
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER SUPM ON SUPM.Id = PMB.MentorUserId
    INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER SUPM2 ON SUPM2.Id = PMB.EntrepreneurUserId
    WHERE SUPM.UserName = LTRIM(RTRIM(@MentorUserName))
      AND PMB.ScheduledAt > SYSUTCDATETIME()
      AND PMB.Status NOT IN (N'Cancelled', N'Completed')
      AND (@FromDate IS NULL OR CAST(PMB.ScheduledAt AS DATE) >= @FromDate)
      AND (@ToDate   IS NULL OR CAST(PMB.ScheduledAt AS DATE) <= @ToDate)
    ORDER BY PMB.ScheduledAt;
END
GO
