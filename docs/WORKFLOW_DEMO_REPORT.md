# Dữ liệu và luồng trải nghiệm — 2026-11-05

Đã nhập vào SQL Server development hiện có. Frontend đọc API thật; dữ liệu có
nhãn DEMO là hư cấu, thanh toán qua cổng Mock, không có tiền/email thực tế.

## Kết quả

| Nhóm | Trước | Sau |
| --- | ---: | ---: |
| Tài khoản | 1 | 14 (thêm 1 Admin, 12 User demo) |
| NGO | 4 | 6 |
| Chiến dịch | 6 | 15 (13 public, 2 draft/cancelled bị ẩn) |
| Partner | 0 | 6, có logo SVG riêng |
| Donation | 1 | 40 |
| Payment attempt | 1 | 39 |
| Câu hỏi / phản hồi | 0 / 0 | 13 / 22 |
| Đăng ký tham gia | 0 | 13 |
| Cập nhật | 0 | 27 (gồm bản nháp nội bộ) |
| Gallery | 10 | 28 (gồm ảnh của chiến dịch nội bộ) |
| Đội ngũ | 0 | 4 hồ sơ hư cấu |

39 khoản demo mới gồm **35 Paid**, 3 Pending (gồm chưa trả/thất bại/processing),
1 Cancelled. Tổng Paid demo **12.450.000 VND**. Số liệu cũ, bao gồm khoản Paid
190.000.000 VND, giữ nguyên. Không có SQL INSERT Paid: DonationService tạo khoản,
PaymentService gọi MockPaymentGateway và chỉ ghi thành công khi server xác nhận.
Một checkout có attempt thất bại rồi retry thành công; attempt cũ vẫn được giữ.

Công cụ nhập thêm 38 khoản; kiểm tra HTTP thêm 1 checkout Paid, 1 câu hỏi/phản hồi
và 1 đăng ký được duyệt. Chiến dịch `demo-cap-sach-den-truong` có 20 lần thành
công, 5.550.000 VND và cả người hiển thị tên/ẩn danh/khách, đủ thử phân trang.

## Xem và thử

- Home: http://localhost:5173/
- Chiến dịch chính: http://localhost:5173/programmes/demo-cap-sach-den-truong
- Partner: http://localhost:5173/partners
- Hướng dẫn: http://localhost:5173/pages/demo-workflow
- Đăng nhập: http://localhost:5173/login
- Admin: `admin@demo.example.invalid`; User: `supporter01@demo.example.invalid`.
  Mật khẩu sinh ngẫu nhiên nằm trong `artifacts/workflow-demo/DEMO_ACCOUNTS.md`;
  toàn bộ 13 tài khoản nằm trong `credentials.local.json` cùng thư mục.

Thành viên xem Quyên góp của tôi, Đăng ký tham gia, Câu hỏi, Mời bạn đồng hành.
Admin xem và xử lý các mục tương ứng; có câu hỏi Open/InProgress/Resolved/Closed
và đăng ký Pending/Approved/Rejected/Cancelled để thử lọc/duyệt/hủy.
Mời bạn vẫn mở Gmail để người dùng tự gửi; không tạo hàng đợi SMTP mới.

## Kiểm tra thực tế

- Tool build: 0 lỗi / 0 warning; plan chỉ đọc trước apply.
- Apply lần đầu thêm đúng số lượng; fingerprint toàn bộ các bản ghi cũ của 16
  bảng không đổi. Apply lần hai thêm **0** ở mọi bảng và fingerprint không đổi.
- 32 kiểm tra HTTP PASS: pagination/search/category/status/sort, update draft và
  ảnh campaign draft không public; DTO/CSV không trả email hay identity riêng tư;
  ẩn danh; phân quyền câu hỏi/donation; guest/private ownership do backend giữ;
  6 logo HTTP 200; checkout Paid/replay idempotency; số tiền/lượt cập nhật đúng;
  tạo câu hỏi/admin trả lời và đăng ký/admin duyệt.
- Chạy lại HTTP exercise: 30 kiểm tra PASS, không tạo thêm câu hỏi/đăng ký hoặc
  attempt thanh toán; bỏ qua hai thao tác tạo đã có. Báo cáo JSON trong artifacts.
- Backend **113/113 PASS** trên SQL Server test DB riêng
  `GiveAidDB_Tests_20261102_dc397007` (không chạy tests trên DB demo).
- Frontend build PASS; **133/133 tests PASS**. Warning bundle >500 kB đã có trước.
- Không xác minh giao diện desktop/mobile qua trình duyệt trong lượt này; công
  cụ native pipe không khả dụng đã ghi nhận trước. Các asset/API được kiểm HTTP.

## Phạm vi và khả năng chạy lại

Không đổi schema, migration, API, payment logic hoặc các bản ghi đã có trước.
Thêm chế độ `--workflow` vào tool ContentImport hiện có, không tạo seed startup.
Chỉ cho phép exact DB `GiveAidDB_Development` ở local. Session lock tránh import
đồng thời. Mỗi service giữ transaction của mình; thao tác không bọc gateway trong
transaction dài. Khi dừng giữa chừng, các thao tác đã commit còn nguyên; kiểm tra
báo cáo và tiếp tục thủ công checkout còn dang dở trong UI.

Partner/NGO demo là hư cấu; không gắn logo doanh nghiệp thật hoặc bịa website.
Ảnh campaign tái sử dụng ảnh Pexels đã kiểm hash/license, caption ghi minh họa.
Fund Utilization vẫn hiển thị trạng thái chưa công bố vì backend chưa có module
chi tiêu; không thêm chứng từ hay khoản chi giả. Hoạt động tham khảo có nguồn và
mọi khoản đóng góp cũ giữ nguyên.

File thay đổi: `tools/GiveAid.ContentImport/Program.cs`, `WorkflowDemo.cs`,
`scripts/Test-WorkflowDemo.ps1`, `frontend/public/images/demo/` (6 SVG + README),
`data/showcase/WORKFLOW_DEMO.md`, báo cáo này, PROGRESS và DECISIONS.
Không đổi component frontend. Checkpoint: `artifacts/workflow-demo/source-before`.
File credentials/checkouts riêng tư thuộc artifacts, được loại khỏi Git và gói
source công khai bởi quy tắc hiện có.
