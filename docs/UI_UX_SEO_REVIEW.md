# Đánh giá UI, UX và SEO Give-AID — 2026-11-15

Định hướng: giúp khách tìm đúng chiến dịch, hiểu người tổ chức, hoàn tất quyên góp
và quay lại đúng trạng thái; giúp Admin biên tập, kiểm tra và xuất bản có kiểm soát.
Giữ nhận diện xanh/kem, banner đầu Home và menu theo đề. Đây là báo cáo phân tích
và đặc tả cải tiến; lượt này không thay UI, nghiệp vụ, schema hoặc dữ liệu.

## Phạm vi bằng chứng

- Đọc source React/CSS, flow donation/auth/CMS, cấu trúc menu, metadata và bản build.
- Gửi GET đến 7 URL local, lưu kết quả ở
  `artifacts/ui-ux-seo-review/public-html.json`. Đây là HTML trước khi chạy JavaScript.
- Browser access host hiện không khả dụng. Không có quan sát trực quan mới trên
  desktop/mobile, phép đo Lighthouse, CrUX, Search Console hoặc dữ liệu người dùng.
- Không suy từ lỗi Vite development sang cấu hình HTTP của production chưa được
  cung cấp. Không kết luận ứng dụng React không thể được Google lập chỉ mục.
- Phân biệt dưới đây: **xác nhận** từ source/HTTP; **rủi ro** cần browser để kết luận;
  **đề xuất** là lựa chọn thiết kế, chưa được kiểm bằng thử nghiệm người dùng.

## Những nền tảng nên giữ

- Home có banner trước chiến dịch nổi bật, đúng yêu cầu đã chốt.
- Palette xanh/kem và tokens dùng chung. Hai cặp màu nền đặc được tính độc lập:
  muted `#56665D` trên card `#FFFDF9` khoảng 5,98:1; chữ trắng trên primary
  `#356859` khoảng 6,41:1. Đây không phải kết luận toàn giao diện đạt WCAG:
  ảnh, gradient, trạng thái và focus cần được kiểm riêng.
- Hero đã dùng WebP khoảng 175 kB, có width/height, eager và fetchPriority high.
  Không coi ảnh này như ảnh PNG lớn chưa được tối ưu.
- Slug chiến dịch và query lọc/phân trang đã có URL; giữ được khả năng chia sẻ.
- Thông báo thanh toán mô phỏng, khách không cần tài khoản, chống gửi lặp,
  tra cứu bằng capability và bảo vệ người ẩn danh cần được giữ nguyên.
- Modal dùng native dialog, tab nội dung có điều hướng bàn phím; đã có focus
  styles và hỗ trợ reduced motion ở CSS/ảnh. Cần kiểm thực tế thay vì làm lại mù.

## Danh sách cải tiến ưu tiên

