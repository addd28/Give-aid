# Nối tài khoản PayPal Sandbox vào Give-AID

## Thử Donate trên mọi chiến dịch công khai

API Development có thể mở checkout thử USD cho cả chiến dịch VND, đã hết
hạn hoặc chưa gắn bên nhận. Checkout thường tiếp tục được ưu tiên khi đã
sẵn sàng. Checkout thử hiển thị tên merchant Sandbox và lưu giao dịch có
nhãn riêng trong lịch sử. Số liệu gây quỹ, lịch sử công khai và sổ quỹ tính
theo các khoản đóng góp thông thường của chiến dịch.

Sau khi áp dụng migration `CampaignSandboxTests`, đặt ID của bên nhận
Sandbox đã duyệt vào biến môi trường trước khi chạy API. Cơ sở dữ liệu
development hiện dùng bên nhận thử `Organization` có ID `1`.

```powershell
$env:Payments__CampaignSandboxTestRecipientId = '1'
$env:PayPal__MobileReturnBaseUrl = 'http://localhost:5081'
dotnet run --project backend/GiveAid.Api --launch-profile http -- --urls 'http://localhost:5080;http://localhost:5081'
```

Web dùng cổng 5080 và APK local dùng cổng 5081. Cấu hình này chỉ có hiệu
lực trong Development. Bỏ biến và khởi động lại API để đóng checkout thử
mới. Các khoản thử đã tạo có thể đối soát trong Development qua bản chụp
merchant trước khi hết hạn.

## Trạng thái hiện tại — 2026-11-27

- `/support-giveaid` dùng tài khoản Business Sandbox của Give-AID. Khoản ủng hộ
  chiến dịch USD dùng tài khoản của NGO phụ trách được gắn trong form sửa chiến dịch.
  Đối tác xuất hiện ở mục tài trợ và đồng hành theo quan hệ `CampaignPartners`.
- Checkout có nút ví PayPal. Form thẻ thử chỉ hiện khi backend bật `CardFieldsEnabled`
  và PayPal xác nhận đủ điều kiện. Admin có thể kiểm tra xác thực REST App trong
  `/admin/recipients`, sau đó dùng `/admin/donations` để đối soát order đã phê duyệt.
- Tài khoản `Organization` trên máy hiện tại đã xác thực được với PayPal Sandbox.
  Lần kiểm tra này tạo và đọc lại một order USD, khớp Merchant ID, số tiền và các mã
  tham chiếu. Order thử dừng ở trạng thái `CREATED`.
- Support Give-AID đang chờ tài khoản `GiveAid`, hồ sơ bên nhận đã duyệt và trang
  CMS `support-giveaid` đã xuất bản. Cả hai luồng dùng môi trường Sandbox.

## Kết quả đã thực hiện — 2026-11-18

Đã tạo REST App **GiveAid-Organization-Sandbox** trên Business Sandbox US
`sb-neaih50271276@business.example.com`, sau xác nhận của chủ dự án về tạo khóa
API/PayPal Developer Agreement. Đã kiểm tra Expanded checkout và Advanced Card
Payments được chọn trên app. Khóa được đưa vào backend .NET user-secrets dưới
`PayPal:Accounts:Organization:*`; tệp staging local đã xóa. Không lưu Client Secret
vào repository, Vite, database hay báo cáo/screenshot.

Đã tạo bằng API Admin trên development local:
- NGO thử ID **7**, `[Sandbox] PayPal Test Organization`.
- Bên nhận ID **1**, ConfigurationKey `Organization`, Merchant ID `RXWWX6ZRA3G7J`.
- Campaign USD ID **16**, slug `paypal-sandbox-usd-test`, mục tiêu **100 USD**.
- Checkout trả `canPay=true`; tên bên nhận đúng tổ chức thử. Nội dung ghi rõ tổ
  chức giả lập và không chuyển tiền thật. Không đổi các campaign/donation cũ.

