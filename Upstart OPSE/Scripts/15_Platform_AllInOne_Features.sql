-- Messaging system: pinned messages (support welcome) + support/inbox safety columns.
-- Idempotent. Target: UPSTART
-- Filtered indexes require QUOTED_IDENTIFIER ON (sqlcmd defaults can leave it OFF).
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE [UPSTART];
GO

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ========== A) PLATFORM_MESSAGES.IS_PINNED ========== */
IF COL_LENGTH(N'dbo.PLATFORM_MESSAGES', N'IS_PINNED') IS NULL
BEGIN
    ALTER TABLE [dbo].[PLATFORM_MESSAGES]
        ADD [IS_PINNED] [bit] NOT NULL
            CONSTRAINT [DF_PLATFORM_MESSAGES_IS_PINNED] DEFAULT ((0));
    PRINT 'Added PLATFORM_MESSAGES.IS_PINNED';
END
GO

/* ========== B) Columns the messaging service relies on (no-ops if 08 already ran) ========== */
IF COL_LENGTH(N'dbo.PLATFORM_CONVERSATIONS', N'IS_SUPPORT_THREAD') IS NULL
    ALTER TABLE [dbo].[PLATFORM_CONVERSATIONS]
        ADD [IS_SUPPORT_THREAD] [bit] NOT NULL
            CONSTRAINT [DF_PLATFORM_CONVERSATIONS_SUPPORT] DEFAULT ((0));
GO

IF COL_LENGTH(N'dbo.PLATFORM_CONVERSATIONS', N'IS_PINNED') IS NULL
    ALTER TABLE [dbo].[PLATFORM_CONVERSATIONS]
        ADD [IS_PINNED] [bit] NOT NULL
            CONSTRAINT [DF_PLATFORM_CONVERSATIONS_PINNED] DEFAULT ((0));
GO

IF COL_LENGTH(N'dbo.PLATFORM_CONVERSATIONS', N'TITLE') IS NULL
    ALTER TABLE [dbo].[PLATFORM_CONVERSATIONS] ADD [TITLE] [nvarchar](200) NULL;
GO

IF COL_LENGTH(N'dbo.PLATFORM_MESSAGES', N'ESCALATION_SENT_AT') IS NULL
    ALTER TABLE [dbo].[PLATFORM_MESSAGES] ADD [ESCALATION_SENT_AT] [datetime2](7) NULL;
GO

IF COL_LENGTH(N'dbo.PLATFORM_MESSAGES', N'READ_AT') IS NULL
    ALTER TABLE [dbo].[PLATFORM_MESSAGES] ADD [READ_AT] [datetime2](7) NULL;
GO

/* ========== C) Helpful index for cold-message counting / welcome lookup ========== */
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PLATFORM_MESSAGES_CONVERSATION_SENDER'
      AND object_id = OBJECT_ID(N'dbo.PLATFORM_MESSAGES'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PLATFORM_MESSAGES_CONVERSATION_SENDER]
        ON [dbo].[PLATFORM_MESSAGES] ([CONVERSATION_ID], [SENDER_ID]);
    PRINT 'Created IX_PLATFORM_MESSAGES_CONVERSATION_SENDER';
END
GO

/* ========== D) Backfill: flag existing welcome messages as pinned (if any were inserted earlier) ========== */
UPDATE m
SET m.[IS_PINNED] = 1
FROM [dbo].[PLATFORM_MESSAGES] m
WHERE m.[IS_PINNED] = 0
  AND m.[CONTENT] = N'Welcome to Upstart! Please contact us whenever you need support. We''re always here to help you.';
GO

/* Note: the permanent 'upstart.support' Identity user + SETUP_PLATFORM_MASTER (Admin) row
   are created automatically by MessagingService.EnsureSupportUserAsync on first use. */
/* ========== E) Mentor bookings: payment hold + one active booking per mentor per slot ==========
   Slots are six 45-minute sessions/day from 10:00 PKT (UTC+5); ScheduledAt is stored as UTC:
     10:00-10:45 PKT = 05:00 UTC   10:45-11:30 PKT = 05:45 UTC   11:30-12:15 PKT = 06:30 UTC
     12:15-13:00 PKT = 07:15 UTC   13:00-13:45 PKT = 08:00 UTC   13:45-14:30 PKT = 08:45 UTC
   Cancelled / Rejected / Expired bookings release the slot (excluded from the unique index). */
IF OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'ReservationExpiresAt') IS NULL
    BEGIN
        ALTER TABLE [dbo].[PLATFORM_MENTOR_BOOKINGS] ADD [ReservationExpiresAt] [datetime2](7) NULL;
        PRINT 'Added PLATFORM_MENTOR_BOOKINGS.ReservationExpiresAt';
    END
