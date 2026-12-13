-- Align low-stock default threshold with InventoryDefaults.LowStockThreshold (10).
-- Safe to re-run.

IF EXISTS (
    SELECT 1 FROM sys.default_constraints
    WHERE name = N'DF_VENDOR_PRODUCTS_THRESHOLD'
)
BEGIN
    ALTER TABLE dbo.VENDOR_PRODUCTS DROP CONSTRAINT DF_VENDOR_PRODUCTS_THRESHOLD;
END
GO

ALTER TABLE dbo.VENDOR_PRODUCTS
    ADD CONSTRAINT DF_VENDOR_PRODUCTS_THRESHOLD DEFAULT (10) FOR STOCK_THRESHOLD;
GO

-- Products still on the legacy default of 5 move to the fixed FYP threshold of 10.
UPDATE dbo.VENDOR_PRODUCTS
SET STOCK_THRESHOLD = 10
WHERE STOCK_THRESHOLD = 5;
GO
