# Đợt sửa UI/UX và SEO — 2026-11-15

Triển khai theo `UI_UX_SEO_REVIEW.md` sau yêu cầu “bắt đầu sửa”. Giữ banner đầu
Home, nhận diện xanh/kem, menu theo đề, English public/member và Vietnamese Admin.
Không đổi schema, giá trị tiền, snapshot giao dịch, trạng thái nghiệp vụ hoặc quyền
Admin/User. Không chạy migration/import/seed, không sửa dữ liệu development và
không gửi thư thật. Có bản sao source trước sửa tại
`artifacts/ui-ux-seo-improvements/source-before.zip`.

## Đã sửa

### Quyên góp và xử lý form

- Change Campaign mở bộ chọn ngay trong popup; số tiền, tên, email, lời nhắn và
  lựa chọn ẩn danh được giữ khi đổi đích.
- Bản nhập chỉ ở bộ nhớ tab, tách theo phiên đăng nhập; xóa khi đổi phiên/đăng
  xuất, khi tạo khoản quyên góp thành công hoặc khi người dùng xác nhận bỏ form.
  Không lưu thông tin liên hệ vào localStorage/sessionStorage; không lưu thẻ/CVV.
  Các capability và idempotency key tiếp tục dùng cơ chế sẵn có.
- Back về trang nền rồi mở lại popup giữ bản nhập. Đóng bằng X/Escape/nền khi
  đã sửa cần chọn Keep Editing hoặc Discard Changes; chuyển focus phù hợp.
  Reload tab trong lúc sửa có cảnh báo beforeunload. Không tuyên bố khôi phục
  bản nhập sau full reload: dữ liệu vẫn chỉ nằm trong bộ nhớ.
- Popup cuộn khi thiếu chiều cao, có overscroll containment; nút tiếp tục có
  vùng sticky trên mobile. Giữ bố cục gọn khi màn hình đủ chỗ.
- Có chỉ báo ba bước Donation details → Simulated payment → Result. Lỗi amount/
  donorName/donorEmail/message đặt cạnh ô, aria-invalid/aria-describedby và focus
  về trường đầu; dữ liệu hợp lệ không bị xóa sau lỗi API.
- Không tự đổi idempotency key sau lỗi chưa rõ kết quả. Chặn đổi đích của yêu
  cầu đã gửi cho tới khi người dùng chủ động chọn Start a New Request. Giữ việc
  retry bằng cùng key; thành công luôn do backend xác nhận.

### Home, điều hướng và chiến dịch

- Home gộp từ 11 section thành 6 nhóm: Hero, Featured Campaigns, Causes,
  Giving Journey, Activity Gallery, Trust (NGO + Statistics). Các trang đầy đủ
  vẫn truy cập qua menu/footer; không xóa chức năng theo đề.
- Home đứng đầu điều hướng desktop. Donate là link trực tiếp tới danh sách;
  nút riêng Open Donate menu mở các lựa chọn mở rộng. Giữ các tên menu bắt buộc.
- Card công khai hiện Goal và số lượt quyên góp, thêm View Campaign và Donate
  Now dạng chữ khi cửa sổ gây quỹ mở; không chỉ phụ thuộc icon.
- Sửa campaignTiming để hiện Opens on khi chưa mở nhận tiền, giữ phân biệt lịch
  hoạt động và cửa sổ gây quỹ. Tổng tiền và lượng ủng hộ vẫn lấy từ API.
- Bộ lọc chính gọn hơn; NGO/sắp xếp vào More Filters, tìm trong danh mục mở khi
  cần. Giữ search/status/cause/NGO/sort/page trong query sẵn có.
- Phân trang chiến dịch dùng liên kết `href` thực, có rel prev/next; vẫn giữ
  filter và dùng React Router khi chuyển trang.
- Nội dung CMS/câu chuyện tách paragraph/heading/link từ plain text; React escape
  nội dung, không dùng dangerouslySetInnerHTML cho dữ liệu Admin nhập.

### Admin

- Form chương trình, cập nhật, CMS và danh mục có cảnh báo beforeunload và khi
  bấm link rời trang nếu đã sửa. Settings đánh dấu đã lưu sau API thành công.
- Trang CMS có Xem trước bản nhập; xem trước không gọi API ghi/xuất bản và vẫn
  render plain text an toàn. Bản xem trước được cập nhật mỗi lần bấm nút.
- Chưa thay thiết kế auth bằng refresh cookie hoặc lưu JWT bền vững. Phiên vẫn
  mất khi full reload theo quyết định cũ; không coi việc sửa UI là đã xử lý xong
  persistence của phiên. Cảnh báo link/reload không chặn được mọi kiểu điều hướng
  bằng nút Back của trình duyệt đối với form Admin.

### SEO, tài liệu HTML và xuất bản

- `PublicDocumentService` chỉ đọc dữ liệu công khai, tái sử dụng các service đang
  kiểm publication. HTML ban đầu có h1, nội dung, link, title, description,
  canonical, Open Graph; ký tự trong database được HTML-encode.
- Vite dev/preview dùng `publicDocuments.ts` để lấy tài liệu từ API. Backend có
  thể phục vụ `frontend/dist` cùng route HTML, robots và sitemap. URL sai hoặc
  nội dung không công khai trả HTTP 404 thực; thiếu dịch vụ trả lỗi phù hợp.
- Không chụp tĩnh HTML vào lúc build: mỗi request đọc nội dung hiện tại nên bản
  Admin đã lưu không bị kẹt ở snapshot cũ. Không phân biệt crawler với người dùng.
