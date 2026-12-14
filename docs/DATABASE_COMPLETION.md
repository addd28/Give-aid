# Bổ sung schema ngày 2026-11-17

Sau phần bổ sung dưới đây, migration CampaignArticleEditor thêm Summary/BodyHtml
và ArticleImages: hiện hành **23 bảng/272 cột/34 FK/76 CHECK/38 NC index**.
Xem [ARTICLE_EDITOR](ARTICLE_EDITOR_20261117.md). Số 22 bảng dưới đây là baseline
CompletionWorkflows/UsdSiteSettings, được giữ để đối chiếu lịch sử.

Yêu cầu mới thay giới hạn 16 bảng và tiền VND của bản MVP. SQL baseline
`database/reference/GiveAidDB_SQLServer.sql` và ERD cũ được giữ làm tham chiếu lịch sử.
Schema hiện hành từ EF migrations và `database/exports/GiveAidDB_Current.sql`:
**22 bảng nghiệp vụ, 265 cột, 32 FK, 76 CHECK, 36 nonclustered index**.
`__EFMigrationsHistory` không nằm trong các số đếm này.

## Hai migration mới

- `20261117125556_CompletionWorkflows`: thêm 6 bảng và 7 cột vào bảng cũ,
  mở CHECK tiền tệ cho USD/VND và CHECK đích nhận cho Give-AID trực tiếp.
- `20261117130905_UsdSiteSettings`: cho phép lưu USD trong thiết lập website.

Không đổi tên/ID, không xóa, chuyển tiền tệ hay quy đổi bất kỳ giao dịch cũ nào.
`Donations.IsGiveAidSupport` mặc định false, các trường snapshot mới nullable cho
bản ghi cũ. Chỉ luồng mới USD được phép tạo khi cấu hình mặc định; adapter mock
VND cũ chỉ còn dành cho kiểm thử hồi quy có opt-in `Payments:EnableLegacyMock`.

## Bảng mới và lý do

| Bảng | Khóa và dữ liệu chính | Lý do |
| --- | --- | --- |
| PaymentRecipients | int Id; Name nvarchar(150); ConfigurationKey nvarchar(64) unique; MerchantId nvarchar(128); NgoId nullable; IsGiveAid; IsApproved; RowVersion | Danh tính bên nhận đã duyệt và tham chiếu cấu hình backend. Không chứa Client Secret. Chỉ một bên nhận Give-AID. |
| CampaignPartners | PK (ProgrammeId, PartnerId); Role nvarchar(100); Description nvarchar(1000); DisplayOrder; IsConfirmed; LogoUseApproved; Evidence nvarchar(2000) | Quan hệ chiến dịch–đối tác; độc lập danh mục NGO. Căn cứ xác nhận chỉ Admin đọc. |
| FundEntries | int Id; ProgrammeId nullable; Kind; OccurredAtUtc; Title; Description; Amount decimal(18,2); Currency; ReportedBy; IsReconciled; IsPublished; DocumentKey; PublicDocumentKey; DocumentPublicApproved; UpdatedByUserId; UpdatedAtUtc; RowVersion | Sổ báo cáo chi, không phải module chuyển tiền. ProgrammeId null là sổ Give-AID. Bản gốc và bản công khai là hai tệp riêng. |
| VolunteerOpportunities | int Id; Title; Description; Requirements; Location; TimeCommitment; DeadlineUtc; ProgrammeId nullable; Status; UpdatedByUserId; UpdatedAtUtc; RowVersion | Bài tuyển có hạn nộp và trạng thái Draft/Published/Closed. Không đổi nghĩa đăng ký quan tâm cũ. |
| VolunteerApplications | int Id; OpportunityId; UserId; FullName; Email; Phone; Motivation; CvKey; Status; InternalNotes; CreatedAtUtc; UpdatedAtUtc; ReviewedByUserId; RowVersion | Unique (OpportunityId, UserId). Lưu hồ sơ có CV, trạng thái và ghi chú riêng tư. |
| InterviewSchedules | int Id; ApplicationId unique; StartsAtUtc; Mode; Location; Contact; Instructions; Revision; EmailStatus; EmailLeaseUntilUtc; EmailError; SentAtUtc; UpdatedByUserId; UpdatedAtUtc; RowVersion | Một lịch hiện tại/hồ sơ; tách kết quả gửi thư khỏi trạng thái tuyển dụng. Revision tăng khi đổi lịch. |

