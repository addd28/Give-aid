# Final checklist — staging để review

Ngày chuẩn bị 2026-11-04. Đây là staging, chưa tự gắn nhãn đã sẵn sàng nộp.

| Hạng mục | Trạng thái/evidence |
| --- | --- |
| Source API/frontend/tests và lockfiles | Có; package loại bin/obj/node_modules/dist/local secrets |
| Requirements R01–R15/E01–E03 | REQUIREMENT_COVERAGE có màn/API/test/gap, không tick hoàn tất UI từ source |
| Guest donation mới nhất | SQL/API/component suites pass; live API demo replay/isolation/failed→retry→Paid/history đã kiểm |
| Schema/ERD/export | 16 bảng/184 cột/19 FK/70 CHECK/30 NC index, Partners FK=0; InitialCreate giữ lịch sử |
| README máy mới | SETUP tách new/existing/restored DB, seed/bootstrap, API/web và troubleshooting |
| Synopsis/report/certificate/TOC | PROJECT_REPORT có liên kết; certificate chờ người có trách nhiệm xác nhận |
| Plan/task/algorithms/GUI/interfaces | TASK_SHEET, ALGORITHMS, GUI_AND_INTERFACES; phân công sinh viên còn trống |
| Unit/integration checklist | TEST_REPORT + REQUIREMENT_COVERAGE, 100/94 mới; frontend là mocks |
| Backup SQL thật | COPY_ONLY/CHECKSUM, VERIFYONLY, full restore/CHECKDB đã có evidence |
| Upload đi kèm | 1 file GUID, hash/bytes đối chiếu DB, có trong package |
| Demo Admin/User | Credential riêng trong submission/DEMO_ACCESS.local.md, login API đã kiểm; dữ liệu MINH HỌA |
| ZIP → giải nén → dependency/config/run | Đã kiểm trên thư mục giải nén mới cùng máy: tool/NuGet/npm install, build/lint/94 frontend tests và runtime API/web/DB restore; evidence extracted-verification.json, không gọi là kiểm máy sạch vật lý |
| UI desktop/mobile/E2E và ảnh luồng chính | Còn chờ browser; không thay bằng ảnh dựng/ERD/reference |
| Hai status reports và feedback | Có bản nháp trung thực, chưa gửi; thông tin/feedback/chữ ký chờ nhóm |
| Batch/Group/thành viên–mã SV/mentor/lịch lớp | CHƯA CUNG CẤP |
| Review cuối / ngày nộp / xác nhận | CHƯA THỰC HIỆN; người dùng tự review và nộp một lần |

## Cấu trúc gói

Source nằm trong GiveAid/, kèm docs/original và diagrams. `database/backup/`
chứa `.bak` demo, `database/uploads/` chứa bytes, `submission/` chứa credential
demo và lưu ý staging, `evidence/` chứa logs/metadata đã chọn. MANIFEST.json ghi
SHA-256 từng file, package kiểm không có bin/obj/node_modules/.env local/secrets.

Khi thiếu Batch/Group, tên gói dùng `STAGING_GIVE-AID_...zip`. Sau khi điền thông
tin và giải quyết các mục chờ, tạo lại gói dạng `Batch_Group_GIVE-AID.zip`, kiểm
giải nén/restore/chạy và toàn checklist trước khi nộp. Không đổi tên một bản chưa
nghiệm thu để coi là final. Không upload portal hoặc gửi email thay người dùng.