END
GO

IF OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'U') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'UX_PLATFORM_MENTOR_BOOKINGS_ActiveSlot'
          AND object_id = OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS'))
BEGIN
    -- Pre-existing double bookings would make the index creation fail: keep the oldest, cancel the rest.
    ;WITH ranked AS (
        SELECT [Id], [Status],
               ROW_NUMBER() OVER (PARTITION BY [MentorUserId], [ScheduledAt] ORDER BY [Id]) AS rn
        FROM [dbo].[PLATFORM_MENTOR_BOOKINGS]
        WHERE [Status] <> N'Cancelled' AND [Status] <> N'Rejected' AND [Status] <> N'Expired'
    )
    UPDATE ranked SET [Status] = N'Cancelled' WHERE rn > 1;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_PLATFORM_MENTOR_BOOKINGS_ActiveSlot]
        ON [dbo].[PLATFORM_MENTOR_BOOKINGS] ([MentorUserId], [ScheduledAt])
        WHERE [Status] <> N'Cancelled' AND [Status] <> N'Rejected' AND [Status] <> N'Expired';
    PRINT 'Created UX_PLATFORM_MENTOR_BOOKINGS_ActiveSlot';
END
GO

/* =====================================================================================
   F) E-COMMERCE PRODUCT ENHANCEMENTS (idempotent)
   - Best Seller flag on marketplace products (table: VENDOR_PRODUCTS, entity MarketplaceItem)
   - Standard unit-of-measure normalisation
   - Stock reservation expiry tracking on orders (ORDER_MASTER)
   - Unit-of-measure snapshot on order line items
   ===================================================================================== */

/* ---------- F1) VENDOR_PRODUCTS.IS_BEST_SELLER ---------- */
IF COL_LENGTH(N'dbo.VENDOR_PRODUCTS', N'IS_BEST_SELLER') IS NULL
BEGIN
    ALTER TABLE [dbo].[VENDOR_PRODUCTS]
        ADD [IS_BEST_SELLER] [bit] NOT NULL
            CONSTRAINT [DF_VENDOR_PRODUCTS_IS_BEST_SELLER] DEFAULT ((0));
    PRINT 'Added VENDOR_PRODUCTS.IS_BEST_SELLER';
END
GO

/* ---------- F2) Catalog ordering index: best sellers first, newest within ---------- */
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_VENDOR_PRODUCTS_BEST_SELLER_CREATED'
      AND object_id = OBJECT_ID(N'dbo.VENDOR_PRODUCTS'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_VENDOR_PRODUCTS_BEST_SELLER_CREATED]
        ON [dbo].[VENDOR_PRODUCTS] ([IS_BEST_SELLER] DESC, [CREATED_AT] DESC)
        INCLUDE ([STATUS], [IS_ACTIVE], [CATEGORY_ID]);
    PRINT 'Created IX_VENDOR_PRODUCTS_BEST_SELLER_CREATED';
END
GO

/* ---------- F3) Normalise legacy free-text units to the standard list ----------
   Standard units: Piece, Pack, Set, Pair, Box, Dozen, Bottle, ml, L, kg, g, lb, Packet,
                   Jar, Can, Unit, Meter, cm, Roll, Bundle
   The API rejects anything outside this list (aliases like 'pcs' are still accepted and mapped). */
