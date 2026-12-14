# Database reference — SQL Server

Schema hiện hành 2026-11-17 có 23 bảng / 272 cột / 34 FK / 76 CHECK / 38 NC index.
Editor thêm Summary/BodyHtml và ArticleImages: [ARTICLE_EDITOR](ARTICLE_EDITOR_20261117.md).
Xem [DATABASE_COMPLETION](DATABASE_COMPLETION.md) cho 6 bảng, snapshot bên nhận,
USD và hai migration mới. Chi tiết dưới đây bảo tồn baseline cũ để đối chiếu.

Schema baseline sau GuestDonations (lịch sử): **16 bảng, 184 cột, 19 FK, 70 CHECK, 30 NC index**.
SQL reference chứa CHECK/default/index/seed chi tiết. `?` nghĩa nullable.
Ngos và Partners độc lập. PK identity trừ SiteSettings.Id là singleton (CHECK Id=1).

## Ngos

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `Name` | `nvarchar(150)` | — |
| `Slug` | `varchar(160)` | UQ |
| `Description` | `nvarchar(max) ?` | — |
| `LogoUrl` | `nvarchar(500) ?` | — |
| `Email` | `nvarchar(254) ?` | — |
| `Phone` | `varchar(25) ?` | — |
| `Address` | `nvarchar(300) ?` | — |
| `WebsiteUrl` | `nvarchar(500) ?` | — |
| `IsActive` | `bit` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |

## Causes

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `Name` | `nvarchar(100)` | — |
| `Slug` | `varchar(120)` | UQ |
| `Description` | `nvarchar(1000) ?` | — |
| `ImageUrl` | `nvarchar(500) ?` | — |
| `DisplayOrder` | `int` | — |
| `IsActive` | `bit` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |

## Users

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `FullName` | `nvarchar(150)` | — |
| `Email` | `nvarchar(254)` | — |
| `NormalizedEmail` | `nvarchar(254)` | UQ |
| `PasswordHash` | `varchar(512)` | — |
| `Phone` | `varchar(25) ?` | — |
| `Occupation` | `nvarchar(100) ?` | — |
| `OrganizationName` | `nvarchar(150) ?` | — |
| `Role` | `tinyint` | — |
| `IsActive` | `bit` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## Partners

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `Name` | `nvarchar(150)` | — |
| `LogoUrl` | `nvarchar(500) ?` | — |
| `WebsiteUrl` | `nvarchar(500) ?` | — |
| `Description` | `nvarchar(1000) ?` | — |
| `DisplayOrder` | `int` | — |
| `IsActive` | `bit` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |

## Programmes

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `NgoId` | `int` | FK |
| `CauseId` | `int` | FK |
| `Title` | `nvarchar(200)` | — |
| `Slug` | `varchar(220)` | UQ |
| `Description` | `nvarchar(max)` | — |
| `CoverImageUrl` | `nvarchar(500) ?` | — |
| `Location` | `nvarchar(300) ?` | — |
| `StartsAtUtc` | `datetime2(3)` | — |
| `EndsAtUtc` | `datetime2(3)` | — |
| `Status` | `tinyint` | — |
| `AcceptsDonations` | `bit` | — |
| `DonationOpensAtUtc` | `datetime2(3) ?` | — |
| `DonationClosesAtUtc` | `datetime2(3) ?` | — |
| `TargetAmount` | `decimal(18,2) ?` | — |
| `Currency` | `char(3)` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## Donations

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `bigint` | PK |
| `DonationCode` | `varchar(32)` | UQ |
| `UserId` | `int ?` | FK, NULL cho khách |
| `DonorName` | `nvarchar(150)` | Snapshot |
| `DonorEmail` | `nvarchar(254)` | Snapshot, không định danh tài khoản |
| `GuestCheckoutHash` | `char(64) ?` | Scope hash; UQ cùng IdempotencyKey |
| `GuestAccessTokenHash` | `char(64) ?` | SHA-256, không raw token |
| `GuestAccessExpiresAtUtc` | `datetime2(3) ?` | Hạn capability |
| `ReceiptEmailStatus` | `varchar(16) ?` | Pending/Sending/Sent/Failed |
| `ReceiptEmailSentAtUtc` | `datetime2(3) ?` | Sau SMTP acceptance |
| `ReceiptEmailLeaseUntilUtc` | `datetime2(3) ?` | Khóa lượt gửi ngắn |
| `ProgrammeId` | `int ?` | FK |
| `GeneralCauseId` | `int ?` | FK |
| `Amount` | `decimal(18,2)` | — |
| `Currency` | `char(3)` | — |
| `Message` | `nvarchar(500) ?` | — |
| `IsAnonymous` | `bit` | — |
| `Status` | `tinyint` | — |
| `IdempotencyKey` | `varchar(64)` | — |
| `RequestHash` | `char(64)` | — |
| `ExpiresAtUtc` | `datetime2(3) ?` | — |
| `PaidAtUtc` | `datetime2(3) ?` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## Invitations

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `SenderUserId` | `int` | FK |
| `RecipientEmail` | `nvarchar(254)` | — |
| `ProgrammeId` | `int ?` | FK |
| `Message` | `nvarchar(1000) ?` | — |
| `SendStatus` | `tinyint` | — |
| `AttemptCount` | `int` | — |
| `LastError` | `nvarchar(500) ?` | — |
| `NextAttemptAtUtc` | `datetime2(3) ?` | — |
| `SentAtUtc` | `datetime2(3) ?` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |

