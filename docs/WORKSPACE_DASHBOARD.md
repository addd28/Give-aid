# Dashboard quản trị và tài khoản trên website

Người dùng yêu cầu thiết kế lại giao diện Admin với dashboard và số liệu rõ ràng,
đồng thời đơn giản hóa thông tin User. Theo điều chỉnh tiếp theo, chỉ Admin có
dashboard; tài khoản User dùng navbar/footer website và các mục trực tiếp.
Giao diện giữ bảng màu kem/xanh GiveAid.

## Sử dụng

- Đăng nhập tại `/login`: Admin mặc định tới `/admin`, User tới `/user/profile`.
  `/user` chuyển tới hồ sơ, không có dashboard thành viên. Reload vẫn yêu cầu
  đăng nhập lại theo cơ chế token trong RAM.
- Sidebar Admin nhóm Điều hành, Chương trình và nội dung, Quản lý. Trên mobile,
  nút menu mở/thu điều hướng trong luồng trang; Escape thu menu và trả focus.
- Admin không có mục hồ sơ; avatar/tên chỉ hiển thị danh tính. Nút bên cạnh dùng
  để đăng xuất. Mở `/user/profile` bằng tài khoản Admin sẽ trở về `/admin`.
- User có nút Hồ sơ của tôi trong navbar và nút tài khoản trên mobile; các mục
  hồ sơ, quyên góp, tham gia, câu hỏi, mời bạn nằm ngay trong website. Form hồ sơ
  chỉ yêu cầu họ tên; email/ngày tham gia hiển thị và các trường bổ sung tùy chọn.
- `/admin/users`: tìm tên/email, xem vai trò/trạng thái/ngày tham gia. Xem thêm
  mở số điện thoại, nghề nghiệp và tổ chức đã lưu. Chưa có API sửa role/khóa user,
  nên giao diện không tạo các thao tác này.

## Ý nghĩa số liệu

- Tổng tiền và lượt thành công chỉ tính Donations Paid. Admin tính toàn bộ,
  gồm khách; member chỉ tính UserId khớp subject đăng nhập. Guest không được
  gộp theo email. Tiền theo chương trình và theo lĩnh vực chung được tách riêng.
- Pending đã quá ExpiresAtUtc được xem là Expired nếu không có payment chưa
  kết thúc, đồng nhất với danh sách quyên góp hiện có.
- Biểu đồ gồm 7 ngày gần nhất theo lịch Việt Nam UTC+7, nhóm theo PaidAtUtc;
  không lấy CreatedAtUtc làm ngày thành công. Ngày không có Paid có giá trị 0.
- Chương trình đang diễn ra là Status Ongoing, tổng chương trình gồm mọi trạng
  thái. Tài khoản gồm cả Admin/User; dòng phụ cho biết số tài khoản active.
- Công việc cần xử lý: registrations Pending; queries Open/InProgress;
  payments Processing; content pages chưa xuất bản. Đây là các hàng đợi riêng.
- Endpoint tổng quan member cũ được giữ tương thích nhưng giao diện tài khoản
  mới không sử dụng. Các trang hoạt động vẫn gọi API riêng theo scope tài khoản.

## API và triển khai

- `GET /api/admin/dashboard`: JWT Admin bắt buộc, trả 403 cho User.
- `GET /api/dashboard/me`: JWT bắt buộc; scope lấy từ claim sub, không nhận userId.
- DashboardService chỉ đọc, SQL aggregate và DTO projection, không thêm schema
  hoặc migration. Money serialize thành string, donation ID serialize thành string.
- API không cache; UI có loading/error/retry/empty states và nút làm mới, không
  thay lỗi tải dữ liệu bằng số 0. Các bảng khác giữ CRUD/phân trang hiện có.
- Files chính: frontend/src/workspace/, auth/AccountPages.tsx,
  directory/DirectoryPages.tsx, App.tsx; backend DashboardController,
  DashboardService, DashboardDtos.

## Kiểm chứng

Ngày 09/11/2026: frontend build/lint PASS, 141 tests PASS; backend build PASS,
114 tests PASS, không skip, trên SQL Server test DB riêng. Live Admin dashboard
khớp tổng tiền/lượt Paid của endpoint statistics hiện có; User nhận 403 từ API
Admin. Frontend 5173 và API 5080 đang phục vụ bản mới.

Chưa kiểm tra trực quan desktop/mobile vì browser access host không khả dụng.
Các biểu đồ và responsive layout chưa có ảnh nghiệm thu. Frontend vẫn có cảnh
báo bundle >500 kB đã tồn tại; không thêm dependency mới.