UPDATE p
SET    p.[UNIT_OF_MEASURE] = m.[STANDARD_UNIT]
FROM   [dbo].[VENDOR_PRODUCTS] p
JOIN (VALUES
        (N'pc', N'Piece'), (N'pcs', N'Piece'), (N'piece', N'Piece'), (N'pieces', N'Piece'), (N'piece(s)', N'Piece'),
        (N'pack', N'Pack'), (N'packs', N'Pack'),
        (N'set', N'Set'), (N'sets', N'Set'),
        (N'pair', N'Pair'), (N'pairs', N'Pair'),
        (N'box', N'Box'), (N'boxes', N'Box'),
        (N'dozen', N'Dozen'), (N'dozens', N'Dozen'),
        (N'bottle', N'Bottle'), (N'bottles', N'Bottle'),
        (N'ml', N'ml'),
        (N'l', N'L'), (N'liter', N'L'), (N'litre', N'L'), (N'liters', N'L'), (N'litres', N'L'),
        (N'kg', N'kg'), (N'kgs', N'kg'), (N'kilogram', N'kg'), (N'kilograms', N'kg'),
        (N'g', N'g'), (N'gm', N'g'), (N'gram', N'g'), (N'grams', N'g'),
        (N'lb', N'lb'), (N'lbs', N'lb'), (N'pound', N'lb'), (N'pounds', N'lb'),
        (N'packet', N'Packet'), (N'packets', N'Packet'), (N'pkt', N'Packet'),
        (N'jar', N'Jar'), (N'jars', N'Jar'),
        (N'can', N'Can'), (N'cans', N'Can'),
        (N'unit', N'Unit'), (N'units', N'Unit'),
        (N'meter', N'Meter'), (N'meters', N'Meter'), (N'metre', N'Meter'), (N'metres', N'Meter'), (N'm', N'Meter'),
        (N'cm', N'cm'),
        (N'roll', N'Roll'), (N'rolls', N'Roll'),
        (N'bundle', N'Bundle'), (N'bundles', N'Bundle')
     ) AS m([ALIAS], [STANDARD_UNIT])
       ON LOWER(LTRIM(RTRIM(p.[UNIT_OF_MEASURE]))) = m.[ALIAS] COLLATE DATABASE_DEFAULT
WHERE  p.[UNIT_OF_MEASURE] IS NOT NULL
  AND  p.[UNIT_OF_MEASURE] COLLATE Latin1_General_BIN2 <> m.[STANDARD_UNIT] COLLATE Latin1_General_BIN2;
PRINT CONCAT('Normalised units on ', @@ROWCOUNT, ' product(s).');
GO

/* Informational: products still carrying a non-standard unit (vendor must pick one when next editing). */
SELECT [ID], [NAME], [UNIT_OF_MEASURE]
FROM   [dbo].[VENDOR_PRODUCTS]
WHERE  [UNIT_OF_MEASURE] IS NOT NULL
  AND  [UNIT_OF_MEASURE] COLLATE Latin1_General_BIN2 NOT IN (
        N'Piece', N'Pack', N'Set', N'Pair', N'Box', N'Dozen', N'Bottle', N'ml', N'L', N'kg',
        N'g', N'lb', N'Packet', N'Jar', N'Can', N'Unit', N'Meter', N'cm', N'Roll', N'Bundle');
GO

/* ---------- F4) ORDER_MASTER: stock reservation expiry + state ---------- */
IF COL_LENGTH(N'dbo.ORDER_MASTER', N'RESERVATION_EXPIRES_AT') IS NULL
BEGIN
    ALTER TABLE [dbo].[ORDER_MASTER] ADD [RESERVATION_EXPIRES_AT] [datetime2](7) NULL;
    PRINT 'Added ORDER_MASTER.RESERVATION_EXPIRES_AT';
END
GO

IF COL_LENGTH(N'dbo.ORDER_MASTER', N'RESERVATION_STATE') IS NULL
BEGIN
    ALTER TABLE [dbo].[ORDER_MASTER] ADD [RESERVATION_STATE] [nvarchar](20) NULL;
    PRINT 'Added ORDER_MASTER.RESERVATION_STATE';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_ORDER_MASTER_RESERVATION_STATE'
      AND parent_object_id = OBJECT_ID(N'dbo.ORDER_MASTER'))
BEGIN
    ALTER TABLE [dbo].[ORDER_MASTER] WITH CHECK
        ADD CONSTRAINT [CK_ORDER_MASTER_RESERVATION_STATE]
        CHECK ([RESERVATION_STATE] IS NULL OR [RESERVATION_STATE] IN (N'Reserved', N'Committed', N'Released'));
END
GO

/* Worker scan index: only rows that still hold stock and have a deadline. */
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_ORDER_MASTER_RESERVATION_EXPIRY'
      AND object_id = OBJECT_ID(N'dbo.ORDER_MASTER'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_ORDER_MASTER_RESERVATION_EXPIRY]
        ON [dbo].[ORDER_MASTER] ([RESERVATION_EXPIRES_AT])
        INCLUDE ([RESERVATION_STATE], [PAYMENT_STATUS])
        WHERE [RESERVATION_STATE] = N'Reserved' AND [RESERVATION_EXPIRES_AT] IS NOT NULL;
    PRINT 'Created IX_ORDER_MASTER_RESERVATION_EXPIRY';
END
GO

/* ---------- F5) ORDER_LINE_ITEMS.UNIT_OF_MEASURE (snapshot at purchase) ---------- */
IF COL_LENGTH(N'dbo.ORDER_LINE_ITEMS', N'UNIT_OF_MEASURE') IS NULL
BEGIN
    ALTER TABLE [dbo].[ORDER_LINE_ITEMS] ADD [UNIT_OF_MEASURE] [nvarchar](30) NULL;
    PRINT 'Added ORDER_LINE_ITEMS.UNIT_OF_MEASURE';