**Giao dịch PayPal Sandbox thực tế đã thành công**, không dùng SDK mock hay gateway
giả trong bài kiểm này. Guest tạo donation **50**, nhập thẻ thử công khai trong
bốn iframe thật của PayPal, thu **1.00 USD**. Backend đọc lại PayPal, xác nhận amount,
currency, merchant và mã order trước khi ghi Paid:

| Dữ liệu | Kết quả thực tế |
| --- | --- |
| PayPal Order ID | `8NM38658ST238464D` |
| Capture ID | `7Y36162997265502B` |
| Donation / payment | `Paid` / `Succeeded`, provider `PayPalSandbox` |
| Tiến độ sau thanh toán | **1.00 / 100.00 USD**, **1%**, **1 lượt thành công** |
| Reload thật | Vẫn Paid và 1% |
| Gọi lại capture/đối soát cùng donation | Succeeded, tổng vẫn 1.00 USD, không cộng trùng |
| Chạy lại script thiết lập | Giữ NGO 7 / recipient 1 / campaign 16, không tạo bản ghi trùng |

Public campaign: `http://localhost:5173/programmes/paypal-sandbox-usd-test`.
Kết quả API đã lọc dữ liệu riêng tư: `artifacts/paypal-setup/payment-proof.json`;
ảnh xác nhận `payment-paid.jpg`, app `apps-created.jpg`; campaign screenshot chỉ
là phần đầu trang, tiến độ public còn được kiểm trực tiếp qua DOM và API.

Trong nghiệm thu phát hiện và sửa:
- Guest PayPal `/configuration` thiếu `X-Donation-Access`: request helper nay gắn
  đúng capability cho `/api/paypal/donations/{id}`; test kiểm không rò sang ID khác,
  API public/Admin hoặc path gần giống. Mock guest configuration cũng bắt buộc header.
- Tăng thời gian chờ riêng order/capture lên 45 giây vì capture có chuỗi gọi PayPal
  và kiểm tra lại; giữ 10 giây cho request thông thường.
- Khi mất response nhưng tải lại đã xác nhận Paid, thông báo lấy trạng thái server,
  không tiếp tục hiển thị yêu cầu kiểm tra kết quả cũ. Test mô phỏng mất capture response.
- Frontend cuối: **231/231, 21 files**, build và lint đạt. Log trong cùng thư mục
  artifacts. Hai script PowerShell parse được và đã chạy thật; provisioning được
  chạy lại thành công để kiểm idempotence. Không thay backend/schema trong lần nối này.

**Ghi nhận ngày 2026-11-18:** Default Application của Business Sandbox VN không hiển thị
Card Fields trong giao diện hiện tại. Chưa cấu hình/duyệt bên nhận Give-AID riêng
và chưa kiểm thử Support Give-AID với merchant thứ hai. Không dùng chung merchant
tổ chức để giả việc tách bên nhận. Muốn thử cả hai bên bằng form thẻ hiện tại,
cần thêm Business Sandbox có Card Fields cho Give-AID và REST App riêng. Không đổi
quốc gia hay xác minh doanh nghiệp thật của tài khoản đăng nhập. Email xác nhận
chưa được gửi; UI báo đúng tình trạng, không coi email là bằng chứng thanh toán.

## Thiết lập các tài khoản tiếp theo

Backend đã có PayPal Sandbox USD. Không cần đổi frontend sang gateway khác.
Một Business Sandbox nhận cho Give-AID, một Business Sandbox khác nhận cho NGO;
REST App phải thuộc đúng Business nhận. Email đăng nhập Sandbox không phải Merchant ID.

## 1. Chuẩn bị thông tin trên PayPal

Apps & Credentials → Sandbox → mở app đúng tài khoản Business. Từng bên nhận cần
Client ID, Client Secret và Merchant ID/Account ID tương ứng. Kiểm tra hỗ trợ
Advanced/Expanded Credit and Debit Card Payments trong Features của app/account;
chỉ bật cờ local sau khi đã xác nhận. Client Secret không đưa vào chat, screenshot,
Vite, source hoặc bản ghi PaymentRecipients.

## 2. Lưu ở backend bằng lời nhắc ẩn

Chạy PowerShell từ thư mục GiveAid:

