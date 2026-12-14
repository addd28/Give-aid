-- EF Core 10.0.11: dotnet ef migrations script --idempotent
-- Current schema: 5 migrations, 23 tables / 272 columns / 34 FK / 76 CHECK / 38 NC indexes.
-- SCHEMA ONLY: UseSeeding/UseAsyncSeeding callbacks do not run from SQL scripts.
-- Select an explicitly prepared development/test database before running this file.
-- Use sqlcmd -b -d <TARGET_DB> -i <FILE>; stop-on-error is required for batch guards.
IF DB_NAME() <> N'GiveAidDB_Development' AND DB_NAME() NOT LIKE N'GiveAidDB[_]Tests[_]%'
    THROW 51000, N'Choose a GIVE-AID development/test database before running this script.', 1;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0 AND name <> N'__EFMigrationsHistory')
   AND OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51001, N'Existing tables without an EF baseline. Inspect the database; do not apply InitialCreate.', 1;
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Causes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Slug] varchar(120) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [ImageUrl] nvarchar(500) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_Causes_DisplayOrder] DEFAULT ((0)),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Causes_IsActive] DEFAULT ((1)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Causes_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_Causes] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Causes_DisplayOrder] CHECK (([DisplayOrder] >= 0)),
        CONSTRAINT [CK_Causes_Name] CHECK ((LEN(LTRIM(RTRIM([Name]))) > 0)),
        CONSTRAINT [CK_Causes_Slug] CHECK ((LEN(LTRIM(RTRIM([Slug]))) > 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Ngos] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        [Slug] varchar(160) NOT NULL,
        [Description] nvarchar(max) NULL,
        [LogoUrl] nvarchar(500) NULL,
        [Email] nvarchar(254) NULL,
        [Phone] varchar(25) NULL,
        [Address] nvarchar(300) NULL,
        [WebsiteUrl] nvarchar(500) NULL,
        [IsActive] bit NOT NULL CONSTRAINT [DF_Ngos_IsActive] DEFAULT ((1)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Ngos_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_Ngos] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Ngos_Name] CHECK ((LEN(LTRIM(RTRIM([Name]))) > 0)),
        CONSTRAINT [CK_Ngos_Slug] CHECK ((LEN(LTRIM(RTRIM([Slug]))) > 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Partners] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        [LogoUrl] nvarchar(500) NULL,
        [WebsiteUrl] nvarchar(500) NULL,
        [Description] nvarchar(1000) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_Partners_DisplayOrder] DEFAULT ((0)),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Partners_IsActive] DEFAULT ((1)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Partners_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_Partners] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Partners_DisplayOrder] CHECK (([DisplayOrder] >= 0)),
        CONSTRAINT [CK_Partners_Name] CHECK ((LEN(LTRIM(RTRIM([Name]))) > 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[SiteSettings] (
        [Id] tinyint NOT NULL CONSTRAINT [DF_SiteSettings_Id] DEFAULT ((1)),
        [SiteName] nvarchar(150) NOT NULL,
        [LogoUrl] nvarchar(500) NULL,
        [ContactEmail] nvarchar(254) NOT NULL,
        [Phone] varchar(25) NULL,
        [Address] nvarchar(300) NULL,
        [ContactContent] nvarchar(2000) NULL,
        [DefaultCurrency] char(3) NOT NULL CONSTRAINT [DF_SiteSettings_DefaultCurrency] DEFAULT (('VND')),
        [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_SiteSettings_UpdatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SiteSettings] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_SiteSettings_ContactEmail] CHECK ((LEN(LTRIM(RTRIM([ContactEmail]))) > 0)),
        CONSTRAINT [CK_SiteSettings_Currency] CHECK (([DefaultCurrency] COLLATE Latin1_General_100_BIN2 = 'VND')),
        CONSTRAINT [CK_SiteSettings_Singleton] CHECK (([Id] = 1)),
        CONSTRAINT [CK_SiteSettings_SiteName] CHECK ((LEN(LTRIM(RTRIM([SiteName]))) > 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[TeamMembers] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [Position] nvarchar(100) NOT NULL,
        [Bio] nvarchar(2000) NULL,
        [PhotoUrl] nvarchar(500) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_TeamMembers_DisplayOrder] DEFAULT ((0)),
        [IsActive] bit NOT NULL CONSTRAINT [DF_TeamMembers_IsActive] DEFAULT ((1)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_TeamMembers_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_TeamMembers] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_TeamMembers_DisplayOrder] CHECK (([DisplayOrder] >= 0)),
        CONSTRAINT [CK_TeamMembers_FullName] CHECK ((LEN(LTRIM(RTRIM([FullName]))) > 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Users] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [NormalizedEmail] nvarchar(254) NOT NULL,
        [PasswordHash] varchar(512) NOT NULL,
        [Phone] varchar(25) NULL,
        [Occupation] nvarchar(100) NULL,
        [OrganizationName] nvarchar(150) NULL,
        [Role] tinyint NOT NULL CONSTRAINT [DF_Users_Role] DEFAULT ((2)),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT ((1)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Users_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Users_Email] CHECK ((LEN(LTRIM(RTRIM([Email]))) > 0 AND LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0)),
        CONSTRAINT [CK_Users_FullName] CHECK ((LEN(LTRIM(RTRIM([FullName]))) > 0)),
        CONSTRAINT [CK_Users_PasswordHash] CHECK ((LEN(LTRIM(RTRIM([PasswordHash]))) > 0)),
        CONSTRAINT [CK_Users_Role] CHECK (([Role] IN (1, 2)))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Programmes] (
        [Id] int NOT NULL IDENTITY,
        [NgoId] int NOT NULL,
        [CauseId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Slug] varchar(220) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [CoverImageUrl] nvarchar(500) NULL,
        [Location] nvarchar(300) NULL,
        [StartsAtUtc] datetime2(3) NOT NULL,
        [EndsAtUtc] datetime2(3) NOT NULL,
        [Status] tinyint NOT NULL CONSTRAINT [DF_Programmes_Status] DEFAULT ((1)),
        [AcceptsDonations] bit NOT NULL CONSTRAINT [DF_Programmes_AcceptsDonations] DEFAULT ((0)),
        [DonationOpensAtUtc] datetime2(3) NULL,
        [DonationClosesAtUtc] datetime2(3) NULL,
        [TargetAmount] decimal(18,2) NULL,
        [Currency] char(3) NOT NULL CONSTRAINT [DF_Programmes_Currency] DEFAULT (('VND')),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Programmes_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Programmes] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Programmes_Currency] CHECK (([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')),
        CONSTRAINT [CK_Programmes_Dates] CHECK (([EndsAtUtc] >= [StartsAtUtc])),
        CONSTRAINT [CK_Programmes_DonationWindow] CHECK (((
                    [DonationOpensAtUtc] IS NULL AND [DonationClosesAtUtc] IS NULL
                ) OR (
                    [DonationOpensAtUtc] IS NOT NULL
                    AND [DonationClosesAtUtc] IS NOT NULL
                    AND [DonationClosesAtUtc] > [DonationOpensAtUtc]
                ))),
        CONSTRAINT [CK_Programmes_FundraisingConfig] CHECK (([AcceptsDonations] = 0 OR (
                    [DonationOpensAtUtc] IS NOT NULL
                    AND [DonationClosesAtUtc] IS NOT NULL
                    AND [TargetAmount] IS NOT NULL AND [TargetAmount] > 0
                ))),
        CONSTRAINT [CK_Programmes_Slug] CHECK ((LEN(LTRIM(RTRIM([Slug]))) > 0)),
        CONSTRAINT [CK_Programmes_Status] CHECK (([Status] IN (1, 2, 3, 4, 5))),
        CONSTRAINT [CK_Programmes_TargetAmount] CHECK (([TargetAmount] IS NULL OR [TargetAmount] > 0)),
        CONSTRAINT [CK_Programmes_Title] CHECK ((LEN(LTRIM(RTRIM([Title]))) > 0)),
        CONSTRAINT [FK_Programmes_CauseId] FOREIGN KEY ([CauseId]) REFERENCES [dbo].[Causes] ([Id]),
        CONSTRAINT [FK_Programmes_NgoId] FOREIGN KEY ([NgoId]) REFERENCES [dbo].[Ngos] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[ContentPages] (
        [Id] int NOT NULL IDENTITY,
        [Slug] varchar(160) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [IsPublished] bit NOT NULL CONSTRAINT [DF_ContentPages_IsPublished] DEFAULT ((0)),
        [PublishedAtUtc] datetime2(3) NULL,
        [UpdatedByUserId] int NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ContentPages_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ContentPages] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_ContentPages_PublishedAt] CHECK (([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)),
        CONSTRAINT [CK_ContentPages_Slug] CHECK ((LEN(LTRIM(RTRIM([Slug]))) > 0)),
        CONSTRAINT [CK_ContentPages_Title] CHECK ((LEN(LTRIM(RTRIM([Title]))) > 0)),
        CONSTRAINT [FK_ContentPages_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[SupportQueries] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Content] nvarchar(4000) NOT NULL,
        [Status] tinyint NOT NULL CONSTRAINT [DF_SupportQueries_Status] DEFAULT ((1)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_SupportQueries_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SupportQueries] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_SupportQueries_Content] CHECK ((LEN(LTRIM(RTRIM([Content]))) > 0)),
        CONSTRAINT [CK_SupportQueries_Status] CHECK (([Status] IN (1, 2, 3, 4))),
        CONSTRAINT [CK_SupportQueries_Subject] CHECK ((LEN(LTRIM(RTRIM([Subject]))) > 0)),
        CONSTRAINT [FK_SupportQueries_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Donations] (
        [Id] bigint NOT NULL IDENTITY,
        [DonationCode] varchar(32) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT [DF_Donations_DonationCode] DEFAULT ((REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))),
        [UserId] int NOT NULL,
        [ProgrammeId] int NULL,
        [GeneralCauseId] int NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] char(3) NOT NULL CONSTRAINT [DF_Donations_Currency] DEFAULT (('VND')),
        [Message] nvarchar(500) NULL,
        [IsAnonymous] bit NOT NULL CONSTRAINT [DF_Donations_IsAnonymous] DEFAULT ((0)),
        [Status] tinyint NOT NULL CONSTRAINT [DF_Donations_Status] DEFAULT ((1)),
        [IdempotencyKey] varchar(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [RequestHash] char(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [ExpiresAtUtc] datetime2(3) NULL,
        [PaidAtUtc] datetime2(3) NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Donations_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Donations] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Donations_Amount] CHECK (([Amount] > 0)),
        CONSTRAINT [CK_Donations_Code] CHECK ((LEN(LTRIM(RTRIM([DonationCode]))) > 0)),
        CONSTRAINT [CK_Donations_Currency] CHECK (([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')),
        CONSTRAINT [CK_Donations_Expiry] CHECK (([ExpiresAtUtc] IS NULL OR [ExpiresAtUtc] > [CreatedAtUtc])),
        CONSTRAINT [CK_Donations_IdempotencyKey] CHECK ((LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0)),
        CONSTRAINT [CK_Donations_PaidAt] CHECK (((
                    [Status] = 2 AND [PaidAtUtc] IS NOT NULL
                ) OR (
                    [Status] <> 2 AND [PaidAtUtc] IS NULL
                ))),
        CONSTRAINT [CK_Donations_PaidTime] CHECK (([PaidAtUtc] IS NULL OR [PaidAtUtc] >= [CreatedAtUtc])),
        CONSTRAINT [CK_Donations_RequestHash] CHECK ((LEN([RequestHash]) = 64 AND [RequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%')),
        CONSTRAINT [CK_Donations_Status] CHECK (([Status] IN (1, 2, 3, 4))),
        CONSTRAINT [CK_Donations_Target] CHECK (((
                    [ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL
                ) OR (
                    [ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL
                ))),
        CONSTRAINT [FK_Donations_GeneralCauseId] FOREIGN KEY ([GeneralCauseId]) REFERENCES [dbo].[Causes] ([Id]),
        CONSTRAINT [FK_Donations_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_Donations_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Invitations] (
        [Id] int NOT NULL IDENTITY,
        [SenderUserId] int NOT NULL,
        [RecipientEmail] nvarchar(254) NOT NULL,
        [ProgrammeId] int NULL,
        [Message] nvarchar(1000) NULL,
        [SendStatus] tinyint NOT NULL CONSTRAINT [DF_Invitations_SendStatus] DEFAULT ((1)),
        [AttemptCount] int NOT NULL CONSTRAINT [DF_Invitations_AttemptCount] DEFAULT ((0)),
        [LastError] nvarchar(500) NULL,
        [NextAttemptAtUtc] datetime2(3) NULL,
        [SentAtUtc] datetime2(3) NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Invitations_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        CONSTRAINT [PK_Invitations] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Invitations_AttemptCount] CHECK (([AttemptCount] >= 0)),
        CONSTRAINT [CK_Invitations_RecipientEmail] CHECK ((LEN(LTRIM(RTRIM([RecipientEmail]))) > 0)),
        CONSTRAINT [CK_Invitations_SendStatus] CHECK (([SendStatus] IN (1, 2, 3, 4))),
        CONSTRAINT [CK_Invitations_SentAt] CHECK (([SendStatus] <> 3 OR [SentAtUtc] IS NOT NULL)),
        CONSTRAINT [FK_Invitations_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_Invitations_SenderUserId] FOREIGN KEY ([SenderUserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[ProgrammeRegistrations] (
        [Id] int NOT NULL IDENTITY,
        [ProgrammeId] int NOT NULL,
        [UserId] int NOT NULL,
        [Message] nvarchar(500) NULL,
        [Status] tinyint NOT NULL CONSTRAINT [DF_ProgrammeRegistrations_Status] DEFAULT ((1)),
        [ReviewedByUserId] int NULL,
        [ReviewedAtUtc] datetime2(3) NULL,
        [RegisteredAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ProgrammeRegistrations_RegisteredAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProgrammeRegistrations] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_ProgrammeRegistrations_DecisionReview] CHECK (([Status] NOT IN (2, 3) OR ([ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL))),
        CONSTRAINT [CK_ProgrammeRegistrations_ReviewPair] CHECK (((
                    [ReviewedByUserId] IS NULL AND [ReviewedAtUtc] IS NULL
                ) OR (
                    [ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL
                ))),
        CONSTRAINT [CK_ProgrammeRegistrations_Status] CHECK (([Status] IN (1, 2, 3, 4))),
        CONSTRAINT [FK_ProgrammeRegistrations_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_ProgrammeRegistrations_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_ProgrammeRegistrations_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[ProgrammeUpdates] (
        [Id] int NOT NULL IDENTITY,
        [ProgrammeId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [UpdateType] tinyint NOT NULL CONSTRAINT [DF_ProgrammeUpdates_UpdateType] DEFAULT ((1)),
        [IsPublished] bit NOT NULL CONSTRAINT [DF_ProgrammeUpdates_IsPublished] DEFAULT ((0)),
        [PublishedAtUtc] datetime2(3) NULL,
        [CreatedByUserId] int NOT NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ProgrammeUpdates_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProgrammeUpdates] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_ProgrammeUpdates_PublishedAt] CHECK (([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)),
        CONSTRAINT [CK_ProgrammeUpdates_Title] CHECK ((LEN(LTRIM(RTRIM([Title]))) > 0)),
        CONSTRAINT [CK_ProgrammeUpdates_UpdateType] CHECK (([UpdateType] IN (1, 2))),
        CONSTRAINT [FK_ProgrammeUpdates_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_ProgrammeUpdates_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[QueryReplies] (
        [Id] int NOT NULL IDENTITY,
        [QueryId] int NOT NULL,
        [SenderUserId] int NOT NULL,
        [Content] nvarchar(4000) NOT NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_QueryReplies_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        CONSTRAINT [PK_QueryReplies] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_QueryReplies_Content] CHECK ((LEN(LTRIM(RTRIM([Content]))) > 0)),
        CONSTRAINT [FK_QueryReplies_QueryId] FOREIGN KEY ([QueryId]) REFERENCES [dbo].[SupportQueries] ([Id]),
        CONSTRAINT [FK_QueryReplies_SenderUserId] FOREIGN KEY ([SenderUserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[PaymentTransactions] (
        [Id] bigint NOT NULL IDENTITY,
        [DonationId] bigint NOT NULL,
        [TransactionCode] varchar(40) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT [DF_PaymentTransactions_TransactionCode] DEFAULT (('TX-' + REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))),
        [Provider] varchar(32) NOT NULL CONSTRAINT [DF_PaymentTransactions_Provider] DEFAULT (('Mock')),
        [ProviderReference] varchar(128) COLLATE Latin1_General_100_BIN2 NULL,
        [IdempotencyKey] varchar(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] char(3) NOT NULL CONSTRAINT [DF_PaymentTransactions_Currency] DEFAULT (('VND')),
        [Status] tinyint NOT NULL CONSTRAINT [DF_PaymentTransactions_Status] DEFAULT ((1)),
        [CardBrand] varchar(24) NULL,
        [CardLast4] char(4) NULL,
        [FailureCode] varchar(64) NULL,
        [FailureReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_PaymentTransactions_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        [CompletedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_PaymentTransactions_Amount] CHECK (([Amount] > 0)),
        CONSTRAINT [CK_PaymentTransactions_CardLast4] CHECK (([CardLast4] IS NULL OR (LEN([CardLast4]) = 4 AND [CardLast4] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'))),
        CONSTRAINT [CK_PaymentTransactions_Code] CHECK ((LEN(LTRIM(RTRIM([TransactionCode]))) > 0)),
        CONSTRAINT [CK_PaymentTransactions_Completion] CHECK (((
                    [Status] IN (1, 2) AND [CompletedAtUtc] IS NULL
                ) OR (
                    [Status] IN (3, 4, 5) AND [CompletedAtUtc] IS NOT NULL
                ))),
        CONSTRAINT [CK_PaymentTransactions_CompletionTime] CHECK (([CompletedAtUtc] IS NULL OR [CompletedAtUtc] >= [CreatedAtUtc])),
        CONSTRAINT [CK_PaymentTransactions_Currency] CHECK (([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')),
        CONSTRAINT [CK_PaymentTransactions_IdempotencyKey] CHECK ((LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0)),
        CONSTRAINT [CK_PaymentTransactions_Provider] CHECK ((LEN(LTRIM(RTRIM([Provider]))) > 0)),
        CONSTRAINT [CK_PaymentTransactions_ProviderReference] CHECK (([ProviderReference] IS NULL OR LEN(LTRIM(RTRIM([ProviderReference]))) > 0)),
        CONSTRAINT [CK_PaymentTransactions_Status] CHECK (([Status] IN (1, 2, 3, 4, 5))),
        CONSTRAINT [CK_PaymentTransactions_SuccessReference] CHECK (([Status] <> 3 OR [ProviderReference] IS NOT NULL)),
        CONSTRAINT [FK_PaymentTransactions_DonationId] FOREIGN KEY ([DonationId]) REFERENCES [dbo].[Donations] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[GalleryImages] (
        [Id] int NOT NULL IDENTITY,
        [ProgrammeId] int NULL,
        [ProgrammeUpdateId] int NULL,
        [ImageUrl] nvarchar(500) NOT NULL,
        [Caption] nvarchar(300) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_GalleryImages_DisplayOrder] DEFAULT ((0)),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_GalleryImages_CreatedAtUtc] DEFAULT ((SYSUTCDATETIME())),
        CONSTRAINT [PK_GalleryImages] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_GalleryImages_DisplayOrder] CHECK (([DisplayOrder] >= 0)),
        CONSTRAINT [CK_GalleryImages_ImageUrl] CHECK ((LEN(LTRIM(RTRIM([ImageUrl]))) > 0)),
        CONSTRAINT [CK_GalleryImages_Owner] CHECK (((
                    [ProgrammeId] IS NOT NULL AND [ProgrammeUpdateId] IS NULL
                ) OR (
                    [ProgrammeId] IS NULL AND [ProgrammeUpdateId] IS NOT NULL
                ))),
        CONSTRAINT [FK_GalleryImages_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_GalleryImages_ProgrammeUpdateId] FOREIGN KEY ([ProgrammeUpdateId]) REFERENCES [dbo].[ProgrammeUpdates] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Causes_Slug] ON [dbo].[Causes] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ContentPages_Slug] ON [dbo].[ContentPages] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Donations_GeneralCauseId_Status] ON [dbo].[Donations] ([GeneralCauseId], [Status]) INCLUDE ([Amount], [UserId]) WHERE [GeneralCauseId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Donations_Paid_ProgrammeId_UserId] ON [dbo].[Donations] ([ProgrammeId], [UserId]) INCLUDE ([Amount]) WHERE [Status] = 2 AND [ProgrammeId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Donations_UserId_CreatedAtUtc] ON [dbo].[Donations] ([UserId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Donations_DonationCode] ON [dbo].[Donations] ([DonationCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Donations_UserId_IdempotencyKey] ON [dbo].[Donations] ([UserId], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_GalleryImages_ProgrammeId_DisplayOrder] ON [dbo].[GalleryImages] ([ProgrammeId], [DisplayOrder], [Id]) WHERE [ProgrammeId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_GalleryImages_ProgrammeUpdateId_DisplayOrder] ON [dbo].[GalleryImages] ([ProgrammeUpdateId], [DisplayOrder], [Id]) WHERE [ProgrammeUpdateId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invitations_SenderUserId_CreatedAtUtc] ON [dbo].[Invitations] ([SenderUserId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invitations_SendStatus_NextAttemptAtUtc] ON [dbo].[Invitations] ([SendStatus], [NextAttemptAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Ngos_Slug] ON [dbo].[Ngos] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_DonationId_CreatedAtUtc] ON [dbo].[PaymentTransactions] ([DonationId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_PaymentTransactions_DonationId_IdempotencyKey] ON [dbo].[PaymentTransactions] ([DonationId], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PaymentTransactions_OneOpenAttemptPerDonation] ON [dbo].[PaymentTransactions] ([DonationId]) WHERE [CompletedAtUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PaymentTransactions_OneSuccessPerDonation] ON [dbo].[PaymentTransactions] ([DonationId]) WHERE [Status] = 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PaymentTransactions_Provider_Reference] ON [dbo].[PaymentTransactions] ([Provider], [ProviderReference]) WHERE [ProviderReference] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_PaymentTransactions_TransactionCode] ON [dbo].[PaymentTransactions] ([TransactionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProgrammeRegistrations_UserId_RegisteredAtUtc] ON [dbo].[ProgrammeRegistrations] ([UserId], [RegisteredAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProgrammeRegistrations_ProgrammeId_UserId] ON [dbo].[ProgrammeRegistrations] ([ProgrammeId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Programmes_CauseId_Status] ON [dbo].[Programmes] ([CauseId], [Status], [StartsAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Programmes_NgoId_Status] ON [dbo].[Programmes] ([NgoId], [Status], [StartsAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Programmes_Status_StartsAtUtc] ON [dbo].[Programmes] ([Status], [StartsAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Programmes_Slug] ON [dbo].[Programmes] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProgrammeUpdates_ProgrammeId_Publication] ON [dbo].[ProgrammeUpdates] ([ProgrammeId], [IsPublished], [PublishedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QueryReplies_QueryId_CreatedAtUtc] ON [dbo].[QueryReplies] ([QueryId], [CreatedAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SupportQueries_Status_CreatedAtUtc] ON [dbo].[SupportQueries] ([Status], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SupportQueries_UserId_CreatedAtUtc] ON [dbo].[SupportQueries] ([UserId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Users_NormalizedEmail] ON [dbo].[Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102131249_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102131249_InitialCreate', N'10.0.11');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    DROP INDEX [UX_Donations_UserId_IdempotencyKey] ON [dbo].[Donations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[dbo].[Donations]') AND [c].[name] = N'UserId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [dbo].[Donations] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [dbo].[Donations] ALTER COLUMN [UserId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [DonorEmail] nvarchar(254) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [DonorName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    UPDATE d SET DonorName=u.FullName, DonorEmail=u.Email
    FROM dbo.Donations d INNER JOIN dbo.Users u ON u.Id=d.UserId;
    IF EXISTS (SELECT 1 FROM dbo.Donations WHERE DonorName IS NULL OR DonorEmail IS NULL
        OR LEN(LTRIM(RTRIM(DonorName)))=0 OR LEN(LTRIM(RTRIM(DonorEmail)))=0)
        THROW 51000,'Donor backfill could not be completed. Migration rolled back.',1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[dbo].[Donations]') AND [c].[name] = N'DonorName');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [dbo].[Donations] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [dbo].[Donations] ALTER COLUMN [DonorName] nvarchar(150) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[dbo].[Donations]') AND [c].[name] = N'DonorEmail');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [dbo].[Donations] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [dbo].[Donations] ALTER COLUMN [DonorEmail] nvarchar(254) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [GuestAccessExpiresAtUtc] datetime2(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [GuestAccessTokenHash] char(64) COLLATE Latin1_General_100_BIN2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [GuestCheckoutHash] char(64) COLLATE Latin1_General_100_BIN2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [ReceiptEmailLeaseUntilUtc] datetime2(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [ReceiptEmailSentAtUtc] datetime2(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [ReceiptEmailStatus] varchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Donations_GuestCheckout_IdempotencyKey] ON [dbo].[Donations] ([GuestCheckoutHash], [IdempotencyKey]) WHERE [GuestCheckoutHash] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Donations_UserId_IdempotencyKey] ON [dbo].[Donations] ([UserId], [IdempotencyKey]) WHERE [UserId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Donations] ADD CONSTRAINT [CK_Donations_DonorSnapshot] CHECK ((LEN(LTRIM(RTRIM([DonorName]))) > 0 AND LEN(LTRIM(RTRIM([DonorEmail]))) > 0))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Donations] ADD CONSTRAINT [CK_Donations_GuestAccess] CHECK ((([UserId] IS NOT NULL AND [GuestCheckoutHash] IS NULL AND [GuestAccessTokenHash] IS NULL AND [GuestAccessExpiresAtUtc] IS NULL) OR ([UserId] IS NULL AND [GuestCheckoutHash] IS NOT NULL AND [GuestAccessTokenHash] IS NOT NULL AND [GuestAccessExpiresAtUtc] IS NOT NULL AND [GuestAccessExpiresAtUtc] > [CreatedAtUtc])))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Donations] ADD CONSTRAINT [CK_Donations_GuestHashes] CHECK ((([GuestCheckoutHash] IS NULL OR (LEN([GuestCheckoutHash]) = 64 AND [GuestCheckoutHash] COLLATE Latin1_General_100_BIN2 NOT LIKE ''%[^0-9A-F]%'')) AND ([GuestAccessTokenHash] IS NULL OR (LEN([GuestAccessTokenHash]) = 64 AND [GuestAccessTokenHash] COLLATE Latin1_General_100_BIN2 NOT LIKE ''%[^0-9A-F]%''))))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Donations] ADD CONSTRAINT [CK_Donations_ReceiptEmail] CHECK (([ReceiptEmailStatus] IS NULL OR [ReceiptEmailStatus] IN (''Pending'',''Sending'',''Sent'',''Failed'')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103102147_GuestDonations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103102147_GuestDonations', N'10.0.11');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Programmes] DROP CONSTRAINT [CK_Programmes_Currency];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[PaymentTransactions] DROP CONSTRAINT [CK_PaymentTransactions_Currency];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Donations] DROP CONSTRAINT [CK_Donations_Currency];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Donations] DROP CONSTRAINT [CK_Donations_Target];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Programmes] ADD [PaymentRecipientId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[PaymentTransactions] ADD [PayPalOrderId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[PaymentTransactions] ADD [ProviderFee] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [IsGiveAidSupport] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [RecipientConfigurationKey] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [RecipientMerchantId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Donations] ADD [RecipientName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE TABLE [dbo].[CampaignPartners] (
        [ProgrammeId] int NOT NULL,
        [PartnerId] int NOT NULL,
        [Role] nvarchar(100) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [DisplayOrder] int NOT NULL,
        [IsConfirmed] bit NOT NULL,
        [LogoUseApproved] bit NOT NULL,
        [Evidence] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_CampaignPartners] PRIMARY KEY ([ProgrammeId], [PartnerId]),
        CONSTRAINT [FK_CampaignPartners_Partners_PartnerId] FOREIGN KEY ([PartnerId]) REFERENCES [dbo].[Partners] ([Id]),
        CONSTRAINT [FK_CampaignPartners_Programmes_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE TABLE [dbo].[FundEntries] (
        [Id] int NOT NULL IDENTITY,
        [ProgrammeId] int NULL,
        [Kind] nvarchar(24) NOT NULL,
        [OccurredAtUtc] datetime2(3) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] varchar(3) NOT NULL,
        [ReportedBy] nvarchar(200) NOT NULL,
        [IsReconciled] bit NOT NULL,
        [IsPublished] bit NOT NULL,
        [DocumentKey] nvarchar(64) NULL,
        [PublicDocumentKey] nvarchar(64) NULL,
        [DocumentPublicApproved] bit NOT NULL,
        [UpdatedByUserId] int NOT NULL,
        [UpdatedAtUtc] datetime2(3) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_FundEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FundEntries_Currency] CHECK ([Currency] IN ('USD','VND')),
        CONSTRAINT [CK_FundEntries_KindAmount] CHECK (([Kind]='Expense' AND [Amount]>0) OR ([Kind]='CampaignUpdate' AND [Amount]=0)),
        CONSTRAINT [CK_FundEntries_Public] CHECK ([IsPublished]=0 OR [IsReconciled]=1),
        CONSTRAINT [FK_FundEntries_Programmes_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_FundEntries_Users_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE TABLE [dbo].[PaymentRecipients] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        [ConfigurationKey] nvarchar(64) NOT NULL,
        [MerchantId] nvarchar(128) NOT NULL,
        [NgoId] int NULL,
        [IsGiveAid] bit NOT NULL,
        [IsApproved] bit NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PaymentRecipients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentRecipients_Ngos_NgoId] FOREIGN KEY ([NgoId]) REFERENCES [dbo].[Ngos] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE TABLE [dbo].[VolunteerOpportunities] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Requirements] nvarchar(max) NOT NULL,
        [Location] nvarchar(300) NOT NULL,
        [TimeCommitment] nvarchar(300) NOT NULL,
        [DeadlineUtc] datetime2(3) NOT NULL,
        [ProgrammeId] int NULL,
        [Status] nvarchar(24) NOT NULL,
        [UpdatedByUserId] int NOT NULL,
        [UpdatedAtUtc] datetime2(3) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VolunteerOpportunities] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_VolunteerOpportunity_Status] CHECK ([Status] IN ('Draft','Published','Closed')),
        CONSTRAINT [FK_VolunteerOpportunities_Programmes_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_VolunteerOpportunities_Users_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE TABLE [dbo].[VolunteerApplications] (
        [Id] int NOT NULL IDENTITY,
        [OpportunityId] int NOT NULL,
        [UserId] int NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [Phone] nvarchar(25) NOT NULL,
        [Motivation] nvarchar(4000) NOT NULL,
        [CvKey] nvarchar(64) NOT NULL,
        [Status] nvarchar(24) NOT NULL,
        [InternalNotes] nvarchar(max) NOT NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL,
        [UpdatedAtUtc] datetime2(3) NOT NULL,
        [ReviewedByUserId] int NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VolunteerApplications] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_VolunteerApplication_Status] CHECK ([Status] IN ('Submitted','Screened','InterviewScheduled','Accepted','Rejected')),
        CONSTRAINT [FK_VolunteerApplications_Users_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_VolunteerApplications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_VolunteerApplications_VolunteerOpportunities_OpportunityId] FOREIGN KEY ([OpportunityId]) REFERENCES [dbo].[VolunteerOpportunities] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE TABLE [dbo].[InterviewSchedules] (
        [Id] int NOT NULL IDENTITY,
        [ApplicationId] int NOT NULL,
        [StartsAtUtc] datetime2(3) NOT NULL,
        [Mode] nvarchar(24) NOT NULL,
        [Location] nvarchar(500) NOT NULL,
        [Contact] nvarchar(300) NOT NULL,
        [Instructions] nvarchar(4000) NOT NULL,
        [Revision] int NOT NULL,
        [EmailStatus] nvarchar(24) NOT NULL,
        [EmailLeaseUntilUtc] datetime2(3) NULL,
        [EmailError] nvarchar(500) NULL,
        [SentAtUtc] datetime2(3) NULL,
        [UpdatedByUserId] int NOT NULL,
        [UpdatedAtUtc] datetime2(3) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_InterviewSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Interview_EmailStatus] CHECK ([EmailStatus] IN ('Pending','Sending','Sent','Failed')),
        CONSTRAINT [FK_InterviewSchedules_Users_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_InterviewSchedules_VolunteerApplications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [dbo].[VolunteerApplications] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Programmes] ADD CONSTRAINT [CK_Programmes_Currency] CHECK (([Currency] COLLATE Latin1_General_100_BIN2 IN (''VND'',''USD'')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentTransactions_PayPalOrderId] ON [dbo].[PaymentTransactions] ([PayPalOrderId]) WHERE [PayPalOrderId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[PaymentTransactions] ADD CONSTRAINT [CK_PaymentTransactions_Currency] CHECK (([Currency] COLLATE Latin1_General_100_BIN2 IN (''VND'',''USD'')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Donations] ADD CONSTRAINT [CK_Donations_Currency] CHECK (([Currency] COLLATE Latin1_General_100_BIN2 IN (''VND'',''USD'')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[Donations] ADD CONSTRAINT [CK_Donations_Target] CHECK (([IsGiveAidSupport]=1 AND [ProgrammeId] IS NULL AND [GeneralCauseId] IS NULL) OR ([IsGiveAidSupport]=0 AND (([ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL) OR ([ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL))))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE INDEX [IX_FundEntries_ProgrammeId_OccurredAtUtc] ON [dbo].[FundEntries] ([ProgrammeId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InterviewSchedules_ApplicationId] ON [dbo].[InterviewSchedules] ([ApplicationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentRecipients_ConfigurationKey] ON [dbo].[PaymentRecipients] ([ConfigurationKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentRecipients_IsGiveAid] ON [dbo].[PaymentRecipients] ([IsGiveAid]) WHERE [IsGiveAid] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    CREATE UNIQUE INDEX [IX_VolunteerApplications_OpportunityId_UserId] ON [dbo].[VolunteerApplications] ([OpportunityId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    ALTER TABLE [dbo].[Programmes] ADD CONSTRAINT [FK_Programmes_PaymentRecipients_PaymentRecipientId] FOREIGN KEY ([PaymentRecipientId]) REFERENCES [dbo].[PaymentRecipients] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117125556_CompletionWorkflows'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117125556_CompletionWorkflows', N'10.0.11');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130905_UsdSiteSettings'
)
BEGIN
    ALTER TABLE [dbo].[SiteSettings] DROP CONSTRAINT [CK_SiteSettings_Currency];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130905_UsdSiteSettings'
)
BEGIN
    EXEC(N'ALTER TABLE [dbo].[SiteSettings] ADD CONSTRAINT [CK_SiteSettings_Currency] CHECK (([DefaultCurrency] COLLATE Latin1_General_100_BIN2 IN (''VND'',''USD'')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117130905_UsdSiteSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117130905_UsdSiteSettings', N'10.0.11');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117140607_CampaignArticleEditor'
)
BEGIN
    ALTER TABLE [dbo].[Programmes] ADD [BodyHtml] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117140607_CampaignArticleEditor'
)
BEGIN
    ALTER TABLE [dbo].[Programmes] ADD [Summary] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117140607_CampaignArticleEditor'
)
BEGIN
    CREATE TABLE [dbo].[ArticleImages] (
        [Id] int NOT NULL IDENTITY,
        [ImageUrl] varchar(100) NOT NULL,
        [ProgrammeId] int NULL,
        [UploadedByUserId] int NOT NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL,
        CONSTRAINT [PK_ArticleImages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ArticleImages_Programmes_ProgrammeId] FOREIGN KEY ([ProgrammeId]) REFERENCES [dbo].[Programmes] ([Id]),
        CONSTRAINT [FK_ArticleImages_Users_UploadedByUserId] FOREIGN KEY ([UploadedByUserId]) REFERENCES [dbo].[Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117140607_CampaignArticleEditor'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ArticleImages_ImageUrl] ON [dbo].[ArticleImages] ([ImageUrl]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117140607_CampaignArticleEditor'
)
BEGIN
    CREATE INDEX [IX_ArticleImages_ProgrammeId] ON [dbo].[ArticleImages] ([ProgrammeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117140607_CampaignArticleEditor'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117140607_CampaignArticleEditor', N'10.0.11');
END;

COMMIT;
GO

