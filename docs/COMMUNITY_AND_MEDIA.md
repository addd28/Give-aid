# Cộng đồng, gallery và email — giai đoạn 06

Ngày kiểm chứng: 2026-11-03. Tiếp tục trên 16 bảng và database hiện có; không có
migration mới, không nối Ngos với Partners. Nội dung câu hỏi/phản hồi/lời mời/chú
thích là plain text, render bằng React text nodes; không hỗ trợ rich HTML.

## Luồng hiện hành — chia sẻ qua Gmail (2026-11-05)

Chi tiết chiến dịch công khai có nút Chia sẻ cạnh Donate. Menu gồm Mời qua Gmail
và Sao chép liên kết, dùng được khi chưa đăng nhập. Gmail mở tab mới ngay từ link
bấm, điền tên/link của chiến dịch hiện tại, để trống người nhận. Người dùng tự
chọn người nhận và bấm Gửi trong Gmail; Give-AID không nhận kết quả gửi.

Trang /user/invitations thay form email và lịch sử SMTP bằng Chia sẻ Give-AID
(trang chủ) và Chọn chiến dịch để chia sẻ (public API + picker hiện có). Query
programme giữ tương thích với link cũ và return-after-login. Hai màn hình dùng
chung CampaignShare. Không gọi API gửi/history/settings SMTP trong luồng member
mới; backend và admin history cũ vẫn giữ để bảo toàn dữ liệu.

Cấu hình trong frontend/.env.local khi có địa chỉ public thực tế:

```dotenv
VITE_PUBLIC_SITE_URL=https://your-giveaid-domain.example
```

Thay bằng origin thật, không phải API/Gmail URL. Đây là giá trị public, không có
secret. Khởi động lại Vite sau khi đổi env; production cần build lại. Không cấu
hình thì dùng window.location.origin. Localhost/127.0.0.1 chỉ mở được trên cùng
máy, cần origin frontend có thể truy cập công khai để mời người khác. Backend
Email:PublicBaseUrl không được frontend đọc; luồng Gmail dùng biến VITE riêng.
Route chia sẻ luôn /programmes/:slug hoặc /, bỏ path/query/hash từ base config.

Demo: mở hai campaign → Chia sẻ → Mời qua Gmail, kiểm tên/link/người nhận trống;
không cần SMTP và không bấm Send để kiểm tra. Thử copy, Close/Escape/outside,
đổi campaign; member thử chọn homepage/chiến dịch và tìm kiếm/phân trang. Clipboard
bị từ chối/unavailable/timeout thì trường link vẫn có thể chọn sao chép thủ công.
Chi tiết kết quả và giới hạn: [GMAIL_SHARING_REPORT.md](GMAIL_SHARING_REPORT.md).

Các mục email SMTP bên dưới mô tả backend/admin legacy được bảo toàn, không phải
form Mời bạn đồng hành hiện tại.

## Chạy và dùng giao diện

Giữ connection string development và JWT theo [AUTH_AND_DIRECTORY.md](AUTH_AND_DIRECTORY.md).
Chạy API/frontend như README; không chạy SQL init hoặc tạo lại DB.

- Programme detail có “Đăng ký tham gia” khi Upcoming/Ongoing và chưa kết thúc,
  cùng link “Mời bạn đồng hành”. User dùng `/user/registrations`, `/user/queries`,
  `/user/invitations`; chỉ xem/thao tác dữ liệu thuộc tài khoản hiện tại.
- Admin dùng `/admin/registrations` để duyệt/từ chối, `/admin/queries` để trả lời/
  chuyển trạng thái, `/admin/invitations` để theo dõi và retry khi được phép.
- `/gallery` và ảnh trong programme detail chỉ lấy ảnh công khai. Admin vào
  `/admin/gallery`, chọn programme rồi chọn owner là programme hoặc một update
  của programme đó; có thể upload trước khi update được công bố. Metadata ảnh
  sửa caption/thứ tự, xóa cần xác nhận riêng trong UI.
