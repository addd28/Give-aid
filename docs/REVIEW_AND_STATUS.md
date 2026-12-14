# Review, monitoring, status reports và feedback

Nguồn: PROGRESS/TEST_REPORT, tài liệu gốc `Project_Specification_NGO.doc`,
`Student_Guide_eProject.txt`, mẫu status/feedback `.xls` giữ nguyên ở docs/original.
Hai status report dưới đây là **bản nháp hồi cứu theo evidence**, chưa được gửi,
không xác nhận lịch 7/10 ngày, mentor review hoặc ngày nộp thực tế.

## Status report 1 — bản nháp để nhóm xác nhận

Batch/Group/thành viên: CHƯA CUNG CẤP. Ngày bắt đầu và kỳ báo cáo theo lớp:
CHƯA CUNG CẤP. Ngày gửi/người nhận/mã phản hồi: CHƯA GỬI/CHƯA CUNG CẤP.

Nội dung có bằng chứng kỹ thuật 2026-11-02: kiểm môi trường, scaffold .NET/React,
EF model/SQL Server/reference seed, auth/profile/NGO/Cause. Logs lịch sử ghi build,
schema test, 35 backend data-model tests rồi 47 backend/22 frontend sau auth.
Đây là kết quả ở thời điểm đó, không phải bộ test cuối. Khó khăn ban đầu kết nối
DB đã được giải quyết bằng SQL Server local và test DB riêng; không dùng SQLite
để xác nhận filtered index/locking. Tệp hỗ trợ: source, migration, ERD và PROGRESS.

Nhóm cần review nội dung, điền việc thực tế từng người và lịch trước khi dùng làm
status report. Không điền ngược ngày gửi để tạo vẻ đã gửi đúng hạn.

## Status report 2 — bản nháp để nhóm xác nhận

Thông tin lớp/nhóm, kỳ báo cáo, người nhận, ngày gửi và nhận xét mentor:
CHƯA CUNG CẤP/CHƯA GỬI.

Evidence 2026-11-03–04: CMS/programme, payment/history, community/gallery, guest
checkout/security và tests; mới nhất 100 backend/94 frontend pass, build/lint
pass. Đã sửa lỗi email NGO optional bằng normalization null và regression test.
Backup demo được full restore/CHECKDB, gói staging có hồ sơ/README/checklist.
Khó khăn còn lại là browser URL detector/host chưa ổn định, nên chưa nghiệm thu
UI desktop/mobile/ảnh; thông tin sinh viên/feedback còn trống.

Kế tiếp: hoàn tất browser QA, kiểm ZIP giải nén theo README, review hồ sơ và điền
thông tin thật. Không tự gửi status hoặc final qua email/portal.

## Review và theo dõi thay đổi

| Phát hiện | Xử lý/evidence | Trạng thái |
| --- | --- | --- |
| Email NGO optional chuỗi rỗng | Normalize null, regression và browser create lịch sử | Đã sửa, test lại |
| Donate cần hỗ trợ khách | Migration/API/UI/tests và guest docs | Đã kiểm API/SQL/component; browser còn thiếu |
| Helper cleanup bỏ sót guest NULL | ID/tag/target guard, rollback rồi cleanup probe thật | Đã kiểm runtime 2026-11-04 |
| Runtime cũ dừng | Khởi chạy đúng cổng/config, HTTP 200 | Kiểm lại readiness khi sử dụng |
| Browser host/URL detector | Dừng theo tool, ghi giới hạn thật | Còn thiếu QA/ảnh |

## Feedback — chờ phản hồi thật

| Nội dung | Giá trị |
| --- | --- |
| Người phản hồi / vai trò / ngày | CHƯA CUNG CẤP |
| Mức hài lòng / điểm theo mẫu gốc | CHƯA ĐÁNH GIÁ |
| Điểm tốt theo người review | CHƯA CÓ PHẢN HỒI |
| Điểm cần cải thiện theo người review | CHƯA CÓ PHẢN HỒI |
| Hành động và người chịu trách nhiệm | CHƯA XÁC NHẬN |
| Chữ ký/xác nhận | CHƯA XÁC NHẬN |

Không coi lỗi kỹ thuật hoặc lời Codex là nhận xét mentor. Khi có thông tin thật,
nhóm điền mẫu `eProject_Status_Report.xls` và `eProject_Feedback_Form.xls` đã nhận,
hoặc dùng bản này nếu người nhận chấp nhận định dạng. Chưa chỉnh hoặc ký mẫu gốc.
