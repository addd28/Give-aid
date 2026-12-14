# Donation và thanh toán mô phỏng — giai đoạn 05

Quy tắc donate không bắt buộc đăng nhập đã thay đổi ngày 2026-11-03:
[GUEST_DONATIONS.md](GUEST_DONATIONS.md) là hợp đồng guest/snapshot/migration hiện
hành. Account API bên dưới vẫn bảo vệ bằng JWT; không dùng nó cho guest.

Đã kiểm chứng bằng build, HTTP integration với SQL Server thật và frontend tests
ngày 2026-11-03. Chưa kiểm browser/mobile trực tiếp. Đây là thanh toán mô phỏng;
không kết nối ngân hàng hoặc gateway thật, không trừ tiền thật.

## Chạy và thử luồng

Dùng database development hiện có và cấu hình auth theo
[AUTH_AND_DIRECTORY.md](AUTH_AND_DIRECTORY.md). Không chạy lại initial migration/SQL init;
nâng cấp GuestDonations trên DB hiện có theo tài liệu guest. Không có tài khoản/mật khẩu demo được tạo sẵn; đăng ký một User qua
UI khi tự thử. Admin bootstrap dùng secure prompt theo tài liệu auth nếu cần.

Từ gốc dự án, mở hai terminal:

```powershell
dotnet run --project backend/GiveAid.Api --launch-profile http
```

```powershell
Set-Location frontend
npm run dev
```

1. Mở `http://localhost:5173/donate/new`, không bắt buộc đăng nhập; hoặc chọn
   Quyên góp trên programme/cause. Màn `/donate` có đường dẫn tới cả hai loại đích.
2. Chọn đúng một programme đang mở gây quỹ hoặc một general cause còn active.
   Nhập số tiền không có dấu phân cách nghìn, ví dụ `100000.50`, lời nhắn tùy chọn
   và lựa chọn ẩn tên công khai. Tạo donation chưa làm tăng tổng gây quỹ.
3. Ở chi tiết donation, dùng thẻ mẫu bên dưới, tên có chữ và ít nhất hai ký tự,
   hạn dùng tháng hiện tại hoặc tương lai, CVV mẫu đúng ba chữ số.
4. Khi bị từ chối, chọn “Thử thanh toán lại” để mở attempt mới trên cùng donation.
   Khi đang xử lý/chưa rõ kết quả, chọn “Kiểm tra kết quả”; không tạo attempt mới.
5. `/user/donations` xem lịch sử của tài khoản hiện tại. Admin dùng
   `/admin/donations` để tìm mã/thành viên, lọc trạng thái, xem chi tiết và thống kê.
   Admin có thể đối soát attempt đang mở, không có thao tác tùy ý đặt Paid.

| Số thẻ mẫu | Kết quả từ adapter phía server |
| --- | --- |
| `4242424242424242` | Succeeded ngay |
| `4000000000000002` | Failed; có thể retry bằng key mới nếu donation còn hợp lệ |
| `4000000000003220` | Processing; kiểm tra sau ít nhất 5 giây tính từ lúc tạo attempt sẽ Succeeded |
| `4000000000009995` | Processing/chưa rõ kết quả; giữ attempt mở, không tự hết hạn hoặc cho retry |

Chỉ bốn số mẫu được chấp nhận. UI gửi thẻ qua request hiện tại rồi xóa ô nhập ngay
khi bắt đầu gửi; không đưa PAN/CVV vào storage, route hoặc React state. Backend
validate số mẫu/Luhn, holder, expiry, CVV và Credit/Debit; chỉ lưu Visa/last4,
không lưu holder, raw PAN hoặc CVV. Kết quả adapter dựa trên metadata mẫu đã lưu
nên server khác vẫn đối soát được reservation sau mất kết nối/khởi động lại.

## Hợp đồng HTTP

Tất cả endpoint dưới đây cần `Authorization: Bearer <accessToken>`, có no-store.
Server lấy chủ sở hữu từ token; client không truyền UserId, role hoặc trạng thái.
Endpoint admin cần role Admin. JSON input từ chối trường lạ, kể cả `status` hoặc
`success` trong yêu cầu đối soát.

