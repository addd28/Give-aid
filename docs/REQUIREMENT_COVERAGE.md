# Đối chiếu yêu cầu với triển khai và bằng chứng

Ngày rà soát: 2026-11-04. Đọc App.tsx, các feature pages, Controllers/Services/DTOs
và tests. Trạng thái **đã kiểm tự động** chỉ xác nhận phạm vi assertion thực sự
chạy; chưa đồng nghĩa đã nghiệm thu UI. Không dòng nào được kết luận hoàn tất
toàn bộ chỉ vì có file source. Kết quả mới: 100 backend pass/0 skip trên SQL
Server riêng, 94 frontend pass (HTTP mocks), build/lint pass.

Tên test dưới đây ở `tests/GiveAid.Api.Tests`; frontend ở `frontend/src`.
Logs đóng gói trong `evidence/` của ZIP; source logs ở artifacts/phase08 và
artifacts/phase07-browser/phase08-20261104-backend-tests.log.

| Yêu cầu | Màn hình và API thực tế | Bằng chứng đã chạy | Phần còn thiếu để nghiệm thu |
| --- | --- | --- | --- |
| R01 Điều hướng | App.tsx: public Home/Donate/Help/About/Partners/Register, user/admin nav; GET health/settings | App.test.tsx, HealthStatus.test.tsx, Website.test.tsx; build TS/Vite | Desktop/mobile mọi route, keyboard/menu/ảnh thật còn chờ browser |
| R02 Auth | /register, /login, /user/profile; POST auth/register/login, GET/PUT auth/me; AccountsController/AccountService | Phase03ApiTests và App.test.tsx: validation/JWT/profile/role/stale; request.test.ts | Browser register/profile/session-expiry đầy đủ; login demo kiểm riêng trong bàn giao |
| R03 Nhiều NGO | /ngos, /ngos/:slug, /admin/ngos + new/:id/edit; api/ngos và api/admin/ngos; DirectoryService | Phase03ApiTests CRUD/filter/roles; App.test.tsx email null regression; desktop create NGO từng quan sát lịch sử | Browser nhiều NGO/detail/edit/hide ở hai kích thước, ảnh minh chứng mới |
| R04 Lĩnh vực | /causes/:slug, /admin/causes; api/causes, api/admin/causes; DirectoryPages | Phase03ApiTests, App.test.tsx; SQL seed 9 Causes và schema tests | Browser filter/selector/empty/error/mobile |
| R05 Donation | /donate/new (alias /user/donations/new); account api/donations; guest api/guest-donations/checkout + POST; DonationService | Phase05PaymentTests; GuestDonationTests anonymous validation, replay, snapshot/no-claim; Donations/GuestDonations.test.tsx | UI guest tạo đến detail trên API thật, ảnh; không gọi mock frontend là E2E |
| R06 Dummy payment | /donations/:id và /user/donations/:id; payments/reconcile/cancel; PaymentService/MockPaymentGateway | Phase05PaymentTests concurrent/retry/unknown/ownership; GuestFailedRetryProcessingAndReplays; frontend mock Paid/Failed | Browser failed → retry, Processing → reconcile và ảnh Paid thật |
| R07 Programme | /programmes, /programmes/:slug; /admin/programmes + new/edit; api/programmes và api/admin/programmes | Phase04ApiTests ProgrammeCrud…/Funding…; Website.test.tsx; Phase07IntegrationTests API workflow | Browser desktop/mobile CRUD/date/filters, ảnh programme |
| R08 Tham gia | ProgrammeDetail/RegistrationsPage; /user/registrations, /admin/registrations; api/registrations và api/admin/registrations | Phase06CommunityTests Registration_DoubleClick…/ClosedHidden…; Community.test.tsx | Browser submit/review/cancel/reapply và stale UI |
| R09 Partners | /partners, /admin/partners; api/partners, api/admin/partners; WebsiteContentService | PartnersAndTeam_CrudOrderingValidationAndSoftHide; Website.test.tsx; SQL Partners FK=0 | Browser logo/link/order/hide/mobile; không gắn Partner vào NGO |
| R10 About | /about, /about/:slug, /pages/:slug; api/pages/:slug, api/team; /admin/content, /admin/team | Phase04 content publication + team CRUD; Website.test.tsx; 10 ContentPages seed | Browser từng mục What we do/Mission/Team/Career/Achievements/Supporters/Read About us |
| R11 Help/Contact | /help, /contact; api/pages/help-centre/contact-us, api/settings; admin content/settings | ContentPages_PublishUnpublishPreviewVersionAndFutureVisibility; Settings_ReadUpdate…; Website.test.tsx | Browser edit → public, validation/stale, contact links |
| R12 Thành viên | /admin/users; GET api/admin/users; projection UserResponse không PasswordHash | Phase03ApiTests auth/roles/users; App.test.tsx | Browser danh sách, phân trang/search và ảnh nếu cần |
| R13 Câu hỏi | /user/queries + :id, /admin/queries + :id; api/queries/replies và admin tương ứng | Queries_PreserveConversation…; Replies_TwoWriters…; Community.test.tsx | Browser hội thoại owner/admin, Closed/reopen/stale |
| R14 Mời bạn | /user/invitations, /admin/invitations; api/invitations; InvitationService/Worker/mailer | Invitations_DurableQuota…; SMTP accepted/rejected/backoff/lost-lease tests; Community.test.tsx | Browser tạo/retry/worker; SMTP delivery thật ngoài phạm vi MVP, không tuyên bố đã gửi thật |
| R15 Gallery | /gallery, /admin/gallery, programme/update gallery; api/gallery, api/admin/gallery, api/media/:file | Gallery_UploadUsesManagedNames…/Rejects…/DraftFuture…/FailedMetadata…; Community.test.tsx | Browser upload/preview/publication/mobile; kiểm bytes trong gói demo khi có ảnh |
| E01 Progress | ProgrammeDetail/FeaturedProgrammes; RaisedAmount/SuccessfulDonationCount/DonorCount trên api/programmes | Funding_IsExactPaidOnlyDistinct…; GuestEmailNeverClaimsAccount…; Phase07IntegrationTests 150.75, donor=1, general không cộng | Browser kiểm tổng/percent/count và ảnh, không suy email thành unique donor |
| E02 History | /user/donations + :id; GET api/donations; guest không có list/email lookup | Phase05 ownership/history + Phase07 workflow; guest không claim theo email; Donations.test.tsx | Browser account history/wrong owner và ảnh tài khoản demo |
| E03 Result | /admin/programmes/:id/updates (new/edit); public /programmes/:slug; update API draft/publish | Updates_FilterDraftFutureHiddenParent…; Phase07 API publish → public; Website.test.tsx | Browser admin publish → public timeline và ảnh kết quả |

