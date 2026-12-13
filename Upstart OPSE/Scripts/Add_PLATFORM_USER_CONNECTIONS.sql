-- Normalized pair-based connections (Entrepreneur → Mentor/Vendor/Marketing/Courier).
-- Independent of PLATFORM_USER_BOOKMARKS (favorites) and legacy PLATFORM_CONNECTIONS (MentorId/VendorId).
IF OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PLATFORM_USER_CONNECTIONS](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [RequesterUserId] [nvarchar](450) NOT NULL,
        [TargetUserId] [nvarchar](450) NOT NULL,
        [Status] [nvarchar](20) NOT NULL CONSTRAINT [DF_PLATFORM_USER_CONNECTIONS_Status] DEFAULT (N'Pending'),
        [IntroMessage] [nvarchar](500) NULL,
        [UnverifiedRiskAcknowledged] [bit] NOT NULL CONSTRAINT [DF_PLATFORM_USER_CONNECTIONS_UnverifiedRisk] DEFAULT ((0)),
        [CreatedAt] [datetime2](7) NOT NULL CONSTRAINT [DF_PLATFORM_USER_CONNECTIONS_CreatedAt] DEFAULT (sysutcdatetime()),
        [UpdatedAt] [datetime2](7) NOT NULL CONSTRAINT [DF_PLATFORM_USER_CONNECTIONS_UpdatedAt] DEFAULT (sysutcdatetime()),
        [AcceptedAt] [datetime2](7) NULL,
        [DeclinedAt] [datetime2](7) NULL,
        [CancelledAt] [datetime2](7) NULL,
        CONSTRAINT [PK_PLATFORM_USER_CONNECTIONS] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PLATFORM_USER_CONNECTIONS_RequesterUserId' AND object_id = OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS'))
    CREATE INDEX [IX_PLATFORM_USER_CONNECTIONS_RequesterUserId] ON [dbo].[PLATFORM_USER_CONNECTIONS]([RequesterUserId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PLATFORM_USER_CONNECTIONS_TargetUserId' AND object_id = OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS'))
    CREATE INDEX [IX_PLATFORM_USER_CONNECTIONS_TargetUserId] ON [dbo].[PLATFORM_USER_CONNECTIONS]([TargetUserId]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PLATFORM_USER_CONNECTIONS_Status' AND object_id = OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS'))
    CREATE INDEX [IX_PLATFORM_USER_CONNECTIONS_Status] ON [dbo].[PLATFORM_USER_CONNECTIONS]([Status]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PLATFORM_USER_CONNECTIONS_RequesterUserId_TargetUserId_Status' AND object_id = OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS'))
    CREATE INDEX [IX_PLATFORM_USER_CONNECTIONS_RequesterUserId_TargetUserId_Status]
        ON [dbo].[PLATFORM_USER_CONNECTIONS]([RequesterUserId], [TargetUserId], [Status]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PLATFORM_USER_CONNECTIONS_Pending_Pair' AND object_id = OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS'))
    CREATE UNIQUE INDEX [IX_PLATFORM_USER_CONNECTIONS_Pending_Pair]
        ON [dbo].[PLATFORM_USER_CONNECTIONS]([RequesterUserId], [TargetUserId])
        WHERE [Status] = N'Pending';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PLATFORM_USER_CONNECTIONS_Accepted_Pair' AND object_id = OBJECT_ID(N'dbo.PLATFORM_USER_CONNECTIONS'))
    CREATE UNIQUE INDEX [IX_PLATFORM_USER_CONNECTIONS_Accepted_Pair]
        ON [dbo].[PLATFORM_USER_CONNECTIONS]([RequesterUserId], [TargetUserId])
        WHERE [Status] = N'Accepted';
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PLATFORM_USER_CONNECTIONS_Requester')
ALTER TABLE [dbo].[PLATFORM_USER_CONNECTIONS] WITH CHECK
    ADD CONSTRAINT [FK_PLATFORM_USER_CONNECTIONS_Requester]
    FOREIGN KEY([RequesterUserId]) REFERENCES [dbo].[SETUP_USERS_PERSONAL_MASTER] ([Id]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PLATFORM_USER_CONNECTIONS_Target')
ALTER TABLE [dbo].[PLATFORM_USER_CONNECTIONS] WITH CHECK
    ADD CONSTRAINT [FK_PLATFORM_USER_CONNECTIONS_Target]
    FOREIGN KEY([TargetUserId]) REFERENCES [dbo].[SETUP_USERS_PERSONAL_MASTER] ([Id]);
GO