| Ưu tiên | Phát hiện và bằng chứng | Tác động | Cải tiến đề xuất / tiêu chí chấp nhận |
| --- | --- | --- | --- |
| P0 | Xác nhận: `CreateDonation.tsx` giữ amount/target trong state cục bộ, tên/email trong input; Change Campaign đi `/donate`, tháo form hiện tại. Modal đóng qua nền/Escape không kiểm form đã sửa. | Đổi chiến dịch hoặc đóng nhầm có thể mất dữ liệu đang nhập. | Đổi chiến dịch ngay trong flow; giữ bản nhập trong bộ nhớ phiên thao tác; cảnh báo khi rời form đã sửa. Không lưu PAN/CVV hoặc tự thêm PII vào localStorage. Kiểm đổi A→B, Back, mở lại và lỗi API. |
| P0 | Rủi ro: `.donation-dialog` đặt max-height theo viewport nhưng `overflow:hidden`; mobile không có fallback cuộn cho nội dung form. | Có thể cắt nút/lỗi khi mở bàn phím, zoom hoặc xoay ngang. | Giữ popup gọn trên màn hình đủ chỗ; cho phần nội dung cuộn khi thiếu chiều cao. Nút tiếp tục luôn tiếp cận được bằng touch và Tab; không ép mọi màn hình phải không cuộn. |
| P0 trước public | Xác nhận: có dữ liệu Simulation, thông tin liên hệ/chính sách chưa duyệt; chưa có cấu hình noindex trong HTML kiểm được. | Người dùng hoặc search có thể nhầm môi trường học tập thành hoạt động thật. | Hiển thị thông báo môi trường học tập rõ ở vị trí thích hợp; staging có noindex ở response ban đầu. Chỉ mở index production sau khi nội dung chính thức được duyệt. Không biến hồ sơ minh họa thành hồ sơ xác minh. |
| P1 | Xác nhận: Home ghép 11 section; điều hướng nhiều mega-panel, đường dẫn lặp giữa các nhóm. | Nhiều lựa chọn trước khi người dùng xác định hành động chính. | Gộp Home thành 6 khối nội dung. Giữ 6 menu bắt buộc, giảm mỗi dropdown còn các tác vụ thực tế. Đây là đề xuất cần kiểm bằng tác vụ người dùng, không phải kết luận từ heatmap. |
| P1 | Xác nhận: bộ lọc campaign có ô tìm chiến dịch, status, sort, ô tìm NGO + select NGO, ô tìm category + select category. | Thao tác chọn chiến dịch phức tạp, nhất là mobile. | Hàng chính: search + cause + status; NGO/sort trong More Filters. Mobile dùng Filters (n), Apply và chips bộ lọc. Giữ query và vị trí cuộn khi Back từ chi tiết. |
| P1 | Xác nhận: card compact giấu target/donation count trong sr-only, donate là icon; `campaignTiming()` chưa xét donationOpensAtUtc. | Khách nhìn thấy số tiền nhưng ít cơ sở so sánh; có thể thấy “days left” trong lúc chưa mở nhận tiền. | Hiển thị Raised / Goal, số lượt và lịch gây quỹ rõ; bổ sung View Campaign. Phân biệt Opens on / X days left / Fundraising closed bằng lịch gây quỹ, không lẫn lịch sự kiện. |
| P1 | Xác nhận: form tổng hợp lỗi thành một thông báo; chưa ánh xạ ApiError.fields cạnh từng ô. | Khách khó biết phải sửa trường nào. | Lỗi cạnh ô + aria-invalid/aria-describedby; summary có liên kết tới trường; focus tới lỗi đầu. Giữ dữ liệu hợp lệ sau lỗi. Không chỉ dựa vào màu đỏ. |
| P1 | Xác nhận: đăng nhập chỉ ở bộ nhớ (`auth/session.ts`); reload buộc đăng nhập lại. | Gián đoạn Admin/member và tăng nguy cơ mất việc đang soạn. | Trước mắt cảnh báo thay đổi chưa lưu và giữ đường quay lại tác vụ sau login. Phiên đăng nhập bền cần thiết kế backend riêng với cookie HttpOnly/refresh và thu hồi phù hợp; không giải quyết bằng lưu JWT tùy tiện vào localStorage. |
| P1 SEO | Xác nhận: index.html có một title/description chung; không có route metadata/canonical/Open Graph trong source đã đọc. | Trang chiến dịch chưa có danh tính riêng khi tìm kiếm/chia sẻ. | Metadata theo route, title/description theo nội dung đã xuất bản; canonical từ domain production; og:title/type/image/url và description. Nội dung quan trọng có trong response HTML công khai. |
| P1 SEO | Xác nhận: Pagination dùng button onClick; Updates chỉ mount khi chọn tab. | Khả năng khám phá trang sau/cập nhật phụ thuộc thao tác JavaScript. | Phân trang bằng a href với URL thật và canonical riêng mỗi trang; cập nhật công khai có link/permalink hoặc tóm tắt hiện sẵn. Vẫn kiểm publication ở API. |
| P1 SEO | Xác nhận local: `/robots.txt`, `/sitemap.xml`, URL sai đều trả app shell HTML 200. | Chưa có tài nguyên crawler đúng định dạng trong dự án; có rủi ro soft 404 nếu deploy giữ nguyên fallback. | Tạo robots/sitemap đúng content-type và status; sitemap chỉ chứa URL công khai hợp lệ. Production cần trả 404 thật cho trang không tồn tại/không công khai; không chỉ đổi dòng chữ trong React. |
| P2 | Xác nhận: bản build có một JS khoảng 674 kB trước nén, CSS khoảng 142 kB; App import cả public/Admin. | Payload ban đầu có cả chức năng khách chưa dùng. | Tách route Admin/member bằng lazy import, tải gallery/biểu đồ khi cần; đo trước/sau. Không suy số byte thành điểm LCP/INP đã đo. |
| P2 | Xác nhận: body CMS dài render trong một p, nội dung hướng dẫn phân đoạn bằng xuống dòng. | Quét đọc khó, cấu trúc heading/link kém rõ. | Nội dung có khối heading, paragraph, list, link được kiểm soát; giữ sanitization và hạn chế URL. Không đổi sang dangerouslySetInnerHTML cho dữ liệu thô. |

P0 là việc bảo vệ thao tác hoặc cần xử lý trước khi public; P1 là luồng chính và
nền SEO; P2 là tối ưu tiếp theo. Mức ưu tiên là đánh giá của người rà soát, không
phải điểm được đo bằng công cụ tự động.

