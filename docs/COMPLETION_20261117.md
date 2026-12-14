# Bàn giao Give-AID — 2026-11-17

Đã triển khai trực tiếp trên ASP.NET Core 10 / EF Core SQL Server 10.0.11 và
React 19 / Vite 7 / TypeScript. Giữ Controllers → Services → DbContext, Users/JWT,
capability khách và đăng ký quan tâm cũ. Không đổi sang kiến trúc khác, không thêm
thư viện ứng dụng, không publish/push/nộp bài hoặc gửi email ra bên ngoài.

## Kết quả theo từng luồng

| Luồng | Database, API và giao diện đã nối | Kết quả kiểm chứng thực tế |
| --- | --- | --- |
| Support Give-AID / chiến dịch | Navbar tới `/support-giveaid`; modal chiến dịch giữ ProgrammeId. `/api/checkout` công bố mục đích và bên nhận, khóa khi thiếu cấu hình. Admin quản lý bên nhận tại `/admin/recipients` và mục đích qua CMS slug `support-giveaid`. Snapshot tên/config key/merchant được lưu vào donation. Báo cáo `/admin/donations` có nút phạm vi Give-AID/chiến dịch và bộ lọc NGO, campaign, ngày, trạng thái, tiền tệ. Lịch sử thành viên giữ cả VND/USD, tách khoản khách theo capability. | SQL integration xác nhận hai bên nhận, hai báo cáo, campaign chỉ tăng bởi khoản của campaign; guest không nhập vào lịch sử member. Frontend kiểm đúng payload/decimal, form lỗi, intent gửi lại và quyền truy cập. HTTP development trả canPay=false, mục đích chưa xác nhận, không giả lập thành công. |
| PayPal Sandbox Card Fields | Backend OAuth/create/capture/GET order tại origin Sandbox cố định. Frontend tải đúng Client ID/merchant, dùng bốn PayPal-hosted fields; không có ô PAN/CVV do Give-AID thu thập. Hiển thị nhãn Sandbox/Test card only, USD. Lưu order/capture/fee và đối chiếu order ID, reference/custom/invoice, merchant, amount, currency, final capture và COMPLETED trước Paid. Session application lock không giữ transaction SQL qua HTTP; request ID gateway ổn định, unique indexes bảo vệ gửi lặp. | Adapter PayPal cục bộ kiểm hai bên nhận, capture đồng thời, decline, timeout sau capture, reconciliation, cancellation và dữ liệu provider bị sửa. Không có giao dịch nào được kiểm chứng trên PayPal Sandbox/Recent Activity. Thiếu cấu hình bên nhận thực và xác nhận Card Fields. |
| Tài trợ và đồng hành | CampaignPartners nối Partners với Programmes; không tạo quan hệ NGO–Partner. Trong form sửa chiến dịch mở “Bên nhận Sandbox, tài trợ & sổ quỹ” để tìm/chọn, sửa vai trò/mô tả/thứ tự, ghi căn cứ, duyệt logo hoặc gỡ. Trang chi tiết có Sponsors & Supporting Organizations, chỉ public quan hệ confirmed, partner active; URL website chỉ HTTP(S). | SQL integration gắn hai đơn vị, kiểm thứ tự và loại căn cứ nội bộ khỏi output public; không dùng tên WHO hay thương hiệu thật làm tài trợ mặc định. Kiểm trực quan desktop/mobile chưa thực hiện được. |
| Use of Funds | Tab Use of Funds gọi báo cáo theo đúng campaign; `/giveaid/use-of-funds` là báo cáo Give-AID riêng. Admin `/admin/funds` chọn sổ, tìm/lọc/phân trang, tạo draft, tải chứng từ gốc, đối chiếu, xuất bản/ẩn; có audit người/thời gian/RowVersion. Bản công khai đã che thông tin riêng tư được tải riêng rồi duyệt. Expense và Campaign Update khác loại; ProgrammeUpdates đã xuất bản cũng xuất hiện trên timeline. | SQL integration kiểm draft không vào tổng, original bị chặn với member/public, bản redacted chỉ public sau duyệt, phí 1 USD được trừ một lần: nhận 30, chi 5, còn 24 USD. Update 0 USD không tăng chi. Nguồn báo cáo, phí chưa biết và thiếu dữ liệu hoàn tiền được ghi rõ. Chưa có báo cáo chi thật do tổ chức cung cấp. |
| Tuyển tình nguyện viên | `/volunteers`, `/volunteers/:id`; Admin tạo/sửa/xem trước/publish/close tại `/admin/volunteers`. Member tải CV PDF qua multipart, xem `/user/applications`; Admin tìm/lọc/xem CV/ghi chú/xét hồ sơ tại `/admin/applications`. CV lưu ngoài webroot, API chỉ owner/Admin. | SQL integration chặn CV giả, >5 MB, trùng hồ sơ, quá hạn, tài khoản khác xem CV và nhảy thẳng từ Submitted/Screened sang Accepted. Kiểm UI multipart, giữ form khi lỗi và ẩn notes. Đăng ký quan tâm cũ giữ nguyên. |
| Phỏng vấn và email | Admin chọn giờ Việt Nam, hình thức, link HTTPS/địa điểm, liên hệ, hướng dẫn. “Lưu lịch và gửi thư mời” commit lịch trước SMTP. Một lịch hiện tại/hồ sơ, revision khi đổi lịch, lease chống gửi đồng thời; resend dùng chính lịch hiện tại. Email tiếng Anh có vị trí, giờ UTC+07:00, thông tin chuẩn bị/liên kết tài khoản; đổi lịch dùng tiêu đề Updated interview invitation. Invite via Gmail cũ được giữ. | SQL integration kiểm Failed → resend Sent → reschedule revision 2, vẫn một schedule ID, trạng thái InterviewScheduled độc lập email. SMTP loopback catcher thực nhận thư qua SmtpClient, kiểm thời gian và link. Không gửi thư ra Internet; UI/browser nhận thư và lịch trong một phiên browser chưa nghiệm thu trực quan. |

