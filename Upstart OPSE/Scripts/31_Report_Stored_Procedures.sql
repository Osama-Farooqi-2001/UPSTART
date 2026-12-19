-- Report stored procedures for UPSTART.
-- Safe to re-run (CREATE OR ALTER).
-- Each procedure validates inputs with IF / ELSE and, on failure, returns the exact SQL error.
USE [UPSTART];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

/*==============================================================================
  1) SP_REPORT_VENDOR_SALES
     Vendor sales totals. Optional vendor filter returns that vendor only.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_VENDOR_SALES
(
    @VendorUserId NVARCHAR(450) = NULL,
    @FromDate     DATE          = NULL,
    @ToDate       DATE          = NULL,
    @PaidOnly     BIT           = 1
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @VendorUserId = NULLIF(LTRIM(RTRIM(@VendorUserId)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 50001, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @PaidOnly NOT IN (0, 1)
        BEGIN
            THROW 50002, 'PaidOnly must be 0 or 1.', 1;
        END
        ELSE IF @VendorUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_USERS_PERSONAL_MASTER
                    WHERE Id = @VendorUserId
                )
        BEGIN
            THROW 50003, 'Vendor user id was not found.', 1;
        END
        ELSE IF @VendorUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @VendorUserId
                      AND RoleName = N'Vendor'
                )
        BEGIN
            THROW 50004, 'The supplied user id does not belong to a vendor.', 1;
        END
        ELSE
        BEGIN
            SELECT
                Vendor.Id AS VendorUserId,
                Vendor.UserName AS VendorUserName,
                LTRIM(RTRIM(Vendor.FirstName + N' ' + ISNULL(NULLIF(Vendor.MiddleName, N'') + N' ', N'') + Vendor.LastName)) AS VendorName,
                Vendor.Email AS VendorEmail,
                COUNT(DISTINCT OM.ORDER_ID) AS TotalOrders,
                SUM(CASE WHEN OM.PAYMENT_STATUS = N'Paid' THEN 1 ELSE 0 END) AS PaidOrders,
                SUM(ISNULL(OM.QUANTITY, 0)) AS UnitsSold,
                SUM(ISNULL(OM.SUBTOTAL_AMOUNT, OM.TOTAL_AMOUNT)) AS SubtotalAmount,
                SUM(ISNULL(OM.TAX_AMOUNT, 0)) AS TaxAmount,
                SUM(ISNULL(OM.PLATFORM_FEE_AMOUNT, 0)) AS PlatformFeeAmount,
                SUM(ISNULL(OM.TOTAL_AMOUNT, 0)) AS GrossSales
            FROM dbo.ORDER_MASTER AS OM
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Vendor
                ON Vendor.Id = OM.PROVIDER_USER_ID
            LEFT JOIN dbo.SETUP_PLATFORM_MASTER AS Plat
                ON Plat.UserId = Vendor.Id
            WHERE
                (
                    OM.PROVIDER_ROLE = N'Vendor'
                    OR LOWER(OM.ORDER_TYPE) = N'marketplace'
                )
                AND ISNULL(OM.IsCancelled, 0) = 0
                AND OM.STATUS NOT IN (N'Cancelled', N'Expired', N'Draft')
                AND (@VendorUserId IS NULL OR OM.PROVIDER_USER_ID = @VendorUserId)
                AND (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
                AND (
                        @PaidOnly = 0
                        OR OM.PAYMENT_STATUS IN (N'Paid', N'PendingCollection', N'CashOnDelivery')
                    )
            GROUP BY
                Vendor.Id,
                Vendor.UserName,
                Vendor.FirstName,
                Vendor.MiddleName,
                Vendor.LastName,
                Vendor.Email
            ORDER BY GrossSales DESC, Vendor.UserName;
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
  2) SP_REPORT_SALES
     Platform sales ledger: marketplace and mentoring orders.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_SALES
(
    @FromDate       DATE          = NULL,
    @ToDate         DATE          = NULL,
    @OrderType      NVARCHAR(20)  = NULL,
    @PaymentMethod  NVARCHAR(30)  = NULL,
    @PaidOnly       BIT           = 1
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @OrderType = NULLIF(LTRIM(RTRIM(@OrderType)), N'');
        SET @PaymentMethod = NULLIF(LTRIM(RTRIM(@PaymentMethod)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 50001, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @PaidOnly NOT IN (0, 1)
        BEGIN
            THROW 50002, 'PaidOnly must be 0 or 1.', 1;
        END
        ELSE IF @OrderType IS NOT NULL
             AND LOWER(@OrderType) NOT IN (N'marketplace', N'mentoring', N'listing')
        BEGIN
            THROW 50005, 'OrderType must be Marketplace, Mentoring, or Listing.', 1;
        END
        ELSE IF @PaymentMethod IS NOT NULL
             AND UPPER(@PaymentMethod) NOT IN (N'COD', N'IBFT', N'STRIPE', N'MANUALPROOF')
        BEGIN
            THROW 50006, 'PaymentMethod must be COD, IBFT, Stripe, or ManualProof.', 1;
        END
        ELSE
        BEGIN
            SELECT
                OM.ORDER_ID,
                OM.ORDER_NUMBER,
                OM.ORDER_TYPE,
                OM.CREATED_DATE,
                Buyer.Id AS BuyerUserId,
                Buyer.UserName AS BuyerUserName,
                Provider.Id AS ProviderUserId,
                Provider.UserName AS ProviderUserName,
                OM.PROVIDER_ROLE,
                OM.LISTING_TITLE,
                OM.QUANTITY,
                OM.SUBTOTAL_AMOUNT,
                OM.TAX_AMOUNT,
                OM.PLATFORM_FEE_AMOUNT,
                OM.TOTAL_AMOUNT,
                OM.PAYMENT_METHOD,
                OM.PAYMENT_STATUS,
                OM.STATUS AS OrderStatus,
                OM.FULFILLMENT_STATUS
            FROM dbo.ORDER_MASTER AS OM
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
                ON Buyer.Id = OM.BUYER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Provider
                ON Provider.Id = OM.PROVIDER_USER_ID
            WHERE
                ISNULL(OM.IsCancelled, 0) = 0
                AND OM.STATUS NOT IN (N'Cancelled', N'Expired', N'Draft')
                AND (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
                AND (@OrderType IS NULL OR LOWER(OM.ORDER_TYPE) = LOWER(@OrderType))
                AND (
                        @PaymentMethod IS NULL
                        OR UPPER(OM.PAYMENT_METHOD) = UPPER(@PaymentMethod)
                        OR (
                            UPPER(@PaymentMethod) = N'IBFT'
                            AND UPPER(OM.PAYMENT_METHOD) = N'MANUALPROOF'
                        )
                    )
                AND (
                        @PaidOnly = 0
                        OR OM.PAYMENT_STATUS IN (N'Paid', N'PendingCollection', N'CashOnDelivery')
                    )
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
  3) SP_REPORT_MONTHLY_ORDERS
     Monthly vendor orders with smart search on vendor user id / username / name / email.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_MONTHLY_ORDERS
(
    @Year         INT           = NULL,
    @Month        INT           = NULL,
    @VendorSearch NVARCHAR(450) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @VendorSearch = NULLIF(LTRIM(RTRIM(@VendorSearch)), N'');

        IF @Year IS NULL AND @Month IS NULL
        BEGIN
            SET @Year = YEAR(SYSUTCDATETIME());
            SET @Month = MONTH(SYSUTCDATETIME());
        END
        ELSE IF @Year IS NULL OR @Month IS NULL
        BEGIN
            THROW 50007, 'Year and Month must both be supplied, or both left empty to use the current month.', 1;
        END

        IF @Year < 2000 OR @Year > 2100
        BEGIN
            THROW 50008, 'Year must be between 2000 and 2100.', 1;
        END
        ELSE IF @Month < 1 OR @Month > 12
        BEGIN
            THROW 50009, 'Month must be between 1 and 12.', 1;
        END
        ELSE IF @VendorSearch IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_USERS_PERSONAL_MASTER AS U
                    INNER JOIN dbo.SETUP_PLATFORM_MASTER AS P
                        ON P.UserId = U.Id
                    WHERE P.RoleName = N'Vendor'
                      AND (
                            U.Id LIKE N'%' + @VendorSearch + N'%'
                            OR U.UserName LIKE N'%' + @VendorSearch + N'%'
                            OR U.Email LIKE N'%' + @VendorSearch + N'%'
                            OR U.FirstName LIKE N'%' + @VendorSearch + N'%'
                            OR U.LastName LIKE N'%' + @VendorSearch + N'%'
                            OR (U.FirstName + N' ' + U.LastName) LIKE N'%' + @VendorSearch + N'%'
                          )
                )
        BEGIN
            THROW 50010, 'No vendor matched the supplied search value.', 1;
        END
        ELSE
        BEGIN
            SELECT
                @Year AS ReportYear,
                @Month AS ReportMonth,
                OM.ORDER_ID,
                OM.ORDER_NUMBER,
                OM.CREATED_DATE,
                Vendor.Id AS VendorUserId,
                Vendor.UserName AS VendorUserName,
                LTRIM(RTRIM(Vendor.FirstName + N' ' + ISNULL(NULLIF(Vendor.MiddleName, N'') + N' ', N'') + Vendor.LastName)) AS VendorName,
                Buyer.Id AS BuyerUserId,
                Buyer.UserName AS BuyerUserName,
                OM.LISTING_TITLE,
                OM.QUANTITY,
                OM.TOTAL_AMOUNT,
                OM.PAYMENT_METHOD,
                OM.PAYMENT_STATUS,
                OM.STATUS AS OrderStatus,
                OM.FULFILLMENT_STATUS,
                OM.IsCancelled
            FROM dbo.ORDER_MASTER AS OM
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Vendor
                ON Vendor.Id = OM.PROVIDER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
                ON Buyer.Id = OM.BUYER_USER_ID
            WHERE
                YEAR(OM.CREATED_DATE) = @Year
                AND MONTH(OM.CREATED_DATE) = @Month
                AND (
                        OM.PROVIDER_ROLE = N'Vendor'
                        OR LOWER(OM.ORDER_TYPE) = N'marketplace'
                    )
                AND (
                        @VendorSearch IS NULL
                        OR Vendor.Id LIKE N'%' + @VendorSearch + N'%'
                        OR Vendor.UserName LIKE N'%' + @VendorSearch + N'%'
                        OR Vendor.Email LIKE N'%' + @VendorSearch + N'%'
                        OR Vendor.FirstName LIKE N'%' + @VendorSearch + N'%'
                        OR Vendor.LastName LIKE N'%' + @VendorSearch + N'%'
                        OR (Vendor.FirstName + N' ' + Vendor.LastName) LIKE N'%' + @VendorSearch + N'%'
                    )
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
  4) SP_REPORT_STOCK_BALANCE
     Current stock balance for vendor products.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_STOCK_BALANCE
(
    @VendorUserId NVARCHAR(450) = NULL,
    @StockStatus  NVARCHAR(20)  = NULL,
    @VendorSearch NVARCHAR(450) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @VendorUserId = NULLIF(LTRIM(RTRIM(@VendorUserId)), N'');
        SET @StockStatus = NULLIF(LTRIM(RTRIM(@StockStatus)), N'');
        SET @VendorSearch = NULLIF(LTRIM(RTRIM(@VendorSearch)), N'');

        IF @VendorUserId IS NOT NULL
           AND NOT EXISTS (
                SELECT 1
                FROM dbo.SETUP_USERS_PERSONAL_MASTER
                WHERE Id = @VendorUserId
           )
        BEGIN
            THROW 50003, 'Vendor user id was not found.', 1;
        END
        ELSE IF @VendorUserId IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_PLATFORM_MASTER
                    WHERE UserId = @VendorUserId
                      AND RoleName = N'Vendor'
                )
        BEGIN
            THROW 50004, 'The supplied user id does not belong to a vendor.', 1;
        END
        ELSE IF @StockStatus IS NOT NULL
             AND @StockStatus NOT IN (N'In Stock', N'Low Stock', N'Out of Stock', N'Not Managed')
        BEGIN
            THROW 50011, 'StockStatus must be In Stock, Low Stock, Out of Stock, or Not Managed.', 1;
        END
        ELSE IF @VendorSearch IS NOT NULL
             AND NOT EXISTS (
                    SELECT 1
                    FROM dbo.SETUP_USERS_PERSONAL_MASTER AS U
                    INNER JOIN dbo.SETUP_PLATFORM_MASTER AS P
                        ON P.UserId = U.Id
                    WHERE P.RoleName = N'Vendor'
                      AND (
                            U.Id LIKE N'%' + @VendorSearch + N'%'
                            OR U.UserName LIKE N'%' + @VendorSearch + N'%'
                            OR U.Email LIKE N'%' + @VendorSearch + N'%'
                            OR U.FirstName LIKE N'%' + @VendorSearch + N'%'
                            OR U.LastName LIKE N'%' + @VendorSearch + N'%'
                          )
                )
        BEGIN
            THROW 50010, 'No vendor matched the supplied search value.', 1;
        END
        ELSE
        BEGIN
            ;WITH StockRows AS
            (
                SELECT
                    VP.ID AS ProductId,
                    VP.NAME AS ProductName,
                    VP.SKU,
                    VP.VENDOR_ID AS VendorUserId,
                    Vendor.UserName AS VendorUserName,
                    LTRIM(RTRIM(Vendor.FirstName + N' ' + ISNULL(NULLIF(Vendor.MiddleName, N'') + N' ', N'') + Vendor.LastName)) AS VendorName,
                    VP.QUANTITY AS CurrentQuantity,
                    VP.RESERVED_QUANTITY AS ReservedQuantity,
                    CASE
                        WHEN VP.QUANTITY - VP.RESERVED_QUANTITY < 0 THEN 0
                        ELSE VP.QUANTITY - VP.RESERVED_QUANTITY
                    END AS AvailableQuantity,
                    VP.STOCK_THRESHOLD AS StockThreshold,
                    VP.MANAGE_STOCK AS ManageStock,
                    VP.STATUS AS ProductStatus,
                    VP.APPROVAL_STATUS AS ApprovalStatus,
                    VP.PRICE,
                    VP.COST_PRICE,
                    CAST(
                        ISNULL(VP.COST_PRICE, VP.PRICE) *
                        CASE WHEN VP.QUANTITY < 0 THEN 0 ELSE VP.QUANTITY END
                        AS DECIMAL(18, 2)
                    ) AS InventoryValue,
                    CASE
                        WHEN VP.MANAGE_STOCK = 0 THEN N'Not Managed'
                        WHEN (VP.QUANTITY - VP.RESERVED_QUANTITY) <= 0 THEN N'Out of Stock'
                        WHEN (VP.QUANTITY - VP.RESERVED_QUANTITY) <=
                             CASE WHEN VP.STOCK_THRESHOLD > 0 THEN VP.STOCK_THRESHOLD ELSE 10 END
                            THEN N'Low Stock'
                        ELSE N'In Stock'
                    END AS StockStatus
                FROM dbo.VENDOR_PRODUCTS AS VP
                INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Vendor
                    ON Vendor.Id = VP.VENDOR_ID
                WHERE
                    VP.STATUS NOT IN (N'Deleted', N'Archived')
                    AND (@VendorUserId IS NULL OR VP.VENDOR_ID = @VendorUserId)
                    AND (
                            @VendorSearch IS NULL
                            OR Vendor.Id LIKE N'%' + @VendorSearch + N'%'
                            OR Vendor.UserName LIKE N'%' + @VendorSearch + N'%'
                            OR Vendor.Email LIKE N'%' + @VendorSearch + N'%'
                            OR Vendor.FirstName LIKE N'%' + @VendorSearch + N'%'
                            OR Vendor.LastName LIKE N'%' + @VendorSearch + N'%'
                        )
            )
            SELECT *
            FROM StockRows
            WHERE @StockStatus IS NULL OR StockStatus = @StockStatus
            ORDER BY VendorUserName, ProductName;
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
  5) SP_REPORT_ORDER_STATUS
     Orders filtered by order status, payment status, and date range.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_ORDER_STATUS
(
    @OrderStatus    NVARCHAR(30) = NULL,
    @PaymentStatus  NVARCHAR(30) = NULL,
    @FromDate       DATE         = NULL,
    @ToDate         DATE         = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @OrderStatus = NULLIF(LTRIM(RTRIM(@OrderStatus)), N'');
        SET @PaymentStatus = NULLIF(LTRIM(RTRIM(@PaymentStatus)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 50001, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @OrderStatus IS NOT NULL
             AND @OrderStatus NOT IN (
                    N'Draft', N'Pending', N'Processing', N'Paid',
                    N'OutForDelivery', N'Completed', N'Cancelled', N'Expired'
                )
        BEGIN
            THROW 50012, 'OrderStatus is not a valid order status.', 1;
        END
        ELSE IF @PaymentStatus IS NOT NULL
             AND @PaymentStatus NOT IN (
                    N'Pending', N'PendingCollection', N'CashOnDelivery',
                    N'PendingVerification', N'CheckoutStarted', N'Paid',
                    N'Rejected', N'Failed', N'Declined', N'Refunded'
                )
        BEGIN
            THROW 50013, 'PaymentStatus is not a valid payment status.', 1;
        END
        ELSE
        BEGIN
            SELECT
                OM.ORDER_ID,
                OM.ORDER_NUMBER,
                OM.ORDER_TYPE,
                OM.CREATED_DATE,
                Buyer.UserName AS BuyerUserName,
                Provider.Id AS ProviderUserId,
                Provider.UserName AS ProviderUserName,
                OM.PROVIDER_ROLE,
                OM.LISTING_TITLE,
                OM.TOTAL_AMOUNT,
                OM.STATUS AS OrderStatus,
                OM.PAYMENT_STATUS,
                OM.PAYMENT_METHOD,
                OM.FULFILLMENT_STATUS,
                OM.IsCancelled,
                OM.CANCELLATION_REASON,
                OM.IS_OUT_FOR_DELIVERY,
                OM.IS_RECEIVED
            FROM dbo.ORDER_MASTER AS OM
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
                ON Buyer.Id = OM.BUYER_USER_ID
            LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Provider
                ON Provider.Id = OM.PROVIDER_USER_ID
            WHERE
                (@OrderStatus IS NULL OR OM.STATUS = @OrderStatus)
                AND (@PaymentStatus IS NULL OR OM.PAYMENT_STATUS = @PaymentStatus)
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
  6) SP_REPORT_CONNECTION_REQUESTS_BY_STATUS
     Connection requests grouped or listed by status.
     Uses PLATFORM_USER_CONNECTIONS, the live connection table.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_CONNECTION_REQUESTS_BY_STATUS
(
    @Status    NVARCHAR(20) = NULL,
    @FromDate  DATE         = NULL,
    @ToDate    DATE         = NULL,
    @SummaryOnly BIT        = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @Status = NULLIF(LTRIM(RTRIM(@Status)), N'');

        IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
        BEGIN
            THROW 50001, 'FromDate cannot be later than ToDate.', 1;
        END
        ELSE IF @SummaryOnly NOT IN (0, 1)
        BEGIN
            THROW 50014, 'SummaryOnly must be 0 or 1.', 1;
        END
        ELSE IF @Status IS NOT NULL
             AND @Status NOT IN (N'Pending', N'Accepted', N'Declined', N'Cancelled')
        BEGIN
            THROW 50015, 'Status must be Pending, Accepted, Declined, or Cancelled.', 1;
        END
        ELSE IF @SummaryOnly = 1
        BEGIN
            SELECT
                C.Status,
                COUNT(*) AS TotalRequests
            FROM dbo.PLATFORM_USER_CONNECTIONS AS C
            WHERE
                (@Status IS NULL OR C.Status = @Status)
                AND (@FromDate IS NULL OR CAST(C.CreatedAt AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(C.CreatedAt AS DATE) <= @ToDate)
            GROUP BY C.Status
            ORDER BY TotalRequests DESC, C.Status;
        END
        ELSE
        BEGIN
            SELECT
                C.Id AS ConnectionId,
                C.Status,
                C.CreatedAt,
                C.UpdatedAt,
                C.AcceptedAt,
                C.DeclinedAt,
                C.CancelledAt,
                Requester.Id AS RequesterUserId,
                Requester.UserName AS RequesterUserName,
                LTRIM(RTRIM(Requester.FirstName + N' ' + ISNULL(NULLIF(Requester.MiddleName, N'') + N' ', N'') + Requester.LastName)) AS RequesterName,
                RequesterRole.RoleName AS RequesterRole,
                TargetUser.Id AS TargetUserId,
                TargetUser.UserName AS TargetUserName,
                LTRIM(RTRIM(TargetUser.FirstName + N' ' + ISNULL(NULLIF(TargetUser.MiddleName, N'') + N' ', N'') + TargetUser.LastName)) AS TargetName,
                TargetRole.RoleName AS TargetRole,
                C.IntroMessage
            FROM dbo.PLATFORM_USER_CONNECTIONS AS C
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Requester
                ON Requester.Id = C.RequesterUserId
            INNER JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS TargetUser
                ON TargetUser.Id = C.TargetUserId
            LEFT JOIN dbo.SETUP_PLATFORM_MASTER AS RequesterRole
                ON RequesterRole.UserId = Requester.Id
            LEFT JOIN dbo.SETUP_PLATFORM_MASTER AS TargetRole
                ON TargetRole.UserId = TargetUser.Id
            WHERE
                (@Status IS NULL OR C.Status = @Status)
                AND (@FromDate IS NULL OR CAST(C.CreatedAt AS DATE) >= @FromDate)
                AND (@ToDate IS NULL OR CAST(C.CreatedAt AS DATE) <= @ToDate)
            ORDER BY C.CreatedAt DESC, C.Id DESC;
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
  7) SP_REPORT_PENDING_VERIFICATION_QUEUE
     Users waiting for admin verification.
==============================================================================*/
CREATE OR ALTER PROCEDURE dbo.SP_REPORT_PENDING_VERIFICATION_QUEUE
(
    @RoleName            NVARCHAR(50) = NULL,
    @VerificationStatus  NVARCHAR(30) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        SET @RoleName = NULLIF(LTRIM(RTRIM(@RoleName)), N'');
        SET @VerificationStatus = NULLIF(LTRIM(RTRIM(@VerificationStatus)), N'');

        IF @RoleName IS NOT NULL
           AND @RoleName NOT IN (N'Entrepreneur', N'Mentor', N'Vendor', N'Marketing', N'Courier', N'Admin')
        BEGIN
            THROW 50016, 'RoleName is not a valid platform role.', 1;
        END
        ELSE IF @VerificationStatus IS NOT NULL
             AND @VerificationStatus NOT IN (N'Pending', N'Submitted')
        BEGIN
            THROW 50017, 'VerificationStatus must be Pending or Submitted for the pending queue.', 1;
        END
        ELSE
        BEGIN
            SELECT
                U.Id AS UserId,
                U.UserName,
                LTRIM(RTRIM(U.FirstName + N' ' + ISNULL(NULLIF(U.MiddleName, N'') + N' ', N'') + U.LastName)) AS FullName,
                U.Email,
                U.PhoneNumber,
                P.RoleName,
                ISNULL(PR.VerificationStatus, N'Pending') AS VerificationStatus,
                ISNULL(PR.IsProfileComplete, 0) AS IsProfileComplete,
                PR.ProfileCompletedAt,
                U.CreatedDate,
                U.IsActive,
                U.IsVerified,
                ISNULL(P.IsRejected, 0) AS IsRejected
            FROM dbo.SETUP_USERS_PERSONAL_MASTER AS U
            LEFT JOIN dbo.SETUP_PLATFORM_MASTER AS P
                ON P.UserId = U.Id
            LEFT JOIN dbo.PLATFORM_USER_PROFILES AS PR
                ON PR.UserId = U.Id
            WHERE
                ISNULL(U.Is_SuperAdmin, 0) = 0
                AND U.IsVerified = 0
                AND ISNULL(P.IsRejected, 0) = 0
                AND ISNULL(PR.VerificationStatus, N'Pending') IN (N'Pending', N'Submitted')
                AND (@RoleName IS NULL OR P.RoleName = @RoleName)
                AND (
                        @VerificationStatus IS NULL
                        OR ISNULL(PR.VerificationStatus, N'Pending') = @VerificationStatus
                    )
            ORDER BY
                CASE WHEN ISNULL(PR.VerificationStatus, N'Pending') = N'Submitted' THEN 0 ELSE 1 END,
                ISNULL(PR.ProfileCompletedAt, U.CreatedDate),
                U.UserName;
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

PRINT 'Report stored procedures created.';
GO
