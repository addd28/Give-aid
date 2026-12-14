# Gmail sharing — 2026-11-05

## Thay đổi

- Chi tiết chiến dịch: Chia sẻ cạnh Donate → Mời qua Gmail / Sao chép liên kết.
  Dùng title/slug từ API programme hiện tại. Anchor target=_blank mở Gmail trực
  tiếp từ click, không await/fetch rồi mới mở tab. To/cc/bcc không được điền.
- URL/URLSearchParams giữ dấu tiếng Việt, ký tự đặc biệt và xuống dòng. Tiêu đề/
  nội dung theo mẫu yêu cầu. Link public /programmes/:slug hoặc homepage /, không
  mang email/token/query/hash của phiên hiện tại. Không báo Đã gửi.
- Member: bỏ form người nhận, SMTP notice, queue và history khỏi luồng hiện hành;
  thay bằng chia sẻ Give-AID hoặc chọn campaign qua public ProgrammePicker đã có.
  Tái sử dụng CampaignShare, giữ link preset và quay lại sau đăng nhập.
- Clipboard chỉ báo Đã sao chép sau success; denied/unavailable/timeout giữ input
  chọn copy thủ công. Menu có Close/Escape/outside, không modal hệ thống/scroll lock.
  Responsive actions và panel theo width của parent để tránh tràn ngang.
- Không sửa backend, Invitations/data cũ, admin history/retry, payment/donate route.
  Không migration, không thêm package.

## File sửa

- frontend/src/website/CampaignShare.tsx
- frontend/src/website/CampaignDetail.tsx
- frontend/src/community/InvitationPages.tsx
- frontend/src/shared/sharing.ts (mới)
- frontend/src/styles.css
- frontend/.env.example
- frontend/src/website/CampaignShare.test.tsx
- frontend/src/website/CampaignIntegration.test.tsx
- frontend/src/community/Community.test.tsx
- frontend/src/shared/sharing.test.ts (mới)
- docs/PROJECT_SPEC.md, DECISIONS.md, PROGRESS.md, COMMUNITY_AND_MEDIA.md
- docs/GMAIL_SHARING_REPORT.md (mới)

## Kết quả kiểm tra

| Kiểm tra | Kết quả |
| --- | --- |
| npm run build | PASS; warning bundle >500 kB hiện có |
| npm run lint | PASS |
| npm test -- --reporter=dot | 131/131 PASS, 11 files |
| Hai route chiến dịch, guest/member, recipient trống, đổi đúng subject/link | PASS qua React DOM tests |
| Ký tự tiếng Việt/&/+/?/#, xuống dòng, public origin, không query/hash/token | PASS |
| Trang member homepage/picker/preset, không gọi Invitations API, draft lỗi không public | PASS |
| Copy success/denied/unavailable/timeout và khi điều hướng Gmail bị ngăn | PASS |
| Donate route giữ programme hiện tại, không đổi payment flow | PASS |
| API 5080 live id1/id2 → production URL helper | PASS, hai title/slug thật từ DB demo |
| Chrome member campaign1 → Gmail tab mới | PASS trực quan: title/body/link đúng, To trống |
| Chrome copy link campaign1 | PASS, hiện Đã sao chép |
| Chrome campaign2 | Menu/URL đúng; tool chặn lúc mở Gmail, chưa xác nhận bản nháp2 |
| Mobile viewport/guest trực quan | Chưa nghiệm thu do Computer Use bị dừng |

API live dùng hai campaign hiện có: Tiếp bước đến trường — chương trình mẫu
và Sức khỏe cộng đồng — chương trình mẫu. Không tạo campaign giả hoặc ghi DB.
Fixtures trong tests chỉ kiểm hành vi component, không thay dữ liệu runtime.
Không bấm Send, không điền người nhận và không gửi email. Có thể có bản nháp Gmail
mới do thao tác mở compose; không xóa draft/tab của người dùng.

Computer Use ban đầu browser host unavailable; fallback native Chrome quan sát
được bản nháp1. Công cụ sau đó tự dừng vì không xác minh current browser URL trên
Windows đủ chắc chắn; không tiếp tục thao tác UI/bypass. Cần kiểm tra tay draft2,
mobile và guest để hoàn tất nghiệm thu trực quan. Backend tests không chạy lại
vì thay đổi chỉ frontend/docs; không dùng kết quả cũ để khẳng định lượt test mới.

## Địa chỉ public cần cấu hình

Demo hiện dùng http://127.0.0.1:5173; link này chỉ dùng trên cùng máy. Trong
frontend/.env.local, đặt VITE_PUBLIC_SITE_URL=https://<frontend-public-host>
với hostname thực có thể truy cập được; restart Vite hoặc build lại production.
Để trống thì dùng window.location.origin; không đưa secret vào VITE variables.
Email:PublicBaseUrl của backend SMTP cũ không được frontend đọc.

Xem [COMMUNITY_AND_MEDIA.md](COMMUNITY_AND_MEDIA.md) để demo/config. Evidence và
checkpoint trước sửa: artifacts/gmail-sharing/ (tests/build/lint logs và live-api-url-check.json).
