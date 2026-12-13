-- BANK_MASTER lookup for payout-details dropdown (empty — insert rows manually).
SET NOCOUNT ON;
GO

-- Rename legacy dbo.banks → dbo.BANK_MASTER if needed.
IF OBJECT_ID(N'dbo.banks', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.BANK_MASTER', N'U') IS NULL
BEGIN
    EXEC sp_rename N'dbo.banks', N'BANK_MASTER';
    PRINT 'Renamed dbo.banks → dbo.BANK_MASTER';
END
GO

-- Align column names to UPPER_SNAKE (COL_LENGTH is case-insensitive — use binary compare).
IF OBJECT_ID(N'dbo.BANK_MASTER', N'U') IS NOT NULL
BEGIN
    DECLARE @col sysname;

    SELECT @col = c.name FROM sys.columns c
    WHERE c.object_id = OBJECT_ID(N'dbo.BANK_MASTER') AND LOWER(c.name) = N'bank_id'
      AND c.name COLLATE Latin1_General_BIN <> N'BANK_ID';
    IF @col IS NOT NULL EXEC sp_rename N'dbo.BANK_MASTER.bank_id', N'BANK_ID', N'COLUMN';

    SET @col = NULL;
    SELECT @col = c.name FROM sys.columns c
    WHERE c.object_id = OBJECT_ID(N'dbo.BANK_MASTER') AND LOWER(c.name) = N'bank_name'
      AND c.name COLLATE Latin1_General_BIN <> N'BANK_NAME';
    IF @col IS NOT NULL EXEC sp_rename N'dbo.BANK_MASTER.bank_name', N'BANK_NAME', N'COLUMN';

    SET @col = NULL;
    SELECT @col = c.name FROM sys.columns c
    WHERE c.object_id = OBJECT_ID(N'dbo.BANK_MASTER') AND LOWER(c.name) = N'created_date'
      AND c.name COLLATE Latin1_General_BIN <> N'CREATED_DATE';
    IF @col IS NOT NULL EXEC sp_rename N'dbo.BANK_MASTER.created_date', N'CREATED_DATE', N'COLUMN';

    SET @col = NULL;
    SELECT @col = c.name FROM sys.columns c
    WHERE c.object_id = OBJECT_ID(N'dbo.BANK_MASTER') AND LOWER(c.name) = N'created_by'
      AND c.name COLLATE Latin1_General_BIN <> N'CREATED_BY';
    IF @col IS NOT NULL EXEC sp_rename N'dbo.BANK_MASTER.created_by', N'CREATED_BY', N'COLUMN';
END
GO

IF OBJECT_ID(N'dbo.BANK_MASTER', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BANK_MASTER](
        [BANK_ID] INT IDENTITY(1,1) NOT NULL,
        [BANK_NAME] VARCHAR(150) NOT NULL,
        [CREATED_DATE] DATETIME NOT NULL CONSTRAINT [DF_BANK_MASTER_CREATED_DATE] DEFAULT (GETDATE()),
        [CREATED_BY] VARCHAR(100) NOT NULL CONSTRAINT [DF_BANK_MASTER_CREATED_BY] DEFAULT ('System'),
        CONSTRAINT [PK_BANK_MASTER] PRIMARY KEY CLUSTERED ([BANK_ID] ASC),
        CONSTRAINT [UQ_BANK_MASTER_BANK_NAME] UNIQUE ([BANK_NAME])
    );
    PRINT 'Created dbo.BANK_MASTER';
END
ELSE
    PRINT 'dbo.BANK_MASTER already exists';
GO

-- No seed data — insert bank rows yourself, e.g.:
-- INSERT INTO dbo.BANK_MASTER (BANK_NAME) VALUES (N'Habib Bank Limited (HBL)');
GO