Các thời gian nghiệp vụ mới dùng UTC `datetime2(3)`. Khoản chi có CHECK phân biệt
Expense với số tiền dương và CampaignUpdate với số tiền bằng 0; CHECK không cho
public khi chưa reconciled. API còn yêu cầu chứng từ gốc trước khi xuất bản Expense.

```mermaid
erDiagram
    Ngos ||--o{ PaymentRecipients : organization
    PaymentRecipients o|--o{ Programmes : configured_recipient
    Programmes ||--o{ CampaignPartners : campaign
    Partners ||--o{ CampaignPartners : partner
    Programmes o|--o{ FundEntries : ledger
    Programmes o|--o{ VolunteerOpportunities : related_campaign
    VolunteerOpportunities ||--o{ VolunteerApplications : applicants
    Users ||--o{ VolunteerApplications : owns
    VolunteerApplications ||--o| InterviewSchedules : current_schedule
```

Không tạo `NgoPartners`, vai trò Guest, bảng Identity hoặc tài khoản quản trị NGO.
FK mới đều NO ACTION, tài liệu/CV không được phục vụ như static files.

## Cột bổ sung vào bảng cũ

- Programmes: `PaymentRecipientId int NULL`, FK PaymentRecipients.
- Donations: `IsGiveAidSupport bit NOT NULL DEFAULT 0`, `RecipientName nvarchar(150) NULL`,
  `RecipientConfigurationKey nvarchar(64) NULL`, `RecipientMerchantId nvarchar(128) NULL`.
  Backend ghi snapshot khi tạo donation USD; không suy lại bên nhận khi capture.
- PaymentTransactions: `PayPalOrderId nvarchar(128) NULL` với unique filtered index;
  `ProviderFee decimal(18,2) NULL`. Capture ID dùng `ProviderReference` có unique
  (Provider, ProviderReference) sẵn có. Amount/Currency lưu trên cả donation/attempt.

Ba đích hợp lệ: programme XOR general cause với IsGiveAidSupport=false, hoặc cả hai
FK null với IsGiveAidSupport=true. General cause là dữ liệu VND lịch sử, không tự
đổi thành khoản ủng hộ nền tảng. Các unique filtered index một success và một
attempt mở/donation được giữ nguyên, đã kiểm trên SQL Server.

## Áp dụng và bảo toàn dữ liệu

Đã áp dụng cả hai migration trên `GiveAidDB_Tests_20261117_Completion` và
`GiveAidDB_Development`. Database development đã có COPY_ONLY backup có checksum:
`C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\Backup\GiveAidDB_before_completion_20261117.bak`.
Migrate không chạy seed. `appsettings.Development.json` hiện tắt seed tự động khi
chạy EF; runtime chưa bao giờ tự migrate/seed. Bộ seed cũ chỉ dùng khi chủ động
opt-in để kiểm thử dữ liệu baseline.

Trên máy khác, backup DB và đặt ConnectionStrings:GiveAid bằng user-secrets/env,
rồi chạy `dotnet ef database update --project backend/GiveAid.Api` từ gốc dự án.
Không chạy SQL khởi tạo tham chiếu lên DB EF đã tồn tại. Các hàm Down có thể xóa
bảng mới; không dùng để rollback DB đã có hồ sơ/chứng từ. Review kế hoạch phục
hồi từ backup hoặc migration tiến tiếp nếu cần rollback nghiệp vụ.
## Cập nhật checkout thử Sandbox — 2026-11-29

Migration `CampaignSandboxTests` thêm `Donations.IsCampaignSandboxTest`
kiểu `bit`, mặc định `false` cho dữ liệu hiện có. Ràng buộc kiểm tra gắn
khoản thử với chiến dịch, USD và bản chụp merchant. Schema gồm 30 bảng
nghiệp vụ, 331 cột và 78 ràng buộc CHECK.

