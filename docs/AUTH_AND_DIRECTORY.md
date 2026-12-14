# Tài khoản, NGO và lĩnh vực — giai đoạn 03

Giai đoạn này dùng Users và schema đã có. Không thêm bảng Identity, migration hoặc
quan hệ Ngos–Partners. Development tiếp tục trỏ `GiveAidDB_Development`; không
chạy lại SQL init, migration hoặc seed để bật auth.

## Thiết lập và chạy

Tại thư mục `GiveAid`:

```powershell
powershell -NoProfile -File scripts/Initialize-DevelopmentAuth.ps1
```

Script tạo khóa JWT ngẫu nhiên 64 byte trong user-secrets nếu chưa có, giữ khóa
và connection string hiện có khi chạy lại. Không in khóa, không tạo tài khoản,
không mở DB. Script dùng chuỗi ASCII để tương thích Windows PowerShell 5.
Khóa development đã được tạo trên máy này; không có mật khẩu/JWT thật trong source.

Bootstrap admin theo thông tin do bạn tự chọn:

```powershell
powershell -NoProfile -File scripts/Initialize-DevelopmentAuth.ps1 -BootstrapAdmin
```

Script hỏi email/tên/mật khẩu bằng secure prompt, chỉ truyền mật khẩu qua môi
trường của tiến trình con và khôi phục môi trường sau khi chạy. Nó gọi lệnh
`--bootstrap-admin` trong Development; không chạy web server, migrate hay seed.
Email đã tồn tại với role User hoặc admin bị khóa sẽ bị từ chối, không tự nâng
quyền/đặt lại mật khẩu. Chạy lặp với admin đang hoạt động không tạo bản ghi mới.
Lệnh này không được phép trong Production. Chưa tạo tài khoản admin tồn tại trên
DB development trong quá trình kiểm thử; không có tài khoản/mật khẩu demo cố định.

API cũng hỗ trợ cấu hình `Jwt:SigningKey`, `Jwt:Issuer`, `Jwt:Audience` qua
user-secrets/env; key tối thiểu 32 byte UTF-8. Cấu hình mẫu chỉ có placeholder.
Thiếu key hợp lệ: login/register trả 503 trước khi tạo user, health vẫn hoạt động.
Không dùng khóa development trên môi trường công khai.

Chạy ở hai terminal:

```powershell
dotnet run --project backend/GiveAid.Api --launch-profile http
```

```powershell
Set-Location frontend
npm run dev
```

API: `http://localhost:5080`; frontend: `http://localhost:5173`.
Đăng ký ở `/register`, đăng nhập ở `/login`, hồ sơ ở `/user/profile`.
Admin đăng nhập bằng tài khoản đã bootstrap rồi vào `/admin/ngos`, `/admin/causes`
hoặc `/admin/users`. Public có `/ngos`, `/ngos/:slug`, `/causes`, `/causes/:slug`.

JWT có thời hạn 30 phút, kiểm chữ ký HS256/issuer/audience/expiry. Mỗi request có
token hợp lệ đều kiểm tra lại user còn hoạt động và role còn khớp DB; thay đổi
role/khóa user làm token cũ không còn được chấp nhận. Không có refresh token.
Frontend giữ token trong bộ nhớ, tự thoát khi hết hạn/401; tải lại trang cần đăng
nhập lại. Đăng xuất xóa phiên ở trình duyệt; token đã cấp vẫn có thể dùng đến
hết hạn nếu chưa đổi role/khóa tài khoản/đổi signing key. Không có endpoint thu
hồi riêng từng token trong schema hiện tại.

## API