| Method/path | Hành vi |
| --- | --- |
| `POST /api/donations` | Tạo: 201 + Location; replay cùng key/payload: 200, cùng Id |
| `GET /api/donations` | Danh sách chỉ của user hiện tại |
| `GET /api/donations/{id}` | Donation + lịch sử attempts chỉ của chủ sở hữu |
| `POST /api/donations/{id}/payments` | Đặt reservation và gọi mock; 200 nếu có kết quả cuối, 202 nếu còn mở |
| `POST /api/donations/{id}/reconcile` | Body `{}`; hỏi adapter server và áp dụng kết quả đã xác minh; 200/202 |
| `POST /api/donations/{id}/cancel` | Body `{}`; hủy donation còn Pending và không có attempt mở; 204 |
| `GET /api/admin/donations` | Tra cứu toàn bộ donation |
| `GET /api/admin/donations/statistics` | Tổng số/trạng thái, Paid amount gồm khách, tách programme/general cause, distinct tài khoản khác NULL |
| `GET /api/admin/donations/{id}` | Chi tiết phục vụ quản trị |
| `POST /api/admin/donations/{id}/reconcile` | Body `{}`; đối soát qua adapter, không sửa tùy ý kết quả |

List hỗ trợ `page` (1–1.000.000), `pageSize` (1–50, mặc định 12), `search`
(tối đa 100 ký tự: mã donation/tên/email trong scope được phép), `status`
(`Pending`, `Paid`, `Cancelled`, `Expired`). Thứ tự CreatedAtUtc rồi Id giảm dần.
Body list: `items`, `totalCount`, `page`, `pageSize`. Detail: `donation`, `payments`;
attempts cũng theo thời gian/Id giảm dần. Các cờ `canPay`, `hasOpenAttempt`,
`attemptCount`, `canReconcile` do server trả để hướng dẫn UI; API vẫn tự kiểm tra
lại khi thực hiện thao tác.

Ví dụ tạo theo programme (đổi Id thành programme thực đang mở):

```json
{
  "programmeId": 4,
  "generalCauseId": null,
  "amount": "100000.50",
  "currency": "VND",
  "message": "Cùng sẻ chia",
  "isAnonymous": true,
  "idempotencyKey": "example-donation-20261103"
}
```

Quyên góp general cause đổi `programmeId` thành null và cung cấp `generalCauseId`.
Amount phải dương, không quá `9999999999999999.99`, không làm tròn phần lẻ. Chỉ VND.
Message tối đa 500 ký tự, trim trước hash/lưu; rỗng thành null. IdempotencyKey cần
16–64 ký tự ASCII chữ/số/gạch ngang/gạch dưới.

Ví dụ thanh toán donation đã tạo, giữ nguyên amount/currency từ server:

```json
{
  "idempotencyKey": "example-payment-20261103",
  "amount": "100000.50",
  "currency": "VND",
  "cardType": "Credit",
  "holder": "TEST HOLDER",
  "number": "4242424242424242",
  "expiryMonth": 12,
  "expiryYear": 2099,
  "cvv": "123"
}
```

Donation/payment Id là bigint, trả JSON **string**; programme/cause/user Id là int.
Tất cả amount trong response/statistics cũng là decimal string để giữ đủ chữ số;
input đọc được decimal string. Frontend giữ nguyên chuỗi khi gửi và format tiền
bằng BigInt. Thời gian UTC có Z, chuẩn hóa millisecond theo datetime2(3).
IsAnonymous chỉ ẩn tên công khai; owner/admin vẫn được xem donor và giao dịch.

Lỗi: 400 input/tiền/thẻ/currency không hợp lệ hoặc trường lạ; 401 chưa đăng nhập;
403 không có role; 404 không thuộc sở hữu hoặc đích không công khai; 409 payload
khác dưới cùng key, snapshot khác, đích đóng, trạng thái không cho phép hoặc xung
đột đồng thời. Không trả raw PAN/CVV trong lỗi validation.

## Trạng thái và bảo toàn tiền

