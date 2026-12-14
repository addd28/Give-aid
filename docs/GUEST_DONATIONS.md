# Quyên góp không cần đăng nhập

Yêu cầu mới ngày 2026-11-03 thay quy tắc donate bắt buộc đăng nhập. Giữ Admin/User,
16 bảng và Ngos/Partners độc lập. Thanh toán vẫn là mock, không trừ tiền thật.

## Dùng thử

Mở http://localhost:5173/donate/new hoặc nút Quyên góp trên programme/lĩnh vực.
Khách nhập tên, email, số tiền, lời nhắn tùy chọn và ẩn tên công khai; tiếp tục
thanh toán ngay. Thẻ mẫu `4242424242424242` thành công, `4000000000000002` thất
bại, `4000000000003220` Processing rồi kiểm lại sau 5 giây, `4000000000009995`
chưa rõ kết quả. Nhập tên mẫu, hạn dùng tương lai và CVV 3 số; không dùng thẻ thật.

Trang `/donations/{id}` của khách cần quyền riêng đã nhận khi tạo hoặc từ fragment
email. Chọn Lưu đường dẫn tra cứu riêng tư để giữ lại đường dẫn có hạn. Không cần
login, không tìm theo email, không tự tạo tài khoản hoặc claim khoản cũ. Người
đăng nhập được điền sẵn tên/email, khoản mới gắn UserId từ JWT và xuất hiện trong
`/user/donations`. Ẩn danh chỉ ẩn tên công khai, không xóa snapshot đối với owner/admin.

## API và quyền

Account API `/api/donations` giữ Authorize/ownership; `/api/admin/donations` giữ
role Admin. JSON không nhận UserId/status/success từ client. Guest API riêng:

| Method/path | Quyền và kết quả |
| --- | --- |
| POST `/api/guest-donations/checkout` body `{}` | Server cấp checkout token ký, hạn 24h; không cookie |
| POST `/api/guest-donations` | Header `X-Guest-Checkout`; name/email bắt buộc, cùng scope/key/payload trả cùng Id và access token |
| GET `/api/guest-donations/{id}` | Header `X-Donation-Access` đúng Id, chưa hết hạn; không có endpoint guest list |
| POST `/{id}/payments` dưới guest prefix | Cùng capability; mock card request giống account API |
| POST `/{id}/reconcile`, `/{id}/cancel` | Cùng capability, body `{}`; giữ quy tắc payment cũ |
| POST `/{id}/receipt` | Cùng capability, body `{}`; chỉ gửi xác nhận khi Paid và SMTP local được bật |

Guest create body ví dụ (key đủ 16–64 ký tự, không dùng lại cho nội dung khác):

```json
{"programmeId":null,"generalCauseId":1,"amount":"100000.25","currency":"VND","donorName":"Khách thử","donorEmail":"guest@example.invalid","message":"Cùng đồng hành","isAnonymous":true,"idempotencyKey":"new-checkout-intent-example"}
```

Guest create response trả `guestAccessToken` và `guestAccessExpiresAtUtc`, nhưng
detail/list không trả raw token. Chỉ đúng owner/admin/capability thấy snapshot
riêng; programme DTO không có email/hash/token. Missing/wrong/expired/cross-donation
capability trả 404 thống nhất. Input không hợp lệ 400, scope/key khác payload 409,
quá giới hạn public 429. Public endpoints giới hạn 60 requests/phút/IP/instance,
request size 256/4096 bytes, input lengths và decimal do server kiểm.

## Token, idempotency và lưu trữ

Checkout có nonce ngẫu nhiên 256 bit, timestamp và HMAC-SHA256 với domain riêng
trên khóa server. Client không tự chọn scope. DB lưu SHA-256 của checkout;
index unique `(GuestCheckoutHash, IdempotencyKey)` lọc non-NULL. Index user/key
lọc UserId non-NULL. Application lock và transaction giữ create race an toàn.
Canonical payload gồm target/exact decimal/VND/message/IsAnonymous/contact;
account requests cũ không gửi contact giữ định dạng RequestHash cũ để replay được.

Access token riêng mỗi donation được HMAC từ checkout + donation Id, chỉ hash lưu
DB, hạn 30 ngày từ tạo. Derivation cho phép retry create sau mất response nhận
lại cùng quyền, không cấp quyền chỉ từ Id. Không dùng email làm định danh khách.
Khóa JWT server cần ổn định giữa các instance; đổi khóa vô hiệu checkout cũ nhưng
access đã phát vẫn kiểm hash đến hạn. Không log token/header hoặc SMTP exception.

