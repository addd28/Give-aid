# GIVE-AID — đặc tả làm việc

Yêu cầu bổ sung 2026-11-17 được triển khai tại
[COMPLETION_20261117](COMPLETION_20261117.md). Luồng mới dùng USD PayPal Sandbox,
6 bảng mới; cập nhật này thay phần VND/mock/16 bảng và các mục ngoài phạm vi
tương ứng bên dưới. Sổ chi là báo cáo, không chuyển/giải ngân tiền qua gateway.


Đặc tả này chuẩn hóa yêu cầu gốc tại `docs/original/NGO-website.doc` và các quyết định
đã chốt trong `docs/DECISIONS.md`. Phân biệt yêu cầu đề với phần mở rộng dưới đây.

## Mục tiêu

Nền tảng giới thiệu nhiều NGO và chương trình thiện nguyện, tiếp nhận quyên góp theo
lĩnh vực/chương trình, hỗ trợ người dùng tham gia hoạt động và gửi câu hỏi.

## Chức năng theo đề

| Mã | Chức năng | Điều kiện hoàn thành |
| --- | --- | --- |
| R01 | Điều hướng | Home, Donate, Help Centre, About us, Our Partners, Register; điều hướng đồng nhất, responsive |
| R02 | Đăng ký/đăng nhập | Thông tin cá nhân/nghề nghiệp; validate; password hash; hai vai trò |
| R03 | NGO | Admin thêm/sửa/ẩn; người dùng xem danh sách/chi tiết nhiều NGO |
| R04 | Lĩnh vực | Admin quản lý; chọn Children, Education, Disabled, Women, Youth, Elderly và các lĩnh vực seed |
| R05 | Quyên góp | Khách hoặc tài khoản; tên/email snapshot, số tiền chính xác, chọn mục đích; optional message và public anonymity |
| R06 | Thanh toán dummy | Credit/debit form có validate; server quyết định kết quả; lưu attempt; xử lý retry và duplicate |
| R07 | Chương trình | Admin quản lý; public xem sắp diễn ra, đang diễn ra và đã hoàn thành |
| R08 | Tham gia | User gửi nguyện vọng cho chương trình còn nhận đăng ký; admin xem/xử lý |
| R09 | Đối tác | Admin quản lý tên/logo/link; public Our Partners |
| R10 | About us | What we do, Our mission, Our team, Career with us, Our achievements, Our supporters, Read About us |
| R11 | Trợ giúp/liên hệ | Help Centre và Contact Us chỉnh sửa được bởi admin |
| R12 | Thành viên | Admin xem danh sách người dùng, không trả PasswordHash ra UI/API |
| R13 | Câu hỏi | User tạo/xem câu hỏi của mình; admin trả lời; giữ lịch sử hội thoại |
| R14 | Mời bạn | Chiến dịch công khai → Chia sẻ → Gmail có tiêu đề/nội dung/link, người nhận trống để tự gửi; có sao chép link. Member chia sẻ trang chủ hoặc chọn chiến dịch; backend SMTP cũ được bảo toàn. |
| R15 | Gallery | Admin upload ảnh programme/update; public xem ảnh hợp lệ |

## Mở rộng đã chọn

| Mã | Chức năng | Điều kiện hoàn thành |
| --- | --- | --- |
| E01 | Tiến độ gây quỹ | Mục tiêu, tiền Paid gồm khách, tỷ lệ và lượt thành công; donor tài khoản đếm riêng, quỹ chung không bị cộng nhầm |
| E02 | Quyên góp của tôi | Chỉ lịch sử thuộc user đăng nhập; chi tiết và retry khi trạng thái cho phép |
| E03 | Cập nhật kết quả | Admin đăng progress/result, nội dung/ảnh; public chỉ thấy bản đã xuất bản |
| E04 | Dashboard quản trị | Tổng quan số liệu database, quyên góp Paid, biểu đồ 7 ngày giờ Việt Nam, trạng thái chương trình và các việc chờ xử lý; chỉ Admin truy cập |
| E05 | Tài khoản thành viên trên website | Hồ sơ và các mục quyên góp/đăng ký/hỏi đáp nằm trong layout website, điều hướng trực tiếp; không có dashboard/sidebar quản trị cho User, không gộp khoản khách theo email |

## Quy tắc chính

- Khách được đọc và quyên góp không đăng nhập; tên/email liên hệ bắt buộc và được
  snapshot. Tra cứu/thanh toán qua capability đúng donation, chỉ hash lưu DB,
  có hạn 30 ngày; không tìm lịch sử bằng email hoặc tự gắn vào tài khoản trùng email.
  Đăng ký tham gia, câu hỏi và lịch sử tài khoản vẫn yêu cầu đăng nhập. Chia sẻ
  chiến dịch công khai qua Gmail/copy cho cả khách; trang chia sẻ trong khu vực
  thành viên và API Invitations SMTP cũ vẫn yêu cầu đăng nhập.
- Programme có tổ chức và lĩnh vực xác định. NGO/Partner không có liên kết riêng.
- Thời gian hoạt động khác thời gian gây quỹ. Target > 0 nếu bật nhận donation.
- Tiền VND decimal; ghi UTC; không lấy frontend làm nguồn xác nhận thanh toán.
- Không được thêm nhiều registration cho cùng một user/programme; đăng ký lại xử lý
  trên bản ghi cũ, bảo toàn chính sách trạng thái.
- Chặn truy cập dữ liệu cá nhân của tài khoản khác; API trả lỗi rõ 400/401/403/404/409.
- Nội dung rich text phải được làm sạch; upload kiểm tra định dạng/dung lượng và tên tệp.

## Ngoài phạm vi phiên bản này

Mobile, NGO self-service portal, thanh toán thật, phân bổ/giải ngân/hoàn tiền,
blockchain, AI, điểm thưởng, donation định kỳ và hệ thống quyền tùy biến.

## Nộp bài

Hai báo cáo tiến độ kèm minh chứng. Final ZIP gồm source, tài liệu/hướng chạy,
thông tin đăng nhập demo phù hợp, database backup và phiếu feedback.
Tên ZIP thể hiện Batch_Group_ProjectTitle. Chỉ một lần nộp final theo hướng dẫn gốc;
người dùng tự review và nộp, Codex không tự submit.