END
GO

/* Backfill the unit snapshot from the product (or the order's PRICE_UNIT) for existing lines. */
UPDATE li
SET    li.[UNIT_OF_MEASURE] = COALESCE(NULLIF(p.[UNIT_OF_MEASURE], N''), NULLIF(o.[PRICE_UNIT], N'unit'))
FROM   [dbo].[ORDER_LINE_ITEMS] li
JOIN   [dbo].[ORDER_MASTER] o ON o.[ORDER_ID] = li.[ORDER_ID]
LEFT JOIN [dbo].[VENDOR_PRODUCTS] p ON p.[ID] = li.[PRODUCT_ID]
WHERE  li.[UNIT_OF_MEASURE] IS NULL
  AND  li.[PRODUCT_ID] IS NOT NULL;
GO

/* ---------- F6) Backfill RESERVATION_STATE for product orders created before this change ----------
   - Open, unpaid orders that were holding stock -> Reserved (fresh 24h grace period before the worker
     may expire them; orders whose proof awaits review get no deadline).
   - Paid orders -> Committed. Cancelled / rejected / expired -> Released. */
UPDATE o
SET    o.[RESERVATION_STATE] =
           CASE
               WHEN o.[PAYMENT_STATUS] = N'Paid' OR o.[STATUS] = N'Paid'                    THEN N'Committed'
               WHEN ISNULL(o.[IsCancelled], 0) = 1 OR o.[STATUS] IN (N'Cancelled', N'Expired')
                    OR o.[PAYMENT_STATUS] = N'Rejected'                                      THEN N'Released'
               ELSE N'Reserved'
           END,
       o.[RESERVATION_EXPIRES_AT] =
           CASE
               WHEN o.[PAYMENT_STATUS] = N'Paid' OR o.[STATUS] = N'Paid'                    THEN NULL
               WHEN ISNULL(o.[IsCancelled], 0) = 1 OR o.[STATUS] IN (N'Cancelled', N'Expired')
                    OR o.[PAYMENT_STATUS] = N'Rejected'                                      THEN NULL
               WHEN o.[PAYMENT_STATUS] = N'PendingVerification'                              THEN NULL
               ELSE DATEADD(HOUR, 24, SYSUTCDATETIME())
           END
FROM   [dbo].[ORDER_MASTER] o
WHERE  o.[RESERVATION_STATE] IS NULL
  AND  EXISTS (SELECT 1 FROM [dbo].[ORDER_LINE_ITEMS] li
               WHERE li.[ORDER_ID] = o.[ORDER_ID] AND li.[PRODUCT_ID] IS NOT NULL);
PRINT CONCAT('Backfilled reservation state on ', @@ROWCOUNT, ' order(s).');
GO

/* App setting Marketplace:ReservationHours (default 24) sets the reservation window;
   ReservationExpiryWorker scans every 5 minutes. */

/* =====================================================================================
   G) MENTOR BOOKING <-> IBFT PAYMENT INTEGRATION (idempotent)
   Flow: POST /api/bookings/mentor creates, in one transaction,
         - PLATFORM_MENTOR_BOOKINGS row   Status = Pending, ReservationExpiresAt = now + Marketplace:ReservationHours
         - ORDER_MASTER row               ORDER_TYPE = 'Mentoring', MENTOR_BOOKING_ID = booking Id,
                                          PAYMENT_METHOD = 'IBFT', STATUS = 'Pending', PAYMENT_STATUS = 'Pending',
                                          RESERVATION_STATE = 'Reserved', RESERVATION_EXPIRES_AT = booking hold deadline
         Proof upload  -> booking keeps the slot, ReservationExpiresAt = NULL (waits for the mentor/admin decision)
         Approve       -> booking Status = Confirmed, ReservationExpiresAt = NULL, order RESERVATION_STATE = Committed
         Reject        -> booking Status = Rejected  (slot freed), order RESERVATION_STATE = Released
         Cancel order  -> booking Status = Cancelled (slot freed)
         Hold expiry   -> booking Status = Expired   (slot freed), order STATUS = 'Expired'
   Price: mentor's published ServiceOffering (cheapest tier / base price) -> SETUP_MENTOR_MASTER.HOURLY_RATE x 45/60
          -> app setting Bookings:DefaultSessionPrice (default 1500 PKR; 0 = free session, confirmed immediately).
   ===================================================================================== */

