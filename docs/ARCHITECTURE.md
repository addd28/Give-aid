# Kiến trúc triển khai

## Backend

Một project ASP.NET Core Web API .NET 10, EF Core SQL Server 10.0.11:

| Thư mục hiện có trong `backend/GiveAid.Api/` | Trách nhiệm |
| --- | --- |
| `Controllers/` | Route, authentication/authorization, gọi service |
| `Services/` | Nghiệp vụ, transaction, ownership, payment state |
| `Entities/` | 22 entity nghiệp vụ |
| `Data/` | DbContext, entity configurations, migration, seed |
| `DTOs/` | Request/response có validate, không expose entity nhạy cảm |
| `Infrastructure/` | Email, PayPal Sandbox, mock hồi quy, private uploads, business clock |
| `Middleware/` | Exception handling và ProblemDetails |

Không bắt buộc thêm repository generic vì DbContext đã quản lý unit of work/tracking.
Thêm abstraction cho email, payment và clock để kiểm thử được mà không gửi tiền/email thật.

Auth: Users hiện có, hash password bằng API thư viện phù hợp, JWT có role và user id.
Không tự thêm các bảng ASP.NET Identity ngoài schema nếu người dùng chưa đổi phạm vi.

```mermaid
flowchart LR
    Browser[React TypeScript / Vite] -->|JSON HTTP, JWT hoặc guest capability| API[Controllers / DTO validation]
    API --> Services[Services / ownership / state machines]
    Services --> EF[EF Core DbContext / SQL Server]
    Services --> PayPal[PayPal Sandbox REST / Card Fields]
    Services --> Mock[Mock adapter: legacy test opt-in]
    Services --> SMTP[SMTP loopback capture]
    Services --> Files[Managed image storage]
```

Public đọc projection đã lọc active/publication. Account dùng JWT HS256 30 phút,
kiểm lại role/active trong DB mỗi request; admin endpoint yêu cầu Admin. Guest
API riêng cấp checkout ký 24 giờ và capability riêng donation 30 ngày; DB chỉ
giữ hash. IsAnonymous chỉ điều khiển tên công khai, không bỏ authorization.
Email trùng tài khoản không làm guest trở thành owner của lịch sử account.

SQL hiện có 22 bảng/265 cột/32 FK/76 CHECK/36 NC index. Ngos và Partners độc lập.
Bốn migration: InitialCreate, GuestDonations, CompletionWorkflows, UsdSiteSettings.
Phần mở rộng và snapshot/ledger/CV/email: [DATABASE_COMPLETION](DATABASE_COMPLETION.md). Schema chi tiết và ERD:
[DATABASE_REFERENCE](DATABASE_REFERENCE.md), [ERD SVG](diagrams/GiveAid_Database_ERD_Current.svg).
DbContext dùng explicit configuration cho tiền decimal(18,2), datetime2(3) UTC,
XOR target, RowVersion và filtered indexes. Controllers không serialize navigation
hoặc password/hash/capability đã lưu. Runtime không tự migrate/seed DB.

Payment gồm reserve transaction → adapter ngoài transaction → apply transaction.
Application lock, RowVersion và unique indexes bảo vệ replay/concurrency. Paid
aggregate ở SQL, không lấy phần trăm/trạng thái do browser gửi. SMTP và file I/O
có xử lý thất bại riêng; receipt lỗi không đảo Paid. [ALGORITHMS](ALGORITHMS.md)
giải thích các bước và giới hạn crash/lease.

## Frontend

Một project `frontend/` React + Vite + TypeScript:

- Public layout: home, NGO, programme, causes, About/Help/Contact, partners, gallery.
- User area: profile, donations, registrations, queries, invitations.
- Admin layout `/admin`: management và dashboard.
- Tách API client, feature pages, reusable UI và shared types. Kiểm tra 401/403/409.
- Loading, empty, validation, payment failed/processing và retry là trạng thái thật.
- Giao diện có thẻ chương trình, thanh tiến độ, nút Donate và timeline updates.

## Tests

- `tests/`: unit tests nghiệp vụ và integration tests dùng SQL Server riêng.
- Trọng tâm: ownership, amount validation, XOR, idempotency, duplicate callbacks,
  duplicate payment attempts, unique registration, tổng tiền chỉ từ Paid.
- Frontend kiểm tra form validation và các luồng chính; build/lint theo toolchain đã tạo.
- E2E khi đủ API/UI: admin tạo programme -> user donation -> history/progress -> update result.

## Dependency và cấu hình

- Kiểm tra .NET SDK/Node/SQL Server thực tế trước; chọn phiên bản ổn định tương thích.
- Lock dependencies bằng lockfile, ghi phiên bản trong README; không tự cài lại mọi tool.
- Không chốt các cổng giả định: ghi URL thật từ launch config và Vite sau scaffold.
- Connection string/secrets từ local config hoặc user-secrets/env; repo chỉ có placeholder.
- Tệp upload nằm ngoài SQL DB; backup cả DB lẫn tệp khi đóng gói và triển khai.

## Phạm vi triển khai

MVP chạy local loopback 5080/5173; QA 5087/5174 dùng test DB riêng. CORS được
cấu hình origin cụ thể, không cookie auth. Secrets từ user-secrets/env, frontend
chỉ có API base URL công khai. Nội dung CMS là plain text render bằng React text
nodes. Gallery kiểm loại/kích thước/nội dung PNG/JPEG, route bytes kiểm publication
và quyền, không serve storage trực tiếp. Gateway/email delivery ngoài loopback,
HTTPS/reverse proxy nhiều instance và vận hành production chưa nghiệm thu.

Gói demo dùng backup từ bản sao test đã bỏ tài khoản QA, tạo admin tổng hợp mới;
không lấy donation development. [BACKUP_RESTORE](BACKUP_RESTORE.md) mô tả full
restore/CHECKDB; [SETUP](SETUP.md) tách DB mới, DB có sẵn và DB restore.