- Donation create dùng khóa transaction `sp_getapplock` theo user + hash key,
  scope unique `(UserId, IdempotencyKey)`. RequestHash SHA-256 của payload canonical
  gồm đích, amount F2, VND, message đã trim và IsAnonymous. Replay cùng payload
  không tạo thêm donation; cùng key khác payload trả 409.
- Donation giữ đích và số tiền/currency; không có endpoint sửa chúng. Programme
  có donation không được đổi NGO/cause. Ngos và Partners tiếp tục độc lập.
- Donation mới có hạn 30 phút, cắt ngắn theo cửa sổ gây quỹ nếu programme đóng
  sớm hơn. Khi đọc/lọc/thống kê, Pending quá hạn và không có attempt mở hiển thị
  Expired; chưa có job nền đổi mọi hàng Pending trong DB thành Expired.
- Start kiểm tra ownership/đích/expiry/snapshot và khóa target trước donation,
  tạo attempt Created rồi commit. Gateway được gọi **ngoài** DB transaction.
  Khóa/unique filtered indexes đảm bảo tối đa một open attempt và một Succeeded.
  Không dùng mutex trong process làm nguồn bảo vệ concurrency.
- Scope payment key `(DonationId, IdempotencyKey)`: replay trả attempt cũ, không
  submit lại gateway. Đổi amount/currency/thẻ mẫu dưới key cũ bị từ chối. Attempt
  Failed chỉ retry bằng key mới, cùng donation và snapshot, khi còn hợp lệ.
- Áp dụng kết quả trong transaction ngắn khóa donation, xác minh Id/code/reference/
  provider/amount/currency và trạng thái. Succeeded cập nhật đồng thời payment và
  donation Paid; duplicate reconcile không đánh dấu/làm tăng tiền lần nữa.
- Lỗi gateway hoặc kết quả không khớp giữ Processing và CompletedAtUtc=null.
  Không cho retry/hủy/tự hết hạn khi chưa rõ kết quả. Reservation đã mở hợp lệ
  vẫn có thể settle sau expiry hoặc sau khi cửa sổ programme đóng. Người dùng
  hoặc admin cần bấm đối soát; chưa có worker/polling nền hay API callback public.
- Chỉ Donations Paid đúng ProgrammeId cộng vào raisedAmount; distinct UserId
  cho donor count. General cause, Pending, Failed không cộng nhầm. Nhãn tỷ lệ
  có thể vượt 100%; thanh progress giới hạn ở 100, không tự đóng gây quỹ khi đủ mục tiêu.

## Kiểm chứng và giới hạn

- Backend: 71/71 test pass, 0 skip trên SQL Server test DB hiện có, gồm 16 case
  giai đoạn 05. HTTP qua TestServer dùng nhiều connection/transaction thực để
  kiểm double-click create/payment, hai server, duplicate result, recovery sau
  timeout, mismatch snapshot/result, ownership, retry, expiry, Paid/distinct/
  general cause và settle muộn. Không dùng InMemory/SQLite để kết luận locking.
- Frontend: 61/61 pass, gồm 23 case donation/payment mới, dùng HTTP mocks.
  Kiểm exact decimal/bigint Id, XOR, idempotency sau mất phản hồi, xóa ô thẻ,
  server quyết định Paid, retry/reconcile/cancel, quyền, pagination/statistics,
  vượt 100% và reset checkout khi đổi donation. Đây chưa phải browser E2E.
- DB test guard `GiveAidDB_Tests_*`; các race tests commit để connection khác
  quan sát rồi cleanup đúng dữ liệu tag ngẫu nhiên. Tests cũ chủ yếu rollback.
  Không create/drop DB hoặc tự migrate; identity/rowversion counters có thể tăng.
- Trên máy này tiếp tục dùng `GiveAidDB_Development` và
  `GiveAidDB_Tests_20261102_dc397007` ở localhost, initial migration hiện có.
  Xem lệnh chạy bộ test ở README, set test connection qua env của process và
  khôi phục/xóa sau kiểm tra; không đổi user-secrets development sang test DB.
- Chưa kiểm browser/mobile trực tiếp, clean restore trên máy khác, production
  hoặc gateway thật. Chưa làm community/gallery/email của 06. Không có phân bổ
  quỹ chung, refund, giải ngân hoặc donation định kỳ.