| Method/route | Quyền | Hành vi |
| --- | --- | --- |
| POST `/api/auth/register` | Public | Tạo User, trả token và DTO hồ sơ; role/field lạ bị 400 |
| POST `/api/auth/login` | Public | Kiểm password hash và trạng thái; lỗi chung 401 |
| GET `/api/auth/me` | Đăng nhập | Hồ sơ theo `sub` trong token |
| PUT `/api/auth/me` | Đăng nhập | Sửa tên/điện thoại/nghề nghiệp/đơn vị, gửi `rowVersion` |
| GET `/api/admin/users` | Admin | Danh sách/phân trang/tìm tên hoặc email; không select hash |
| GET `/api/ngos`, `/api/causes` | Public | Chỉ bản ghi active |
| GET `/api/ngos/{slug}`, `/api/causes/{slug}` | Public | Chi tiết active; bản ghi ẩn/không tồn tại trả 404 |
| GET `/api/ngos/{slug}/programmes` | Public | Phân trang programme thuộc đúng NGO, cause active, status Upcoming/Ongoing/Completed |
| GET `/api/admin/ngos`, `/api/admin/causes` | Admin | Bao gồm bản ghi đang ẩn |
| GET `/api/admin/ngos/{id}`, `/api/admin/causes/{id}` | Admin | Chi tiết để sửa |
| POST `/api/admin/ngos`, `/api/admin/causes` | Admin | Thêm, trả 201 và Location |
| PUT `/api/admin/ngos/{id}`, `/api/admin/causes/{id}` | Admin | Sửa, bao gồm `isActive` để khôi phục hiển thị |
| DELETE `/api/admin/ngos/{id}`, `/api/admin/causes/{id}` | Admin | Ẩn bằng `IsActive=false`, giữ bản ghi/FK, trả 204 |

List nhận `page` (1–1.000.000), `pageSize` (1–50, mặc định 12), `search` (tối đa
100 ký tự). Response: `{ items, totalCount, page, pageSize }`. Thứ tự ổn định:
NGO/users theo Id; Causes theo DisplayOrder rồi Id; programme theo StartsAtUtc rồi
Id. `/programmes` của NGO chỉ dùng phân trang, chưa có tìm kiếm toàn programme.

Register: `fullName`, `email`, `password` dài 12–128 ký tự; `phone`, `occupation`,
`organizationName` tùy chọn. Email trim/uppercase thành NormalizedEmail và unique
index chặn cả trùng do race. Hash dùng `PasswordHasher<User>` của ASP.NET Core,
không dùng Identity store. Profile giữ email/role cố định; RowVersion stale trả
409, cần tải lại trước khi lưu. Login/register dùng chung rate limit 20 request/
phút/IP trên mỗi API instance; không nhận IP từ header forwarded tùy ý.

NGO: `name`, `slug`, `description`, `logoUrl`, `email`, `phone`, `address`,
`websiteUrl`, `isActive`. Cause: `name`, `slug`, `description`, `imageUrl`,
`displayOrder`, `isActive`. Slug phải là chữ thường ASCII/số, phân tách bằng dấu
gạch ngang, unique; URL chỉ http/https không chứa user-info. Mô tả là **plain
text**, React escape khi hiển thị; chưa nhận rich HTML/upload ở giai đoạn này.

Lỗi trả ProblemDetails/ValidationProblemDetails tiếng Việt:
400 input, 401 chưa/không còn xác thực, 403 sai quyền, 404 không thấy/đã ẩn,
409 email/slug trùng hoặc hồ sơ stale, 429 rate limit, 503 thiếu cấu hình JWT.
DTO không chứa PasswordHash/NormalizedEmail/navigation. Nội dung tài khoản/admin
được đặt no-store. UI guard hỗ trợ điều hướng; quyền quyết định nằm ở API.

## Kiểm thử

Tại gốc dự án, dùng DB test **đã có** `GiveAidDB_Tests_20261102_dc397007`:

```powershell
dotnet restore GiveAid.slnx --locked-mode
dotnet build GiveAid.slnx --no-restore
$env:GIVEAID_SQLSERVER_TEST_CONNECTION = 'Server=localhost;Database=GiveAidDB_Tests_20261102_dc397007;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress
Remove-Item Env:GIVEAID_SQLSERVER_TEST_CONNECTION
Set-Location frontend
npm run build
npm run lint
npm test
```

Test API thật dùng WebApplicationFactory và SQL Server test DB riêng, mỗi scenario
có connection/transaction chung cho HTTP requests rồi rollback, không migrate/seed
hoặc ghi vào development DB. SQL Server có thể tăng identity/rowversion counters
ngay cả khi rollback; không khẳng định các counter được phục hồi. Thiếu biến kết
nối thì các SQL fact/theory skip có lý do, không được coi là bộ đầy đủ pass.
Signing key và mật khẩu hằng trong test chỉ phục vụ user test rollback, không
được dùng làm credentials thực tế.

Frontend tests dùng HTTP mocks, chưa thay thế browser/mobile QA trực tiếp.
Xem số liệu/giới hạn kiểm chứng thực tế trong `PROGRESS.md`.
