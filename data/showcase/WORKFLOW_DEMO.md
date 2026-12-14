# Bộ dữ liệu trải nghiệm đầy đủ (local)

Mọi tên người, tổ chức, đối tác, chiến dịch và kết quả có nhãn `[DEMO]` là hư cấu.
Đây là dữ liệu được lưu trong SQL Server và đọc bởi API hiện có, không phải mock
frontend. Không có tiền thật, email được gửi hoặc tuyên bố hợp tác thật.

Chạy tại thư mục GiveAid:

```powershell
dotnet run --project tools/GiveAid.ContentImport -- --workflow
dotnet run --project tools/GiveAid.ContentImport -- --workflow --apply
```

Lệnh đầu chỉ đọc/kiểm tra. Lệnh sau chỉ được chạy với DB local đã có tên
`GiveAidDB_Development`; không tạo schema, migration hoặc seed khi mở API.
Ảnh JPEG được kiểm hash từ catalogue hiện có, upload qua GalleryService.

- 13 tài khoản demo: 1 Admin, 12 User; email miền `.example.invalid`.
- 2 NGO hư cấu; 9 chiến dịch với các trạng thái Ongoing/Upcoming/Completed/Draft/
  Cancelled. Public chỉ thấy 7 chiến dịch mới. Cửa sổ demo tính từ lần apply đầu.
- 6 partner có logo SVG riêng, 4 hồ sơ đội ngũ, 27 updates gồm bản nháp kiểm quyền,
  18 ảnh minh họa Pexels (credit ở caption), trang `/pages/demo-workflow`.
- 38 donations: có tên/ẩn danh/khách/quỹ chung, pending/từ chối/hủy/processing/
  retry thành công. Paid được xác nhận qua PaymentService + MockPaymentGateway,
  không INSERT Paid trực tiếp. Tổng tiền chỉ tính Paid; không giả chứng từ chi.
- 12 câu hỏi, 21 phản hồi, 4 trạng thái; 12 đăng ký với 4 trạng thái review.
- Không tạo Invitations SMTP: chức năng mời hiện dùng Gmail để người dùng tự gửi.
- Partner hư cấu không có website chính thức, nên không thêm link giả.

Mật khẩu sinh ngẫu nhiên và thông tin checkout khách chỉ nằm trong
`artifacts/workflow-demo/credentials.local.json` (đã bị `.gitignore` loại trừ).
Không commit, gửi hay đưa file này vào gói source công khai. Tài khoản chính để thử:
`admin@demo.example.invalid`, `supporter01@demo.example.invalid`.
Tool không đặt lại mật khẩu hoặc nâng quyền tài khoản đã tồn tại. Giữ file local
để chạy lại. Session lock tránh hai import cùng lúc. Dữ liệu cũ được fingerprint
trước/sau; chạy lại bỏ qua bản ghi demo đã có, không reset sửa đổi của người dùng.
Mỗi thao tác service commit độc lập theo nghiệp vụ; nếu dừng giữa chừng, dữ liệu
đã tạo vẫn còn. Kiểm tra báo cáo trước khi chạy lại; checkout đang dang dở không
bị tự thanh toán bởi lần import lại. Thử lại bằng UI khi khoản còn hạn.

Logo ở `frontend/public/images/demo/` là SVG tạo bằng code cho demo, không phải
logo của doanh nghiệp thật. Origin asset mặc định `http://localhost:5173`, có thể
cấu hình `Demo__SiteUrl` trước lần apply. Không dùng bộ dữ liệu này trên production.

## Nội dung About

`about-content.json` chứa nội dung tiếng Việt cho 8 trang About đã có. Khi API
local đang chạy và tài khoản admin demo đã được tạo, dùng:

```powershell
powershell -NoProfile -File scripts/Update-AboutContent.ps1
powershell -NoProfile -File scripts/Update-AboutContent.ps1 -Apply
```

Lệnh đầu chỉ đọc. Lệnh sau cập nhật qua API CMS có JWT admin và RowVersion,
không INSERT trang trùng. Chỉ thay đúng body placeholder gốc hoặc bỏ qua body
đã giống manifest; nếu trang đã được người dùng biên tập riêng thì dừng trước
khi ghi. Snapshot nội dung trước sửa nằm trong `artifacts/about-content/`.
Title, slug và thời điểm công bố đang có được giữ nguyên. Không lưu HTML vào
body; frontend hiển thị plain text với xuống dòng hiện có. Our Team và Our
Supporters tiếp tục đọc dữ liệu team/partners, không chép danh sách vào bài viết.
