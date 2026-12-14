# GIVE-AID

Nền tảng kết nối thiện nguyện, quản lý chiến dịch/hoạt động cộng đồng, tiếp nhận quyên góp (USD qua PayPal Sandbox), minh bạch sử dụng quỹ (*Use of Funds*), tuyển tình nguyện viên và tương tác cộng đồng.

Dự án gồm 3 thành phần dùng chung một hệ thống API và cơ sở dữ liệu:

| Thành phần | Công nghệ | Thư mục | Địa chỉ local mặc định |
| --- | --- | --- | --- |
| **Backend API** | ASP.NET Core Web API (.NET 10), EF Core, SQL Server | `backend/GiveAid.Api` | `http://localhost:5080` |
| **Web (Public & Admin)** | React 19, Vite 7, TypeScript, Tailwind CSS | `frontend/` | `http://localhost:5173` |
| **Mobile App** | Flutter (Android / iOS) | `mobile/` | Kết nối qua `adb reverse` tới `5080` & `5173` |

---

## 1. Yêu cầu môi trường (Windows)

Trước khi chạy dự án, cần cài đặt:

- **.NET SDK 10.0** (theo `global.json`: `10.0.303` hoặc bản patch mới hơn cùng nhánh 10.0)
- **SQL Server** (SQL Server 2022+ Developer/Express) và **SSMS** (hoặc `sqlcmd`)
- **Visual Studio 2022 (17.13+) / Visual Studio 2026** (hỗ trợ `.NET 10` và định dạng solution `.slnx`) để chạy Backend
- **Node.js 20.19+** (hoặc **Node.js 22.12+**) và `npm` để chạy Web
- **Flutter SDK** và **Android Studio** (có Android SDK + máy ảo Android Emulator hoặc điện thoại thật bật USB Debugging) để chạy Mobile

Kiểm tra nhanh phiên bản trên PowerShell:

```powershell
dotnet --version
node --version
npm --version
flutter --version
```

---

## 2. Cài đặt lần đầu (Clone, Dependency & Database)

Mở PowerShell tại thư mục gốc của repository (nơi chứa file `GiveAid.slnx`):

### 2.1. Clone dự án và khôi phục gói thư viện

```powershell
git clone https://github.com/addd28/Give-aid.git
cd Give-aid

# Backend (.NET & EF Core CLI tool)
dotnet tool restore
dotnet restore GiveAid.slnx --locked-mode

# Frontend (Web)
cd frontend
npm ci
cd ..

# Mobile (Flutter)
cd mobile
flutter pub get
cd ..
```

### 2.2. Tạo Database trên SQL Server

Mở **SQL Server Management Studio (SSMS)** (hoặc `sqlcmd`) và chạy lệnh tạo database trống với collation `Latin1_General_100_CI_AS_SC`:

```sql
CREATE DATABASE [GiveAidDB_Development]
COLLATE Latin1_General_100_CI_AS_SC;
```

### 2.3. Cấu hình User Secrets (Connection String & JWT)

> Không commit mật khẩu hay khóa bí mật vào source code. Dự án lưu cấu hình local trong `.NET User Secrets` (`UserSecretsId = giveaid-api-development`), Visual Studio và `dotnet run` sẽ tự động đọc khi chạy ở môi trường `Development`.

Chạy tại thư mục gốc dự án (thay `Server=localhost` nếu SQL Server của bạn dùng instance khác, ví dụ `Server=.\SQLEXPRESS`):

```powershell
# 1. Lưu chuỗi kết nối SQL Server (Windows Authentication)
dotnet user-secrets set "ConnectionStrings:GiveAid" "Server=localhost;Database=GiveAidDB_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True" --project backend/GiveAid.Api

# 2. Tự động tạo khóa JWT development an toàn (>= 32 byte)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Initialize-DevelopmentAuth.ps1
```

### 2.4. Chạy EF Core Migration và Seed dữ liệu mẫu ban đầu

```powershell
$env:DOTNET_ENVIRONMENT = "Development"
$env:Database__SeedReferenceData = "true"
dotnet ef database update --project backend/GiveAid.Api
Remove-Item Env:Database__SeedReferenceData
```

Lệnh trên sẽ tạo toàn bộ bảng, khóa ngoại, index và nạp dữ liệu tham chiếu mẫu ban đầu (lĩnh vực, NGO, chương trình, trang nội dung, cài đặt hệ thống).

### 2.5. Tạo tài khoản Admin đầu tiên

