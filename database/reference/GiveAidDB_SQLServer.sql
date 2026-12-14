/*
===============================================================================
 GIVE-AID | SQL Server database | v1.0
 Database: GiveAidDB
 Source: GiveAid_Database_ERD.drawio (16 tables / 184 columns / 19 foreign keys)
 Encoding: UTF-8 with BOM. Recommended SQL Server 2016 or later.
===============================================================================
 CÁCH CHẠY TRONG SSMS
 1. Kết nối SQL Server Database Engine bằng tài khoản có quyền tạo database.
 2. Mở file này bằng File > Open > File, rồi chạy toàn bộ bằng F5.
 3. Refresh Databases > GiveAidDB > Tables.

 Đây là script KHỞI TẠO database mới hoặc database GiveAidDB còn trống.
 Nếu database đã có bảng, script dừng; không DROP / DELETE dữ liệu có sẵn.
 Phần tạo bảng, index và seed nằm trong một transaction; lỗi sẽ rollback.
 CREATE DATABASE chạy ngoài transaction; khi lỗi có thể còn database trống.
 Chạy bằng API/ADO.NET: cần tách GO thành các batch, GO không phải câu T-SQL.
 Không chạy lại script này sau khi backend đã áp dụng EF Core Migrations.
 Schema sau đó cần được quản lý bằng migrations/baseline phù hợp; script không
 tự tạo __EFMigrationsHistory hay giả lập một migration đã chạy.

 PHẠM VI
 - Hai vai trò: ADMIN / USER. Admin quản lý thông tin nhiều NGO.
 - Donation chọn chương trình HOẶC quỹ chung của lĩnh vực (XOR).
 - Thanh toán giả lập; lưu từng lần thử, không lưu số thẻ đầy đủ hoặc CVV.
 - MVP dùng VND; các CHECK khóa loại tiền để thống kê không cộng lẫn tiền tệ.
 - Seed: 9 lĩnh vực, 2 NGO MẪU, 2 chương trình MẪU, 10 trang và 1 cấu hình.
 - Không seed tài khoản, mật khẩu, donation hoặc giao dịch thanh toán.
   Tạo tài khoản qua backend với PasswordHash được hash đúng thuật toán đã chọn.

 QUY TẮC CẦN THỰC THI Ở APPLICATION SERVICE (không dùng trigger)
 - Kiểm tra ADMIN cho API quản trị; xác thực chủ sở hữu cho dữ liệu cá nhân.
 - Chuẩn hóa email; validate email / URL / dữ liệu thẻ tại cả API và UI.
 - Không đổi NgoId / CauseId của Programme khi đã phát sinh Donation.
 - Kiểm tra chương trình/lĩnh vực đang hoạt động, cửa sổ nhận tiền và đăng ký.
 - Khóa Amount / Currency / đích nhận tiền khi bắt đầu thanh toán.
 - Dùng cùng IdempotencyKey để trả lại kết quả cũ; RequestHash là SHA-256 của
   payload đã canonicalize. Cùng khóa, khác payload phải bị từ chối.
 - Payment.Amount/Currency là snapshot mỗi lần thử; phải khớp Donation trước
   khi ghi nhận thành công. Chỉ xử lý kết quả đã xác thực phía server.
 - Khóa/serialize theo Donation; không thu tiền nếu Paid hoặc còn lần thử đang
   xử lý/chưa xác định kết quả. Unique index không thay thế idempotency ở gateway.
 - Cập nhật PaymentTransactions và Donations trong cùng transaction ngắn.
   Không gọi gateway hoặc email trong lúc giữ transaction database.
 - Request timeout không có nghĩa gateway đã thất bại; phải đối soát trước thử lại.
 - UpdatedAtUtc do ứng dụng cập nhật. Mọi thời điểm lưu UTC. RowVersion không
   phải ngày giờ. Không cascade xóa lịch sử tài chính.
 - Email Sent nghĩa dịch vụ gửi đã chấp nhận, không khẳng định người nhận đã đọc.

 THAM CHIẾU KỸ THUẬT
 https://learn.microsoft.com/en-us/sql/t-sql/statements/create-index-transact-sql
 https://learn.microsoft.com/en-us/sql/relational-databases/tables/unique-constraints-and-check-constraints
===============================================================================
*/
USE [master];
GO

IF DB_ID(N'GiveAidDB') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [GiveAidDB] COLLATE Latin1_General_100_CI_AS_SC;');
END;
GO

USE [GiveAidDB];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

-- Guard also prevents creating application tables in master if USE failed.
IF DB_NAME() <> N'GiveAidDB'
    THROW 51000, N'Chưa kết nối đúng GiveAidDB. Dừng khởi tạo.', 1;

