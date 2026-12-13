-- Seed 15 perfume-oil marketplace listings for vendor muhammad.fahad.
-- Images (Vite public): /images/products/muhammad-fahad/
-- Safe to re-run: skips SKUs that already exist for the vendor.
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

DECLARE @VendorId nvarchar(450);

-- Prefer exact username match on personal master / linked identity
SELECT TOP (1) @VendorId = u.Id
FROM SETUP_USERS_PERSONAL_MASTER u
WHERE
    LOWER(LTRIM(RTRIM(ISNULL(u.UserName, N'')))) IN (N'muhammad.fahad', N'muhammadfahad')
 OR LOWER(LTRIM(RTRIM(ISNULL(u.Email, N'')))) LIKE N'%muhammad.fahad%'
 OR LOWER(LTRIM(RTRIM(ISNULL(u.Email, N'')))) LIKE N'%muhammadfahad%'
 OR LOWER(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N''))) LIKE N'%muhammad%fahad%';

IF @VendorId IS NULL
BEGIN
    RAISERROR(N'Could not find user/vendor muhammad.fahad. Create the Vendor account first, then re-run.', 16, 1);
    RETURN;
END

PRINT CONCAT(N'Seeding perfume oils for muhammad.fahad Id: ', @VendorId);

-- Optional cleanup if an earlier Bilal Pasha seed was run by mistake with BP-ATTAR SKUs
DELETE img
FROM INVENTORY_IMAGES img
INNER JOIN VENDOR_PRODUCTS p ON p.ID = img.PRODUCT_ID
WHERE p.VENDOR_ID = @VendorId
  AND p.SKU LIKE N'BP-ATTAR-%';

DELETE FROM VENDOR_PRODUCTS
WHERE VENDOR_ID = @VendorId
  AND SKU LIKE N'BP-ATTAR-%';

DECLARE @Products TABLE (
    Sku nvarchar(50) NOT NULL,
    Name nvarchar(200) NOT NULL,
    Slug nvarchar(220) NOT NULL,
    ShortDescription nvarchar(500) NULL,
    Description nvarchar(4000) NULL,
    Price decimal(12,2) NOT NULL,
    WholesalePrice decimal(12,2) NULL,
    Qty int NOT NULL,
    Tags nvarchar(500) NULL,
    Img1 nvarchar(500) NOT NULL,
    Img2 nvarchar(500) NOT NULL
);

INSERT INTO @Products (Sku, Name, Slug, ShortDescription, Description, Price, WholesalePrice, Qty, Tags, Img1, Img2)
VALUES
(N'MF-ATTAR-001', N'Oud Royale Perfume Oil', N'oud-royale',
 N'Rich aged oud attar with warm amber depth — 12ml roller.',
 N'Hand-blended perfume oil featuring aged oud wood, soft amber, and a dry woody base. Long-lasting alcohol-free attar by Muhammad Fahad. Ideal for evening wear. Net 12ml roller bottle.',
 4500, 3200, 40, N'oud,attar,perfume oil,unisex',
 N'/images/products/muhammad-fahad/bp-oud-royale-1.jpg', N'/images/products/muhammad-fahad/bp-oud-royale-2.jpg'),
(N'MF-ATTAR-002', N'Rose Damascus Perfume Oil', N'rose-damascus',
 N'Soft Damascena rose attar with a clean floral trail — 12ml.',
 N'Delicate Damask rose perfume oil with light musk undertones. Alcohol-free roller attar crafted for daily wear. 12ml glass bottle by Muhammad Fahad Attars.',
 3800, 2700, 55, N'rose,floral,attar,perfume oil',
 N'/images/products/muhammad-fahad/bp-rose-damascus-1.jpg', N'/images/products/muhammad-fahad/bp-rose-damascus-2.jpg'),
(N'MF-ATTAR-003', N'Musk Al Tahara Perfume Oil', N'musk-al-tahara',
 N'Clean white musk attar — soft, pure, everyday — 12ml.',
 N'Classic Musk Al Tahara style perfume oil: clean, powdery white musk with a soft skin scent finish. Alcohol-free. 12ml roller by Muhammad Fahad.',
 2200, 1500, 80, N'musk,tahara,clean,attar',
 N'/images/products/muhammad-fahad/bp-musk-tahara-1.jpg', N'/images/products/muhammad-fahad/bp-musk-tahara-2.jpg'),
(N'MF-ATTAR-004', N'Amber Sahara Perfume Oil', N'amber-sahara',
 N'Warm golden amber with soft vanilla sweetness — 12ml.',
 N'Golden amber perfume oil with resinous warmth and a hint of vanilla. Long-lasting alcohol-free attar for cooler evenings. 12ml by Muhammad Fahad Attars.',
 3200, 2300, 45, N'amber,warm,vanilla,attar',
 N'/images/products/muhammad-fahad/bp-amber-sahara-1.jpg', N'/images/products/muhammad-fahad/bp-amber-sahara-2.jpg'),