Chạy script bên dưới và nhập Email, Họ tên, Mật khẩu (12–128 ký tự) theo hướng dẫn trên màn hình:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Initialize-DevelopmentAuth.ps1 -BootstrapAdmin
```

---

## 3. Hướng dẫn chạy dự án (3 phần độc lập)

Khuyến nghị khởi động theo đúng thứ tự: **Backend → Web → Mobile**.

### Bước 1: Chạy Backend bằng Visual Studio

1. Mở **Visual Studio** → chọn **Open a project or solution** → chọn file **`GiveAid.slnx`**.
2. Trong **Solution Explorer**, kiểm tra dự án `backend/GiveAid.Api` đã in đậm (nếu chưa, chuột phải vào `GiveAid.Api` → **Set as Startup Project**).
3. Trên thanh công cụ, chọn launch profile là **`http`** (chạy tại `http://localhost:5080`, môi trường `Development`).
4. Bấm **`Ctrl + F5`** (*Debug → Start Without Debugging*).
   - **Khuyến nghị dùng `Ctrl + F5` thay vì `F5`:** khi chạy bằng `Ctrl + F5`, Visual Studio sẽ không tự tạm dừng (break) ở các `OperationCanceledException` lúc trình duyệt chuyển trang nhanh.
   - Giữ cửa sổ console đen của `GiveAid.Api` mở trong suốt quá trình chạy (có thể thu nhỏ xuống taskbar).
5. Kiểm tra API hoạt động bằng cách mở trình duyệt vào:
   - `http://localhost:5080/api/health` → trả về JSON `{"status":"ok","service":"GIVE-AID API",...}`

*(Nếu muốn chạy Backend bằng dòng lệnh thay vì Visual Studio:)*

```powershell
dotnet run --project backend/GiveAid.Api --launch-profile http
```

---

### Bước 2: Chạy Web (React + Vite)

Mở **VS Code** (hoặc terminal PowerShell riêng) tại thư mục `frontend/`:

```powershell
cd frontend
npm run dev
```

Mở trình duyệt tại **`http://localhost:5173`**:
- Giao diện người dùng công khai: `/`
- Đăng nhập / Đăng ký: `/login`, `/register`
- Trang quản trị Admin (dùng tài khoản vừa tạo ở bước 2.5): `/admin`
- API được Vite proxy mặc định tới `http://localhost:5080` (có thể đổi qua `frontend/.env.local` dựa theo `frontend/.env.example`).

---

### Bước 3: Chạy Mobile App (Flutter)

Ứng dụng Mobile dùng chung API `http://localhost:5080` với Web (tài khoản thành viên, chiến dịch, quyên góp, ứng tuyển tình nguyện, hỏi đáp...). Admin thao tác quản trị trên Web.

#### Cách 1: Chạy bằng Android Studio (Khuyến nghị)

1. Mở **Android Studio** → **Open** → chọn thư mục **`mobile/`**.
2. Mở **Device Manager** → bấm nút **Play (▶)** để khởi động máy ảo Android (hoặc cắm điện thoại Android đã bật **USB Debugging**).
3. **Bắt buộc — mở cổng từ máy ảo/điện thoại về máy tính (`adb reverse`):**
   Sau khi máy ảo đã lên màn hình chính, mở tab **Terminal** trong Android Studio và chạy:

   ```powershell
   adb reverse tcp:5080 tcp:5080
   adb reverse tcp:5173 tcp:5173
   ```

   > **Nếu báo lỗi `adb is not recognized`:** chạy trực tiếp bằng đường dẫn `adb.exe` trong Android SDK:
   > ```powershell
   > & "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" reverse tcp:5080 tcp:5080
   > & "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" reverse tcp:5173 tcp:5173
   > ```
   > Chạy thành công sẽ in ra `5080` và `5173`.

4. Trên thanh toolbar của Android Studio, chọn đúng thiết bị máy ảo → chọn `lib/main.dart` → bấm nút **Run (▶)**.

#### Cách 2: Chạy bằng Terminal riêng

Sau khi máy ảo đã bật và đã chạy 2 lệnh `adb reverse` ở trên:

```powershell
cd mobile
flutter devices
flutter run
```

*(Nếu có nhiều thiết bị, chỉ định rõ ID thiết bị, ví dụ: `flutter run -d emulator-5554`.)*

---

## 4. Xử lý các lỗi thường gặp

| Triệu chứng | Nguyên nhân | Cách khắc phục |
| --- | --- | --- |
| Mobile báo **"Could not connect to GIVE-AID"** dù Backend đang chạy | Chưa chạy `adb reverse`, hoặc `adb reverse` bị reset sau khi tắt/bật lại máy ảo / mở lại Android Studio | Chạy lại 2 lệnh `adb reverse tcp:5080 tcp:5080` và `adb reverse tcp:5173 tcp:5173`, sau đó bấm **Hot Restart** (nút mũi tên xanh xoay tròn trong Android Studio hoặc phím **`R`** trong terminal Flutter) |
| Mobile vẫn hiện giao diện cũ sau khi sửa code | Đang bấm mở lại app cũ đã cài sẵn trên máy ảo thay vì build lại | Chạy lại **Run (▶)** trong Android Studio hoặc `flutter run` để cài đè bản mới |
| Visual Studio tự dừng vào dòng `await ...Async(ct)` có dấu **X đỏ** | Đang chạy ở chế độ Debug (`F5`) nên VS chặn khi trình duyệt hủy request cũ (`OperationCanceledException`) | Dừng Debug (`Shift + F5`) rồi chạy lại bằng **`Ctrl + F5`** (*Start Without Debugging*) |
| Frontend báo lỗi cổng `5173` đang bận | Có tiến trình Vite/Node cũ chưa tắt | Đóng terminal cũ đang chạy `npm run dev` rồi chạy lại |
| API báo lỗi kết nối SQL Server | Dịch vụ SQL Server chưa chạy hoặc sai tên server trong User Secrets | Kiểm tra dịch vụ SQL Server đang Running và cập nhật lại `ConnectionStrings:GiveAid` bằng `dotnet user-secrets set` |