IF @@TRANCOUNT <> 0
    THROW 51001, N'Có transaction đang mở. Hãy kết thúc transaction trước khi chạy.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM sys.tables WHERE [is_ms_shipped] = 0)
        THROW 51002, N'GiveAidDB đã có bảng. Script chỉ khởi tạo database trống, không ghi đè.', 1;

    -- 01. Users
    -- Role: 1=Admin, 2=User.
    CREATE TABLE [dbo].[Users]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [NormalizedEmail] nvarchar(254) NOT NULL,
        [PasswordHash] varchar(512) NOT NULL,
        [Phone] varchar(25) NULL,
        [Occupation] nvarchar(100) NULL,
        [OrganizationName] nvarchar(150) NULL,
        [Role] tinyint NOT NULL CONSTRAINT [DF_Users_Role] DEFAULT (2),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT (1),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Users_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Users_Role] CHECK ([Role] IN (1, 2)),
        CONSTRAINT [CK_Users_FullName] CHECK (LEN(LTRIM(RTRIM([FullName]))) > 0),
        CONSTRAINT [CK_Users_Email] CHECK (LEN(LTRIM(RTRIM([Email]))) > 0 AND LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0),
        CONSTRAINT [CK_Users_PasswordHash] CHECK (LEN(LTRIM(RTRIM([PasswordHash]))) > 0)
    );

    -- 02. Ngos
    CREATE TABLE [dbo].[Ngos]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Slug] varchar(160) NOT NULL,
        [Description] nvarchar(max) NULL,
        [LogoUrl] nvarchar(500) NULL,
        [Email] nvarchar(254) NULL,
        [Phone] varchar(25) NULL,
        [Address] nvarchar(300) NULL,
        [WebsiteUrl] nvarchar(500) NULL,
        [IsActive] bit NOT NULL CONSTRAINT [DF_Ngos_IsActive] DEFAULT (1),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Ngos_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_Ngos] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Ngos_Name] CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),
        CONSTRAINT [CK_Ngos_Slug] CHECK (LEN(LTRIM(RTRIM([Slug]))) > 0)
    );

    -- 03. Causes
    CREATE TABLE [dbo].[Causes]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Slug] varchar(120) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [ImageUrl] nvarchar(500) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_Causes_DisplayOrder] DEFAULT (0),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Causes_IsActive] DEFAULT (1),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Causes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_Causes] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Causes_Name] CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),
        CONSTRAINT [CK_Causes_Slug] CHECK (LEN(LTRIM(RTRIM([Slug]))) > 0),
        CONSTRAINT [CK_Causes_DisplayOrder] CHECK ([DisplayOrder] >= 0)
    );

    -- 04. Partners
    CREATE TABLE [dbo].[Partners]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [LogoUrl] nvarchar(500) NULL,
        [WebsiteUrl] nvarchar(500) NULL,
        [Description] nvarchar(1000) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_Partners_DisplayOrder] DEFAULT (0),
        [IsActive] bit NOT NULL CONSTRAINT [DF_Partners_IsActive] DEFAULT (1),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Partners_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_Partners] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Partners_Name] CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),
        CONSTRAINT [CK_Partners_DisplayOrder] CHECK ([DisplayOrder] >= 0)
    );

    -- 05. Programmes
    -- Status: 1=Draft, 2=Upcoming, 3=Ongoing, 4=Completed, 5=Cancelled.
    CREATE TABLE [dbo].[Programmes]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [NgoId] int NOT NULL,
        [CauseId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Slug] varchar(220) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [CoverImageUrl] nvarchar(500) NULL,
        [Location] nvarchar(300) NULL,
        [StartsAtUtc] datetime2(3) NOT NULL,
        [EndsAtUtc] datetime2(3) NOT NULL,
        [Status] tinyint NOT NULL CONSTRAINT [DF_Programmes_Status] DEFAULT (1),
        [AcceptsDonations] bit NOT NULL CONSTRAINT [DF_Programmes_AcceptsDonations] DEFAULT (0),
        [DonationOpensAtUtc] datetime2(3) NULL,
        [DonationClosesAtUtc] datetime2(3) NULL,
        [TargetAmount] decimal(18,2) NULL,
        [Currency] char(3) NOT NULL CONSTRAINT [DF_Programmes_Currency] DEFAULT ('VND'),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Programmes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Programmes] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_Programmes_NgoId] FOREIGN KEY ([NgoId])
            REFERENCES [dbo].[Ngos] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_Programmes_CauseId] FOREIGN KEY ([CauseId])
            REFERENCES [dbo].[Causes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_Programmes_Title] CHECK (LEN(LTRIM(RTRIM([Title]))) > 0),
        CONSTRAINT [CK_Programmes_Slug] CHECK (LEN(LTRIM(RTRIM([Slug]))) > 0),
        CONSTRAINT [CK_Programmes_Status] CHECK ([Status] IN (1, 2, 3, 4, 5)),
        CONSTRAINT [CK_Programmes_Dates] CHECK ([EndsAtUtc] >= [StartsAtUtc]),
        CONSTRAINT [CK_Programmes_TargetAmount] CHECK ([TargetAmount] IS NULL OR [TargetAmount] > 0),
        CONSTRAINT [CK_Programmes_Currency] CHECK ([Currency] COLLATE Latin1_General_100_BIN2 = 'VND'),
        CONSTRAINT [CK_Programmes_DonationWindow] CHECK ((
                [DonationOpensAtUtc] IS NULL AND [DonationClosesAtUtc] IS NULL
            ) OR (
                [DonationOpensAtUtc] IS NOT NULL
                AND [DonationClosesAtUtc] IS NOT NULL
                AND [DonationClosesAtUtc] > [DonationOpensAtUtc]
            )),
        CONSTRAINT [CK_Programmes_FundraisingConfig] CHECK ([AcceptsDonations] = 0 OR (
                [DonationOpensAtUtc] IS NOT NULL
                AND [DonationClosesAtUtc] IS NOT NULL
                AND [TargetAmount] IS NOT NULL AND [TargetAmount] > 0
            ))
    );

    -- 06. ProgrammeRegistrations
    -- Status: 1=Pending, 2=Approved, 3=Rejected, 4=Cancelled.
    CREATE TABLE [dbo].[ProgrammeRegistrations]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [ProgrammeId] int NOT NULL,
        [UserId] int NOT NULL,
        [Message] nvarchar(500) NULL,
        [Status] tinyint NOT NULL CONSTRAINT [DF_ProgrammeRegistrations_Status] DEFAULT (1),
        [ReviewedByUserId] int NULL,
        [ReviewedAtUtc] datetime2(3) NULL,
        [RegisteredAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ProgrammeRegistrations_RegisteredAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProgrammeRegistrations] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_ProgrammeRegistrations_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_ProgrammeRegistrations_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_ProgrammeRegistrations_ProgrammeId] FOREIGN KEY ([ProgrammeId])
            REFERENCES [dbo].[Programmes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_ProgrammeRegistrations_Status] CHECK ([Status] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_ProgrammeRegistrations_ReviewPair] CHECK ((
                [ReviewedByUserId] IS NULL AND [ReviewedAtUtc] IS NULL
            ) OR (
                [ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL
            )),
        CONSTRAINT [CK_ProgrammeRegistrations_DecisionReview] CHECK ([Status] NOT IN (2, 3) OR ([ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL))
    );

    -- 07. ProgrammeUpdates
    -- UpdateType: 1=Progress, 2=Result.
    CREATE TABLE [dbo].[ProgrammeUpdates]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [ProgrammeId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [UpdateType] tinyint NOT NULL CONSTRAINT [DF_ProgrammeUpdates_UpdateType] DEFAULT (1),
        [IsPublished] bit NOT NULL CONSTRAINT [DF_ProgrammeUpdates_IsPublished] DEFAULT (0),
        [PublishedAtUtc] datetime2(3) NULL,
        [CreatedByUserId] int NOT NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ProgrammeUpdates_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProgrammeUpdates] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_ProgrammeUpdates_ProgrammeId] FOREIGN KEY ([ProgrammeId])
            REFERENCES [dbo].[Programmes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_ProgrammeUpdates_CreatedByUserId] FOREIGN KEY ([CreatedByUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_ProgrammeUpdates_Title] CHECK (LEN(LTRIM(RTRIM([Title]))) > 0),
        CONSTRAINT [CK_ProgrammeUpdates_UpdateType] CHECK ([UpdateType] IN (1, 2)),
        CONSTRAINT [CK_ProgrammeUpdates_PublishedAt] CHECK ([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)
    );

    -- 08. GalleryImages
    CREATE TABLE [dbo].[GalleryImages]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [ProgrammeId] int NULL,
        [ProgrammeUpdateId] int NULL,
        [ImageUrl] nvarchar(500) NOT NULL,
        [Caption] nvarchar(300) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_GalleryImages_DisplayOrder] DEFAULT (0),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_GalleryImages_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_GalleryImages] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_GalleryImages_ProgrammeUpdateId] FOREIGN KEY ([ProgrammeUpdateId])
            REFERENCES [dbo].[ProgrammeUpdates] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_GalleryImages_ProgrammeId] FOREIGN KEY ([ProgrammeId])
            REFERENCES [dbo].[Programmes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_GalleryImages_Owner] CHECK ((
                [ProgrammeId] IS NOT NULL AND [ProgrammeUpdateId] IS NULL
            ) OR (
                [ProgrammeId] IS NULL AND [ProgrammeUpdateId] IS NOT NULL
            )),
        CONSTRAINT [CK_GalleryImages_ImageUrl] CHECK (LEN(LTRIM(RTRIM([ImageUrl]))) > 0),
        CONSTRAINT [CK_GalleryImages_DisplayOrder] CHECK ([DisplayOrder] >= 0)
    );

    -- 09. Donations
    -- Status: 1=Pending, 2=Paid, 3=Cancelled, 4=Expired.
    CREATE TABLE [dbo].[Donations]
    (
        [Id] bigint IDENTITY(1,1) NOT NULL,
        [DonationCode] varchar(32) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT [DF_Donations_DonationCode] DEFAULT (REPLACE(CONVERT(varchar(36), NEWID()), '-', '')),
        [UserId] int NULL,
        [ProgrammeId] int NULL,
        [GeneralCauseId] int NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] char(3) NOT NULL CONSTRAINT [DF_Donations_Currency] DEFAULT ('VND'),
        [Message] nvarchar(500) NULL,
        [IsAnonymous] bit NOT NULL CONSTRAINT [DF_Donations_IsAnonymous] DEFAULT (0),
        [Status] tinyint NOT NULL CONSTRAINT [DF_Donations_Status] DEFAULT (1),
        [IdempotencyKey] varchar(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [RequestHash] char(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [ExpiresAtUtc] datetime2(3) NULL,
        [PaidAtUtc] datetime2(3) NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Donations_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [DonorName] nvarchar(150) NOT NULL,
        [DonorEmail] nvarchar(254) NOT NULL,
        [GuestCheckoutHash] char(64) COLLATE Latin1_General_100_BIN2 NULL,
        [GuestAccessTokenHash] char(64) COLLATE Latin1_General_100_BIN2 NULL,
        [GuestAccessExpiresAtUtc] datetime2(3) NULL,
        [ReceiptEmailStatus] varchar(16) NULL,
        [ReceiptEmailSentAtUtc] datetime2(3) NULL,
        [ReceiptEmailLeaseUntilUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Donations] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_Donations_GeneralCauseId] FOREIGN KEY ([GeneralCauseId])
            REFERENCES [dbo].[Causes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_Donations_ProgrammeId] FOREIGN KEY ([ProgrammeId])
            REFERENCES [dbo].[Programmes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_Donations_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_Donations_Target] CHECK ((
                [ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL
            ) OR (
                [ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL
            )),
        CONSTRAINT [CK_Donations_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_Donations_Currency] CHECK ([Currency] COLLATE Latin1_General_100_BIN2 = 'VND'),
        CONSTRAINT [CK_Donations_Status] CHECK ([Status] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_Donations_Code] CHECK (LEN(LTRIM(RTRIM([DonationCode]))) > 0),
        CONSTRAINT [CK_Donations_IdempotencyKey] CHECK (LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0),
        CONSTRAINT [CK_Donations_RequestHash] CHECK (LEN([RequestHash]) = 64 AND [RequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%'),
        CONSTRAINT [CK_Donations_PaidAt] CHECK ((
                [Status] = 2 AND [PaidAtUtc] IS NOT NULL
            ) OR (
                [Status] <> 2 AND [PaidAtUtc] IS NULL
            )),
        CONSTRAINT [CK_Donations_PaidTime] CHECK ([PaidAtUtc] IS NULL OR [PaidAtUtc] >= [CreatedAtUtc]),
        CONSTRAINT [CK_Donations_DonorSnapshot] CHECK (LEN(LTRIM(RTRIM([DonorName]))) > 0 AND LEN(LTRIM(RTRIM([DonorEmail]))) > 0),
        CONSTRAINT [CK_Donations_GuestAccess] CHECK (([UserId] IS NOT NULL AND [GuestCheckoutHash] IS NULL AND [GuestAccessTokenHash] IS NULL AND [GuestAccessExpiresAtUtc] IS NULL) OR ([UserId] IS NULL AND [GuestCheckoutHash] IS NOT NULL AND [GuestAccessTokenHash] IS NOT NULL AND [GuestAccessExpiresAtUtc] IS NOT NULL AND [GuestAccessExpiresAtUtc] > [CreatedAtUtc])),
        CONSTRAINT [CK_Donations_GuestHashes] CHECK (([GuestCheckoutHash] IS NULL OR (LEN([GuestCheckoutHash]) = 64 AND [GuestCheckoutHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-F]%')) AND ([GuestAccessTokenHash] IS NULL OR (LEN([GuestAccessTokenHash]) = 64 AND [GuestAccessTokenHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-F]%'))),
        CONSTRAINT [CK_Donations_ReceiptEmail] CHECK ([ReceiptEmailStatus] IS NULL OR [ReceiptEmailStatus] IN ('Pending','Sending','Sent','Failed')),
        CONSTRAINT [CK_Donations_Expiry] CHECK ([ExpiresAtUtc] IS NULL OR [ExpiresAtUtc] > [CreatedAtUtc])
    );

    -- 10. PaymentTransactions
    -- Status: 1=Created, 2=Processing, 3=Succeeded, 4=Failed, 5=Cancelled.
    CREATE TABLE [dbo].[PaymentTransactions]
    (
        [Id] bigint IDENTITY(1,1) NOT NULL,
        [DonationId] bigint NOT NULL,
        [TransactionCode] varchar(40) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT [DF_PaymentTransactions_TransactionCode] DEFAULT ('TX-' + REPLACE(CONVERT(varchar(36), NEWID()), '-', '')),
        [Provider] varchar(32) NOT NULL CONSTRAINT [DF_PaymentTransactions_Provider] DEFAULT ('Mock'),
        [ProviderReference] varchar(128) COLLATE Latin1_General_100_BIN2 NULL,
        [IdempotencyKey] varchar(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] char(3) NOT NULL CONSTRAINT [DF_PaymentTransactions_Currency] DEFAULT ('VND'),
        [Status] tinyint NOT NULL CONSTRAINT [DF_PaymentTransactions_Status] DEFAULT (1),
        [CardBrand] varchar(24) NULL,
        [CardLast4] char(4) NULL,
        [FailureCode] varchar(64) NULL,
        [FailureReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_PaymentTransactions_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [CompletedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_PaymentTransactions_DonationId] FOREIGN KEY ([DonationId])
            REFERENCES [dbo].[Donations] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_PaymentTransactions_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_PaymentTransactions_Currency] CHECK ([Currency] COLLATE Latin1_General_100_BIN2 = 'VND'),
        CONSTRAINT [CK_PaymentTransactions_Status] CHECK ([Status] IN (1, 2, 3, 4, 5)),
        CONSTRAINT [CK_PaymentTransactions_Code] CHECK (LEN(LTRIM(RTRIM([TransactionCode]))) > 0),
        CONSTRAINT [CK_PaymentTransactions_Provider] CHECK (LEN(LTRIM(RTRIM([Provider]))) > 0),
        CONSTRAINT [CK_PaymentTransactions_IdempotencyKey] CHECK (LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0),
        CONSTRAINT [CK_PaymentTransactions_ProviderReference] CHECK ([ProviderReference] IS NULL OR LEN(LTRIM(RTRIM([ProviderReference]))) > 0),
        CONSTRAINT [CK_PaymentTransactions_Completion] CHECK ((
                [Status] IN (1, 2) AND [CompletedAtUtc] IS NULL
            ) OR (
                [Status] IN (3, 4, 5) AND [CompletedAtUtc] IS NOT NULL
            )),
        CONSTRAINT [CK_PaymentTransactions_CompletionTime] CHECK ([CompletedAtUtc] IS NULL OR [CompletedAtUtc] >= [CreatedAtUtc]),
        CONSTRAINT [CK_PaymentTransactions_SuccessReference] CHECK ([Status] <> 3 OR [ProviderReference] IS NOT NULL),
        CONSTRAINT [CK_PaymentTransactions_CardLast4] CHECK ([CardLast4] IS NULL OR (LEN([CardLast4]) = 4 AND [CardLast4] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'))
    );

    -- 11. SupportQueries
    -- Status: 1=Open, 2=InProgress, 3=Resolved, 4=Closed.
    CREATE TABLE [dbo].[SupportQueries]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [UserId] int NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Content] nvarchar(4000) NOT NULL,
        [Status] tinyint NOT NULL CONSTRAINT [DF_SupportQueries_Status] DEFAULT (1),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_SupportQueries_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SupportQueries] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_SupportQueries_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_SupportQueries_Status] CHECK ([Status] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_SupportQueries_Subject] CHECK (LEN(LTRIM(RTRIM([Subject]))) > 0),
        CONSTRAINT [CK_SupportQueries_Content] CHECK (LEN(LTRIM(RTRIM([Content]))) > 0)
    );

    -- 12. QueryReplies
    CREATE TABLE [dbo].[QueryReplies]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [QueryId] int NOT NULL,
        [SenderUserId] int NOT NULL,
        [Content] nvarchar(4000) NOT NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_QueryReplies_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_QueryReplies] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_QueryReplies_QueryId] FOREIGN KEY ([QueryId])
            REFERENCES [dbo].[SupportQueries] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_QueryReplies_SenderUserId] FOREIGN KEY ([SenderUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_QueryReplies_Content] CHECK (LEN(LTRIM(RTRIM([Content]))) > 0)
    );

    -- 13. Invitations
    -- SendStatus: 1=Pending, 2=Sending, 3=Sent, 4=Failed.
    CREATE TABLE [dbo].[Invitations]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [SenderUserId] int NOT NULL,
        [RecipientEmail] nvarchar(254) NOT NULL,
        [ProgrammeId] int NULL,
        [Message] nvarchar(1000) NULL,
        [SendStatus] tinyint NOT NULL CONSTRAINT [DF_Invitations_SendStatus] DEFAULT (1),
        [AttemptCount] int NOT NULL CONSTRAINT [DF_Invitations_AttemptCount] DEFAULT (0),
        [LastError] nvarchar(500) NULL,
        [NextAttemptAtUtc] datetime2(3) NULL,
        [SentAtUtc] datetime2(3) NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Invitations_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Invitations] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_Invitations_SenderUserId] FOREIGN KEY ([SenderUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [FK_Invitations_ProgrammeId] FOREIGN KEY ([ProgrammeId])
            REFERENCES [dbo].[Programmes] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_Invitations_SendStatus] CHECK ([SendStatus] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_Invitations_RecipientEmail] CHECK (LEN(LTRIM(RTRIM([RecipientEmail]))) > 0),
        CONSTRAINT [CK_Invitations_AttemptCount] CHECK ([AttemptCount] >= 0),
        CONSTRAINT [CK_Invitations_SentAt] CHECK ([SendStatus] <> 3 OR [SentAtUtc] IS NOT NULL)
    );

    -- 14. ContentPages
    CREATE TABLE [dbo].[ContentPages]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Slug] varchar(160) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [IsPublished] bit NOT NULL CONSTRAINT [DF_ContentPages_IsPublished] DEFAULT (0),
        [PublishedAtUtc] datetime2(3) NULL,
        [UpdatedByUserId] int NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ContentPages_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ContentPages] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_ContentPages_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT [CK_ContentPages_Slug] CHECK (LEN(LTRIM(RTRIM([Slug]))) > 0),
        CONSTRAINT [CK_ContentPages_Title] CHECK (LEN(LTRIM(RTRIM([Title]))) > 0),
        CONSTRAINT [CK_ContentPages_PublishedAt] CHECK ([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)
    );

    -- 15. TeamMembers
    CREATE TABLE [dbo].[TeamMembers]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Position] nvarchar(100) NOT NULL,
        [Bio] nvarchar(2000) NULL,
        [PhotoUrl] nvarchar(500) NULL,
        [DisplayOrder] int NOT NULL CONSTRAINT [DF_TeamMembers_DisplayOrder] DEFAULT (0),
        [IsActive] bit NOT NULL CONSTRAINT [DF_TeamMembers_IsActive] DEFAULT (1),
        [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_TeamMembers_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(3) NULL,
        CONSTRAINT [PK_TeamMembers] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_TeamMembers_FullName] CHECK (LEN(LTRIM(RTRIM([FullName]))) > 0),
        CONSTRAINT [CK_TeamMembers_DisplayOrder] CHECK ([DisplayOrder] >= 0)
    );

    -- 16. SiteSettings
    CREATE TABLE [dbo].[SiteSettings]
    (
        [Id] tinyint NOT NULL CONSTRAINT [DF_SiteSettings_Id] DEFAULT (1),
        [SiteName] nvarchar(150) NOT NULL,
        [LogoUrl] nvarchar(500) NULL,
        [ContactEmail] nvarchar(254) NOT NULL,
        [Phone] varchar(25) NULL,
        [Address] nvarchar(300) NULL,
        [ContactContent] nvarchar(2000) NULL,
        [DefaultCurrency] char(3) NOT NULL CONSTRAINT [DF_SiteSettings_DefaultCurrency] DEFAULT ('VND'),
        [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_SiteSettings_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SiteSettings] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_SiteSettings_Singleton] CHECK ([Id] = 1),
        CONSTRAINT [CK_SiteSettings_SiteName] CHECK (LEN(LTRIM(RTRIM([SiteName]))) > 0),
        CONSTRAINT [CK_SiteSettings_ContactEmail] CHECK (LEN(LTRIM(RTRIM([ContactEmail]))) > 0),
        CONSTRAINT [CK_SiteSettings_Currency] CHECK ([DefaultCurrency] COLLATE Latin1_General_100_BIN2 = 'VND')
    );

    -- Indexes: uniqueness, idempotency, payment concurrency and read queries.
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Ngos_Slug]
        ON [dbo].[Ngos] ([Slug] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_Causes_Slug]
        ON [dbo].[Causes] ([Slug] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_Users_NormalizedEmail]
        ON [dbo].[Users] ([NormalizedEmail] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_Programmes_Slug]
        ON [dbo].[Programmes] ([Slug] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_Donations_DonationCode]
        ON [dbo].[Donations] ([DonationCode] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_ContentPages_Slug]
        ON [dbo].[ContentPages] ([Slug] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_PaymentTransactions_TransactionCode]
        ON [dbo].[PaymentTransactions] ([TransactionCode] ASC);

    CREATE NONCLUSTERED INDEX [IX_Programmes_Status_StartsAtUtc]
        ON [dbo].[Programmes] ([Status] ASC, [StartsAtUtc] ASC, [Id] ASC);

    CREATE NONCLUSTERED INDEX [IX_Programmes_NgoId_Status]
        ON [dbo].[Programmes] ([NgoId] ASC, [Status] ASC, [StartsAtUtc] ASC, [Id] ASC);

    CREATE NONCLUSTERED INDEX [IX_Programmes_CauseId_Status]
        ON [dbo].[Programmes] ([CauseId] ASC, [Status] ASC, [StartsAtUtc] ASC, [Id] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_ProgrammeRegistrations_ProgrammeId_UserId]
        ON [dbo].[ProgrammeRegistrations] ([ProgrammeId] ASC, [UserId] ASC);

    CREATE NONCLUSTERED INDEX [IX_ProgrammeRegistrations_UserId_RegisteredAtUtc]
        ON [dbo].[ProgrammeRegistrations] ([UserId] ASC, [RegisteredAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_ProgrammeUpdates_ProgrammeId_Publication]
        ON [dbo].[ProgrammeUpdates] ([ProgrammeId] ASC, [IsPublished] ASC, [PublishedAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_GalleryImages_ProgrammeId_DisplayOrder]
        ON [dbo].[GalleryImages] ([ProgrammeId] ASC, [DisplayOrder] ASC, [Id] ASC)
        WHERE [ProgrammeId] IS NOT NULL;

    CREATE NONCLUSTERED INDEX [IX_GalleryImages_ProgrammeUpdateId_DisplayOrder]
        ON [dbo].[GalleryImages] ([ProgrammeUpdateId] ASC, [DisplayOrder] ASC, [Id] ASC)
        WHERE [ProgrammeUpdateId] IS NOT NULL;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_Donations_UserId_IdempotencyKey]
        ON [dbo].[Donations] ([UserId] ASC, [IdempotencyKey] ASC) WHERE [UserId] IS NOT NULL;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_Donations_GuestCheckout_IdempotencyKey]
        ON [dbo].[Donations] ([GuestCheckoutHash] ASC, [IdempotencyKey] ASC) WHERE [GuestCheckoutHash] IS NOT NULL;

    CREATE NONCLUSTERED INDEX [IX_Donations_UserId_CreatedAtUtc]
        ON [dbo].[Donations] ([UserId] ASC, [CreatedAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_Donations_Paid_ProgrammeId_UserId]
        ON [dbo].[Donations] ([ProgrammeId] ASC, [UserId] ASC)
        INCLUDE ([Amount])
        WHERE [Status] = 2 AND [ProgrammeId] IS NOT NULL;

    CREATE NONCLUSTERED INDEX [IX_Donations_GeneralCauseId_Status]
        ON [dbo].[Donations] ([GeneralCauseId] ASC, [Status] ASC)
        INCLUDE ([Amount], [UserId])
        WHERE [GeneralCauseId] IS NOT NULL;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_PaymentTransactions_DonationId_IdempotencyKey]
        ON [dbo].[PaymentTransactions] ([DonationId] ASC, [IdempotencyKey] ASC);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_PaymentTransactions_Provider_Reference]
        ON [dbo].[PaymentTransactions] ([Provider] ASC, [ProviderReference] ASC)
        WHERE [ProviderReference] IS NOT NULL;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_PaymentTransactions_OneSuccessPerDonation]
        ON [dbo].[PaymentTransactions] ([DonationId] ASC)
        WHERE [Status] = 3;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_PaymentTransactions_OneOpenAttemptPerDonation]
        ON [dbo].[PaymentTransactions] ([DonationId] ASC)
        WHERE [CompletedAtUtc] IS NULL;

    CREATE NONCLUSTERED INDEX [IX_PaymentTransactions_DonationId_CreatedAtUtc]
        ON [dbo].[PaymentTransactions] ([DonationId] ASC, [CreatedAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_SupportQueries_UserId_CreatedAtUtc]
        ON [dbo].[SupportQueries] ([UserId] ASC, [CreatedAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_SupportQueries_Status_CreatedAtUtc]
        ON [dbo].[SupportQueries] ([Status] ASC, [CreatedAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_QueryReplies_QueryId_CreatedAtUtc]
        ON [dbo].[QueryReplies] ([QueryId] ASC, [CreatedAtUtc] ASC, [Id] ASC);

    CREATE NONCLUSTERED INDEX [IX_Invitations_SenderUserId_CreatedAtUtc]
        ON [dbo].[Invitations] ([SenderUserId] ASC, [CreatedAtUtc] DESC, [Id] DESC);

    CREATE NONCLUSTERED INDEX [IX_Invitations_SendStatus_NextAttemptAtUtc]
        ON [dbo].[Invitations] ([SendStatus] ASC, [NextAttemptAtUtc] ASC, [Id] ASC);

    -- -----------------------------------------------------------------------
    -- Reference and clearly labeled demonstration data. No financial balances.
    -- -----------------------------------------------------------------------
    DECLARE @NowUtc datetime2(3) = SYSUTCDATETIME();

    INSERT INTO [dbo].[Causes] ([Name], [Slug], [Description], [DisplayOrder])
    VALUES
        (N'Trẻ em', 'children', N'Hỗ trợ chăm sóc và bảo vệ trẻ em.', 10),
        (N'Người khuyết tật', 'disabled', N'Hỗ trợ tiếp cận dịch vụ và hòa nhập cộng đồng.', 20),
        (N'Giáo dục', 'education', N'Học bổng, dụng cụ học tập và cơ hội học tập.', 30),
        (N'Người cao tuổi', 'elderly', N'Chăm sóc và hỗ trợ người cao tuổi.', 40),
        (N'Việc làm', 'employment', N'Đào tạo kỹ năng và hỗ trợ sinh kế.', 50),
        (N'Môi trường', 'environment', N'Bảo vệ môi trường và phát triển bền vững.', 60),
        (N'Sức khỏe', 'health', N'Hỗ trợ chăm sóc sức khỏe cộng đồng.', 70),
        (N'Phụ nữ', 'women', N'Hỗ trợ sức khỏe, sinh kế và cơ hội cho phụ nữ.', 80),
        (N'Thanh niên', 'youth', N'Phát triển kỹ năng và hoạt động cộng đồng cho thanh niên.', 90);

    INSERT INTO [dbo].[Ngos] ([Name], [Slug], [Description], [Email])
    VALUES
        (N'NGO Giáo dục Mẫu', 'ngo-giao-duc-mau',
         N'Tổ chức minh họa phục vụ phát triển và kiểm thử, không phải hồ sơ NGO thật.',
         N'education@example.invalid'),
        (N'NGO Sức khỏe Mẫu', 'ngo-suc-khoe-mau',
         N'Tổ chức minh họa phục vụ phát triển và kiểm thử, không phải hồ sơ NGO thật.',
         N'health@example.invalid');

    INSERT INTO [dbo].[Programmes]
        ([NgoId], [CauseId], [Title], [Slug], [Description], [Location],
         [StartsAtUtc], [EndsAtUtc], [Status], [AcceptsDonations],
         [DonationOpensAtUtc], [DonationClosesAtUtc], [TargetAmount], [Currency])
    SELECT n.[Id], c.[Id], N'Tiếp bước đến trường — chương trình mẫu',
           'tiep-buoc-den-truong-mau',
           N'Dữ liệu minh họa: hỗ trợ học tập. Chưa phát sinh quyên góp hay kết quả thực tế.',
           N'Địa điểm minh họa', DATEADD(DAY, 14, @NowUtc), DATEADD(DAY, 15, @NowUtc),
           2, 1, @NowUtc, DATEADD(DAY, 13, @NowUtc), 50000000.00, 'VND'
    FROM [dbo].[Ngos] AS n CROSS JOIN [dbo].[Causes] AS c
    WHERE n.[Slug] = 'ngo-giao-duc-mau' AND c.[Slug] = 'education';

    INSERT INTO [dbo].[Programmes]
        ([NgoId], [CauseId], [Title], [Slug], [Description], [Location],
         [StartsAtUtc], [EndsAtUtc], [Status], [AcceptsDonations],
         [DonationOpensAtUtc], [DonationClosesAtUtc], [TargetAmount], [Currency])
    SELECT n.[Id], c.[Id], N'Sức khỏe cộng đồng — chương trình mẫu',
           'suc-khoe-cong-dong-mau',
           N'Dữ liệu minh họa: hoạt động chăm sóc sức khỏe. Chưa có giao dịch thực tế.',
           N'Địa điểm minh họa', DATEADD(DAY, 21, @NowUtc), DATEADD(DAY, 22, @NowUtc),
           2, 1, @NowUtc, DATEADD(DAY, 20, @NowUtc), 30000000.00, 'VND'
    FROM [dbo].[Ngos] AS n CROSS JOIN [dbo].[Causes] AS c
    WHERE n.[Slug] = 'ngo-suc-khoe-mau' AND c.[Slug] = 'health';

    INSERT INTO [dbo].[ContentPages] ([Slug], [Title], [Body], [IsPublished], [PublishedAtUtc])
    VALUES
        ('about-us', N'About us', N'Nội dung mẫu — giới thiệu GIVE-AID. Admin cần biên tập trước khi công bố thực tế.', 1, @NowUtc),
        ('what-we-do', N'What we do', N'Nội dung mẫu — các hoạt động của nền tảng và NGO liên kết.', 1, @NowUtc),
        ('our-mission', N'Our mission', N'Nội dung mẫu — sứ mệnh hỗ trợ cộng đồng.', 1, @NowUtc),
        ('our-team', N'Our team', N'Nội dung mẫu — danh sách đội ngũ được quản lý tại TeamMembers.', 1, @NowUtc),
        ('career-with-us', N'Career with us', N'Nội dung mẫu — thông tin cơ hội tham gia và làm việc.', 1, @NowUtc),
        ('our-achievements', N'Our achievements', N'Nội dung mẫu — chỉ công bố thành tựu sau khi có minh chứng.', 1, @NowUtc),
        ('our-supporters', N'Our supporters', N'Nội dung mẫu — các đơn vị và cá nhân đồng hành.', 1, @NowUtc),
        ('read-about-us', N'Read About us', N'Nội dung mẫu — các thông tin giới thiệu khác.', 1, @NowUtc),
        ('help-centre', N'Help Centre', N'Nội dung mẫu — hướng dẫn sử dụng và gửi câu hỏi hỗ trợ.', 1, @NowUtc),
        ('contact-us', N'Contact Us', N'Nội dung mẫu — thông tin liên hệ được cấu hình tại SiteSettings.', 1, @NowUtc);

    INSERT INTO [dbo].[SiteSettings]
        ([Id], [SiteName], [ContactEmail], [ContactContent], [DefaultCurrency])
    VALUES
        (1, N'GIVE-AID', N'contact@example.invalid',
         N'Cấu hình mẫu: thay email, số điện thoại và địa chỉ trước khi sử dụng thực tế.', 'VND');

    -- Deployment self-checks. They execute only when you run this script on SQL Server.
    IF (SELECT COUNT(*) FROM sys.tables WHERE [is_ms_shipped] = 0) <> 16
        THROW 51003, N'Số lượng bảng không đúng 16. Rollback khởi tạo.', 1;

    IF (SELECT COUNT(*) FROM sys.foreign_keys WHERE [is_ms_shipped] = 0) <> 19
        THROW 51004, N'Số lượng foreign key không đúng 19. Rollback khởi tạo.', 1;

    IF (SELECT COUNT(*) FROM sys.columns AS c
        INNER JOIN sys.tables AS t ON t.[object_id] = c.[object_id]
        WHERE t.[is_ms_shipped] = 0) <> 176
        THROW 51005, N'Số lượng cột không khớp ERD (176). Rollback khởi tạo.', 1;

    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [is_disabled] = 1 OR [is_not_trusted] = 1)
       OR EXISTS (SELECT 1 FROM sys.check_constraints WHERE [is_disabled] = 1 OR [is_not_trusted] = 1)
        THROW 51006, N'Có constraint bị vô hiệu hoặc không trusted. Rollback khởi tạo.', 1;

    IF (SELECT COUNT(*) FROM [dbo].[Causes]) <> 9
       OR (SELECT COUNT(*) FROM [dbo].[Ngos]) <> 2
       OR (SELECT COUNT(*) FROM [dbo].[Programmes]) <> 2
       OR (SELECT COUNT(*) FROM [dbo].[ContentPages]) <> 10
       OR (SELECT COUNT(*) FROM [dbo].[SiteSettings]) <> 1
        THROW 51007, N'Dữ liệu khởi tạo không đầy đủ. Rollback khởi tạo.', 1;

    COMMIT TRANSACTION;

    PRINT N'Khởi tạo GiveAidDB thành công: 16 bảng, 176 cột, 19 foreign key.';
    PRINT N'Chưa có tài khoản đăng nhập. Tạo tài khoản bằng backend với mật khẩu được hash.';

    SELECT t.[name] AS [TableName], COUNT(c.[column_id]) AS [ColumnCount]
    FROM sys.tables AS t
    INNER JOIN sys.columns AS c ON c.[object_id] = t.[object_id]
    WHERE t.[is_ms_shipped] = 0
    GROUP BY t.[name]
    ORDER BY t.[name];
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
TRUY VẤN THAM KHẢO (bỏ comment khi cần; không tạo bảng tổng hợp dư thừa)

-- Tiến độ gây quỹ: chỉ khoản Paid và chỉ tiền trực tiếp của chương trình.
-- DonorCount đếm người dùng khác nhau, kể cả người chọn ẩn tên công khai.
SELECT p.[Id], p.[Title], p.[TargetAmount], p.[Currency],
       COALESCE(a.[RaisedAmount], CONVERT(decimal(38,2), 0)) AS [RaisedAmount],
       COALESCE(a.[DonorCount], 0) AS [DonorCount],
       CAST(CASE WHEN p.[TargetAmount] > 0
            THEN COALESCE(a.[RaisedAmount], 0) * 100.0 / p.[TargetAmount]
            ELSE NULL END AS decimal(19,2)) AS [ProgressPercent]
FROM [dbo].[Programmes] AS p
LEFT JOIN (
    SELECT [ProgrammeId], SUM([Amount]) AS [RaisedAmount],
           COUNT(DISTINCT [UserId]) AS [DonorCount]
    FROM [dbo].[Donations]
    WHERE [Status] = 2 AND [ProgrammeId] IS NOT NULL
    GROUP BY [ProgrammeId]
) AS a ON a.[ProgrammeId] = p.[Id];

-- Thay giá trị đầu vào bằng user đã được xác thực trong backend.
-- Backend phải tự lấy UserId từ session/JWT, không tin UserId do client gửi.
DECLARE @UserId int = 1;
SELECT TOP (20) d.[Id], d.[DonationCode], d.[Amount], d.[Currency], d.[Status],
       d.[CreatedAtUtc], d.[PaidAtUtc], p.[Title] AS [ProgrammeTitle],
       c.[Name] AS [GeneralCauseName]
FROM [dbo].[Donations] AS d
LEFT JOIN [dbo].[Programmes] AS p ON p.[Id] = d.[ProgrammeId]
LEFT JOIN [dbo].[Causes] AS c ON c.[Id] = d.[GeneralCauseId]
WHERE d.[UserId] = @UserId
ORDER BY d.[CreatedAtUtc] DESC, d.[Id] DESC;

-- Backup riêng ra đường dẫn hợp lệ mà dịch vụ SQL Server có quyền ghi.
-- Backup database không bao gồm các ảnh/tệp nằm ngoài DB.
-- Không tự động chạy lệnh backup trong script khởi tạo này.
*/
