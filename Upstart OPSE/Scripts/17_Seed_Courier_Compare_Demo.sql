-- Demo enrichment for courier compare (rates / coverage / ETA fields).
-- Safe to re-run: only fills empty / zero values on existing SETUP_COURIOR_MASTER rows.

IF OBJECT_ID(N'dbo.SETUP_COURIOR_MASTER', N'U') IS NULL
BEGIN
    PRINT 'SETUP_COURIOR_MASTER missing — skip courier seed.';
END
ELSE
BEGIN
    UPDATE dbo.SETUP_COURIOR_MASTER
    SET
        BASE_DELIVERY_FEE = CASE WHEN BASE_DELIVERY_FEE IS NULL OR BASE_DELIVERY_FEE <= 0 THEN 450 ELSE BASE_DELIVERY_FEE END,
        COVERAGE_CITIES = CASE WHEN COVERAGE_CITIES IS NULL OR LTRIM(RTRIM(COVERAGE_CITIES)) = '' THEN N'Karachi,Lahore,Islamabad,Rawalpindi' ELSE COVERAGE_CITIES END,
        COVERAGE_AREAS = CASE WHEN COVERAGE_AREAS IS NULL OR LTRIM(RTRIM(COVERAGE_AREAS)) = '' THEN N'Sindh,Punjab' ELSE COVERAGE_AREAS END,
        VEHICLE_TYPE = CASE WHEN VEHICLE_TYPE IS NULL OR LTRIM(RTRIM(VEHICLE_TYPE)) = '' THEN N'Van' ELSE VEHICLE_TYPE END,
        MAX_WEIGHT_KG = CASE WHEN MAX_WEIGHT_KG IS NULL OR MAX_WEIGHT_KG <= 0 THEN 50 ELSE MAX_WEIGHT_KG END,
        SAME_DAY_AVAILABLE = CASE WHEN SAME_DAY_AVAILABLE = 0 THEN 1 ELSE SAME_DAY_AVAILABLE END,
        IS_SEARCHABLE = 1,
        IS_ACTIVE = 1,
        LISTINGS_JSON = CASE
            WHEN LISTINGS_JSON IS NULL OR LTRIM(RTRIM(LISTINGS_JSON)) = '' OR LISTINGS_JSON = N'[]'
            THEN N'[{"id":1,"title":"Standard Parcel","description":"Intercity parcel","category":"Intercity","basePrice":450,"priceUnit":"shipment","deliveryDays":3,"isActive":true},{"id":2,"title":"Express","description":"Faster delivery","category":"Express","basePrice":850,"priceUnit":"shipment","deliveryDays":1,"isActive":true}]'
            ELSE LISTINGS_JSON
        END
    WHERE IS_ACTIVE = 1;

    -- Slight variety for demos when multiple couriers exist
    ;WITH numbered AS (
        SELECT USER_ID,
               ROW_NUMBER() OVER (ORDER BY USER_ID) AS rn
        FROM dbo.SETUP_COURIOR_MASTER
        WHERE IS_ACTIVE = 1
    )
    UPDATE c
    SET
        BASE_DELIVERY_FEE = CASE n.rn % 3
            WHEN 1 THEN 350
            WHEN 2 THEN 550
            ELSE 750
        END,
        SAME_DAY_AVAILABLE = CASE WHEN n.rn % 2 = 1 THEN 1 ELSE 0 END,
        VEHICLE_TYPE = CASE n.rn % 3
            WHEN 1 THEN N'Bike'
            WHEN 2 THEN N'Van'
            ELSE N'Truck'
        END,
        MAX_WEIGHT_KG = CASE n.rn % 3
            WHEN 1 THEN 15
            WHEN 2 THEN 50
            ELSE 200
        END
    FROM dbo.SETUP_COURIOR_MASTER c
    INNER JOIN numbered n ON n.USER_ID = c.USER_ID;

    PRINT 'Courier compare demo fields updated.';
END
GO
