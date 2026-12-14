# Quản lý số người đăng ký và liên hệ

Đã triển khai ngày 2026-11-15.

1. Vào **Admin → Chương trình → Người đăng ký** tại chiến dịch cần quản lý.
   Hoặc vào **Đăng ký tham gia → Lọc theo chiến dịch**.
2. Xem năm số liệu: tổng đăng ký, chờ duyệt, đã duyệt, từ chối và đã hủy.
   Bộ đếm bao gồm tất cả trang, theo chiến dịch/từ khóa đã chọn; chọn trạng thái
   chỉ lọc danh sách bên dưới. Tổng bao gồm cả đã hủy và từ chối, không phải số
   người đã có mặt. Mỗi thành viên có tối đa một đăng ký cho mỗi chiến dịch.
3. Tìm theo tên, email, điện thoại hoặc tên chiến dịch; duyệt từng trang kết quả.
   Bộ lọc giữ trong URL khi chuyển trang hoặc quay lại đường dẫn.
4. Mỗi người có tên, email, số điện thoại nếu đã cung cấp, nguyện vọng, thời điểm
   đăng ký, trạng thái và thông tin xử lý. Các thông tin này lấy từ database.
5. **Gửi email** mở ứng dụng email; **Mở Gmail** mở bản nháp Gmail với người nhận,
   tiêu đề và lời chào tiếng Anh; **Sao chép email** hỗ trợ liên hệ thủ công.
   **Gọi điện** xuất hiện khi hồ sơ có số phù hợp cho liên kết tel.
   Admin phải tự sửa nội dung lịch/nhiệm vụ và gửi thư. Không tự gửi email hoặc
   tự đánh dấu đã liên hệ. Trình duyệt có thể yêu cầu đăng nhập Gmail hoặc cấu
   hình ứng dụng email/điện thoại.
6. Nếu thiếu số điện thoại, giao diện ghi **Chưa cung cấp**. Thành viên bổ sung
   tại **My Profile → Phone**, lưu lại; Admin tải lại danh sách để nhận số mới.
   Thông tin liên hệ là hồ sơ hiện tại, không phải snapshot lúc đăng ký.

Thông tin liên hệ người khác và thống kê chỉ dành cho Admin. Member chỉ truy
cập đăng ký của mình; phone không được thêm vào member registration response.
Không thay đổi database schema, dữ liệu development hoặc luồng tài chính.

Ví dụ đối chiếu dữ liệu mô phỏng hiện có: `[Simulation] Weekend Volunteering`
(programmeId=11) có3 đăng ký, gồm2 đã duyệt và1 đã hủy; cả3 thiếu phone.
Đây là dữ liệu học tập, không chứng minh sự kiện hoặc người tham gia thực tế.

Kiểm tra: frontend181/181, backend131/131 (SQL Server test DB riêng, 0skip),
lint và build pass. Log và GET live verification ở
`artifacts/registration-management/`. Chưa kiểm tra trình duyệt trực quan mới;
test Gmail xác nhận URL/bản nháp, không gửi thư thật. Module lịch, phân công,
điểm danh và nhật ký liên hệ chưa được bổ sung trong thay đổi này.