---

## 5. Tính năng tùy chọn (PayPal Sandbox & Email local)

### 5.1. Cấu hình thanh toán PayPal Sandbox (USD)

> Repository **không chứa** `ClientId` / `ClientSecret` / `MerchantId` PayPal thật để đảm bảo bảo mật. Sau khi clone về, bạn cần nối tài khoản PayPal Sandbox theo 3 bước sau để thanh toán thử USD (cả Web và Mobile):

1. **Lấy khóa Sandbox:** Đăng nhập [PayPal Developer](https://developer.paypal.com) → **Apps & Credentials → Sandbox** → tạo/mở REST App thuộc tài khoản **Sandbox Business** để lấy `Client ID`, `Client Secret` và `Merchant ID` (dùng tài khoản **Sandbox Personal** để đóng vai người quyên góp khi test).
2. **Lưu khóa vào `.NET User Secrets` bằng script có sẵn:**
   ```powershell
   # Tài khoản nhận quyên góp cho Give-AID
   powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Set-PayPalSandboxAccount.ps1 -ConfigurationKey GiveAid

   # (Tùy chọn) Tài khoản nhận quyên góp riêng cho NGO / chiến dịch
   powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Set-PayPalSandboxAccount.ps1 -ConfigurationKey Organization
   ```
   Khởi động lại Backend sau khi lưu khóa.
3. **Duyệt bên nhận trên trang Admin:**
   - Mở `http://localhost:5173/admin/recipients` (đăng nhập bằng tài khoản Admin đã tạo ở mục 2.5).
   - Tạo và duyệt bên nhận với `ConfigurationKey` tương ứng (`GiveAid` cho Give-AID trực tiếp, hoặc `Organization` gắn với NGO), bấm kiểm tra kết nối, rồi gắn bên nhận đó cho các chiến dịch USD đang mở.

Xem hướng dẫn chi tiết hơn (bao gồm Card Fields và chế độ checkout thử) tại [docs/PAYPAL_SANDBOX_SETUP.md](docs/PAYPAL_SANDBOX_SETUP.md) và cấu trúc mẫu ở [backend/GiveAid.Api/appsettings.Example.json](backend/GiveAid.Api/appsettings.Example.json).

### 5.2. Bắt email local (không gửi email ra Internet)

```powershell
powershell -NoProfile -File scripts/Start-LocalEmailCapture.ps1
```

Sau đó cấu hình `Email__Enabled=true`, `Email__Host=127.0.0.1`, `Email__Port=1025` khi chạy API.

---

## 6. Build và Kiểm thử (Test)

```powershell
# Backend
dotnet build GiveAid.slnx --no-restore
dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore

# Frontend
cd frontend
npm run lint
npm test
npm run build
cd ..

# Mobile
cd mobile
flutter analyze
flutter test
cd ..
```

---

## 7. Cấu trúc thư mục

```text
.
├── GiveAid.slnx              # Solution mở trực tiếp trong Visual Studio
├── global.json               # Pin phiên bản .NET SDK 10
├── backend/
│   └── GiveAid.Api/          # ASP.NET Core Web API, EF Core Entities, Migrations, Services
├── frontend/                 # Ứng dụng Web React + Vite + TypeScript (Public & Admin)
├── mobile/                   # Ứng dụng Mobile Flutter (xem thêm mobile/README.md)
├── tests/
│   └── GiveAid.Api.Tests/    # Unit & Integration Tests cho Backend
├── database/                 # SQL tham chiếu và script export schema
├── scripts/                  # Script PowerShell hỗ trợ setup Auth/Admin/Sandbox/Email
└── docs/                     # Tài liệu kiến trúc, ERD, thiết kế và hướng dẫn chi tiết
```

Xem thêm tài liệu chi tiết:
- Kiến trúc hệ thống: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- Chi tiết ứng dụng Mobile Flutter: [mobile/README.md](mobile/README.md)
- Chi tiết cấu hình PayPal Sandbox: [docs/PAYPAL_SANDBOX_SETUP.md](docs/PAYPAL_SANDBOX_SETUP.md)
- Thiết lập cơ sở dữ liệu: [database/README.md](database/README.md)
