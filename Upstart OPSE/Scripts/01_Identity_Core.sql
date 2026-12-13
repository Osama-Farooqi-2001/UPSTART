USE [UPSTART]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID(N'dbo.SETUP_PLATFORM_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_PLATFORM_MASTER](
	[UserId] [nvarchar](450) NOT NULL,
	[UserName] [nvarchar](max) NOT NULL,
	[RoleId] [nvarchar](max) NOT NULL,
	[RoleName] [nvarchar](max) NOT NULL,
	[CreatedDate] [datetime2](7) NOT NULL,
	[CreatedBy] [nvarchar](max) NOT NULL,
	[ConcurrencyStamp] [nvarchar](max) NOT NULL,
	[IsRejected] [bit] NOT NULL CONSTRAINT [DF_SETUP_PLATFORM_MASTER_IsRejected] DEFAULT ((0)),
	[ModifiedDate] [datetime2](7) NULL,
	[Modifiedby] [varchar](50) NULL,
 CONSTRAINT [PK_SETUP_PLATFORM_MASTER] PRIMARY KEY CLUSTERED ([UserId] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_USERS_PERSONAL_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_USERS_PERSONAL_MASTER](
	[Id] [nvarchar](450) NOT NULL,
	[FirstName] [nvarchar](50) NOT NULL,
	[MiddleName] [nvarchar](50) NULL,
	[LastName] [nvarchar](50) NOT NULL,
	[Email] [nvarchar](256) NOT NULL,
	[Address] [nvarchar](250) NULL,
	[Address2] [nvarchar](250) NULL,
	[CNIC] [nvarchar](15) NOT NULL,
	[DateOfBirth] [datetime2](7) NOT NULL CONSTRAINT [DF_USERS_DOB] DEFAULT ('1900-01-01'),
	[CreatedDate] [datetime2](7) NOT NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[ModifiedDate] [datetime2](7) NULL,
	[ModifiedBy] [nvarchar](100) NULL,
	[IsActive] [bit] NOT NULL,
	[UserName] [nvarchar](256) NULL,
	[NormalizedUserName] [nvarchar](256) NULL,
	[NormalizedEmail] [nvarchar](256) NULL,
	[EmailConfirmed] [bit] NOT NULL,
	[PasswordHash] [nvarchar](max) NULL,
	[SecurityStamp] [nvarchar](max) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
	[PhoneNumber] [nvarchar](max) NULL,
	[PhoneNumberConfirmed] [bit] NOT NULL,
	[TwoFactorEnabled] [bit] NOT NULL,
	[LockoutEnd] [datetimeoffset](7) NULL,
	[LockoutEnabled] [bit] NOT NULL,
	[AccessFailedCount] [int] NOT NULL,
	[IsSuperAdmin] [bit] NOT NULL CONSTRAINT [DF_SETUP_USERS_PERSONAL_MASTER_IsSuperAdmin] DEFAULT ((0)),
	[IsVerified] [bit] NOT NULL CONSTRAINT [DF_SETUP_USERS_PERSONAL_MASTER_IsVerified] DEFAULT ((0)),
	[VerifiedDate] [datetime2](7) NULL,
	[VerifiedBy] [nvarchar](450) NULL,
 CONSTRAINT [PK_SETUP_USERS_PERSONAL_MASTER] PRIMARY KEY CLUSTERED ([Id] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_ROLES_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_ROLES_MASTER](
	[Id] [nvarchar](450) NOT NULL,
	[Name] [nvarchar](256) NULL,
	[NormalizedName] [nvarchar](256) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
 CONSTRAINT [PK_SETUP_ROLES_MASTER] PRIMARY KEY CLUSTERED ([Id] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_USERS_ROLES_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_USERS_ROLES_MASTER](
	[UserId] [nvarchar](450) NOT NULL,
	[RoleId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_SETUP_USERS_ROLES_MASTER] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_USER_CLAIMS_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_USER_CLAIMS_MASTER](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](450) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_SETUP_USER_CLAIMS_MASTER] PRIMARY KEY CLUSTERED ([Id] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_USER_ROLE_CLAIMS', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_USER_ROLE_CLAIMS](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RoleId] [nvarchar](450) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_SETUP_USER_ROLE_CLAIMS] PRIMARY KEY CLUSTERED ([Id] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_USER_TOKENS_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_USER_TOKENS_MASTER](
	[UserId] [nvarchar](450) NOT NULL,
	[LoginProvider] [nvarchar](450) NOT NULL,
	[Name] [nvarchar](450) NOT NULL,
	[Value] [nvarchar](max) NULL,
 CONSTRAINT [PK_SETUP_USER_TOKENS_MASTER] PRIMARY KEY CLUSTERED ([UserId] ASC, [LoginProvider] ASC, [Name] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_USERS_NET_LOGIN_MASTER', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_USERS_NET_LOGIN_MASTER](
	[LoginProvider] [nvarchar](450) NOT NULL,
	[ProviderKey] [nvarchar](450) NOT NULL,
	[ProviderDisplayName] [nvarchar](max) NULL,
	[UserId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_SETUP_USERS_NET_LOGIN_MASTER] PRIMARY KEY CLUSTERED ([LoginProvider] ASC, [ProviderKey] ASC)
)
GO

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
 CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED ([MigrationId] ASC)
)
GO

IF OBJECT_ID(N'dbo.SETUP_PENDING_SIGNUPS', N'U') IS NULL
CREATE TABLE [dbo].[SETUP_PENDING_SIGNUPS](
	[SessionId] [nvarchar](64) NOT NULL,
	[NormalizedEmail] [nvarchar](256) NOT NULL,
	[Email] [nvarchar](256) NOT NULL,
	[PayloadJson] [nvarchar](max) NOT NULL,
	[OtpHash] [nvarchar](128) NOT NULL,
	[ExpiresAt] [datetime2](7) NOT NULL,
	[FailedAttempts] [int] NOT NULL CONSTRAINT [DF_PENDING_FAILED] DEFAULT ((0)),
	[OtpSendCount] [int] NOT NULL CONSTRAINT [DF_PENDING_OTP] DEFAULT ((1)),
	[RateLimitWindowStart] [datetime2](7) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[ClientIp] [nvarchar](64) NULL,
 PRIMARY KEY CLUSTERED ([SessionId] ASC)
)
GO

PRINT 'Identity/core tables done';