## Build, test và bằng chứng

- `dotnet build GiveAid.slnx --no-restore -v quiet`: thành công, 0 warning / 0 error.
- `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress`:
  **155/155 passed, 0 skipped**, với GIVEAID_SQLSERVER_TEST_CONNECTION trỏ đến
  `GiveAidDB_Tests_20261117_Completion`, SQL Server thật. Log:
  `artifacts/completion-20261117/backend-tests.txt`.
- `npm --prefix frontend run build`: thành công.
- `npm --prefix frontend run lint`: thành công, không warning.
- `npm --prefix frontend test -- --reporter=dot`: **217/217 passed, 20 files**.
  Log `artifacts/completion-20261117/frontend-tests.txt`.
- Các bài UI mock card cũ được thay bằng kiểm thử Card Fields/SDK giả lập,
  recipient/currency/intent mới. Giữ hồi quy backend mock VND với opt-in riêng,
  kiểm schema/index SQL cũ cùng các phần mở rộng mới; không coi SDK giả lập là Sandbox thật.
- HTTP development: `/support-giveaid`, `/volunteers`, `/giveaid/use-of-funds`
  trả 200 qua Vite/public document service. `/api/checkout` trả USD, mục đích
  chưa có, recipient chưa configured và canPay=false. `/api/volunteer-opportunities`
  trả danh sách rỗng thật. Không seed bài tuyển/tài trợ/báo cáo chi giả để lấp trang.
- Kiểm HTTP sau build cuối được lưu tại `artifacts/completion-20261117/http-smoke.json`;
  `/programmes` cũng trả 200. API chạy ở localhost:5080, Vite ở localhost:5173,
  email trong process hiện tại đang tắt. Kiểm database development thấy 49 donation
  lịch sử và 0 PaymentRecipients mới; không tự tạo bên nhận khi chưa có danh tính
  tài khoản được xác nhận. Backup đã qua RESTORE VERIFYONLY WITH CHECKSUM.
