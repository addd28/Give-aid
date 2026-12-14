# Cài đặt và chạy trên máy mới

Mọi lệnh chạy trong thư mục `GiveAid` có `AGENTS.md` và `GiveAid.slnx`.
Hướng dẫn dành cho Windows/PowerShell, SQL Server 2022 trở lên. Các kiểm tra trên
máy phát triển không thay cho nghiệm thu một máy Windows sạch hoàn toàn.

## Công cụ và dependency

Cài .NET SDK 10.0.303 (hoặc patch trong cùng feature band mà global.json chấp nhận),
Node 20.19 trở lên trong major 20 hoặc Node >=22.12 theo package.json, npm và
SQL Server/SSMS hoặc sqlcmd. Bản đã kiểm: Node 20.19.5, npm 10.8.2, SQL Server
16.0.1210.3. Lượt verification ngoài sandbox dùng npm 11.12.1; npm 10.8.2 là
phiên bản đã kiểm ở các lượt trước/trong sandbox. Có kết nối package registry
khi restore dependency lần đầu.

```powershell
dotnet --version
node --version
npm --version
dotnet tool restore
dotnet restore GiveAid.slnx --locked-mode
Set-Location frontend
npm ci
Set-Location ..
dotnet build GiveAid.slnx --no-restore
```

Manifest `.config/dotnet-tools.json` pin EF CLI 10.0.11. Không sửa lockfile chỉ
để bỏ qua restore lỗi; đọc lỗi và kiểm đúng SDK/registry/proxy trước.
Có thể dùng `npm ci --no-audit` để cài dependency mà không chờ audit mạng trong
bước này; verification bản giải nén đã dùng tùy chọn đó, lockfile giữ nguyên.

## Chọn đúng nhánh database

**Máy hiện tại:** giữ `GiveAidDB_Development` và
`GiveAidDB_Tests_20261102_dc397007` đã tồn tại. Không chạy lệnh tạo/restore/schema
init bên dưới vào hai DB này. Kết nối development đã ở user-secrets.

**Máy nhận gói demo:** restore `database/backup/GiveAid_Demo.bak` vào DB MỚI,
theo [BACKUP_RESTORE.md](BACKUP_RESTORE.md). DB đã có hai migration và một admin
demo; không chạy initial migration/seed lại. Mật khẩu demo nằm trong
`submission/DEMO_ACCESS.local.md` của gói staging, không có trong source Git.

**Máy mới không dùng backup:** tạo database trống tên `GiveAidDB_Development`
bằng SQL Server với collation `Latin1_General_100_CI_AS_SC`, rồi cấu hình kết nối
và chạy migration. Chỉ thực hiện sau khi xác nhận DB đích chưa có bảng/dữ liệu.

```sql
IF DB_ID(N'GiveAidDB_Development') IS NOT NULL
    THROW 51000, 'Database already exists; inspect it instead of recreating.', 1;
CREATE DATABASE [GiveAidDB_Development] COLLATE Latin1_General_100_CI_AS_SC;
```

Ví dụ kết nối Windows Authentication (thay server và database phù hợp):

```powershell
dotnet user-secrets set 'ConnectionStrings:GiveAid' 'Server=<SERVER>;Database=<NEW_OR_RESTORED_DB>;Integrated Security=True;Encrypt=True;TrustServerCertificate=False' --project backend/GiveAid.Api
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Initialize-DevelopmentAuth.ps1
```

Với SQL Server local dùng chứng chỉ tự ký, chỉ cấu hình development local có thể
dùng `TrustServerCertificate=True`; server khác dùng chứng chỉ hợp lệ.
`appsettings.Example.json` chỉ là mẫu, không tự nạp và không chứa secret thật.
Script auth giữ khóa đã có, không ghi đè connection. Không cần mật khẩu SQL khi
dùng Windows Authentication; tài khoản Windows phải có quyền trên DB đích.

Chỉ nhánh DB **mới trống**, sau khi đặt connection đúng:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet ef database update --project backend/GiveAid.Api
```

UseSeeding chỉ chạy khi migration/EF initialization được gọi trong Development
và `Database:SeedReferenceData=true`: 9 Causes, 2 Ngos, 2 Programmes, 10 trang,
1 SiteSettings. Không seed user/donation/payment. API startup không tự migrate
hoặc seed. SQL export là phương án schema thay thế, không chạy thêm lên DB đã có.
Nhánh SQL có sẵn chưa có EF history: xem [database/README](../database/README.md),
không tự thêm history giả để vượt lỗi.

## Tài khoản và chạy ứng dụng

DB khởi tạo từ migration chưa có admin. Tạo admin local qua secure prompt:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Initialize-DevelopmentAuth.ps1 -BootstrapAdmin
```

Không cần bootstrap nếu dùng admin của backup demo. Bootstrap không đổi mật khẩu,
không nâng quyền User đã có; admin active trùng email được giữ nguyên.

Terminal API:

```powershell
$env:Database__SeedReferenceData = 'false'
$env:Email__Enabled = 'false'
dotnet run --project backend/GiveAid.Api --no-build --no-restore --launch-profile http
```