## Thay đổi guest mới nhất

GuestDonationTests chạy trong bộ 100/100 mới, không skip: anonymous create/Paid,
scope/key replay và payload khác 409, hai scope độc lập, thiếu/sai/hết hạn/cross-id
capability 404, retry/Processing/concurrent reconcile giữ một Succeeded, snapshot
và không claim theo email, successful count gồm guest, SMTP 250/550 không đảo Paid.
Frontend GuestDonations.test.tsx kiểm public form → mock Paid, lost-response retry
giữ intent/key, invalid email, access denial và import fragment/sessionStorage.
Những assertion này xác nhận API/SQL/component; toàn workflow browser và ảnh thật
vẫn là hạng mục riêng. Chi tiết tên case/giới hạn ở [TEST_REPORT](TEST_REPORT.md).

## Schema và hồ sơ

Hai DB đang dùng thực tế: 16 bảng nghiệp vụ/184 cột/19 FK/70 CHECK/30 NC index,
Partners FK=0, constraints trusted/enabled. GuestDonations nối tiếp InitialCreate;
EF model, SQL reference/current export và ERD hiện hành được đối chiếu trong 08.
Số 176 cột chỉ là lịch sử initial, không dùng làm số liệu hiện hành. Backup/restore
và demo có evidence riêng [BACKUP_RESTORE](BACKUP_RESTORE.md).

Chấp nhận cuối cùng còn phụ thuộc browser QA, ảnh, kiểm gói giải nén, thông tin
nhóm/feedback và review checklist. Không tự tick hoàn tất các phần chưa quan sát.