## ContentPages

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `Slug` | `varchar(160)` | UQ |
| `Title` | `nvarchar(200)` | — |
| `Body` | `nvarchar(max)` | — |
| `IsPublished` | `bit` | — |
| `PublishedAtUtc` | `datetime2(3) ?` | — |
| `UpdatedByUserId` | `int ?` | FK |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## ProgrammeUpdates

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `ProgrammeId` | `int` | FK |
| `Title` | `nvarchar(200)` | — |
| `Content` | `nvarchar(max)` | — |
| `UpdateType` | `tinyint` | — |
| `IsPublished` | `bit` | — |
| `PublishedAtUtc` | `datetime2(3) ?` | — |
| `CreatedByUserId` | `int` | FK |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## PaymentTransactions

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `bigint` | PK |
| `DonationId` | `bigint` | FK |
| `TransactionCode` | `varchar(40)` | UQ |
| `Provider` | `varchar(32)` | — |
| `ProviderReference` | `varchar(128) ?` | — |
| `IdempotencyKey` | `varchar(64)` | — |
| `Amount` | `decimal(18,2)` | — |
| `Currency` | `char(3)` | — |
| `Status` | `tinyint` | — |
| `CardBrand` | `varchar(24) ?` | — |
| `CardLast4` | `char(4) ?` | — |
| `FailureCode` | `varchar(64) ?` | — |
| `FailureReason` | `nvarchar(500) ?` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `CompletedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## ProgrammeRegistrations

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `ProgrammeId` | `int` | FK |
| `UserId` | `int` | FK |
| `Message` | `nvarchar(500) ?` | — |
| `Status` | `tinyint` | — |
| `ReviewedByUserId` | `int ?` | FK |
| `ReviewedAtUtc` | `datetime2(3) ?` | — |
| `RegisteredAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## TeamMembers

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `FullName` | `nvarchar(150)` | — |
| `Position` | `nvarchar(100)` | — |
| `Bio` | `nvarchar(2000) ?` | — |
| `PhotoUrl` | `nvarchar(500) ?` | — |
| `DisplayOrder` | `int` | — |
| `IsActive` | `bit` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |

## GalleryImages

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `ProgrammeId` | `int ?` | FK |
| `ProgrammeUpdateId` | `int ?` | FK |
| `ImageUrl` | `nvarchar(500)` | — |
| `Caption` | `nvarchar(300) ?` | — |
| `DisplayOrder` | `int` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |

## SupportQueries

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `UserId` | `int` | FK |
| `Subject` | `nvarchar(200)` | — |
| `Content` | `nvarchar(4000)` | — |
| `Status` | `tinyint` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |
| `UpdatedAtUtc` | `datetime2(3) ?` | — |
| `RowVersion` | `rowversion` | — |

## QueryReplies

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `int` | PK |
| `QueryId` | `int` | FK |
| `SenderUserId` | `int` | FK |
| `Content` | `nvarchar(4000)` | — |
| `CreatedAtUtc` | `datetime2(3)` | — |

## SiteSettings

| Cột | SQL type / nullable | Key |
| --- | --- | --- |
| `Id` | `tinyint` | PK |
| `SiteName` | `nvarchar(150)` | — |
| `LogoUrl` | `nvarchar(500) ?` | — |
| `ContactEmail` | `nvarchar(254)` | — |
| `Phone` | `varchar(25) ?` | — |
| `Address` | `nvarchar(300) ?` | — |
| `ContactContent` | `nvarchar(2000) ?` | — |
| `DefaultCurrency` | `char(3)` | — |
| `UpdatedAtUtc` | `datetime2(3)` | — |
| `RowVersion` | `rowversion` | — |

## Foreign keys

| Bảng con / cột | Tham chiếu |
| --- | --- |
| `Programmes.NgoId` | `Ngos.Id` |
| `Donations.GeneralCauseId` | `Causes.Id` |
| `Invitations.SenderUserId` | `Users.Id` |
| `GalleryImages.ProgrammeUpdateId` | `ProgrammeUpdates.Id` |
| `Donations.ProgrammeId` | `Programmes.Id` |
| `QueryReplies.QueryId` | `SupportQueries.Id` |
| `PaymentTransactions.DonationId` | `Donations.Id` |
| `ProgrammeUpdates.ProgrammeId` | `Programmes.Id` |
| `Programmes.CauseId` | `Causes.Id` |
| `Donations.UserId` | `Users.Id` |
| `ContentPages.UpdatedByUserId` | `Users.Id` |
| `ProgrammeRegistrations.UserId` | `Users.Id` |
| `ProgrammeRegistrations.ReviewedByUserId` | `Users.Id` |
| `Invitations.ProgrammeId` | `Programmes.Id` |
| `GalleryImages.ProgrammeId` | `Programmes.Id` |
| `QueryReplies.SenderUserId` | `Users.Id` |
| `ProgrammeRegistrations.ProgrammeId` | `Programmes.Id` |
| `SupportQueries.UserId` | `Users.Id` |
| `ProgrammeUpdates.CreatedByUserId` | `Users.Id` |

## Quy tắc cần map rõ

- Donations: ProgrammeId XOR GeneralCauseId.
- Donation snapshot tên/email bắt buộc; guest phải có scope/access hash và expiry,
  account không có guest fields. User/key unique khi UserId non-NULL, guest scope/key
  unique khi GuestCheckoutHash non-NULL. Không dùng email làm ownership.
- GalleryImages: ProgrammeId XOR ProgrammeUpdateId.
- Payment: unique success theo DonationId; unique attempt còn mở; unique provider reference.
- Đọc enum codes, collation, CHECK, defaults và index cụ thể trong SQL reference.
- Registration unique (ProgrammeId, UserId). User.NormalizedEmail unique.
- Nhiều FK đến Users có vai trò khác nhau; cấu hình navigation tường minh và NO ACTION.