- Đây là HTML fallback phục vụ trước JavaScript; React khởi tạo bằng createRoot
  và thay vùng root. **Chưa phải SSR React có hydration và dữ liệu preload chung**.
  Chưa đo TTFB/CLS/LCP khi chuyển từ fallback sang React; cần QA trực quan và đo
  trên thiết bị trước khi khẳng định đạt Core Web Vitals.
- Metadata tiếp tục cập nhật khi điều hướng trong SPA. Canonical bỏ query nhạy
  cảm/hash, giữ page cho các trang phân trang campaign; search/sort/filter được
  noindex. Khu Admin/account/checkout/tra cứu donation không đưa vào sitemap.
- Bổ sung permalink công khai `/programmes/:slug/updates/:id`; API và HTML cùng
  chặn bản nháp, lịch công bố tương lai, sai cha hoặc cha không còn công khai.
  Timeline và liên kết latest update dẫn tới permalink thực.
- Sitemap động chỉ có nội dung công khai được phép index, không chứa dữ liệu
  cá nhân. Những hồ sơ có nhãn Simulation/DEMO hoặc mẫu được loại theo tên; đây
  không phải cơ chế phân loại giao dịch hay cơ chế kiểm chứng tổ chức mới.
- `Website:AllowIndexing=false` mặc định: HTML/header noindex, sitemap rỗng nhưng
  đúng XML. Không tự mở index cho dữ liệu học tập. Không dùng Disallow toàn site
  để ngăn crawler đọc noindex. Không thêm rating/NGO credentials hoặc số liệu giả.

### Tải mã theo nhu cầu

- Lazy load các màn CMS/chương trình/hộp thư/dashboard/quyên góp Admin và modal
  gallery hàng loạt. Tách StatusBadge khỏi module dashboard dùng chung.
- Tách React/motion thành chunk riêng. Bản build cuối: entry khoảng 421 kB trước
  nén; React khoảng 51 kB, motion khoảng 139 kB; các chunk Admin tải khi cần.
  Entry nhỏ hơn không có nghĩa toàn bộ tải ban đầu chỉ còn 421 kB. Chưa đo số
  liệu hiệu năng thực tế; không quy đổi kích thước bundle thành điểm Lighthouse.

## Cấu hình chạy và deploy

Development giữ `http://localhost:5173`, API `http://localhost:5080`. Bản preview
ở `http://localhost:4173`; Vite proxy `/api` về API local, gồm header xác thực và
body theo cơ chế proxy sẵn có. Built app mặc định dùng API cùng origin, không
gán localhost vào trình duyệt của người dùng production.

Các cấu hình backend mới:

```json
"Website": {
  "PublicBaseUrl": "https://<PUBLIC_FRONTEND_HOST>",
  "AllowIndexing": false,
  "ServeFrontend": true
}
```

- `PublicBaseUrl` phải là origin HTTPS; HTTP chỉ cho loopback. Local mặc định
  5173, do đó preview/host API local cùng canonical về origin đã chọn.
- Có thể cấu hình `Website:DistPath` nếu dist nằm ở vị trí khác.
- `VITE_API_BASE_URL` để trống khi host cùng API; chỉ đặt origin tuyệt đối khi
  triển khai tách dịch vụ. `VITE_PUBLIC_SITE_URL`, nếu đặt, phải khớp public origin
  backend để canonical và URL chia sẻ nhất quán.
- Chỉ bật AllowIndexing trên production sau khi có domain và nội dung được duyệt.
  Không upload riêng dist lên một static host rồi coi dynamic HTML/404/sitemap là
  tự có: cần host .NET hiện tại hoặc cấu hình reverse proxy tương đương.

## Kiểm chứng thật

- Frontend build và lint thành công; **179/179 tests pass**. Test mới kiểm giữ
  thông tin khi đổi cause, đóng nhầm/Back/mở lại, focus lỗi, metadata theo route,
  loại token khỏi canonical và ngày chưa mở gây quỹ. Test cũ được cập nhật để chờ
  chunk lazy và dùng link phân trang mới, giữ các kiểm chứng payload/quyền cũ.
- Backend build thành công, 0 warning/error; **129/129 tests pass, 0 skip** trên
  SQL Server riêng `GiveAidDB_Tests_20261102_dc397007`. Có kiểm HTML đọc SQL mới,
  encode script, 404/draft/private, update đúng publication/parent và sitemap.
- GET HTTP trên cả 5173, 4173 và 5080: Home/campaign/update có title và h1 riêng,
  canonical; route sai 404; robots text/plain, sitemap application/xml; API health
  và asset của bản build trả 200. Log ở `http-verification.json`.
- Smoke test bản JS đã build trong jsdom: module/chunk khởi tạo được, Home →
  Campaign → popup Donate hoạt động và amount giữ khi mở chọn lại. Script từ chối
  mọi request ghi dữ liệu. **Đây là kiểm DOM phần mềm, không phải browser E2E**.
- Browser access host vẫn unavailable. Chưa có screenshot, nghiệm thu desktop/
  mobile thật, kiểm bàn phím phần cứng, Gmail thật, Lighthouse hay Core Web Vitals.
  Không suy kết quả HTTP/jsdom thành việc đã nghiệm thu trực quan.

Log và bằng chứng ở `artifacts/ui-ux-seo-improvements/`. API, Vite dev và preview
được giữ chạy. Các việc còn cần kiểm tiếp: bố cục khi zoom/mở bàn phím, chuyển
HTML fallback sang React, quản lý phiên qua reload, cảnh báo Back của Admin và
chỉ số từ production sau khi có domain được duyệt.
