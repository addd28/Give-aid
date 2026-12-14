# Algorithms và invariant

Tài liệu ánh xạ logic đã triển khai, không mô tả payment provider thật.

## Tạo donation và replay

Validate contact/amount/currency và target XOR. Account lấy UserId từ JWT;
guest kiểm checkout nonce ký HMAC-SHA256 và hạn 24 giờ. Chuẩn hóa payload rồi
SHA-256 thành RequestHash. Trong transaction ngắn, khóa scope/key và target,
kiểm active/publication/fundraising window. Nếu key đã có cùng hash, trả bản ghi
cũ; khác hash trả 409. Nếu chưa có, insert Pending và snapshot donor, commit.
Unique indexes giữ user/key và guest-scope/key riêng; key khách không tranh với
khách khác. Guest access token riêng donation, chỉ lưu hash và hạn 30 ngày.

## Payment reserve → gateway → apply

```mermaid
flowchart TD
    A[Validate quyền, thẻ mẫu, amount/currency] --> B[Transaction reserve: khóa donation, kiểm trạng thái và key]
    B --> C[Commit một attempt mở]
    C --> D[Mock gateway ngoài transaction]
    D --> E[Transaction apply: kiểm snapshot/result]
    E --> F{Kết quả server}
    F -->|Succeeded| G[Attempt thành công và donation Paid]
    F -->|Failed| H[Attempt thất bại, cho retry khi hợp lệ]
    F -->|Processing hoặc unknown| I[Giữ attempt mở, chỉ đối soát]
    G --> J[Receipt ngoài transaction]
```

Replay cùng payment key trả attempt đã có; payload mismatch bị từ chối. Unique
filtered indexes giới hạn tối đa một attempt mở và một Succeeded/donation.
Retry Failed dùng key mới, cùng donation. Không cho client đặt Paid, không thay
đích khi thanh toán; programme có donation không được đổi NGO/Cause. Unknown
giữ attempt mở kể cả khi donation hết hạn; reconcile xác minh phía server rồi
apply một lần. Không giữ transaction SQL trong thời gian chờ gateway/email.

## Aggregate chính xác

RaisedAmount(programme) = SUM Amount của Donations có ProgrammeId khớp và
Status=Paid. GeneralCauseId không đi vào tổng chương trình. SuccessfulDonationCount
đếm mọi Paid row, kể cả guest. DonorCount đếm distinct UserId non-NULL.
Frontend dùng decimal string/BigInt định dạng tiền, không cộng bằng Number;
phần trăm làm tròn để hiển thị, có thể vượt 100%, không tự đóng fundraising.

## Quyền sở hữu và guest capability

Account GET/history/pay dùng owner/admin như từng route quy định. Guest GET/pay/
cancel/reconcile/receipt cần X-Donation-Access đúng donation; token thiếu/sai/hết
hạn/cross-id trả 404. Email chỉ là snapshot liên hệ, không phải phép tra cứu hay
claim tài khoản. Email link dùng fragment; frontend bỏ fragment khỏi address và
giữ capability trong sessionStorage theo tab/Id, không đưa vào query API/logs.

## Concurrency và publication

Programme/update/page/settings/profile dùng RowVersion. PUT stale trả 409, UI tải
bản mới để người dùng review; không tự ghi đè. Public lọc active parent, trạng
thái programme và IsPublished/PublishedAtUtc theo UTC. Draft không xuất hiện ở
timeline hoặc gallery bytes. Plain text được render bằng React text nodes.

## Community, email và file

Registration unique user/programme; Pending update hoặc Cancelled reapply giữ
row lịch sử và RowVersion, không ghi đè Approved/Rejected. Query reply và đổi
status cha chung transaction; chỉ owner/admin, Closed chặn reply đến khi mở lại.

Invitation giữ quota và chặn trùng trong transaction lock; worker claim Sending
lease 2 phút, SMTP ngoài transaction, tối đa ba lượt với backoff. Sent chỉ sau
SMTP acceptance; mất lease/ACK không rõ không coi là delivery chắc chắn. Guest
receipt đồng bộ sau Paid commit, lease chống concurrent send; SMTP fail không
đảo Paid. Crash giữa ACK/ghi Sent có thể cần kiểm capture trước retry; không có
exactly-once SMTP. Email host chỉ loopback trong MVP.

Upload chỉ PNG/JPEG tối đa 5 MB/4096 mỗi chiều, kiểm cấu trúc bytes, tên GUID và
owner XOR. File ngoài wwwroot, URL bytes kiểm publication/role; DB save fail có
bù xóa file mới. Không tự sweep orphan. Backup phải gồm DB và bytes tương ứng.
Chi tiết API/test: các tài liệu DONATIONS_AND_PAYMENTS, GUEST_DONATIONS,
COMMUNITY_AND_MEDIA và TEST_REPORT.
