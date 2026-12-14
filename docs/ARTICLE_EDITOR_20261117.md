# Trình soạn bài chiến dịch — 2026-11-17

## Màn đăng bài — bổ sung 2026-11-30

`/admin/posts/new` và `/admin/posts/:id/edit` dùng chung CampaignRichEditor/Tiptap
đã có cho Article, CampaignUpdate và VolunteerOpening. Màn đăng bài dùng nhãn
quản trị tiếng Việt; bài công khai vẫn giữ nguyên nội dung tiếng Anh đã nhập.
Toolbar icon: đoạn/H2/H3, đậm/nghiêng, hai loại danh sách, trích dẫn, liên kết,
chèn/thay ảnh, xóa định dạng, undo/redo. Có placeholder, đếm từ/ký tự và nhãn
truy cập/phím tắt. Giữ paste Word/Docs, kéo thả ảnh, alt/caption và upload cũ.

Xem trước mở dialog từ dữ liệu đang soạn, hỗ trợ khung máy tính/điện thoại và
cuộn bài dài; không gửi request lưu hoặc xuất bản. Lưu có khóa toàn bộ trường,
toolbar/link/metadata ảnh, chặn submit trùng và lưu khi ảnh chưa tải xong.
Thông báo lưu nháp theo qua chuyển trang sau lần tạo đầu, RowVersion cập nhật
cho lần ghi tiếp. Lỗi lưu/409 giữ nguyên nội dung; lỗi thay ảnh khôi phục ảnh cũ.

API Posts kiểm nội dung sau sanitizer trước Publish: cần title/summary không trống
và body có text hiển thị hoặc ảnh managed hợp lệ thuộc bài/Admin. HTML chỉ
đoạn trống, br, khoảng trắng/ký tự định dạng hoặc script bị loại không được coi
là bài đầy đủ. Cover riêng không thỏa body; vẫn cho lưu nháp khi body trống.
Không thay schema, ownership/publication hoặc tự đăng bài vào development DB.

Đã nâng cấp trực tiếp form `/admin/programmes/new` và
`/admin/programmes/:id/edit`. Tiêu đề/mô tả ngắn nằm trên editor, ảnh đại diện và
thao tác xuất bản ở sidebar; màn nhỏ xếp thành các khối riêng. NGO, danh mục,
slug, lịch và gây quỹ ở Cài đặt chiến dịch. Bên nhận/đơn vị đồng hành giữ các
form nghiệp vụ hiện có bên dưới, mở được sau lần lưu nháp đầu tiên.

## Editor và hiển thị

- Tiptap OSS **3.34.0** (React/Core/PM/StarterKit), phù hợp React 19 hiện tại;
  repository trước đó chỉ có textarea/PlainContent, chưa có rich editor dùng chung.
  Dùng schema bài viết nhỏ và React node view cho figure, không cần extension trả phí.
- Toolbar: đoạn văn, H2/H3, đậm/nghiêng, hai loại danh sách, trích dẫn,
  chèn/sửa/gỡ link HTTP(S), chèn/thay/gỡ ảnh, hoàn tác/làm lại.
- Paste HTML Word/Docs giữ ngữ nghĩa cơ bản, chuyển bold/italic trên span,
  bỏ font/màu/style/class/event và nội dung thực thi; bọc `b` font-weight normal
  của Google Docs không làm đậm cả bài. Ảnh từ host ngoài không được nhúng qua paste.
- Upload chọn file, paste ảnh từ clipboard hoặc thả vào vị trí trong editor.
  Placeholder được ánh xạ theo document hiện tại khi upload bất đồng bộ hoàn tất;
  tiến độ/error có thông báo. Chọn figure để nhập alt/chú thích, thay hoặc gỡ.
  Thay ảnh giữ alt/chú thích; lỗi upload giữ nội dung và ảnh cũ.
