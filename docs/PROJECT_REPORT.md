# GIVE-AID — báo cáo dự án và synopsis

Bản chuẩn bị review ngày 2026-11-04. Trạng thái: source và kiểm thử tự động đã
có bằng chứng; browser QA và thông tin nhóm còn thiếu. Chưa xác nhận sẵn sàng nộp.

## Thông tin và chứng nhận hoàn thành

| Trường | Giá trị |
| --- | --- |
| Batch / Group | CHƯA CUNG CẤP |
| Thành viên, mã sinh viên | CHƯA CUNG CẤP |
| Mentor / trung tâm | CHƯA CUNG CẤP |
| Ngày bắt đầu / kết thúc theo lớp | CHƯA CUNG CẤP |
| Người xác nhận hoàn thành, chữ ký, ngày xác nhận | CHƯA XÁC NHẬN |

Phần này là chỗ điền chứng nhận sau review, không phải chứng chỉ đã ký hoặc
tuyên bố giảng viên đã nghiệm thu. Không suy ra lịch sinh viên từ timestamp file.

## Mục lục hồ sơ

1. Synopsis và bài toán: tài liệu này.
2. Customer requirements: [PROJECT_SPEC](PROJECT_SPEC.md), R01–R15/E01–E03.
3. Kế hoạch, phân công, task sheet: [TASK_SHEET](TASK_SHEET.md).
4. Kiến trúc: [ARCHITECTURE](ARCHITECTURE.md); quyết định: [DECISIONS](DECISIONS.md).
5. E-R diagram: [SVG](diagrams/GiveAid_Database_ERD_Current.svg),
   [PNG](diagrams/GiveAid_Database_ERD_Preview.png),
   [drawio chỉnh sửa](diagrams/GiveAid_Database_ERD.drawio);
   [data dictionary](DATABASE_REFERENCE.md).
6. Algorithms: [ALGORITHMS](ALGORITHMS.md).
7. GUI standards và interface design: [GUI_AND_INTERFACES](GUI_AND_INTERFACES.md).
8. Review/monitoring, hai báo cáo tiến độ và feedback:
   [REVIEW_AND_STATUS](REVIEW_AND_STATUS.md).
9. Unit/integration checklist và evidence: [TEST_REPORT](TEST_REPORT.md).
10. Cài đặt: [SETUP](SETUP.md); backup/restore: [BACKUP_RESTORE](BACKUP_RESTORE.md).
11. Final checklist: [SUBMISSION_CHECKLIST](SUBMISSION_CHECKLIST.md).

## Synopsis và định nghĩa vấn đề

Người muốn giúp cộng đồng cần tìm NGO, lĩnh vực và chương trình phù hợp, biết
tiến độ gây quỹ, và theo dõi khoản đóng góp của mình. Người quản trị cần một nơi
duy trì nội dung, tiếp nhận đăng ký, phản hồi câu hỏi và công bố kết quả hoạt động.
GIVE-AID gom các luồng này vào website tiếng Việt gồm public, user và admin area.

Khách có thể quyên góp mà không đăng nhập bằng tên/email liên hệ và capability
riêng. Tài khoản có hồ sơ, lịch sử, đăng ký tham gia, câu hỏi và lời mời. Admin
quản lý NGO/lĩnh vực/chương trình, CMS/đối tác/đội ngũ, donation, hỗ trợ và gallery.
Các cập nhật chỉ công khai sau publication. Ngos và Partners độc lập.

## Giải pháp và phạm vi

Backend ASP.NET Core Web API .NET 10, EF Core SQL Server; frontend React/Vite/
TypeScript. Users giữ Admin/User, không thêm Guest role. 16 bảng nghiệp vụ và
metadata migration riêng; snapshot donor bảo toàn thông tin tại thời điểm đóng
góp. Amount/Id trả string JSON để giữ chính xác, UTC datetime2(3) và RowVersion.

MVP dùng payment mock với validation và state machine phía server; không thu
tiền thật. Invitation và receipt chỉ SMTP loopback capture opt-in. Gallery bytes
ngoài DB có bảo vệ publication. Không có mobile app riêng, giải ngân/hoàn tiền,
NGO portal, recurring donation hoặc production deployment đã nghiệm thu.

## Kết quả và tiêu chí chấp nhận

Bộ mới ngày 2026-11-04: backend build 0 warning/error, SQL Server tests 100/100,
0 skip; frontend 94/94, build/lint pass. Workflow API/SQL có admin tạo NGO/cause/
programme, user thành công/failed/retry, owner history, general fund isolation,
admin publish Result và public timeline. Guest tests bao phủ scoped replay,
capability/expiry/isolation, không claim email, totals và local SMTP 250/550.

Backup demo có checksum, VERIFYONLY, full restore và DBCC CHECKDB trên DB mới;
không lấy dữ liệu giao dịch development. Các kết quả tự động không thay nghiệm
thu browser: desktop/mobile toàn route và UI workflow vẫn phải hoàn tất theo
checklist. Thông tin nhóm, phản hồi/chữ ký và ngày gửi hai status report cần do
người dùng bổ sung. Chi tiết bằng chứng nằm trong TEST_REPORT/PROGRESS; tài liệu
gốc trong `docs/original` được giữ nguyên.