/* G1) Sweep index for BookingService.ReleaseExpiredReservationsAsync (only lapsing Pending holds). */
IF OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'ReservationExpiresAt') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_PLATFORM_MENTOR_BOOKINGS_ReservationExpiry'
          AND object_id = OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_PLATFORM_MENTOR_BOOKINGS_ReservationExpiry]
        ON [dbo].[PLATFORM_MENTOR_BOOKINGS] ([ReservationExpiresAt])
        INCLUDE ([MentorUserId], [ScheduledAt])
        WHERE [Status] = N'Pending' AND [ReservationExpiresAt] IS NOT NULL;
    PRINT 'Created IX_PLATFORM_MENTOR_BOOKINGS_ReservationExpiry';
END
GO

/* G2) Order lookup by booking (checkout page, approve/reject/expire sync). */
IF COL_LENGTH(N'dbo.ORDER_MASTER', N'MENTOR_BOOKING_ID') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_ORDER_MASTER_MENTOR_BOOKING_ID'
          AND object_id = OBJECT_ID(N'dbo.ORDER_MASTER'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_ORDER_MASTER_MENTOR_BOOKING_ID]
        ON [dbo].[ORDER_MASTER] ([MENTOR_BOOKING_ID])
        INCLUDE ([PAYMENT_STATUS], [STATUS])
        WHERE [MENTOR_BOOKING_ID] IS NOT NULL;
    PRINT 'Created IX_ORDER_MASTER_MENTOR_BOOKING_ID';
END
GO

/* G3) FK ORDER_MASTER.MENTOR_BOOKING_ID -> PLATFORM_MENTOR_BOOKINGS.Id (skipped if orphaned rows exist). */
IF OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.ORDER_MASTER', N'MENTOR_BOOKING_ID') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE name = N'FK_ORDER_MASTER_MENTOR_BOOKING'
          AND parent_object_id = OBJECT_ID(N'dbo.ORDER_MASTER'))
BEGIN
    IF EXISTS (
        SELECT 1 FROM [dbo].[ORDER_MASTER] o
        WHERE o.[MENTOR_BOOKING_ID] IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM [dbo].[PLATFORM_MENTOR_BOOKINGS] b WHERE b.[Id] = o.[MENTOR_BOOKING_ID]))
    BEGIN
        PRINT 'Skipped FK_ORDER_MASTER_MENTOR_BOOKING: ORDER_MASTER has MENTOR_BOOKING_ID values with no matching booking.';
    END
    ELSE
    BEGIN
        ALTER TABLE [dbo].[ORDER_MASTER] WITH CHECK
            ADD CONSTRAINT [FK_ORDER_MASTER_MENTOR_BOOKING]
            FOREIGN KEY ([MENTOR_BOOKING_ID]) REFERENCES [dbo].[PLATFORM_MENTOR_BOOKINGS] ([Id]);
        PRINT 'Created FK_ORDER_MASTER_MENTOR_BOOKING';
    END
END
GO

/* G4) Backfill: mentoring orders created before this change (if any) hold the slot like product orders do. */
UPDATE o
SET    o.[ORDER_TYPE] = N'Mentoring'
FROM   [dbo].[ORDER_MASTER] o
WHERE  o.[MENTOR_BOOKING_ID] IS NOT NULL
  AND  o.[ORDER_TYPE] <> N'Mentoring';
GO

/* G5) Informational: legacy Pending bookings with no payment order and no hold deadline. They keep their slot
   until the mentor/admin cancels them (set Status = N'Cancelled'), or give them a deadline, e.g.:
     UPDATE b SET ReservationExpiresAt = DATEADD(HOUR, 24, SYSUTCDATETIME()) ... (they have no order to pay for). */
IF OBJECT_ID(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'U') IS NOT NULL
BEGIN
    SELECT b.[Id], b.[MentorUserId], b.[EntrepreneurUserId], b.[ScheduledAt], b.[Status]
    FROM   [dbo].[PLATFORM_MENTOR_BOOKINGS] b
    WHERE  b.[Status] = N'Pending'
      AND  b.[ReservationExpiresAt] IS NULL
      AND  NOT EXISTS (SELECT 1 FROM [dbo].[ORDER_MASTER] o WHERE o.[MENTOR_BOOKING_ID] = b.[Id]);
END
GO

/* App settings: Marketplace:ReservationHours (slot hold window, default 24h) and
   Bookings:DefaultSessionPrice (PKR, used when the mentor has no offering / hourly rate; default 1500). */

PRINT 'Script 15 complete.';
GO