- Chưa tạo admin/demo user tồn tại. Nếu cần admin, người dùng tự chọn tài khoản
  qua secure bootstrap theo tài liệu auth. Không có mật khẩu mặc định trong source.

## Backend email lời mời legacy — cấu hình và demo (2026-11-05)

Tái sử dụng Invitations và SMTP adapter/hàng đợi hiện có; không migration.
Mặc định Email:Enabled=false: POST vẫn lưu Pending, chưa gửi email. Trang mời
đọc GET /api/invitations/settings để hiển thị dịch vụ đang tắt hoặc cấu hình
chưa hợp lệ; không giả báo Sent. Sau khi thay cấu hình cần khởi động lại API.

### Demo bằng mail catcher cục bộ

Từ gốc GiveAid, terminal capture:

```powershell
powershell -NoProfile -File scripts/Start-LocalEmailCapture.ps1
```

Script bind 127.0.0.1:1025, ghi file .eml tại artifacts/email-capture, không relay.
Chỉ dùng địa chỉ tổng hợp như friend@example.invalid khi demo. Terminal API:

```powershell
$env:Email__Enabled = 'true'
$env:Email__Host = '127.0.0.1'
$env:Email__Port = '1025'
$env:Email__UseSsl = 'false'
$env:Email__AllowExternalDelivery = 'false'
$env:Email__FromAddress = 'giveaid@example.invalid'
$env:Email__PublicBaseUrl = 'http://127.0.0.1:5173'
$env:Database__SeedReferenceData = 'false'
dotnet run --project backend/GiveAid.Api --launch-profile http
```

Form member SMTP đã được thay bằng Gmail theo yêu cầu mới. Để kiểm thử backend
legacy, dùng các API POST/GET /api/invitations với bearer token hoặc bộ tests
InvitationCompletionTests/Phase06CommunityTests; chỉ dùng email .invalid và
SMTP capture. Admin /admin/invitations vẫn theo dõi/retry dữ liệu cũ. Backend
lưu Pending; worker mỗi 5 giây claim Sending rồi ghi Sent sau SMTP accepted DATA.
Mở .eml để xem cả text/plain và text/html.
Thử tắt catcher rồi tạo lời mời mới: Failed có thông báo an toàn và lịch retry.
Khởi động lại catcher, đợi backoff hoặc retry khi được phép, kiểm tra Sent.
Sent chỉ là SMTP chấp nhận, không xác nhận inbox hay người nhận đã đọc.
Dừng API/catcher bằng Ctrl+C; xóa các biến Email__* đã đặt trong terminal demo
trước lần chạy khác. Không dùng cấu hình SMTP thật để demo tự động.

### Cấu hình SMTP ngoài cho lời mời

Các giá trị thực phải đặt bằng environment hoặc dotnet user-secrets của
backend/GiveAid.Api; appsettings.Example.json chỉ là mẫu, không tự nạp.

| Khóa environment | Giá trị cần điền |
| --- | --- |
| Email__Enabled | true để worker hoạt động |
| Email__AllowExternalDelivery | true để cho phép host SMTP ngoài |
| Email__Host / Email__Port | Host SMTP và cổng STARTTLS của nhà cung cấp, thường 587 |
| Email__UseSsl | true bắt buộc với host ngoài |
| Email__UserName / Email__Password | Thông tin SMTP/app password theo nhà cung cấp; không commit/log |
| Email__FromAddress | Email thuộc Give-AID được nhà cung cấp cho phép gửi |
| Email__PublicBaseUrl | Origin HTTPS frontend, ví dụ https://giveaid.example; không path/query/fragment/userinfo |
| Invitations__MaxPerHour | Mặc định 5, hợp lệ 1–1.000 lời mời/tài khoản/giờ |
| Invitations__ResendCooldownMinutes | Mặc định 10, hợp lệ 1–1.440 phút cho cùng email/programme |

Địa chỉ From và tên GIVE-AID lấy từ server; tên người mời chỉ trong nội dung.
HTML encode tên, tiêu đề, lời nhắn và URL. Email multipart có plain text và HTML;
link do backend tạo từ origin cấu hình + slug của programme đang public, hoặc /.
Không chấp nhận URL đích từ client, không tự tạo tài khoản cho người nhận.