Terminal web:

```powershell
Set-Location frontend
$env:VITE_API_BASE_URL = 'http://localhost:5080'
npm run dev -- --port 5173 --strictPort
```

Mở http://localhost:5173/. Health http://localhost:5080/api/health chỉ là liveness;
kiểm thêm `/api/programmes` và `/api/settings` để xác nhận DB. Frontend chỉ chứa
URL API công khai, không đặt JWT key/password vào biến VITE_. CORS local mặc định
cho localhost/127.0.0.1:5173. Giữ terminal chạy; cổng bận thì xác định process
trước khi dừng hoặc đổi cả API URL/CORS đồng bộ.

Để kiểm gói giải nén trên cùng máy đang chạy development, dùng **env của terminal
riêng** thay vì ghi đè user-secrets. Ví dụ sau khi restore thành công vào DB mới:

```powershell
$env:ConnectionStrings__GiveAid = 'Server=localhost;Database=<NEW_RESTORED_DB>;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
$keyBytes = New-Object byte[] 64
$keyRandom = [Security.Cryptography.RandomNumberGenerator]::Create()
$keyRandom.GetBytes($keyBytes)
$keyRandom.Dispose()
$env:Jwt__SigningKey = [Convert]::ToBase64String($keyBytes)
[Array]::Clear($keyBytes, 0, $keyBytes.Length)
$env:Database__SeedReferenceData = 'false'
$env:Email__Enabled = 'false'
$env:Cors__AllowedOrigins__0 = 'http://localhost:5179'
$env:Cors__AllowedOrigins__1 = 'http://127.0.0.1:5179'
New-Item -ItemType Directory storage/uploads -Force | Out-Null
Copy-Item database/uploads/* storage/uploads/
dotnet run --project backend/GiveAid.Api --no-build --no-restore --no-launch-profile -- --urls http://localhost:5090 --environment Development
```

Terminal web trong `frontend`: đặt VITE_API_BASE_URL=http://localhost:5090,
chạy `npm run dev -- --port 5179 --strictPort`, mở http://localhost:5179/.
Đóng terminal verification khi xong sẽ bỏ env này; connection/JWT development
bền vững không thay. Không dùng tên DB ví dụ nếu chưa restore nó thành công.

Đăng nhập admin tại `/login`, mở khu vực quản trị; đăng ký User tại `/register`.
JWT frontend giữ trong memory, reload cần đăng nhập lại. Guest tại `/donate/new`
không cần tài khoản; capability theo tab/sessionStorage, không tự gộp lịch sử khi
đăng nhập cùng email. Backup bàn giao có programme MINH HỌA, Paid mẫu, User history
và Result; lịch demo được tạo 2026-11-04 và mở thêm 30 ngày. Sau cửa sổ đó admin
cần điều chỉnh hoặc tạo programme demo mới; không giả định ngày seed luôn còn mở.

## Thanh toán, email và upload

Chỉ thẻ tổng hợp: `4242424242424242` thành công, `4000000000000002` bị từ chối,
`4000000000003220` Processing rồi đối soát sau ít nhất 5 giây,
`4000000000009995` chưa rõ kết quả. Dùng tên giả, hạn 12/2099, CVV 123; không có
gateway thu tiền thật. Retry dùng cùng donation; Processing phải đối soát trước.
Chi tiết [DONATIONS_AND_PAYMENTS](DONATIONS_AND_PAYMENTS.md), [GUEST_DONATIONS](GUEST_DONATIONS.md).

Email mặc định tắt. Nếu cần demo SMTP, chạy `Start-LocalEmailCapture.ps1` và cấu
hình API Email host loopback/port khớp capture; chỉ địa chỉ `.invalid`, không relay
ra ngoài. Hướng đầy đủ [COMMUNITY_AND_MEDIA](COMMUNITY_AND_MEDIA.md). Gallery bytes
lưu `storage/uploads` hoặc `Storage:RootPath`; khi có ảnh phải backup cả files và
DB. Backup demo hiện không có gallery nên không thiếu bytes đi kèm.

## Kiểm thử

```powershell
dotnet build GiveAid.slnx --no-restore
dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress
Set-Location frontend
npm test
npm run lint
npm run build
```

SQL tests chỉ chạy đủ khi `GIVEAID_SQLSERVER_TEST_CONNECTION` trỏ DB riêng tên
`GiveAidDB_Tests_*`, có cùng schema/collation và reference data. Không trỏ vào DB
demo/development có giao dịch. Trên máy hiện tại dùng guard trong helper đã có;
trên máy khác chuẩn bị test DB trống riêng bằng migration. Không có connection
thì SQL tests báo skip; không được gọi đó là full pass. Xem [TEST_REPORT](TEST_REPORT.md).

Mất kết nối: kiểm hai terminal, đúng cổng, service SQL và secret connection; không
tạo lại DB để chữa lỗi runtime. 401: đăng nhập lại; 403: kiểm đúng role; 409: tải
lại bản ghi và review thay đổi trước khi lưu lại. 404 guest có thể do thiếu/sai/
hết hạn capability, không tra cứu bằng email.
