-- Courier and Marketing report stored procedures for UPSTART.
-- Safe to re-run (CREATE OR ALTER).
-- Each procedure validates inputs with IF / ELSE and, on failure, returns the exact SQL error.
USE [UPSTART];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

/*==============================================================================
  1) SP_REPORT_SERVICE_LISTINGS
     Marketing / Courier service packages.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_SERVICE_LISTINGS
(
    @ProviderUserId NVARCHAR(450) = NULL,
    @RoleName       NVARCHAR(50)  = NULL,
    @IsActive       TINYINT       = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @ProviderUserId = NULLIF(LTRIM(RTRIM(@ProviderUserId)), N'');
        SET @RoleName = NULLIF(LTRIM(RTRIM(@RoleName)), N'');

        IF @RoleName IS NOT NULL AND @RoleName NOT IN (N'Marketing', N'Courier')
        BEGIN
            THROW 51001, 'RoleName must be Marketing or Courier.', 1;
        END
        ELSE IF @IsActive IS NOT NULL AND @IsActive NOT IN (0, 1)
        BEGIN
            THROW 51002, 'IsActive must be 0 or 1.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @ProviderUserId)
        BEGIN
            THROW 51003, 'Provider user id was not found.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @ProviderUserId
                      AND RoleName IN (N'Marketing', N'Courier')
                )
        BEGIN
            THROW 51004, 'The supplied user id does not belong to Marketing or Courier.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND @RoleName IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @ProviderUserId
                      AND RoleName = @RoleName
                )
        BEGIN
            THROW 51005, 'The supplied user id does not match the requested role.', 1;
        END
        ELSE
        BEGIN
            SELECT
                SO.Id AS ListingId,
                SO.UserId AS ProviderUserId,
                U.UserName AS ProviderUserName,
                LTRIM(RTRIM(U.FirstName + N' ' + ISNULL(NULLIF(U.MiddleName, N'') + N' ', N'') + U.LastName)) AS ProviderName,
                SO.Role AS RoleName,
                SO.Title,
                SO.Category,
                SO.Domain,
                SO.BasePrice,
                SO.PriceUnit,
                SO.IsActive,
                SO.saved_asdraft AS SavedAsDraft,
                SO.CreatedAt,
                SO.UpdatedAt
            FROM dbo.PLATFORM_SERVICE_OFFERINGS AS SO
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS U
                ON U.Id = SO.UserId
            WHERE
                SO.Role IN (N'Marketing', N'Courier')
                AND (@ProviderUserId IS NULL OR SO.UserId = @ProviderUserId)
                AND (@RoleName IS NULL OR SO.Role = @RoleName)
                AND (@IsActive IS NULL OR SO.IsActive = @IsActive)
            ORDER BY SO.Role, U.UserName, SO.Title;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  2) SP_REPORT_INQUIRIES
     Inquiries received by Marketing / Courier providers.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_INQUIRIES
(
    @ProviderUserId NVARCHAR(450) = NULL,
    @RoleName       NVARCHAR(50)  = NULL,
    @Status         NVARCHAR(30)  = NULL,
    @FromDate       DATE          = NULL,
    @ToDate         DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @ProviderUserId = NULLIF(LTRIM(RTRIM(@ProviderUserId)), N'');
        SET @RoleName = NULLIF(LTRIM(RTRIM(@RoleName)), N'');
        SET @Status = NULLIF(LTRIM(RTRIM(@Status)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 51006, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @RoleName IS NOT NULL AND @RoleName NOT IN (N'Marketing', N'Courier')
        BEGIN
            THROW 51001, 'RoleName must be Marketing or Courier.', 1;
        END
        ELSE IF @Status IS NOT NULL AND @Status NOT IN (N'Open', N'Replied', N'Closed')
        BEGIN
            THROW 51007, 'Status must be Open, Replied, or Closed.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @ProviderUserId)
        BEGIN
            THROW 51003, 'Provider user id was not found.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @ProviderUserId
                      AND RoleName IN (N'Marketing', N'Courier')
                )
        BEGIN
            THROW 51004, 'The supplied user id does not belong to Marketing or Courier.', 1;
        END
        ELSE
        BEGIN
            SELECT
                I.INQUIRY_ID AS InquiryId,
                I.SUBJECT AS Subject,
                I.CATEGORY AS Category,
                I.STATUS AS Status,
                I.CREATED_AT AS CreatedAt,
                I.FROM_USER_ID AS FromUserId,
                Sender.UserName AS FromUserName,
                Provider.Id AS ProviderUserId,
                Provider.UserName AS ProviderUserName,
                Plat.RoleName,
                (
                    SELECT COUNT(*)
                    FROM dbo.PLATFORM_INQUIRY_REPLIES AS R
                    WHERE R.INQUIRY_ID = I.INQUIRY_ID
                ) AS ReplyCount
            FROM dbo.PLATFORM_INQUIRIES AS I
            INNER JOIN dbo.SETUP_PLATFORM_MASTER AS Plat
                ON Plat.RoleName IN (N'Marketing', N'Courier')
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Provider
                ON Provider.Id = Plat.UserId
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Sender
                ON Sender.Id = I.FROM_USER_ID
            WHERE
                (
                    EXISTS (
                        SELECT 1
                        FROM STRING_SPLIT(REPLACE(ISNULL(I.TO_USER_IDS, N''), N' ', N''), N',') AS S
                        WHERE S.value = Provider.Id
                    )
                    OR EXISTS (
                        SELECT 1
                        FROM dbo.PLATFORM_INQUIRY_REPLIES AS R
                        WHERE R.INQUIRY_ID = I.INQUIRY_ID
                          AND R.FROM_USER_ID = Provider.Id
                    )
                )
                AND (@ProviderUserId IS NULL OR Provider.Id = @ProviderUserId)
                AND (@RoleName IS NULL OR Plat.RoleName = @RoleName)
                AND (@Status IS NULL OR I.STATUS = @Status)
                AND (@FromDate IS NULL OR CAST(I.CREATED_AT AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(I.CREATED_AT AS DATE) <= @ToDate)
            ORDER BY I.CREATED_AT DESC, I.INQUIRY_ID DESC;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  3) SP_REPORT_FAVORITES
     Bookmarks / favorites received by Marketing / Courier providers.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_FAVORITES
(
    @ProviderUserId NVARCHAR(450) = NULL,
    @RoleName       NVARCHAR(50)  = NULL,
    @FromDate       DATE          = NULL,
    @ToDate         DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @ProviderUserId = NULLIF(LTRIM(RTRIM(@ProviderUserId)), N'');
        SET @RoleName = NULLIF(LTRIM(RTRIM(@RoleName)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 51006, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @RoleName IS NOT NULL AND @RoleName NOT IN (N'Marketing', N'Courier')
        BEGIN
            THROW 51001, 'RoleName must be Marketing or Courier.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @ProviderUserId)
        BEGIN
            THROW 51003, 'Provider user id was not found.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @ProviderUserId
                      AND RoleName IN (N'Marketing', N'Courier')
                )
        BEGIN
            THROW 51004, 'The supplied user id does not belong to Marketing or Courier.', 1;
        END
        ELSE
        BEGIN
            SELECT
                B.Id AS BookmarkId,
                B.CreatedAt,
                Provider.Id AS ProviderUserId,
                Provider.UserName AS ProviderUserName,
                Plat.RoleName,
                Fan.Id AS BookmarkedByUserId,
                Fan.UserName AS BookmarkedByUserName,
                LTRIM(RTRIM(Fan.FirstName + N' ' + ISNULL(NULLIF(Fan.MiddleName, N'') + N' ', N'') + Fan.LastName)) AS BookmarkedByName
            FROM dbo.PLATFORM_USER_BOOKMARKS AS B
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Provider
                ON Provider.Id = B.BookmarkedUserId
            INNER JOIN dbo.SETUP_PLATFORM_MASTER AS Plat
                ON Plat.UserId = Provider.Id
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Fan
                ON Fan.Id = B.UserId
            WHERE
                Plat.RoleName IN (N'Marketing', N'Courier')
                AND (@ProviderUserId IS NULL OR Provider.Id = @ProviderUserId)
                AND (@RoleName IS NULL OR Plat.RoleName = @RoleName)
                AND (@FromDate IS NULL OR CAST(B.CreatedAt AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(B.CreatedAt AS DATE) <= @ToDate)
            ORDER BY B.CreatedAt DESC, B.Id DESC;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  4) SP_REPORT_RATINGS
     Ratings summary, or individual reviews when requested.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_RATINGS
(
    @ProviderUserId     NVARCHAR(450) = NULL,
    @RoleName           NVARCHAR(50)  = NULL,
    @ShowReviewDetails  TINYINT       = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @ProviderUserId = NULLIF(LTRIM(RTRIM(@ProviderUserId)), N'');
        SET @RoleName = NULLIF(LTRIM(RTRIM(@RoleName)), N'');

        IF @RoleName IS NOT NULL AND @RoleName NOT IN (N'Marketing', N'Courier')
        BEGIN
            THROW 51001, 'RoleName must be Marketing or Courier.', 1;
        END
        ELSE IF @ShowReviewDetails NOT IN (0, 1)
        BEGIN
            THROW 51008, 'ShowReviewDetails must be 0 or 1.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @ProviderUserId)
        BEGIN
            THROW 51003, 'Provider user id was not found.', 1;
        END
        ELSE IF @ProviderUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @ProviderUserId
                      AND RoleName IN (N'Marketing', N'Courier')
                )
        BEGIN
            THROW 51004, 'The supplied user id does not belong to Marketing or Courier.', 1;
        END
        ELSE IF @ShowReviewDetails = 1
        BEGIN
            SELECT
                R.Id AS ReviewId,
                R.ProviderUserId,
                Provider.UserName AS ProviderUserName,
                R.ProviderRole,
                R.ReviewerUserId,
                Reviewer.UserName AS ReviewerUserName,
                R.Rating,
                R.Comment,
                R.CreatedAt
            FROM dbo.PLATFORM_PROVIDER_REVIEWS AS R
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Provider
                ON Provider.Id = R.ProviderUserId
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Reviewer
                ON Reviewer.Id = R.ReviewerUserId
            WHERE
                R.ProviderRole IN (N'Marketing', N'Courier')
                AND (@ProviderUserId IS NULL OR R.ProviderUserId = @ProviderUserId)
                AND (@RoleName IS NULL OR R.ProviderRole = @RoleName)
            ORDER BY R.CreatedAt DESC, R.Id DESC;
        END
        ELSE
        BEGIN
            SELECT
                U.Id AS ProviderUserId,
                U.UserName AS ProviderUserName,
                LTRIM(RTRIM(U.FirstName + N' ' + ISNULL(NULLIF(U.MiddleName, N'') + N' ', N'') + U.LastName)) AS ProviderName,
                Plat.RoleName,
                ISNULL(PR.AverageRating, 0) AS AverageRating,
                ISNULL(PR.ReviewCount, 0) AS ReviewCount,
                (
                    SELECT COUNT(*)
                    FROM dbo.PLATFORM_PROVIDER_REVIEWS AS R
                    WHERE R.ProviderUserId = U.Id
                ) AS StoredReviewRows
            FROM dbo.SETUP_USERS_PERSONAL_MASTER AS U
            INNER JOIN dbo.SETUP_PLATFORM_MASTER AS Plat
                ON Plat.UserId = U.Id
            LEFT JOIN dbo.PLATFORM_USER_PROFILES AS PR
                ON PR.UserId = U.Id
            WHERE
                Plat.RoleName IN (N'Marketing', N'Courier')
                AND (@ProviderUserId IS NULL OR U.Id = @ProviderUserId)
                AND (@RoleName IS NULL OR Plat.RoleName = @RoleName)
            ORDER BY Plat.RoleName, AverageRating DESC, U.UserName;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  5) SP_REPORT_COURIER_DELIVERY_ASSIGNMENTS
     Orders assigned to a courier.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_COURIER_DELIVERY_ASSIGNMENTS
(
    @CourierUserId NVARCHAR(450) = NULL,
    @FromDate      DATE          = NULL,
    @ToDate        DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @CourierUserId = NULLIF(LTRIM(RTRIM(@CourierUserId)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 51006, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @CourierUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @CourierUserId)
        BEGIN
            THROW 51009, 'Courier user id was not found.', 1;
        END
        ELSE IF @CourierUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @CourierUserId
                      AND RoleName = N'Courier'
                )
        BEGIN
            THROW 51010, 'The supplied user id does not belong to a courier.', 1;
        END
        ELSE
        BEGIN
            SELECT
                OM.ORDER_ID,
                OM.ORDER_NUMBER,
                OM.CREATED_DATE,
                OM.COURIER_USER_ID AS CourierUserId,
                Courier.UserName AS CourierUserName,
                Buyer.UserName AS BuyerUserName,
                Vendor.UserName AS VendorUserName,
                OM.LISTING_TITLE,
                OM.TOTAL_AMOUNT,
                OM.STATUS AS OrderStatus,
                OM.PAYMENT_STATUS,
                OM.FULFILLMENT_STATUS,
                OM.IS_OUT_FOR_DELIVERY,
                OM.OUT_FOR_DELIVERY_AT,
                OM.IS_RECEIVED,
                OM.RECEIVED_AT,
                OM.SHIPPING_ADDRESS
            FROM dbo.ORDER_MASTER AS OM
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Courier
                ON Courier.Id = OM.COURIER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
                ON Buyer.Id = OM.BUYER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Vendor
                ON Vendor.Id = OM.PROVIDER_USER_ID
            WHERE
                OM.COURIER_USER_ID IS NOT NULL
                AND (@CourierUserId IS NULL OR OM.COURIER_USER_ID = @CourierUserId)
                AND (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
            ORDER BY OM.CREATED_DATE DESC, OM.ORDER_ID DESC;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  6) SP_REPORT_COURIER_OUT_FOR_DELIVERY
     Orders currently out for delivery.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_COURIER_OUT_FOR_DELIVERY
(
    @CourierUserId NVARCHAR(450) = NULL,
    @FromDate      DATE          = NULL,
    @ToDate        DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @CourierUserId = NULLIF(LTRIM(RTRIM(@CourierUserId)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 51006, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @CourierUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @CourierUserId)
        BEGIN
            THROW 51009, 'Courier user id was not found.', 1;
        END
        ELSE IF @CourierUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @CourierUserId
                      AND RoleName = N'Courier'
                )
        BEGIN
            THROW 51010, 'The supplied user id does not belong to a courier.', 1;
        END
        ELSE
        BEGIN
            SELECT
                OM.ORDER_ID,
                OM.ORDER_NUMBER,
                OM.CREATED_DATE,
                OM.COURIER_USER_ID AS CourierUserId,
                Courier.UserName AS CourierUserName,
                Buyer.UserName AS BuyerUserName,
                Vendor.UserName AS VendorUserName,
                OM.LISTING_TITLE,
                OM.TOTAL_AMOUNT,
                OM.STATUS AS OrderStatus,
                OM.FULFILLMENT_STATUS,
                OM.IS_OUT_FOR_DELIVERY,
                OM.OUT_FOR_DELIVERY_AT,
                OM.SHIPPING_ADDRESS
            FROM dbo.ORDER_MASTER AS OM
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Courier
                ON Courier.Id = OM.COURIER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
                ON Buyer.Id = OM.BUYER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Vendor
                ON Vendor.Id = OM.PROVIDER_USER_ID
            WHERE
                (
                    OM.IS_OUT_FOR_DELIVERY = 1
                    OR OM.FULFILLMENT_STATUS = N'OutForDelivery'
                    OR OM.STATUS = N'OutForDelivery'
                )
                AND ISNULL(OM.IS_RECEIVED, 0) = 0
                AND ISNULL(OM.IsCancelled, 0) = 0
                AND (@CourierUserId IS NULL OR OM.COURIER_USER_ID = @CourierUserId)
                AND (@FromDate IS NULL OR CAST(ISNULL(OM.OUT_FOR_DELIVERY_AT, OM.CREATED_DATE) AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(ISNULL(OM.OUT_FOR_DELIVERY_AT, OM.CREATED_DATE) AS DATE) <= @ToDate)
            ORDER BY OM.OUT_FOR_DELIVERY_AT DESC, OM.ORDER_ID DESC;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  7) SP_REPORT_COURIER_DELIVERED_ORDERS
     Completed / received deliveries.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_COURIER_DELIVERED_ORDERS
(
    @CourierUserId NVARCHAR(450) = NULL,
    @FromDate      DATE          = NULL,
    @ToDate        DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @CourierUserId = NULLIF(LTRIM(RTRIM(@CourierUserId)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 51006, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @CourierUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @CourierUserId)
        BEGIN
            THROW 51009, 'Courier user id was not found.', 1;
        END
        ELSE IF @CourierUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @CourierUserId
                      AND RoleName = N'Courier'
                )
        BEGIN
            THROW 51010, 'The supplied user id does not belong to a courier.', 1;
        END
        ELSE
        BEGIN
            SELECT
                OM.ORDER_ID,
                OM.ORDER_NUMBER,
                OM.CREATED_DATE,
                OM.COURIER_USER_ID AS CourierUserId,
                Courier.UserName AS CourierUserName,
                Buyer.UserName AS BuyerUserName,
                Vendor.UserName AS VendorUserName,
                OM.LISTING_TITLE,
                OM.TOTAL_AMOUNT,
                OM.STATUS AS OrderStatus,
                OM.FULFILLMENT_STATUS,
                OM.IS_RECEIVED,
                OM.RECEIVED_AT,
                OM.Deliveredon AS DeliveredOn,
                OM.SHIPPING_ADDRESS
            FROM dbo.ORDER_MASTER AS OM
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Courier
                ON Courier.Id = OM.COURIER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
                ON Buyer.Id = OM.BUYER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Vendor
                ON Vendor.Id = OM.PROVIDER_USER_ID
            WHERE
                (
                    OM.IS_RECEIVED = 1
                    OR OM.FULFILLMENT_STATUS = N'Delivered'
                    OR OM.STATUS = N'Completed'
                )
                AND ISNULL(OM.IsCancelled, 0) = 0
                AND (
                        @CourierUserId IS NULL
                        OR OM.COURIER_USER_ID = @CourierUserId
                    )
                AND (
                        @FromDate IS NULL
                        OR CAST(ISNULL(OM.RECEIVED_AT, ISNULL(OM.Deliveredon, OM.CREATED_DATE)) AS DATE) >= @FromDate
                    )
                AND (
                        @ToDate IS NULL
                        OR CAST(ISNULL(OM.RECEIVED_AT, ISNULL(OM.Deliveredon, OM.CREATED_DATE)) AS DATE) <= @ToDate
                    )
            ORDER BY ISNULL(OM.RECEIVED_AT, OM.CREATED_DATE) DESC, OM.ORDER_ID DESC;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

/*==============================================================================
  8) SP_REPORT_MARKETING_PACKAGE_INTEREST
     Marketing packages with inquiry, order, and bookmark interest.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_MARKETING_PACKAGE_INTEREST
(
    @MarketingUserId NVARCHAR(450) = NULL,
    @FromDate        DATE          = NULL,
    @ToDate          DATE          = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @MarketingUserId = NULLIF(LTRIM(RTRIM(@MarketingUserId)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 51006, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @MarketingUserId IS NOT NULL
             AND NOT EXISTS (SELECT 1 FROM dbo.SETUP_USERS_PERSONAL_MASTER WHERE Id = @MarketingUserId)
        BEGIN
            THROW 51011, 'Marketing user id was not found.', 1;
        END
        ELSE IF @MarketingUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @MarketingUserId
                      AND RoleName = N'Marketing'
                )
        BEGIN
            THROW 51012, 'The supplied user id does not belong to a marketing provider.', 1;
        END
        ELSE
        BEGIN
            SELECT
                SO.Id AS ListingId,
                SO.Title AS PackageTitle,
                SO.Category,
                SO.BasePrice,
                SO.IsActive,
                SO.UserId AS MarketingUserId,
                U.UserName AS MarketingUserName,
                LTRIM(RTRIM(U.FirstName + N' ' + ISNULL(NULLIF(U.MiddleName, N'') + N' ', N'') + U.LastName)) AS MarketingName,
                (
                    SELECT COUNT(*)
                    FROM dbo.PLATFORM_INQUIRIES AS I
                    WHERE
                        (
                            EXISTS (
                                SELECT 1
                                FROM STRING_SPLIT(REPLACE(ISNULL(I.TO_USER_IDS, N''), N' ', N''), N',') AS S
                                WHERE S.value = SO.UserId
                            )
                        )
                        AND (@FromDate IS NULL OR CAST(I.CREATED_AT AS DATE) >= @FromDate)
                        AND (@ToDate IS NULL OR CAST(I.CREATED_AT AS DATE) <= @ToDate)
                ) AS InquiryCount,
                (
                    SELECT COUNT(*)
                    FROM dbo.ORDER_MASTER AS OM
                    WHERE
                        OM.PROVIDER_USER_ID = SO.UserId
                        AND (
                                OM.LISTING_ID = SO.Id
                                OR OM.LISTING_TITLE = SO.Title
                            )
                        AND ISNULL(OM.IsCancelled, 0) = 0
                        AND (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
                        AND (@ToDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
                ) AS OrderCount,
                (
                    SELECT COUNT(*)
                    FROM dbo.ORDER_MASTER AS OM
                    WHERE
                        OM.PROVIDER_USER_ID = SO.UserId
                        AND (
                                OM.LISTING_ID = SO.Id
                                OR OM.LISTING_TITLE = SO.Title
                            )
                        AND OM.PAYMENT_STATUS = N'Paid'
                        AND ISNULL(OM.IsCancelled, 0) = 0
                        AND (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
                        AND (@ToDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
                ) AS PaidOrderCount,
                (
                    SELECT COUNT(*)
                    FROM dbo.PLATFORM_USER_BOOKMARKS AS B
                    WHERE
                        B.BookmarkedUserId = SO.UserId
                        AND (@FromDate IS NULL OR CAST(B.CreatedAt AS DATE) >= @FromDate)
                        AND (@ToDate IS NULL OR CAST(B.CreatedAt AS DATE) <= @ToDate)
                ) AS BookmarkCount
            FROM dbo.PLATFORM_SERVICE_OFFERINGS AS SO
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS U
                ON U.Id = SO.UserId
            WHERE
                SO.Role = N'Marketing'
                AND (@MarketingUserId IS NULL OR SO.UserId = @MarketingUserId)
            ORDER BY InquiryCount DESC, OrderCount DESC, SO.Title;
        END
    END TRY
    BEGIN CATCH
        SELECT
            CAST(0 AS BIT) AS Success,
            ERROR_NUMBER() AS ErrorNumber,
            ERROR_SEVERITY() AS ErrorSeverity,
            ERROR_STATE() AS ErrorState,
            ERROR_PROCEDURE() AS ErrorProcedure,
            ERROR_LINE() AS ErrorLine,
            ERROR_MESSAGE() AS ErrorMessage;
    END CATCH
END
GO

PRINT 'Courier and Marketing report stored procedures created.';
GO