Adapter tái sử dụng System.Net.Mail.SmtpClient: UseSsl bật STARTTLS, không hỗ trợ
implicit TLS cổng 465 hoặc OAuth riêng. Dùng SMTP hỗ trợ STARTTLS và cơ chế xác
thực hiện có; không tắt kiểm tra chứng chỉ. Xem
[Microsoft: EnableSsl](https://learn.microsoft.com/en-us/dotnet/api/system.net.mail.smtpclient.enablessl?view=net-10.0)
và [AlternateViews](https://learn.microsoft.com/en-us/dotnet/api/system.net.mail.mailmessage.alternateviews?view=net-10.0).
Settings chỉ kiểm cấu hình, chưa kiểm kết nối/credential/provider. Lỗi gửi trả
Failed chung, không lộ SMTP exception/secret. Cấu hình SMTP ngoài áp dụng cho
invitation; guest donation receipt giữ phạm vi local capture đã có.

Chưa được cung cấp tài khoản SMTP hoặc địa chỉ thật để kiểm thử. Bản này chỉ
kiểm chứng SMTP loopback .invalid, chưa chứng minh khả năng phát thư qua provider
thật, vào inbox, render trên từng email client hoặc SPF/DKIM/DMARC của miền gửi.
Bật worker sẽ xử lý cả Pending/Failed đến hạn đang có trong DB: kiểm tra lịch sử
và môi trường trước khi bật trên dữ liệu thực.

## Đăng ký tham gia

Chương trình nhận interest khi public (NGO/Cause active), status Upcoming/Ongoing
và `EndsAtUtc > server UTC now`. Lịch này độc lập cửa sổ gây quỹ. Không thêm cột
AcceptsRegistrations ngoài schema. User có thể chọn programme bằng search/pagination;
UI chặn chương trình đã kết thúc, API kiểm lại điều kiện khi ghi.

Unique `(ProgrammeId, UserId)` và transaction khóa programme bảo đảm một hàng.
Double-click cùng lời nhắn Pending trả lại hàng cũ. Sửa lời nhắn Pending hoặc
đăng ký lại Cancelled cần RowVersion; reapply chuyển Pending, xóa review hiện tại,
giữ Id và RegisteredAtUtc. Không tự ghi đè Approved/Rejected. User được hủy
Pending/Approved; Rejected cần admin xử lý, không hủy rồi vượt qua quyết định.
Admin được duyệt/từ chối hàng chưa Cancelled; reviewer/time lấy từ token/server.
Stale writer trả 409, UI tải lại phiên bản trước khi xử lý tiếp.

| Endpoint | Input/kết quả |
| --- | --- |
| `GET /api/registrations` | History owner; filter `programmeId`, `status`, `search` |
| `GET /api/registrations/{id}` | Owner detail; 404 khi khác owner |
| `POST /api/registrations` | `{programmeId, message?, rowVersion?}`; 201 mới, 200 dùng/cập nhật hàng cũ |
| `POST /api/registrations/{id}/cancel` | `{rowVersion}`; DTO mới |
| `GET /api/admin/registrations`, `GET .../{id}` | Admin lookup |
| `PUT /api/admin/registrations/{id}` | `{status: "Approved" hoặc "Rejected", rowVersion}` |

Response gồm programme, user name/email trong scope cho phép, message, review,
RowVersion và `canCancel`/`canReapply`. Message tối đa 500 ký tự.

## Câu hỏi và lịch sử hội thoại

User tạo Subject 1–200 và Content 1–4.000 ký tự, mặc định Open. Không sửa/xóa câu
hỏi gốc hay phản hồi đã gửi; nội dung lịch sử được giữ nguyên. Reply tối đa 4.000
ký tự, sender lấy từ token. User reply trên Resolved mở lại Open; admin reply
chuyển InProgress. Closed chặn thêm phản hồi; admin có thể đổi trạng thái để mở lại.
Mọi reply/status update dùng RowVersion của query cha trong transaction; thêm
reply và đổi query cùng thành công hoặc rollback, kể cả hai request cùng timestamp.

| Endpoint | Input/kết quả |
| --- | --- |
| `GET /api/queries`, `GET /api/queries/{id}` | Owner list/detail; subject search/status filter |
| `POST /api/queries` | `{subject, content}`; 201 |
| `GET /api/queries/{id}/replies` | Owner history có pagination, mới nhất trước |
| `POST /api/queries/{id}/replies` | `{content, rowVersion}`; trả query cha với version mới |
| `GET /api/admin/queries`, `GET .../{id}`, `GET .../{id}/replies` | Admin xem trong scope quản trị |
| `POST /api/admin/queries/{id}/replies` | `{content, rowVersion}`; trả query mới |
| `PUT /api/admin/queries/{id}/status` | `{status, rowVersion}`; Open/InProgress/Resolved/Closed |

UI giữ bản nháp reply khi gặp stale 409, tải lại root/history để user gửi lại với
version hiện tại. List chỉ lấy excerpt 240 ký tự bằng SQL, detail lấy nội dung đầy đủ.

## Hàng đợi Invitations

| Endpoint | Input/kết quả |
| --- | --- |
| `POST /api/invitations` | `{recipientEmail, programmeId?, message?}`; 201 Pending |
| `GET /api/invitations`, `GET .../{id}` | Owner history/detail |
| `GET /api/invitations/settings` | Authenticated; quota/cooldown/attempt limit và thông báo cấu hình an toàn |
| `POST /api/invitations/{id}/retry` | Body `{}`; enqueue lại Failed đủ điều kiện |
| `GET /api/admin/invitations`, `GET .../{id}` | Admin lookup |
| `POST /api/admin/invitations/{id}/retry` | Body `{}`; cùng giới hạn, không có API tùy ý đặt Sent |

Email tối đa 254 ký tự, không display-name/CRLF; message tối đa 1.000, programme
nếu có phải public. Không mời chính email của mình. Lock DB theo sender bảo vệ
quota cấu hình (mặc định **5 lời mời/giờ/user**) giữa nhiều process. Cùng recipient/programme trong
cooldown cấu hình (mặc định 10 phút) bị 409 để tránh double-click. Quota 429 hiển thị thông báo thực từ server.

Worker claim Pending/Failed đến hạn bằng SQL row lock/READPAST, đổi Sending và
tăng AttemptCount, commit lease 2 phút, rồi gọi SMTP **ngoài DB transaction**.
Finalize kiểm status/attempt hiện tại rồi mới ghi Sent/SentAtUtc hoặc Failed.
Lỗi provider không được log/lưu nguyên văn; LastError dùng thông báo cố định.
Sender/đích programme được kiểm tra lại trước gửi.

Tối đa 3 lượt xử lý; lỗi SMTP thông thường backoff 1 phút rồi 5 phút. User/admin
không tăng giới hạn hoặc bỏ backoff qua retry endpoint. Lease Sending quá hạn
chuyển Failed, NextAttemptAtUtc=null, yêu cầu kiểm tra với người nhận/dịch vụ email và retry rõ ràng, không
tự gửi lại một kết quả chưa biết. SMTP/DB không có transaction phân tán: crash sau
SMTP acceptance trước finalize có thể dẫn đến gửi trùng nếu retry; không tuyên bố
exactly-once. Không thêm bảng outbox hoặc trạng thái enum ngoài thiết kế.

## Gallery và bytes trên local storage

| Endpoint | Hành vi |
| --- | --- |
| `GET /api/gallery` | Public listing; `programmeId` gồm ảnh trực tiếp + published updates, hoặc lọc `programmeUpdateId` |
| `GET /api/media/{guid}.png` hoặc `.jpg` | Kiểm quyền/publication tại mỗi lần đọc bytes, không static serving |
| `GET /api/admin/gallery` | Admin thấy cả draft, cùng filter/pagination |
| `POST /api/admin/gallery` | Multipart: `file`, đúng một `programmeId`/`programmeUpdateId`, `caption?`, `displayOrder` |
| `PUT /api/admin/gallery/{id}` | JSON `{caption, displayOrder}`, không đổi owner |
| `DELETE /api/admin/gallery/{id}` | Xóa metadata rồi xóa managed file; 204. Nếu ảnh đang là ảnh bìa programme, trả 409 và yêu cầu đổi/gỡ ảnh bìa trước. |

Caption tối đa 300; thứ tự nguyên không âm. Chỉ PNG/JPEG tối đa **5 MB** và
**4096 × 4096**; request multipart có giới hạn 6 MB gồm overhead. Kiểm MIME/đuôi/
signature/cấu trúc: PNG kiểm CRC/chunks, bounded zlib rows, không interlace/APNG/
16-bit; JPEG kiểm markers, frame/scan headers và kích thước, không tái mã hóa ảnh.
Không nhận SVG/GIF/WebP hoặc file đổi đuôi/đính payload sau ảnh. Filename gốc bị
bỏ qua; lưu GUID + đuôi server xác định, không ghi theo path do client truyền.

Mặc định bytes ở `GiveAid/storage/uploads/`, **ngoài wwwroot**; có thể đặt absolute
`Storage:RootPath` bằng cấu hình ngoài source. DB chỉ giữ đường dẫn managed
`/api/media/<guid>.<ext>`. Response có image Content-Type, nosniff, sandbox CSP và
no-store. Public phải có programme visible và update published/PublishedAtUtc
đã tới; unpublish hoặc ẩn parent chặn cả URL bytes cũ. Admin xem draft bằng fetch
Bearer rồi blob URL trong memory, có revoke khi unmount; không token trong URL.

Gallery không có RowVersion: caption/thứ tự theo lần ghi cuối; upload owner cố định.
Nếu SaveChanges lỗi, file mới được bù xóa; nếu metadata đã commit thì giữ file khi
response bị hủy. Xóa metadata xong nhưng xóa file lỗi có thể để orphan; file orphan
không được serve khi không có DB row. SQL và filesystem không atomic khi process
crash. Không có tự động quét/xóa tệp hoặc migration dữ liệu.

**Backup phải gồm cả DB và toàn bộ thư mục Storage:RootPath**. Dừng API/uploads
để lấy một mốc nhất quán, bảo toàn tên GUID và khôi phục cả hai cùng mốc. File SQL
export/DB backup riêng không chứa bytes ảnh. `storage/uploads/`, captures và
artifacts bị Git ignore; không dùng Git làm bản sao lưu ảnh.

## Kiểm chứng và giới hạn

- Backend **88/88 pass, 0 skip**, gồm 17 case mới. SQL Server test DB hiện có:
  ownership/role, concurrent duplicate registration, stale/cancel/reapply/window,
  conversation rollback/history, quota/duplicate invitation, real TCP SMTP capture
  250/550, lease recovery/backoff/3 attempts, parent visibility, PNG/JPEG roundtrip,
  XOR/spoof/truncated/oversize uploads, draft/future/unpublish/hidden parent và bù xóa file.
- Frontend **85/85 pass**, gồm 24 case mới, HTTP mocks. Build/lint pass, EF không
  pending model changes. Live Kestrel smoke: public gallery/health 200, invalid
  page 400, missing image 404, user/admin routes không token 401.
- SMTP capture nhận/từ chối thật ở loopback trong SQL tests; dispatcher được gọi
  trực tiếp trong test, không bật worker gửi từ dữ liệu development. Script
  capture standalone cũng đã smoke bằng SMTP client thực và tự dừng với `-Once`.
- Không gửi email ra ngoài, không create/drop/init/migrate DB, không sửa schema/
  secrets hoặc tạo admin development. Test data commit/cleanup theo đúng scenario;
  identity/rowversion counters có thể tăng, số bản ghi mẫu được giữ nguyên.
- Chưa QA browser/mobile/E2E trình duyệt, bật worker trên DB development, SMTP thật,
  production/clean restore hoặc backup/restore files thực tế. Giai đoạn 07 là bước
  tiếp theo để kiểm tích hợp toàn dự án theo requirement coverage.