(N'MF-ATTAR-005', N'Jasmine Night Perfume Oil', N'jasmine-night',
 N'Night-blooming jasmine attar, lush and romantic — 12ml.',
 N'Lush jasmine sambac perfume oil with a soft green floral opening. Alcohol-free roller bottle. Romantic night fragrance by Muhammad Fahad.',
 3600, 2500, 42, N'jasmine,floral,night,attar',
 N'/images/products/muhammad-fahad/bp-jasmine-night-1.jpg', N'/images/products/muhammad-fahad/bp-jasmine-night-2.jpg'),
(N'MF-ATTAR-006', N'Sandalwood Mysore Perfume Oil', N'sandalwood-mysore',
 N'Creamy Mysore-style sandalwood attar — calm & woody — 12ml.',
 N'Smooth creamy sandalwood perfume oil with soft milky wood notes. Meditative alcohol-free attar. 12ml roller by Muhammad Fahad Attars.',
 4200, 3000, 35, N'sandalwood,woody,attar,unisex',
 N'/images/products/muhammad-fahad/bp-sandalwood-1.jpg', N'/images/products/muhammad-fahad/bp-sandalwood-2.jpg'),
(N'MF-ATTAR-007', N'White Oud Perfume Oil', N'white-oud',
 N'Clean modern oud with soft florals — lighter oud wear — 12ml.',
 N'A lighter white-oud interpretation: clean woods, soft florals, and subtle musk. Alcohol-free perfume oil for office and day wear. 12ml by Muhammad Fahad.',
 4100, 2900, 38, N'white oud,oud,modern,attar',
 N'/images/products/muhammad-fahad/bp-white-oud-1.jpg', N'/images/products/muhammad-fahad/bp-white-oud-2.jpg'),
(N'MF-ATTAR-008', N'Saffron Elixir Perfume Oil', N'saffron-elixir',
 N'Precious saffron spice with honeyed warmth — 12ml.',
 N'Saffron-forward perfume oil with honeyed spice and soft leather-wood dry down. Luxurious alcohol-free attar. 12ml roller by Muhammad Fahad Attars.',
 5200, 3800, 28, N'saffron,spice,luxury,attar',
 N'/images/products/muhammad-fahad/bp-saffron-1.jpg', N'/images/products/muhammad-fahad/bp-saffron-2.jpg'),
(N'MF-ATTAR-009', N'Black Musk Perfume Oil', N'black-musk',
 N'Dark sensual musk with soft incense trail — 12ml.',
 N'Deep black musk perfume oil with incense and soft oriental woods. Bold alcohol-free attar for night. 12ml by Muhammad Fahad.',
 2900, 2000, 50, N'black musk,dark,oriental,attar',
 N'/images/products/muhammad-fahad/bp-black-musk-1.jpg', N'/images/products/muhammad-fahad/bp-black-musk-2.jpg'),
(N'MF-ATTAR-010', N'Citrus Neroli Perfume Oil', N'citrus-neroli',
 N'Bright neroli & bergamot — fresh daytime attar — 12ml.',
 N'Fresh citrus-neroli perfume oil with bergamot sparkle and a clean soft base. Alcohol-free roller for daytime freshness. 12ml by Muhammad Fahad Attars.',
 2600, 1800, 60, N'citrus,neroli,fresh,attar',
 N'/images/products/muhammad-fahad/bp-citrus-neroli-1.jpg', N'/images/products/muhammad-fahad/bp-citrus-neroli-2.jpg'),
(N'MF-ATTAR-011', N'Vanilla Orchid Perfume Oil', N'vanilla-orchid',
 N'Creamy vanilla orchid — sweet soft gourmand — 12ml.',
 N'Creamy vanilla and soft orchid perfume oil with a comforting gourmand trail. Alcohol-free. 12ml roller bottle by Muhammad Fahad.',
 3100, 2200, 48, N'vanilla,orchid,gourmand,attar',
 N'/images/products/muhammad-fahad/bp-vanilla-orchid-1.jpg', N'/images/products/muhammad-fahad/bp-vanilla-orchid-2.jpg'),
(N'MF-ATTAR-012', N'Frankincense Gold Perfume Oil', N'frankincense-gold',
 N'Sacred frankincense resin with golden woods — 12ml.',
 N'Resinous frankincense perfume oil with golden woods and soft incense smoke. Spiritual alcohol-free attar. 12ml by Muhammad Fahad Attars.',
 3900, 2800, 33, N'frankincense,incense,resin,attar',
 N'/images/products/muhammad-fahad/bp-frankincense-1.jpg', N'/images/products/muhammad-fahad/bp-frankincense-2.jpg'),