- `CampaignArticle` dùng chung cho preview Admin và bài công khai; không inject
  chuỗi HTML trực tiếp, chỉ tạo cây React allowlist. Figure tự co chiều ngang,
  caption dưới ảnh. Thẻ Home/danh sách lấy Summary; public detail giữ nút Donate,
  tiến độ và tab báo cáo từ dữ liệu nghiệp vụ.
- Preview ngay trong Admin, có khung desktop/375 px. Không tạo link preview công
  khai hay token query. Public API/page/media trả 404 khi chiến dịch còn Draft.
  Xem trước dùng dữ liệu đang soạn, không tự lưu hoặc xuất bản.
- Lưu nháp ở lại form, cập nhật RowVersion; tạo mới chuyển sang trang sửa đúng ID.
  Xuất bản Draft → Upcoming theo enum hiện có. Published dùng Lưu thay đổi.
  Khi lỗi/409 giữ editor, cover file và trường nhập; tải lại có xác nhận bỏ thay đổi.
  Beforeunload và link nội bộ cảnh báo dữ liệu chưa lưu; Back/Forward dùng thêm
  Navigation API ở trình duyệt hỗ trợ. Không có autosave/localStorage chứa bản nháp.

Tài liệu thư viện: [React installation](https://tiptap.dev/docs/editor/getting-started/install/react),
[StarterKit](https://tiptap.dev/docs/editor/extensions/functionality/starterkit),
[React node views](https://tiptap.dev/docs/editor/extensions/custom-extensions/node-views/react).

## Lưu nội dung và ảnh

Migration `20261117140607_CampaignArticleEditor`: Programmes thêm
`Summary nvarchar(1000) NULL`, `BodyHtml nvarchar(max) NULL`; giữ Description
plain text cho tương thích. Không chuyển hàng loạt hoặc suy diễn HTML từ nội dung
cũ. Bài cũ dùng PlainContent; khi mở editor, văn bản được escape rồi chuyển thành
đoạn/heading theo quy tắc hiển thị cũ. Chỉ lần lưu rich edit rõ ràng mới ghi BodyHtml.
Client cũ không gửi BodyHtml vẫn giữ HTML hiện có.

Backend dùng **AngleSharp 1.10.4** để parse HTML5 rồi dựng lại allowlist:
`p,h2,h3,strong,em,ul,ol,li,blockquote,br,a,figure,figcaption,img`.
Không copy thuộc tính input. Link chỉ HTTP(S), không userinfo/control/space;
ảnh chỉ `/api/media/{32 hex}.png|jpg`. Link có noopener/noreferrer, alt được encode.
Giới hạn HTML 150.000 ký tự, text fallback 30.000, 50 ảnh phân biệt, sâu tối đa 64 cấp.
Server kiểm ảnh thuộc chiến dịch hoặc upload chưa gắn của chính Admin trong cùng
transaction với Save; không tin URL managed do client tự đặt.

`POST /api/admin/article-images` multipart `file`, chỉ Admin. Tái dùng
ImageUpload validator và kho managed Gallery: kiểm bytes thực, extension/MIME,
PNG không interlace hoặc JPEG, ≤5 MiB, tối đa 4096×4096. Metadata mới ArticleImages
cho phép upload trước khi campaign có ID; URL GUID bền vững, không lưu blob/data URL
vào bài. Upload chưa gắn chỉ Admin xem được. Sau Save ảnh gắn ProgrammeId; public
chỉ đọc ảnh khi campaign visible và BodyHtml còn tham chiếu URL. Gỡ ảnh không xóa
bytes ngay để tránh làm hỏng undo/nội dung khác; ảnh chưa dùng cần dọn qua audit
storage khi có chính sách lưu trữ, chưa thêm tác vụ tự xóa. Media trả no-store/nosniff.
CV/chứng từ vẫn ở kho/API riêng; không có static file fallback đọc file private.

## Database đã áp dụng

- Development và test SQL Server đã lên migration mới: **23 bảng nghiệp vụ,
  272 cột, 34 FK, 76 CHECK, 38 nonclustered index**, không tính EF history.
- COPY_ONLY/CHECKSUM backup trước thay đổi tại thư mục SQL Server Backup:
  `GiveAidDB_before_article_editor_20261117.bak`; RESTORE VERIFYONLY WITH CHECKSUM hợp lệ.
- 15 chiến dịch development cũ vẫn BodyHtml NULL; SHA-256 Description từng ID
  trước/sau bằng nhau. Không tạo bài thử hoặc thay trạng thái bài thật ở development.
- SQL export current đã tái sinh idempotent, giữ guard database/baseline và không seed.
  Runtime không tự migrate/seed. Giữ mọi ID, donation, currency và RowVersion cũ.

## Kiểm thử thực tế và giới hạn nghiệm thu

- Backend: build không warning/error; **164/164**, không skip, dùng SQL Server test
  DB riêng. 9 case mới kiểm sanitizer/XSS, upload quyền Admin và file giả, ownership,
  draft media/page private, multipart cover + summary + hai heading + list + figure
  giữa bài, reload, publish, public HTML/ảnh, summary card, stale-save và bài cũ.
  Dữ liệu các scenario được dọn sau kiểm thử.
- Frontend: **224/224** (21 files); build và ESLint đạt. Dùng editor Tiptap thật
  trong jsdom, chỉ mock HTTP/upload và các phép đo layout mà jsdom không có.
  Kiểm toolbar/undo, paste, progress/error, alt/caption/remove; luồng lưu → remount
  → preview desktop/mobile frame → publish → public bài/nút Donate; lỗi giữ bài và
  cảnh báo rời trang. Remount/mock API không được coi là browser reload thật.
- npm runtime audit: 0 vulnerability; không ép nâng các dependency dev ngoài phạm vi.
- HTTP smoke trên tiến trình development thật: Home 200, campaign cũ ID 3 trả
  page 200 và giữ title/nội dung/Donate trong HTML; Admin API không token trả 401.
  Đây là kiểm HTTP, chưa phải quan sát giao diện trong browser.
- **Chưa nghiệm thu trực quan bằng trình duyệt desktop/điện thoại.** Computer Use
  dừng phiên vì không xác định được URL Chrome với độ tin cậy đủ để thực thi policy.
  Không tiếp tục tự động hóa bằng công cụ khác và không có screenshot được tuyên bố
  là đã kiểm tra. Khung preview 375 px/jsdom không thay thế kiểm tra viewport thật.

Khi có lại browser automation: đăng nhập Admin tại `http://localhost:5173`, tạo nháp
có cover, summary, H2/H3, list và figure có alt/caption nằm giữa hai đoạn; Save,
reload trang thật, Preview, Publish. Mở URL công khai ở viewport 1366 và 375 px,
kiểm ảnh/caption/không tràn ngang/Donate/progress/tabs; mở một campaign cũ và đối
chiếu nội dung. Trước publish xác nhận public URL và media nháp đều 404. Thử bỏ
thay đổi khi Back/đóng tab, và lỗi save/upload. Đây là phần nghiệm thu còn lại.

Log lệnh/kết quả trong `artifacts/article-editor-20261117/`: frontend build/lint/test,
backend build/test, backup/migration/metadata, legacy-before/after và runtime audit.
API development khởi động với seed/email tắt; Vite ở 5173, API ở 5080.

Lệnh chạy kiểm tra từ thư mục GiveAid (PowerShell):

```powershell
npm --prefix frontend run build
npm --prefix frontend run lint
npm --prefix frontend test -- --reporter=dot
dotnet build GiveAid.slnx --no-restore
$env:GIVEAID_SQLSERVER_TEST_CONNECTION='Server=localhost;Database=GiveAidDB_Tests_20261117_Completion;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress
```

Chạy frontend build xong rồi mới chạy backend tests vì PublicDocumentTests đọc
`frontend/dist`; build lại đồng thời sẽ tạm xóa template và làm kiểm HTML trả 503.