Frontend lưu scope, pending intent và access theo donation trong sessionStorage
của tab, không localStorage. Nó giữ intent khi lỗi mạng, xóa intent sau create
thành công, giữ token khi reload. Email link dùng `#access=...`; fragment không gửi
trong HTTP URL, được xóa khỏi thanh địa chỉ sau nhập và API chỉ nhận token qua
header. Không cookie, `credentials: omit`, CORS vẫn exact origin allowlist; không
mở wildcard/credential CORS hoặc nới auth cho lịch sử/cộng đồng/admin.
Đóng tab/mất browser storage cần email/đường dẫn đã giữ, không có lookup email hoặc
claim history. SessionStorage vẫn là secret cùng origin: bảo vệ XSS, dùng HTTPS,
redact custom headers ở proxy/telemetry khi triển khai. Rate limit nhiều instance
cần thực thi thêm ở proxy dùng chung; không tin X-Forwarded-For chưa được cấu hình.

## Schema và migration

`20261103102147_GuestDonations` mở rộng DB Code First hiện có, không tạo lại DB:
UserId nullable; DonorName nvarchar(150)/DonorEmail nvarchar(254) bắt buộc; hai
guest hash char(64) BIN2, access expiry datetime2(3); receipt status/lease/SentAt.
Hiện có **16 bảng / 184 cột / 19 FK / 70 CHECK / 30 NC index**.

Migration thêm snapshot nullable, UPDATE JOIN Users để backfill, kiểm tra dữ liệu
rồi đổi NOT NULL. Guest bắt buộc đủ hash/expiry; account không có guest fields.
XOR, VND/Amount, financial indexes/FK và RowVersion giữ nguyên. Down chủ động từ
chối làm mất snapshot; rollback cần kế hoạch backup/forward migration có review.

Máy hiện tại dùng localhost / GiveAidDB_Development và test DB riêng
GiveAidDB_Tests_20261102_dc397007. Script `scripts/Upgrade-GuestDonations.ps1`
guard đúng các target/migration/table count, tắt seed, chỉ đặt connection trong
process rồi khôi phục. Sau backup COPY_ONLY/CHECKSUM đã kiểm:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Upgrade-GuestDonations.ps1 -Mode Test
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Upgrade-GuestDonations.ps1 -Mode RunTests
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Upgrade-GuestDonations.ps1 -Mode Development
```

Script phụ thuộc user-secrets/Windows Auth của máy này. Trên máy khác cấp connection
an toàn, inspect/back up target hiện có rồi áp dụng EF migration tương ứng. Không
chạy SQL reference/init cùng EF; SQL Current export là lựa chọn schema/history,
không seed. InitialCreate export giữ lịch sử 176 cột, không phải schema mới.

## Email capture và thanh toán

Sau Succeeded/reconcile, Paid đã commit trước email. Receipt lưu Pending ban đầu,
claim Sending/lease 2 phút bằng khóa DB, SMTP ngoài transaction, Sent + SentAt chỉ
sau DATA được SMTP chấp nhận. Disabled email giữ Pending, không giả đã gửi; SMTP
lỗi ghi Failed, không đảo Paid. Email chứa confirmation và link capability.
Chỉ cấu hình loopback SMTP được dùng; không tự gửi thư ra ngoài.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-LocalEmailCapture.ps1
# Trong terminal API trước khi chạy API:
$env:Email__Enabled='true'
$env:Email__Host='127.0.0.1'
$env:Email__Port='1025'
$env:Email__PublicBaseUrl='http://localhost:5173'
```

Chỉ dùng email/dữ liệu tổng hợp khi thử. Không có email worker/outbox cho receipt
vì DB không lưu raw capability. Người có token có thể retry; Sent không gửi lại.
Crash sau SMTP ACK trước ghi Sent có thể gây trùng khi retry sau lease: kiểm
capture trước retry, không hứa exactly-once. Capture `.eml` có link riêng, cần giữ
kín như email thật; không đưa vào log công khai/commit. Worker invitation cũ dùng
cùng Email.Enabled nên cũng chỉ bật trong môi trường capture thích hợp.

## Số liệu

RaisedAmount chỉ tổng Paid của programme, gồm guest + account, không gồm general
cause. SuccessfulDonationCount là số hàng Paid đúng programme. DonorCount/PaidDonorCount
chỉ distinct UserId khác NULL; không phải tổng người thật bao gồm khách. UI hiển
thị lượt quyên góp thành công; không dùng email chưa xác minh để khẳng định donor.

Kết quả/giới hạn mới và các lệnh đã chạy thật xem PROGRESS/TEST_REPORT. Tests SQL
không dùng SQLite/InMemory để chứng minh locking/index. Browser/mobile/E2E chỉ
được ghi pass khi có quan sát thực tế, tách khỏi frontend mocks.