- CUA: inventory báo **“The browser access host is unavailable”**; cửa sổ Chrome
  đang minimized, getApp không lấy được state. Không có ảnh xác nhận desktop/mobile,
  không tuyên bố nghiệm thu UI trực quan. Kiểm RTL/HTTP không thay cho kiểm browser.
- Source checkpoint trước sửa: `artifacts/completion-20261117/source-before.zip`.
  Migration và backup: xem [DATABASE_COMPLETION.md](DATABASE_COMPLETION.md).

## Cấu hình còn cần cung cấp

Hai REST App riêng của hai tài khoản **Business Sandbox**: GiveAid và Organization.
Ví dụ trong `backend/GiveAid.Api/appsettings.Example.json`, chỉ chứa placeholder.
Từng key cấu hình cần ClientId, ClientSecret, MerchantId và CardFieldsEnabled.
ClientSecret đặt bằng user-secrets/backend env; không đưa vào Vite hay database.
Backend cố định Sandbox, không có lựa chọn live trên giao diện.

```powershell
# Từ gốc GiveAid; thay placeholder tại máy của người cấu hình.
dotnet user-secrets set 'PayPal:Accounts:GiveAid:ClientId' '<SANDBOX_CLIENT_ID>' --project backend/GiveAid.Api
dotnet user-secrets set 'PayPal:Accounts:GiveAid:ClientSecret' '<SANDBOX_SECRET>' --project backend/GiveAid.Api
dotnet user-secrets set 'PayPal:Accounts:GiveAid:MerchantId' '<SANDBOX_MERCHANT_ID>' --project backend/GiveAid.Api
dotnet user-secrets set 'PayPal:Accounts:GiveAid:CardFieldsEnabled' 'true' --project backend/GiveAid.Api
# Lặp lại với key Organization và REST App của tài khoản Business Sandbox thứ hai.
```