## Luồng thao tác đề xuất

**Khách quyên góp:** Home → danh sách chiến dịch → chi tiết → nhập khoản quyên góp
→ kiểm tra/thanh toán mô phỏng → kết quả từ server → lưu đường dẫn tra cứu.
Cho phép đường Donate nhanh hiện có, nhưng luôn hiện đúng chiến dịch/người nhận.

1. Danh sách cho thấy khác biệt giữa các chiến dịch trước khi khách mở chi tiết.
2. Chi tiết có tiêu đề, NGO, mục đích, ngày hoạt động, cửa sổ gây quỹ và cập nhật
   gần nhất đã xuất bản. Donate Now là hành động chính, Share là phụ.
3. Form hiển thị tiến trình “Donation details → Simulated payment → Result”,
   số tiền/đích được giữ khi quay lại. Message ghi Optional; tên/email là Required.
4. Khi đang gửi, chặn gửi lặp nhưng hiển thị trạng thái; không báo thành công
   trước phản hồi server. Khi kết quả chưa rõ, hướng về Check Result của khoản cũ.
5. Kết quả cho thấy mã, số tiền, trạng thái, liên kết riêng tư và cách theo dõi;
   giải thích khoản khách không tự gắn vào tài khoản trùng email.

**Mời bạn:** chi tiết → Share → Invite via Gmail → kiểm tên/URL → chọn người nhận
và Send trong Gmail. Copy Link xác nhận sau khi clipboard trả thành công.
Giữ hành vi này; chỉ bổ sung bản xem trước thông điệp nếu kiểm người dùng cho
thấy cần. Không tạo trạng thái “Sent” từ việc mở cửa sổ Gmail.

**Admin:** danh sách có tìm/lọc → sửa → lưu bản nháp → xem trước → xuất bản
→ mở trang công khai → tải lại đối chiếu. Giữ bản nhập khi lỗi 409; cho xem bản
mới trước khi áp dụng thay đổi, không âm thầm thay bản đang soạn. Sau lưu cần
thông báo rõ bản ghi, trạng thái và link công khai, giữ filter/trang danh sách.

## Bố cục UI đề xuất

Home: **Hero → Featured Campaigns → Causes → How Giving Works → Published Updates
→ About/Trust → Footer**. Banner vẫn đứng đầu; phần đội ngũ/NGO/thống kê có thể
gộp trong About/Trust và dẫn tới trang đầy đủ. Không xóa chức năng theo đề.

Navbar giữ **Home, Donate, Help Centre, About Us, Our Partners, Register**.
Donate có thể là link trực tiếp đến danh sách; nếu có dropdown thì tách nút mở
menu với tên link để khách không phải đoán. Với người đã đăng nhập, Register đổi
thành Account phù hợp, giữ đường hỗ trợ/quyên góp dễ thấy.

Trang chiến dịch desktop: khu câu chuyện/ảnh bên trái, panel thông tin và Donate
bên phải. Mobile: tiêu đề/người tổ chức → ảnh → tóm tắt/Donate → câu chuyện/cập
nhật. Có thể dùng thanh Donate cố định ở đáy, nhưng không che lỗi, focus hoặc nội
dung và phải xử lý safe area/bàn phím. Đây là đề xuất cần đo trên thiết bị thật.

Đặt cỡ chữ nội dung dễ đọc và tăng khoảng cách cho metadata nhỏ 10–12px hiện có.
Mục tiêu thiết kế nút chính 44–48px cao; đây là lựa chọn về tiện dụng, không phải
khẳng định WCAG AA bắt buộc mọi nút 44px. WCAG 2.2 AA quy định target tối thiểu
24×24 CSS px hoặc các ngoại lệ/khoảng cách phù hợp. Thử keyboard, zoom 200%,
text dài, trạng thái lỗi, 320px và bàn phím mobile trước khi kết luận đạt.
[W3C — Target Size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum),
[Focus Not Obscured](https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum).

## Cấu hình SEO đề xuất

| Nhóm URL | Chính sách đề xuất |
| --- | --- |
| Home, chiến dịch/NGO/cause và nội dung đã duyệt | Cho index trên production; title/description/canonical theo trang; HTTP 200 có nội dung phù hợp. |
| Danh sách `?page=2...` | Link href tới trang tiếp; self-canonical, không trỏ mọi trang về page 1. |
| Search/sort/tổ hợp lọc | Chọn tập trang đích có giá trị; noindex tổ hợp không muốn lập chỉ mục. Tránh sinh vô hạn URL. |
| Admin, account, checkout, tra cứu quyên góp | Không đưa vào sitemap; noindex theo response phù hợp, duy trì authentication/capability độc lập. Noindex không bảo vệ dữ liệu. |
| Draft, hidden, URL sai | Không có trong sitemap; public API và server route trả trạng thái đúng. |
| Staging/học tập | Noindex ở response HTML/header; mở index production bằng cấu hình môi trường có kiểm tra. |

