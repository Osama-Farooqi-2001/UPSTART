-- Seed sample logo/branding package JSON onto Marketing masters that have empty LISTINGS_JSON.
-- Safe to re-run.

IF OBJECT_ID(N'dbo.SETUP_MARKETING_MASTER', N'U') IS NULL
BEGIN
    PRINT 'SETUP_MARKETING_MASTER missing — skip marketing seed.';
END
ELSE
BEGIN
    UPDATE dbo.SETUP_MARKETING_MASTER
    SET LISTINGS_JSON = N'[
      {"id":1,"title":"Logo Starter","description":"Primary logo + favicon","category":"Branding","basePrice":15000,"priceUnit":"package","deliveryDays":5,"isActive":true},
      {"id":2,"title":"Brand Kit","description":"Logo suite, colors, typography","category":"Branding","basePrice":45000,"priceUnit":"package","deliveryDays":10,"isActive":true},
      {"id":3,"title":"Full Identity","description":"Brand kit + social templates","category":"Branding","basePrice":85000,"priceUnit":"package","deliveryDays":14,"isActive":true}
    ]',
        IS_SEARCHABLE = 1,
        IS_ACTIVE = 1,
        STARTING_PRICE = CASE WHEN STARTING_PRICE IS NULL OR STARTING_PRICE <= 0 THEN 15000 ELSE STARTING_PRICE END
    WHERE IS_ACTIVE = 1
      AND (LISTINGS_JSON IS NULL OR LTRIM(RTRIM(LISTINGS_JSON)) = '' OR LISTINGS_JSON = N'[]');

    PRINT 'Marketing branding package seed applied where listings were empty.';
END
GO