```powershell
powershell -NoProfile -File scripts/Set-PayPalSandboxAccount.ps1 -ConfigurationKey GiveAid
powershell -NoProfile -File scripts/Set-PayPalSandboxAccount.ps1 -ConfigurationKey Organization -CardFieldsConfirmed
```

Script hỏi Client ID, Merchant ID, rồi Client Secret với input ẩn. Nó dùng stdin
để nhập vào .NET user-secrets, không đưa secret vào tham số lệnh/output. Thư mục
user-secrets nằm ngoài repository; script giữ các thiết lập khác, từ chối đổi
merchant/app của key đã dùng. User-secrets là kho development theo user, không
phải kho mã hóa dành cho production. Không chạy qua Windows UI automation.

Bỏ `-CardFieldsConfirmed` để dùng ví PayPal. Thêm cờ này sau khi xác nhận tài khoản
hỗ trợ Card Fields. Khởi động lại API để nhận cấu hình. Backend cố định Sandbox.
Với nhiều tổ chức, chạy script với một `ConfigurationKey` riêng cho mỗi REST App.

Với development fixture Admin đã có, có thể tạo/gắn campaign demo local bằng:

```powershell
powershell -NoProfile -File scripts/Initialize-PayPalSandboxDemo.ps1 -MerchantId '<SANDBOX_MERCHANT_ID>'
```

Script chỉ gửi auth vào API loopback, chỉ sử dụng fixture Admin local dưới artifacts,
tạo dữ liệu mang nhãn Sandbox và giữ bản ghi nếu chạy lại. Nó từ chối đổi merchant,
NGO hay bên nhận đã gắn khác; không tự Paid hoặc xóa dữ liệu. Nếu không có fixture,
dùng form Admin bên dưới, không tạo lại/nâng quyền tài khoản của người dùng.

## 3. Gắn bên nhận trong Admin

Mở `/admin/recipients`, tạo/duyệt:

| Bên nhận | ConfigurationKey | Merchant ID | NGO | Give-AID trực tiếp |
| --- | --- | --- | --- | --- |
| Give-AID Sandbox | GiveAid | ID tài khoản Give-AID | Để trống | Có |
| Organization Sandbox | Organization | ID tài khoản tổ chức | Chọn đúng NGO | Không |

Chọn **Kiểm tra kết nối** để xác nhận PayPal Sandbox chấp nhận thông tin đăng nhập
của REST App. Xác nhận merchant nhận tiền trong giao dịch thử.

Tạo chiến dịch USD hoặc chọn chiến dịch USD chưa có quyên góp, mở cửa sổ gây quỹ
và gắn tài khoản của NGO phụ trách trong **Bên nhận Sandbox, tài trợ & sổ quỹ**.
Sau khi chiến dịch có quyên góp, hệ thống giữ bên nhận để đối soát. Support Give-AID
cần trang CMS slug `support-giveaid` có mục đích đã duyệt và xuất bản.

## 4. Kiểm thử với PayPal thật trong môi trường Sandbox

Donate một khoản nhỏ bằng tài khoản Personal Sandbox hoặc thẻ thử do PayPal cung cấp
khi Card Fields khả dụng. Kiểm Order/Capture ID,
amount USD, merchant đúng bên nhận, trạng thái Succeeded/Paid, public progress tăng
đúng chiến dịch. Support Give-AID không tăng campaign. Kiểm Activity ở từng
Business Sandbox, tải lại website và thử đối soát lại không cộng trùng. Không dùng
SDK mock/test backend để khẳng định đã nhận được giao dịch PayPal Sandbox thực tế.

Tài liệu chính thức:
- [Sandbox accounts](https://developer.paypal.com/sandbox-testing/accounts)
- [REST API credentials](https://www.paypal.com/us/cshelp/article/how-do-i-create-paypal-rest-api-credentials-ts1949)
- [PayPal Checkout](https://developer.paypal.com/v5/checkout/getting-started/)
- [Card Fields](https://developer.paypal.com/v5/expanded/integrate)
- [Test cards](https://developer.paypal.com/sandbox-testing/card-testing)
