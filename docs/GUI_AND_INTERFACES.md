# GUI standards, interface design và checklist browser

Giao diện tiếng Việt, layout public/user/admin trong một React app. Header/footer
thống nhất, menu responsive, skip-link và labels form. Public dùng card/grid,
workspace có nav riêng. Loading/empty/error có thông báo và retry; validation
phía client hỗ trợ người dùng, API quyết định nghiệp vụ/quyền.

## Danh mục màn hình cần kiểm

Mỗi dòng kiểm ở desktop (ví dụ 1440×900) và mobile (390×844), cả trạng thái có dữ
liệu/empty/loading/error nếu route có fetch, focus/keyboard và không tràn ngang.
Các cột sau là **chưa nghiệm thu toàn bộ**, không phải pass từ source inspection.

| Nhóm màn hình / route | Hành vi chính | Desktop | Mobile |
| --- | --- | --- | --- |
| / | Home, menu/footer, featured programme | Chờ | Chờ |
| /ngos, /ngos/:slug | Nhiều NGO, detail, programme parent | Chờ | Chờ |
| /causes, /causes/:slug | Lĩnh vực và donate target | Chờ | Chờ |
| /programmes, /donate | Search/filter/pagination/cards/progress | Chờ | Chờ |
| /programmes/:slug | Detail/donate/interest/invite/updates/gallery | Chờ | Chờ |
| /about, /about/:slug, /pages/:slug | Mỗi page seed, team và publication | Chờ | Chờ |
| /help, /contact, /partners, /gallery | Nội dung, contact/link/logo/ảnh | Chờ | Chờ |
| /register, /login | Required/invalid/duplicate/credentials/error/redirect | Chờ | Chờ |
| /donate/new, alias /user/donations/new | Guest public, account prefill, XOR/decimal/contact | Chờ | Chờ |
| /donations/:id | Capability, Paid/Failed/Processing/retry/reconcile/denied | Chờ | Chờ |
| /user, /user/profile | Nav, profile RowVersion/401 | Chờ | Chờ |
| /user/donations, /user/donations/:id | History/filter/detail, wrong owner | Chờ | Chờ |
| /user/registrations | Submit/cancel/reapply/review state | Chờ | Chờ |
| /user/queries, /user/queries/:id | Conversation/closed/stale/owner | Chờ | Chờ |
| /user/invitations | Queue/status/quota/retry | Chờ | Chờ |
| /admin, /admin/users | Admin guard/dashboard/member projection | Chờ | Chờ |
| /admin/ngos, /admin/causes + new/:id/edit | CRUD/ẩn/bật lại, optional fields | Chờ | Chờ |
| /admin/programmes + new/:id/edit | Dates/parents/money/stale/hide | Chờ | Chờ |
| /admin/programmes/:id/updates + new/:id/edit | Draft/publish/result/timeline | Chờ | Chờ |
| /admin/content, /admin/partners, /admin/team + new/:id/edit | Nội dung/publication/order/ẩn | Chờ | Chờ |
| /admin/settings | Singleton/branding/contact/stale | Chờ | Chờ |
| /admin/donations + :id | Lookup/statistics/reconcile/privacy | Chờ | Chờ |
| /admin/registrations, /admin/queries + :id | Review/conversation/role/versions | Chờ | Chờ |
| /admin/invitations, /admin/gallery | Status/retry/upload/preview/publication | Chờ | Chờ |
| Route không tồn tại / 401/403/404/409 | Message, retry/login/back, không lộ donor | Chờ | Chờ |

## API/interface conventions

Controllers nhận DTO, không nhận entity navigation. JSON amount/bigint Id là
string; UTC timestamp ISO có Z, RowVersion base64 gửi lại khi edit. Paging có
page/pageSize và thứ tự ổn định. Public GET projection lọc active/publication;
Bearer JWT cho account/Admin, guest capability chỉ qua X-Donation-Access đúng Id.
Guest POST create thêm X-Guest-Checkout do server ký. Lỗi 400/401/403/404/409 trả
ProblemDetails/validation message; không để request tự đặt Paid hoặc UserId.
Gallery upload multipart, preview private qua Bearer/blob; public bytes vẫn kiểm
publication. API route cụ thể nằm trong REQUIREMENT_COVERAGE và các feature docs.

## Kịch bản E2E và ảnh bắt buộc

Dùng test DB hoặc demo clone, contact/card/ảnh tổng hợp. Không thao tác dữ liệu
development của người dùng. Ghi file ảnh thật, URL không có raw token ở query,
timestamp/viewport/actor và kết quả quan sát vào evidence/index.md.

1. Admin đăng nhập, quản lý ít nhất hai NGO → chụp admin list/detail.
2. Admin tạo programme mở gây quỹ, target dương → chụp public detail.
3. Logout, guest nhập contact/amount → tạo donation không chuyển login → chụp form.
4. Mock failed, retry cùng donation, Paid → chụp kết quả và attempts.
5. Reload bằng capability hợp lệ; thiếu/sai/cross-id bị từ chối, không donor leak.
   Cùng create key/payload không tạo duplicate; account cùng email không claim guest.
6. User đăng nhập, tạo Paid account donation → chụp history của mình; user khác 404.
7. Admin tạo Result draft, public chưa thấy; publish → chụp timeline/result public.
8. Kiểm progress chỉ từ Paid programme, guest count đúng; general fund không cộng.

Ảnh ERD/diagram là tài liệu thiết kế, không thay ảnh app chạy thật. Checklist còn
Chờ thì giữ staging, không ghi 07/browser QA hoàn tất. Công cụ hiện từng bị URL
detector dừng; không dùng hình dựng hoặc frontend mocks để lấp chỗ thiếu này.