(N'MF-ATTAR-013', N'Patchouli Earth Perfume Oil', N'patchouli-earth',
 N'Earthy patchouli with soft cocoa woods — 12ml.',
 N'Grounded patchouli perfume oil with earthy depth and a soft cocoa-wood finish. Alcohol-free roller. 12ml by Muhammad Fahad.',
 2800, 1950, 44, N'patchouli,earthy,woody,attar',
 N'/images/products/muhammad-fahad/bp-patchouli-1.jpg', N'/images/products/muhammad-fahad/bp-patchouli-2.jpg'),
(N'MF-ATTAR-014', N'Lavender Haze Perfume Oil', N'lavender-haze',
 N'Calming lavender with soft herbal musk — 12ml.',
 N'Soothing lavender perfume oil with herbal freshness and a clean musk base. Alcohol-free attar for calm evenings. 12ml by Muhammad Fahad Attars.',
 2400, 1650, 70, N'lavender,herbal,calm,attar',
 N'/images/products/muhammad-fahad/bp-lavender-1.jpg', N'/images/products/muhammad-fahad/bp-lavender-2.jpg'),
(N'MF-ATTAR-015', N'Bakhoor Blend Perfume Oil', N'bakhoor-blend',
 N'Inspired by bakhoor incense — smoky sweet woods — 12ml.',
 N'Bakhoor-inspired perfume oil with smoky woods, soft florals, and sweet resin. Alcohol-free Middle Eastern style attar. 12ml roller by Muhammad Fahad.',
 3400, 2400, 36, N'bakhoor,incense,oriental,attar',
 N'/images/products/muhammad-fahad/bp-bakhoor-1.jpg', N'/images/products/muhammad-fahad/bp-bakhoor-2.jpg');

DECLARE @Sku nvarchar(50), @Name nvarchar(200), @Slug nvarchar(220),
        @Short nvarchar(500), @Desc nvarchar(4000), @Price decimal(12,2),
        @Wholesale decimal(12,2), @Qty int, @Tags nvarchar(500),
        @Img1 nvarchar(500), @Img2 nvarchar(500), @ProductId int;

DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT Sku, Name, Slug, ShortDescription, Description, Price, WholesalePrice, Qty, Tags, Img1, Img2
    FROM @Products;

OPEN c;
FETCH NEXT FROM c INTO @Sku, @Name, @Slug, @Short, @Desc, @Price, @Wholesale, @Qty, @Tags, @Img1, @Img2;

WHILE @@FETCH_STATUS = 0
BEGIN
    IF EXISTS (SELECT 1 FROM VENDOR_PRODUCTS WHERE VENDOR_ID = @VendorId AND SKU = @Sku)
    BEGIN
        PRINT CONCAT(N'Skip existing SKU ', @Sku);
    END
    ELSE
    BEGIN
        INSERT INTO VENDOR_PRODUCTS (
            VENDOR_ID, NAME, SLUG, SKU,
            SHORT_DESCRIPTION, DESCRIPTION, TAGS, SEARCH_KEYWORDS,
            PRICE, WHOLESALE_PRICE, CURRENCY,
            QUANTITY, INITIAL_QUANTITY, RESERVED_QUANTITY, STOCK_THRESHOLD,
            MANAGE_STOCK, STATUS, APPROVAL_STATUS,
            UNIT_OF_MEASURE, IS_ACTIVE, PRODUCT_TYPE,
            SHIPPING_REQUIRED, CREATED_AT, UPDATED_AT, PUBLISHED_AT
        )
        VALUES (
            @VendorId, @Name, @Slug, @Sku,
            @Short, @Desc, @Tags, @Tags,
            @Price, @Wholesale, N'PKR',
            @Qty, @Qty, 0, 10,
            1, N'Published', N'Approved',
            N'bottle', 1, N'Simple',
            1, SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME()
        );

        SET @ProductId = SCOPE_IDENTITY();

        INSERT INTO INVENTORY_IMAGES (PRODUCT_ID, IMAGE_URL, SORT_ORDER, IS_FEATURED, CREATED_AT)
        VALUES
            (@ProductId, @Img1, 0, 1, SYSUTCDATETIME()),
            (@ProductId, @Img2, 1, 0, SYSUTCDATETIME());

        PRINT CONCAT(N'Inserted ', @Sku, N' as product #', @ProductId);
    END

    FETCH NEXT FROM c INTO @Sku, @Name, @Slug, @Short, @Desc, @Price, @Wholesale, @Qty, @Tags, @Img1, @Img2;
END

CLOSE c;
DEALLOCATE c;

PRINT N'Done seeding muhammad.fahad perfume oils.';
GO