Chỉ bật CardFieldsEnabled sau khi kiểm tra hỗ trợ advanced card payments của tài
khoản. SDK vẫn kiểm isEligible và báo lỗi nếu không đủ điều kiện. Tham khảo
[PayPal Card Fields](https://developer.paypal.com/v5/expanded/integrate) và
[Orders capture](https://developer.paypal.com/api/orders/v2/orders-capture).

Trong Admin, thêm hai bên nhận với ConfigurationKey trùng backend và Merchant ID
đúng tài khoản, duyệt; tổ chức phải chọn NgoId. Chỉ một bản ghi Give-AID trực tiếp.
Tạo trang CMS tiếng Anh slug `support-giveaid`, nhập mục đích đã xác nhận và xuất
bản. Tạo chiến dịch USD với mục tiêu đã duyệt, cửa sổ nhận tiền đang mở, trạng thái
công khai; gắn bên nhận tổ chức đúng NGO. Campaign VND cũ được giữ nguyên, không
đổi sang USD để giữ lịch sử và số tiền; tạo campaign USD mới cho phiên thử nghiệm.
Key đã dùng phải tiếp tục trỏ đến đúng merchant cũ để capture/đối soát snapshot.

Email dùng lại nhóm `Email`/LocalEmailOptions và SMTP. Mặc định tắt; môi trường
hiện chạy cũng tắt email ngoài. Khi thử loopback, mở catcher rồi bật Email.Enabled,
Host=127.0.0.1, Port=1025, FromAddress hợp lệ, PublicBaseUrl=http://localhost:5173.
Không dùng SMTP thật trong các bài kiểm thử.

```powershell
powershell -NoProfile -File scripts/Start-LocalEmailCapture.ps1
# Trong process chạy API thử: Email__Enabled=true, Email__Host=127.0.0.1,
# Email__Port=1025; khởi động lại API để nhận cấu hình.
```

CV/chứng từ mặc định ở `storage/private`, ngoài webroot. Khi triển khai cần thư
mục bền vững có quyền đọc/ghi cho API, backup cả database lẫn private storage.
Validation kiểm MIME/extension, signature PDF và EOF, dung lượng <=5 MB; đây không
phải antivirus hoặc kiểm định toàn bộ nội dung PDF. Không đưa CV lên static host.

## Nội dung cần chủ dự án duyệt

Danh sách chỉ đọc tại `artifacts/completion-20261117/content-review.txt`; không xóa
bản ghi hoặc donation có sẵn. Các chiến dịch Simulation có ID 1, 2, 7–15; Partners
1–6 và CMS “Give-AID Simulation Guide” cần được chủ dự án review. Tệp báo cáo có
thêm các NGO/CMS khớp tiêu chí rà soát. Đây là dấu hiệu cần duyệt, không phải chỉ
thị xóa tự động.

Cần bổ sung mục đích pháp lý/hoạt động của khoản Support Give-AID, tên bên nhận
chính xác, hai cấu hình Sandbox, bài tuyển thật, căn cứ quan hệ tài trợ/quyền logo,
báo cáo chi và bản chứng từ được duyệt. Không có quan hệ WHO được tự gán.
Logo SVG trong `public/images/demo` là minh họa hư cấu cũ, không dùng làm bằng
chứng tài trợ mới. Ảnh hero trẻ em do người dùng cung cấp vẫn giữ nguyên; README
ảnh ghi chưa có tác giả/giấy phép, cần chủ dự án xác nhận quyền trước công bố ngoài.
Không dựng số liệu chi, tuyển dụng hay kết quả tài trợ để thay trạng thái rỗng.

## Các bước nghiệm thu trực quan/Sandbox còn lại

1. Desktop ~1366 px và mobile ~375 px: mở navbar Support Give-AID, kiểm tên/mục
   đích/amount USD. Thanh toán thẻ test, lưu order/capture và mở Recent Activity
   của tài khoản Give-AID. Tiếp tục donation một campaign, kiểm tài khoản tổ chức,
   hai bộ lọc Admin và tiến độ chỉ campaign tương ứng. Thử decline và bấm gửi lặp.
2. Admin mở edit campaign → “Bên nhận Sandbox, tài trợ & sổ quỹ”; gắn hai đối tác
   có căn cứ, nhập role/order/logo approval, lưu rồi mở lại. Trang public phải
   phân biệt organizer, funds recipient và supporting organizations.
3. `/admin/funds?programmeId=<id>`: tạo draft, tải original riêng tư, tải bản redacted,
   mở lại bản ghi, đối chiếu/duyệt public/xuất bản. Tab Use of Funds phải tính đúng
   Expense, bỏ draft/ẩn và không cộng Campaign Update vào spent. Kiểm cả sổ Give-AID.
4. Tạo/publish bài tuyển. Member Apply PDF; Admin sơ duyệt, lưu lịch và gửi vào
   loopback catcher. Mở `/user/applications/:id`, kiểm giờ Việt Nam và CV. Tắt mail
   để thử Failed, bật lại/resend, đổi lịch. Đăng nhập tài khoản khác thử URL CV.
5. Reload từng màn hình sau lưu; đăng nhập lại nếu JWT memory-only bị xóa khi reload.
   Xác nhận dữ liệu đến từ API, không từ state cục bộ. Kiểm bàn phím, vùng cuộn,
   dialog PDF và ảnh/tệp công khai trên cả hai viewport.

Hiện không có kết quả PayPal Recent Activity hoặc bộ ảnh desktop/mobile để xác
nhận các bước này đã chạy trong browser. Không dùng các kết quả cục bộ thay cho
nghiệm thu bên ngoài còn thiếu.
