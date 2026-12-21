USE [UPSTART];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_REPORT_INCOMPLETE_PROFILES
(
    @RoleName NVARCHAR(50)  = NULL,
    @FromDate DATE          = NULL,
    @ToDate   DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @RoleName = NULLIF(LTRIM(RTRIM(@RoleName)), N'');

    IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
    BEGIN
        RAISERROR('FromDate cannot be later than ToDate.', 16, 1);
        RETURN;
    END

    SELECT
        SUPM.UserName                                           AS UserName,
        SUPM.FirstName + ' ' + SUPM.LastName                    AS FullName,
        SUPM.Email                                              AS Email,
        SPM.RoleName                                            AS RoleName,
        SUPM.IsActive                                           AS IsActive,
        SUPM.IsVerified                                         AS IsVerified,
        ISNULL(PUP.IsProfileComplete, 0)                        AS IsProfileComplete,
        PUP.VerificationStatus                                  AS VerificationStatus,
        SUPM.CreatedDate                                        AS RegisteredOn,
        PUP.UpdatedAt                                           AS ProfileUpdatedOn
    FROM dbo.SETUP_USERS_PERSONAL_MASTER SUPM
    INNER JOIN dbo.SETUP_PLATFORM_MASTER SPM ON SPM.UserId = SUPM.Id
    LEFT JOIN dbo.PLATFORM_USER_PROFILES AS PUP ON PUP.UserId = SUPM.Id
    WHERE ISNULL(SUPM.ISSUPERADMIN, 0) = 0
      AND (
            PUP.UserId IS NULL
            OR ISNULL(PUP.IsProfileComplete, 0) = 0
          )
      AND (@RoleName IS NULL OR SPM.RoleName = @RoleName)
      AND (@FromDate IS NULL OR CAST(SUPM.CreatedDate AS DATE) >= @FromDate)
      AND (@ToDate   IS NULL OR CAST(SUPM.CreatedDate AS DATE) <= @ToDate)
    ORDER BY SUPM.CreatedDate DESC, SUPM.UserName;
END
GO
