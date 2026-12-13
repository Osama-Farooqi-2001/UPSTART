USE [UPSTART]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_CONNECTION_REPORT]
(
    @UserName NVARCHAR(100)
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        CASE WHEN SUPM.UserName = @UserName
            THEN SUPM.FirstName + ' ' + ISNULL(NULLIF(SUPM.MiddleName,'') + ' ','') + SUPM.LastName
            ELSE SUPM1.FirstName + ' ' + ISNULL(NULLIF(SUPM1.MiddleName,'') + ' ','') + SUPM1.LastName
        END AS [User Name],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM.UserName ELSE SUPM1.UserName END AS [User ID],
        CASE WHEN SUPM.UserName = @UserName THEN SPM1.RoleName ELSE SPM.RoleName END AS [User Role],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM.Email ELSE SUPM1.Email END AS [User Email],
        CASE WHEN SUPM.UserName = @UserName
            THEN SUPM1.FirstName + ' ' + ISNULL(NULLIF(SUPM1.MiddleName,'') + ' ','') + SUPM1.LastName
            ELSE SUPM.FirstName + ' ' + ISNULL(NULLIF(SUPM.MiddleName,'') + ' ','') + SUPM.LastName
        END AS [Connected User],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM1.UserName ELSE SUPM.UserName END AS [Connected User ID],
        CASE WHEN SUPM.UserName = @UserName THEN SPM.RoleName ELSE SPM1.RoleName END AS [Connected User Role],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM1.Email ELSE SUPM.Email END AS [Connected User Email],
        PCR.Status,
        PCR.RespondedAt AS [Created Date],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM1.IsVerified ELSE SUPM.IsVerified END AS [Verified User],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM1.VerifiedDate ELSE SUPM.VerifiedDate END AS [Verified Date],
        CASE WHEN SUPM.UserName = @UserName THEN SUPM1.VerifiedBy ELSE SUPM.VerifiedBy END AS [Verified By]
    FROM PLATFORM_CONNECTION_REQUESTS PCR
    INNER JOIN SETUP_USERS_PERSONAL_MASTER SUPM ON SUPM.Id = PCR.SenderId
    INNER JOIN SETUP_USERS_PERSONAL_MASTER SUPM1 ON SUPM1.Id = PCR.ReceiverId
    INNER JOIN SETUP_PLATFORM_MASTER SPM ON SPM.UserId = SUPM1.Id
    INNER JOIN SETUP_PLATFORM_MASTER SPM1 ON SPM1.UserId = SUPM.Id
    WHERE SUPM.UserName = @UserName OR SUPM1.UserName = @UserName;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_GET_ORDER_REPORT_BY_MENTOR_NAME]
(
    @OrderNumber NVARCHAR(50) = NULL,
    @MentorName NVARCHAR(100) = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        OM.ORDER_ID,
        OM.ORDER_NUMBER,
        Mentor.UserName AS [Mentor Name],
        Entrepreneur.UserName AS [Entrepreneur Name],
        OM.LISTING_TITLE,
        OM.TOTAL_AMOUNT AS [Amount],
        OM.STATUS AS [Status],
        OM.CREATED_DATE AS [Created Date],
        OM.IsCancelled
    FROM ORDER_MASTER AS OM
    LEFT JOIN SETUP_USERS_PERSONAL_MASTER AS Mentor ON OM.PROVIDER_USER_ID = Mentor.Id
    LEFT JOIN SETUP_USERS_PERSONAL_MASTER AS Entrepreneur ON OM.BUYER_USER_ID = Entrepreneur.Id
    WHERE
        (@OrderNumber IS NULL OR @OrderNumber = '' OR OM.ORDER_NUMBER LIKE '%' + @OrderNumber + '%')
        AND (@MentorName IS NULL OR @MentorName = '' OR Mentor.UserName LIKE '%' + @MentorName + '%')
        AND (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
        AND (@ToDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
    ORDER BY OM.CREATED_DATE DESC;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_MENTOR_ENTREPRENEUR_DETAILS_REPORT]
(
    @MentorUserName NVARCHAR(100)
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        SUPM1.FirstName + ' ' + ISNULL(NULLIF(SUPM1.MiddleName, '') + ' ', '') + SUPM1.LastName AS [Mentor Name],
        SUPM.FirstName + ' ' + ISNULL(NULLIF(SUPM.MiddleName, '') + ' ', '') + SUPM.LastName AS [Entrepreneur Name],
        SUPM.UserName AS [Entrepreneur UserId],
        SUPM.Email AS [Entrepreneur Email],
        PMC.CreatedAt AS [Connection Date],
        SUPM1.IsVerified AS [Verified User],
        SUPM1.VerifiedDate AS [Verified Date],
        SUPM1.VerifiedBy AS [Verified By],
        PMC.IsActive
    FROM PLATFORM_CONNECTIONS AS PMC
    INNER JOIN SETUP_USERS_PERSONAL_MASTER AS SUPM ON PMC.EntrepreneurId = SUPM.Id
    INNER JOIN SETUP_USERS_PERSONAL_MASTER AS SUPM1 ON PMC.MentorId = SUPM1.Id
    WHERE SUPM1.UserName = @MentorUserName
    ORDER BY PMC.CreatedAt DESC;
END
GO

PRINT 'Procs done (AspNet admin procs and truncated monthly sessions SP skipped)';
