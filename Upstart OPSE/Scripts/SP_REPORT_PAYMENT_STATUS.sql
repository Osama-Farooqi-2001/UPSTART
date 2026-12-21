USE [UPSTART];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_REPORT_PAYMENT_STATUS
(
    @FromDate       DATE          = NULL,
    @ToDate         DATE          = NULL,
    @PaymentStatus  NVARCHAR(30)  = NULL,
    @PaymentMethod  NVARCHAR(30)  = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @PaymentStatus = NULLIF(LTRIM(RTRIM(@PaymentStatus)), N'');
    SET @PaymentMethod = NULLIF(LTRIM(RTRIM(@PaymentMethod)), N'');

    IF @FromDate IS NOT NULL AND @ToDate IS NOT NULL AND @FromDate > @ToDate
    BEGIN
        RAISERROR('FromDate cannot be later than ToDate.', 16, 1);
        RETURN;
    END

    SELECT
        OM.ORDER_ID                                             AS OrderId,
        OM.ORDER_NUMBER                                         AS OrderNumber,
        Buyer.UserName                                          AS BuyerUserName,
        Buyer.FirstName + ' ' + Buyer.LastName                  AS BuyerName,
        Provider.UserName                                       AS ProviderUserName,
        Provider.FirstName + ' ' + Provider.LastName            AS ProviderName,
        OM.PROVIDER_ROLE                                        AS ProviderRole,
        OM.ORDER_TYPE                                           AS OrderType,
        OM.LISTING_TITLE                                        AS ListingTitle,
        OM.TOTAL_AMOUNT                                         AS TotalAmount,
        OM.PAYMENT_METHOD                                       AS PaymentMethod,
        OM.PAYMENT_STATUS                                       AS PaymentStatus,
        OM.STATUS                                               AS OrderStatus,
        OM.CREATED_DATE                                         AS CreatedDate
    FROM dbo.ORDER_MASTER AS OM
    LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Buyer
        ON Buyer.Id = OM.BUYER_USER_ID
    LEFT JOIN dbo.SETUP_USERS_PERSONAL_MASTER AS Provider
        ON Provider.Id = OM.PROVIDER_USER_ID
    WHERE (@FromDate IS NULL OR CAST(OM.CREATED_DATE AS DATE) >= @FromDate)
      AND (@ToDate   IS NULL OR CAST(OM.CREATED_DATE AS DATE) <= @ToDate)
      AND (@PaymentStatus IS NULL OR OM.PAYMENT_STATUS = @PaymentStatus)
      AND (@PaymentMethod IS NULL OR OM.PAYMENT_METHOD = @PaymentMethod)
    ORDER BY OM.CREATED_DATE DESC, OM.ORDER_ID DESC;
END
GO