Google có thể render JavaScript, vì vậy SPA không tự đồng nghĩa “không SEO được”.
Tuy nhiên source HTML hiện chỉ là shell. Ưu tiên render trước nội dung và metadata
các route công khai (server rendering hoặc prerender có cập nhật theo CMS), giữ
Admin dạng SPA. Đánh giá phạm vi trước khi đổi framework; không cần viết lại toàn
bộ chỉ để sửa title. Khi dùng prerender phải có cơ chế làm mới sau Admin save,
không để bản HTML cũ hiển thị khác database.
[Google — JavaScript SEO](https://developers.google.com/search/docs/crawling-indexing/javascript/javascript-seo-basics).

Pagination phải có URL crawl được; Google thường khám phá qua a href và không
bấm nút để nạp nội dung. Mỗi trang phân trang nên có canonical riêng.
[Google — Pagination](https://developers.google.com/search/docs/specialty/ecommerce/pagination-and-incremental-page-loading).

Noindex cần được crawler đọc được; không vừa Disallow một URL rồi trông đợi bot
đọc noindex trong chính URL đó. Không đặt noindex cho toàn app shell rồi gỡ bằng
JavaScript trên trang public. Không thêm hreflang vi trỏ tới Admin: Admin tiếng
Việt không phải bản dịch tiếng Việt của trang công khai.
[Google — noindex](https://developers.google.com/search/docs/crawling-indexing/block-indexing).

Open Graph lấy tên/ảnh công khai đúng chiến dịch, chỉ dùng tài nguyên được phép
công khai và domain đã cấu hình. Không dùng localhost hoặc ảnh private làm URL
chia sẻ production. Schema Organization/Breadcrumb chỉ chứa dữ kiện xác minh;
không tự thêm NGO registration, rating, số người được giúp hoặc dữ liệu chi tiền.
Không hứa rich results hoặc thứ hạng từ việc thêm schema.
[Open Graph protocol](https://ogp.me/).

## Thứ tự triển khai và nghiệm thu

1. Khép kín donation: giữ dữ liệu khi đổi đích/Back, xử lý đóng nhầm, lỗi từng ô,
   mobile thiếu chiều cao, trạng thái trả về từ server. Giữ invariant tiền và
   phân quyền, không đưa thành công thanh toán sang quyết định ở client.
2. Tinh gọn Home/menu/card/bộ lọc; sửa mô tả thời gian gây quỹ. Đối chiếu luồng
   khách và người dùng mới trước khi đổi palette hoặc thêm animation.
3. Admin: draft/preview/publish, cảnh báo thay đổi chưa lưu, lỗi cạnh ô và phản
   hồi sau lưu. Xử lý việc phiên mất khi reload trong thiết kế auth riêng.
4. SEO: metadata theo route, link phân trang, sitemap/robots, index rules,
   response HTML/404. Chọn domain và kiểm staging/production trước public.
5. Đo rồi tối ưu payload, ảnh, font, animation. Mục tiêu Core Web Vitals ở phân
   vị 75, tách mobile/desktop: LCP ≤2,5s, INP ≤200ms, CLS ≤0,1; hiện chưa đo.
   [web.dev — Web Vitals](https://web.dev/articles/vitals).

Ma trận QA: khách/thành viên/Admin; viewport 320, 375, 768, 1440px; zoom 200%;
keyboard và touch; mạng chậm/đứt; empty/error/loading; title dài; số tiền lớn;
double click; draft/hidden; Back/Forward/reload; Gmail mở/copy lỗi; save CMS và
đọc lại public/SQL. Trên production kiểm response HTML, status, metadata, URL
Inspection/Search Console và preview chia sẻ. Lighthouse lab chỉ là một loại
bằng chứng, không thay kết quả người dùng thật.

Chỉ số sản phẩm có thể theo dõi sau khi có cơ chế phù hợp: mở chi tiết từ danh
sách, bắt đầu form, lỗi từng bước, hoàn tất do server xác nhận, và thời gian Admin
từ sửa đến lưu/xem public. Không ghi donor name/email, token, nội dung hỗ trợ hoặc
thông tin thẻ vào analytics; không coi click Donate là quyên góp thành công.
