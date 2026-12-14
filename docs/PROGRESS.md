# Tiến độ GIVE-AID

### Đồng bộ giao diện nhắn tin hỗ trợ sang mobile — 2026-11-30

- My Questions có card hội thoại, preview trả lời gần nhất, ngày/trạng thái,
  nút New Question, tìm kiếm và bộ lọc server. Form mới có người nhận Give-AID
  Support, Subject/Your Question, counter, nút Submit cố định và bảo vệ nháp.
  POST thành công mở thẳng thread đúng ID server, giữ ngôn ngữ nội dung đã nhập.
- Tách `support_ui.dart` (compose, status, bubble, reply box) và
  `support_conversation.dart` (GET/POST/pagination/refresh). Tin người dùng bên
  phải, đội hỗ trợ bên trái; thời gian en-US, tin mới ở dưới. Tải phản hồi cũ
  theo trang và gộp ID; cập nhật mỗi 15 giây khi route hiện ở foreground.
- Reply dùng RowVersion mới, chặn gửi trùng khi đang xử lý, giữ nháp khi POST
  lỗi/409, Closed ẩn ô trả lời. Dừng polling khi app ra nền, tải lại khi resume.
  Không đổi API/schema, không thêm thông báo online/typing giả hoặc gửi email.
- Giữ route/controller cũ trong account.dart và hot reload (không hot restart)
  thành công trên Pixel 8 để bảo toàn nội dung đang nhập. Không gửi tin nhắn
  thật bằng công cụ để kiểm thử; test dùng MockClient.
- Toàn bộ Flutter 38/38 tests pass, Flutter analyze không có lỗi. Kiểm tra
  tạo/chuyển thread, bàn phím nhỏ, giữ nháp, bubble, 409/refresh, gửi trùng,
  lifecycle Closed/Open, phân trang và bộ lọc. Logs và backup nằm trong
  `artifacts/mobile-messaging-20261130/`. README đã cập nhật bản đồ màn hình/code.
- APK debug mới build thành công. GET thực tế trên tài khoản demo xác nhận
  5 hội thoại thuộc đúng owner, đọc replies/RowVersion được; tài khoản khác
  nhận 404. Không tạo hội thoại hoặc reply thật trong kiểm tra này.

### Chuẩn hóa hồ sơ người dùng mobile — 2026-11-30

- Tách `mobile/lib/profile.dart`: ProfileIdentity (avatar chữ cái Unicode,
  tên/email, ngày tham gia, trạng thái) dùng chung trong Account và My Profile.
  Form chia Personal Information và Work & Organization; tên bắt buộc, phone
  theo regex API, Occupation/Organization tùy chọn, giới hạn 150/25/100/150.
- GET `/api/auth/me` khi mở để lấy bản mới nhất, PUT đúng bốn trường cùng
  RowVersion; cập nhật session/secure storage sau lưu. Email và role không có
  input chỉnh sửa. Footer có dirty/saving/saved, chặn lưu trùng, giữ form sau lưu.
  Back/reload hỏi trước khi bỏ thay đổi; 409 giữ draft và cho Reload Profile.
- Toàn bộ Flutter 30/30 tests pass, Flutter analyze không có lỗi. Có kiểm tra
  màn hình 320 px, text scale 1.3, nhập sai, lưu nối tiếp với RowVersion mới,
  xung đột và bỏ thay đổi. Logs: `artifacts/mobile-profile-20261130/`.
- Đã hot restart trên Pixel 8 và quan sát thẻ Account mới với session hiện tại.
  Không sửa thông tin cá nhân thật để kiểm thử. Cập nhật bảng tra màn hình/class
  và giải thích profile flow trong `mobile/README.md`.
- APK debug mới build thành công; app đang chạy đã nhận thay đổi qua hot restart.

### Ẩn khối Where the support goes trên mobile — 2026-11-30

- Home không hiện khối số liệu Where the support goes và nút See how funds
  are used bên trong. Điều khiển bằng `Landing._showImpactSummary = false`
  tại `mobile/lib/home.dart`; khoảng cách riêng của khối được ẩn cùng.
- Flutter analyze không có lỗi; build, cài và chạy lại thành công trên Pixel 8.

### Tạm ẩn Track a donation trên mobile — 2026-11-30

- Tab Give không hiện shortcut Track a donation và khoảng cách dành riêng cho nó.
  Dùng `GivingPage._showDonationTracking = false` trong `mobile/lib/discover.dart`
  để có thể bật lại. Chức năng tra cứu và lịch sử trong Account vẫn được giữ.
- Flutter analyze không có lỗi; build/cài/chạy lại thành công trên Pixel 8.
  Kiểm tra trực tiếp tab Give: Find a campaign nối tiếp Featured campaigns,
  không còn Track a donation hoặc khoảng trống của shortcut.

### Đồng bộ Flutter và hướng dẫn code mobile — 2026-11-30

- Mobile dùng en-US; tiền parse bằng BigInt cents, USD `$1,250.00`, payload
  canonical hai chữ số thập phân. Bỏ usdEstimate và mặc định đưa campaign
  Sandbox đã đóng vào bộ lọc donate; không đổi các bản ghi VND lịch sử.
- Tách `funds.dart`: ba số liệu, financial details, timeline Expense/Outcome
  mới nhất trước, một cột, ảnh/caption, details và View receipt theo API công khai.
  Empty state: No published activity yet. Tách `donation_history.dart` với tìm
  tên, amount USD/visibility/date filters và CSV cùng phạm vi API.
- Đồng bộ Donate to Give-AID / Donate to This Campaign / Donation Amount /
  Fundraising Goal / Use of Funds / Volunteer Applications, trạng thái duyệt
  ứng viên, Help Center và ngày giờ en-US. Giữ luồng mở ví/capture và capability.
- `mobile/README.md` có kiến trúc, cây thư mục, bảng màn hình/class, ví dụ sửa
  giao diện, data/API flow, giải thích state và kịch bản thuyết trình 5–7 phút.
- Kiểm chứng: baseline Flutter analyze và 7/7 widget tests pass trước thay đổi;
  bản source cuối `dart --suppress-analytics analyze mobile` không có lỗi;
  16 kiểm tra runtime pure Dart về exact money pass. Thêm 9 tests và cập nhật
  expectations cho USD/labels; chưa chạy được toàn bộ Flutter suite sau sửa.
  GET API xác nhận 8 campaign eligible canPay=true, Give-AID canPay=true,
  public history USD-only, 5 posts, 5 openings và 3 timeline entries campaign 16.
- Pixel_8/emulator-5554 Android 17 đã boot; adb reverse 5080/5173 đã thiết lập.
  Flutter assembleDebug và cài APK thành công, nhưng lần mở app trả Error type 3,
  Activity class does not exist. Namespace/manifest/MainActivity source khớp;
  chưa kết luận nguyên nhân và không sửa native config theo phỏng đoán.
- Lần chạy Flutter tiếp theo cần quyền SDK ngoài workspace bị automatic approval
  review từ chối vì usage limit (review không hoàn tất, không kết luận unsafe).
  Lần thử test trong sandbox không tiến triển nên đã dừng shell của tác vụ.
  Chưa xác nhận app mở được / UI trên thiết bị / PayPal mobile sau bản đồng bộ;
  iOS chưa build. APK hiện có là bản trước các chỉnh cuối, chưa phải sign-off.
- Logs/proof/backup: `artifacts/mobile-sync-20261130/`. Cần chạy lại
  `flutter analyze`, `flutter test`, `flutter run -d emulator-5554` khi quyền chạy
  SDK khả dụng, kiểm tra UI và luồng PayPal Personal buyer trên thiết bị.

### Ẩn VND trong public Donation History và sửa Search — 2026-11-30

- PublicDonations lọc Paid USD trước search/amount/date/pagination, áp dụng
  đồng nhất cho danh sách, totalCount và CSV. Không UPDATE/DELETE dữ liệu cũ.
  Bộ lọc số tiền public cố định USD, bỏ prop currency thừa ở transparency panel.
- Search input dùng flex co giãn, nút không shrink và không wrap chữ; giữ bố cục
  responsive hiện có. Test SQL thêm legacy Paid VND vào cùng campaign, kiểm bị
  ẩn khỏi count/search/CSV nhưng amount/currency trong SQL không đổi.
- HTTP campaign demo-cap-sach-den-truong: public history còn 1 khoản USD,
  CSV không chứa VND. Backend build 0 warning/error; SQL Server 180/180 pass;
  frontend suite và ESLint pass. Logs: artifacts/public-usd-history-20261130.

### Hoàn thiện dữ liệu luồng và Sandbox — 2026-11-30

- Đã nạp app GiveAid riêng từ user-secrets, OAuth connection thành công, merchant
  tách Organization. Backup development COPY_ONLY/CHECKSUM đã RESTORE VERIFYONLY
  trước fixture. Không đưa credentials vào source hoặc logs.
- Cấu hình 8 campaign USD đúng cửa sổ nhận, tất cả canPay=true ở thời điểm kiểm;
  giữ recipient Organization của campaign 16, dùng Give-AID thu hộ cho các
  campaign chưa có bên nhận. Giữ nguyên thời gian/nội dung của campaign user tạo.
  Public catalogue không còn đưa campaign hết hạn/chưa mở/VND vào bộ lọc donate.
- Giữ 3 post/5 application đã có; thêm 1 tuyển công khai, 1 nháp, 1 intake đóng
  và 5 hồ sơ hư cấu qua API. Tổng 6 posts, 5 openings, 10 applications; đủ
  Submitted/Screened/InterviewScheduled/Accepted/Rejected. Hai thư phỏng vấn đã
  qua InterviewNotifications + SMTP local và nhận .eml thực tế; không gửi Internet.
- Expense mẫu $0.25 campaign 16 đi qua upload original, Submit, Reconcile,
  Publish, upload public, ApproveEvidence. Outcome Result 29 có ảnh minh họa demo.
  PDF CV và hai receipt đã tạo/render/kiểm trực quan; không chứa dữ liệu cá nhân thật.
- PayPal API đọc lại và xác nhận COMPLETED đúng amount/currency/merchant/capture:
  donation55 GiveAid $2.50 ngày 30/11; donation50 campaign $1.00 đã có từ 18/11.
  Reconcile lại không cộng trùng. Hai đơn mới56/57 vẫn Pending, không tính vào Paid.
- 48 runtime checks pass: checkouts, đóng/hết hạn, hai phạm vi báo cáo, CV privacy,
  public receipt bytes, outcome photo/details và các trạng thái hỗ trợ/hoạt động.
  Fixture rerun không tăng số bản ghi; SHA256 amount/currency lịch sử khớp snapshot.
- Backend build/API + content-import tool 0 warning/error; SQL Server regression
  180/180 pass, không skip. Frontend 265/265 pass, ESLint/build pass; giữ advisory
  bundle >500kB đã có. API5080/Vite5173 vẫn chạy, background email/legacy mock tắt.
- Chi tiết và đường dẫn trình bày: docs/PROJECT_READY_20261130.md; proof/tests:
  artifacts/project-ready-20261130. Website/mobile visual QA chưa được xác nhận
  do browser host unavailable/URL policy. Không deploy hoặc đổi PayPal live.

### Public Use of Funds: summary và timeline — 2026-11-30

- Thay summary dài bằng ba số Amount Raised / Published Expenses / Reported
  Balance, giữ phí/hoàn tiền/chuyển khoản trong Financial details. Bỏ bộ lọc phụ;
  timeline Expense/Outcome luôn mới nhất trước, một cột ở mọi kích thước.
- Expense có ngày, mục đích chi, tiền USD và View receipt khi có bản public đã
  duyệt. Link mở tab mới, endpoint public trả PDF/ảnh để xem; Admin download
  và quyền bản gốc không đổi. Outcome có thành quả, ảnh/caption và Read details
  từ Result công khai khi sẵn có. Empty state: No published activity yet.
- API chỉ lấy ledger đúng campaign/currency, đã reconciled/published và không
  hẹn xuất bản tương lai; merge Result đã xuất bản của campaign. Photos query
  theo đúng update công khai, không N+1. Transfer vẫn trong financial details,
  internal ledger giữ dữ liệu cũ; SSR đồng bộ nhãn/ảnh/link/empty state.
- Không đổi schema/dữ liệu development hoặc tạo nội dung tài chính để demo.
  Source-before.zip và logs: artifacts/use-of-funds-20261130. Chi tiết:
  docs/USE_OF_FUNDS_20261130.md.
- dotnet build GiveAid.slnx --no-restore -v quiet: pass, 0 warning/error.
  SQL Server test DB riêng: 179/179 pass, không skip. Test mới kiểm campaign
  scope, draft/future, USD/VND, ảnh Result công khai và SSR; test receipt kiểm
  MIME PDF/nosniff và không forced attachment. Frontend 265/265 pass, build và
  ESLint pass; giữ advisory bundle >500 kB hiện có.
- Browser host unavailable. Native CUA dừng vì không xác định chắc URL browser
  để thực thi policy; không gọi thêm UI automation sau đó. Chưa kiểm trực quan
  desktop/mobile. Vite5173/API5080 vẫn chạy, email/background email vẫn tắt.

### Chuẩn hóa American English và USD — 2026-11-30

- Public/member/Admin, điều hướng, form, editor đăng bài, nhãn trạng thái,
  validation, email, biên nhận và báo cáo dùng en-US. HTML lang/API
  Content-Language en-US, PayPal SDK en_US. Giữ nguyên nội dung người dùng;
  cả thông báo lỗi cấu hình/SMTP trả qua DTO cũng đã chuyển sang English.
- Dùng shared/money.ts với BigInt cents và MoneyDisplay.cs với decimal en-US.
  Input/summary có USD, hiển thị người nhận đã duyệt trước checkout. Chuỗi
  25.5 được chuẩn hóa 25.50; gateway gửi USD + chuỗi hai số thập phân. Server
  kiểm amount/currency/merchant/reference và capture COMPLETED trước Paid.
- Tổng campaign lọc đúng currency; dashboard/report mặc định USD loại VND,
  lịch sử và recent donations vẫn giữ currency thật. Bỏ USD estimate theo tỷ
  giá cố định; không đổi số tiền/currency Donations hoặc PaymentTransactions.
- Áp dụng manifest demo hệ thống: 30 records và một sửa chính tả US bổ sung,
  mục tiêu USD có chủ đích; bỏ qua Programmes/3/Description đã chỉnh riêng,
  không đụng campaign Sandbox 16 hoặc campaign do người dùng tạo 17. Có
  COPY_ONLY/CHECKSUM + RESTORE VERIFYONLY trước mỗi apply; SHA256 toàn bộ cột
  lịch sử donation/payment trước/sau giống nhau. Preview cuối ChangedRecords=0.
- npm test -- --maxWorkers=2 --reporter=json: 263/263 pass, 23 files.
  npm run build pass (còn advisory bundle >500 kB); ESLint pass. dotnet build
  GiveAid.slnx --no-restore -v quiet: 0 warning/error. SQL Server regression
  178/178 pass, không skip. Bộ SQL regression và
  bằng chứng kiểm tra tại artifacts/en-us-usd-20261130; chi tiết kiểm tra và
  phần live còn thiếu: docs/EN_US_USD_STANDARDIZATION.md.
- Kiểm thử hai đích Give-AID/campaign qua order/capture/confirmation/receipt/
  report dùng adapter PayPal xác định, merchant riêng. Recording HTTP handler
  kiểm JSON của gateway thật; thêm API invalid amount/currency, VND exclusion,
  English messages và saved article formatting/image/caption. Đây chưa phải
  capture được duyệt qua giao diện PayPal-hosted.
- HTTP local 5173/5080 đều 200; site lang en-US, API header en-US, statistics
  currency USD. Campaign recipient sẵn sàng. GiveAid app riêng chưa có trong
  user-secrets ở lần kiểm gần nhất; user đang hoàn tất cấu hình. Purpose page
  cũng chưa xuất bản. Chuẩn bị Initialize-GiveAidSandboxDemo.ps1 để kiểm
  connection và recipient riêng, không ghi đè draft/merchant đang dùng.
- CUA browser host unavailable; chưa nghiệm thu trực quan desktop/mobile hoặc
  buyer approval/capture mới trên PayPal. Không gửi email thật, không bật mock
  legacy ở development, không publish/deploy. API/Vite vẫn chạy cho user xem.

### Hoàn thiện Rich Text Editor cho màn đăng bài — 2026-11-30

- Kiểm tra xác nhận Posts đã dùng CampaignRichEditor/Tiptap từ trước; lượt này
  hoàn thiện trực tiếp /admin/posts/new và /admin/posts/:id/edit, không cài thêm
  editor hoặc thay schema. Giữ Article/CampaignUpdate/VolunteerOpening, payload
  bodyHtml, RowVersion, upload ArticleImages và renderer HTML allowlist hiện có.
- Toolbar chuyển sang icon có aria-label/title/phím tắt, nhãn VI tại Posts và
  mặc định EN cho campaign để giữ tương thích. Có đoạn/H2/H3, đậm/nghiêng, list,
  quote/link/image, xóa định dạng, undo/redo, placeholder và đếm từ/ký tự. Theo
  dõi link/redo trong editor state, dùng ID riêng cho mỗi select kiểu đoạn.
- Form đăng bài chia vùng viết và sidebar xuất bản, nhãn Admin VI. Xem trước
  mở native dialog theo nội dung chưa lưu, có khung máy tính/điện thoại và cuộn
  bài dài; không gửi request lưu/publish. Ảnh có tiến độ, alt/caption, giữ ảnh cũ
  khi thay thất bại; vẫn hỗ trợ paste Word/Docs, clipboard/drop qua luồng cũ.
- Khóa trường, editor, link/image controls khi lưu; ref guard chặn submit trùng
  và gửi khi ảnh chưa tải xong. Giữ draft khi lỗi/409, update RowVersion sau lưu,
  mang thông báo lưu qua chuyển route sau tạo lần đầu. Giữ dirty guard hiện có.
- Client/API chặn Publish body chỉ có HTML trống. Backend kiểm sau sanitizer:
  title/summary không trống, body có text hiển thị hoặc ảnh managed inline đúng
  quyền. Cover riêng không thỏa body. Draft body trống vẫn lưu được. Không đổi
  publication/ownership hoặc tự tạo bài/upload/publish vào development DB.
- PASS: frontend build, ESLint entrypoint preserve-symlinks; toàn bộ frontend
  22 files / 249 tests. Thêm 9 PostEditor integration cases bằng Tiptap thật,
  mock HTTP/upload; 7 ArticleEditor regression cases EN vẫn đạt. Kiểm formatted
  HTML/publish/remount/version, preview no-save, empty/draft, 409, upload/error,
  selected-image/link controls và fieldset lock.
- PASS: dotnet build GiveAid.slnx --no-restore, 0 warnings/errors. Bộ API đầy đủ
  173/173, 0 failed/skip, 44,438 giây trên GiveAidDB_Tests_20261117_Completion.
  Thêm 3 SQL facts cho markup rỗng/script/ký tự định dạng, bản public/version
  giữ nguyên khi từ chối edit, trim title/summary, body có định dạng/ảnh đúng quyền.
  Chạy backend sau frontend build vì PublicDocumentTests đọc dist.
- API đã nạp bản mới ở 5080 với email/seed tắt; Vite ở 5173. HTTP 200: health,
  Posts public đọc SQL và route /admin/posts/new. Chưa nghiệm thu giao diện trực
  quan trên desktop/mobile: CUA thấy cửa sổ Admin nhưng cửa sổ đang minimized và
  getApp không lấy được state. Không dùng browser driver khác để vượt giới hạn,
  không tuyên bố screenshot/viewport thật hoặc thao tác publish trình duyệt.
- Bundle chính 971,29 kB minified còn warning >500 kB như baseline; không đổi
  dependency/build chunk trong phạm vi này. File chính: completion/Posts.tsx,
  post-editor.css, website/CampaignRichEditor.tsx, campaign-rich-editor.css,
  articleSchema.ts, Services/EditorialService.cs và hai tệp test mới.
  Backup frontend/docs trước sửa: artifacts/rich-post-editor-20261130/source-before.zip;
  log API và launcher PID cùng thư mục. Decision 67 và tài liệu editor đã cập nhật.

### Khởi chạy dự án cục bộ — 2026-11-30

- Khởi động API theo profile http tại localhost:5080 và Vite tại localhost:5173,
  chạy nền với cấu hình/dependency hiện có. Không sửa mã ứng dụng hoặc chạy migration.
- Phiên API đặt Email:Enabled=false, InterviewEmail:BackgroundEnabled=false và
  Database:SeedReferenceData=false; không tự gửi email hoặc seed dữ liệu.
- Đã kiểm HTTP 200: API health, danh sách programme đọc SQL, frontend root và
  /api/settings qua Vite proxy. Log/PID: artifacts/run-20261130-132117/.

### Tối ưu giao diện quản trị web — 2026-11-29

- Gom menu quản trị theo nhóm công việc và thêm Find a page. Trên màn hẹp, menu
  mở trong ngăn bên có tìm kiếm. Phím Escape đóng ngăn và trả focus về nút mở.
  Thanh điều hướng vẫn dùng được khi nội dung của một trang admin đang tải.
- Tổng quan đưa các lượt đăng ký, yêu cầu hỗ trợ và giao dịch cần xem lên đầu.
  Có lối tạo chiến dịch và bài tuyển. Liên kết số liệu mở danh sách tương ứng
  với bộ lọc hỗ trợ bởi API. Biểu đồ có bảng tổng tiền từng ngày.
- Danh sách chiến dịch lưu từ khóa, trạng thái, sắp xếp và trang trên URL.
  Thao tác chính nằm trên dòng. More mở cập nhật, quyên góp, đăng ký và ẩn.
  Chi tiết chiến dịch, trình sửa và hồ sơ ứng viên có lối quay lại bộ lọc trước đó.
  Báo cáo quyên góp thu gọn bộ lọc phụ, ghi rõ phạm vi tổng USD hoặc VND và giữ
  loại tiền khi xóa bộ lọc.
- `npm --prefix frontend run build` và `npm --prefix frontend run lint` đạt.
  `npm --prefix frontend test -- --reporter=dot --maxWorkers=2` đạt 240/240
  trên 21 tệp. Vite báo gói JS chính 961,02 kB sau minify.
- Chrome headless kiểm với tài khoản demo và API local ở chiều rộng 1.440 px
  và 390 px. Đã kiểm menu, quay lại danh sách đã lọc, báo cáo VND và màn hồ sơ
  ở luồng đọc. Kiểm thử đơn vị dùng dữ liệu mẫu cho ca xem chi tiết hồ sơ.
  [Ảnh giao diện](../artifacts/admin-web-ux-overview.png).

### Tối ưu giao diện GIVE-AID Mobile — 2026-11-29

- Ưu tiên chiến dịch nổi bật trên Home. Give có lối tìm chiến dịch và tra cứu quyên góp
  ngay đầu trang. Tìm kiếm hiển thị số kết quả, có lối xóa từ khóa và đặt lại bộ lọc.
  Các bộ lọc News tự xuống dòng để mục Volunteer openings dễ thấy trên màn hẹp.
- Trang chi tiết ghim Donate khi API xác nhận có thể thanh toán. Người dùng có thể
  mở cập nhật và báo cáo sử dụng quỹ ngay bên dưới tiến độ gây quỹ. Form đánh dấu
  số tiền chọn, cập nhật tổng USD và cuộn tới trường cần sửa khi kiểm tra dữ liệu.
  Màn thanh toán đưa Check payment lên làm nút chính khi có đơn PayPal đang chờ.
- Flutter analyze đạt và 7/7 widget test đạt. Bộ test kiểm tra trạng thái chờ và
  xác nhận thanh toán bằng API mô phỏng, gồm kiểm tra trên khung 320×640 với chữ lớn.
  Build APK debug bằng `--dart-define=GIVEAID_API_URL=http://localhost:5081` và cài
  thành công trên Pixel 8. Bản iOS còn chờ kiểm thử trên thiết bị.
- Kiểm tra trực tiếp với API development trên Pixel 8. Có 15/15 chiến dịch mở được
  Donate, 5 chiến dịch trong bộ lọc Completed. Đã kiểm tìm kiếm, tra cứu quyên góp,
  nút Donate khi cuộn và tổng USD trên form. Lượt kiểm thiết bị dừng ở bước nhập liệu.
  [Ảnh bốn màn hình](../artifacts/mobile/ux-overview.png) ·
  [APK debug](../mobile/build/app/outputs/flutter-apk/app-debug.apk)

### Mở Donate Sandbox cho toàn bộ chiến dịch công khai — 2026-11-29

- API Development trên cổng 5080 và 5081 trả `canPay=true` cho 15/15
  chiến dịch. Chiến dịch 16 dùng checkout đã cấu hình. Mười bốn chiến dịch
  còn lại có checkout thử bằng USD qua bên nhận Sandbox `Organization`.
  Web và mobile hiển thị tên bên nhận và nhãn giao dịch thử.
- Migration `20261129133859_CampaignSandboxTests` đã áp dụng ở development
  và DB kiểm thử riêng. Development có bản sao lưu `COPY_ONLY` với checksum
  đã qua `RESTORE VERIFYONLY`. Sau khi bật luồng thử, đối chiếu API xác nhận
  thời hạn, tiền tệ, bên nhận của chiến dịch và tổng công khai khớp trước đó.
- API tạo được order thật trên PayPal Sandbox cho chiến dịch đã kết thúc
  và nhận URL phê duyệt từ PayPal. Bản ghi kiểm tra đã hủy trong GIVE-AID
  khi đang ở trạng thái chờ phê duyệt. Trên Pixel 8, APK mới mở đúng form
  Donate từ chiến dịch Completed. Trang chiến dịch đã kết thúc và trang 2
  của danh sách Donate trên web trả HTTP 200.
- `dotnet test` trên SQL Server đạt 170/170. Web build, lint và 237/237 test
  đạt. Flutter analyze, 6/6 test và build APK debug đạt.
  [Cấu hình chạy lại](PAYPAL_SANDBOX_SETUP.md#thử-donate-trên-mọi-chiến-dịch-công-khai).

### Hoàn thiện bố cục Flutter theo ảnh tham khảo — 2026-11-29

- Tổ chức app thành Home, Give, News và Explore. Mở tài khoản ở thanh trên.
  Trang chủ có ảnh bìa GIVE-AID, đối tác, chiến dịch nổi bật, hoạt động
  còn ở tương lai, lĩnh vực và số liệu từ API.
- Give dùng tìm kiếm, bộ lọc và sắp xếp của backend. Chi tiết chiến dịch
  có tiến độ, quyên góp công khai, bài cập nhật và báo cáo quỹ. News đọc
  các bài đã xuất bản và dẫn bài tuyển đến màn ứng tuyển theo ID đợt tuyển.
- Explore mở tuyển tình nguyện, hoạt động, NGO, đối tác, lĩnh vực và ảnh
  công khai. Màn tuyển dùng mô tả của đợt tuyển khi API bài viết trả 204.
  Ngôn ngữ public/member là tiếng Anh theo quy ước dự án.
- `flutter analyze --no-pub` đạt và `flutter test --no-pub` đạt 5/5.
  Build APK debug với `GIVEAID_API_URL=http://localhost:5081` đạt. API
  development trả 0 bài đã xuất bản và 0 đợt tuyển. Ca có dữ liệu được
  kiểm tra bằng fixture trong bộ test Flutter.
- Cài APK trên Pixel 8 và kiểm tra bốn tab với API development. Lưu
  [ảnh tổng quan](../artifacts/mobile/redesign-overview.png).

### Ứng dụng Flutter cho khách và thành viên — 2026-11-29

- Tạo `mobile/` với bốn tab Home, Campaigns, Get involved và Account. Khách
  xem bài tuyển công khai, chiến dịch và báo cáo quỹ. Thành viên nộp CV PDF,
  theo dõi lịch phỏng vấn, đăng ký hoạt động và gửi câu hỏi hỗ trợ.
- Checkout USD dùng API hiện có với endpoint tạo order cho ví PayPal mobile.
  Trình duyệt mở liên kết phê duyệt Sandbox. Người dùng quay lại app để
  kiểm tra kết quả đã đối soát. CV và khoản quyên góp cá nhân dùng quyền
  truy cập hiện có. Admin quản lý trên web.
- `flutter analyze` đạt và hai kiểm thử Flutter đạt. Bộ kiểm thử .NET đạt
  168/168 trên SQL Server test riêng, gồm tạo lại order cùng giao dịch và
  chỉ capture sau khi cổng thanh toán xác nhận đã phê duyệt.
- Chạy Android trên Pixel 8 với API development ở cổng 5081 qua adb reverse.
  Đã kiểm tra trang chủ, chi tiết chiến dịch có dữ liệu SQL Server và mục bài
  tuyển ở trạng thái trống. Ca có bài tuyển công khai và quay lại ứng tuyển
  sau đăng nhập được kiểm thử bằng dữ liệu mô phỏng.
- `flutter build apk --debug --dart-define=GIVEAID_API_URL=http://localhost:5081`
  tạo APK ở `mobile/build/app/outputs/flutter-apk/app-debug.apk`. Ảnh kiểm
  tra Android lưu ở `artifacts/mobile/`.
- Đợt này chưa build iOS trên macOS hoặc hoàn tất giao dịch PayPal Sandbox
  qua trình duyệt Android. Cách cấu hình và chạy tại [mobile/README](../mobile/README.md).

### Khởi chạy cục bộ — 2026-11-29

- Chạy `dotnet run --project backend/GiveAid.Api --launch-profile http` và
  `npm run dev` trong `frontend`. API tại `http://localhost:5080` và web tại
  `http://localhost:5173` tiếp tục chạy nền.
- Kiểm HTTP trả 200 cho trang chủ, entry frontend, `/api/programmes` và
  `/api/settings`. API health báo `ok`, danh sách đọc được 15 chương trình
  từ SQL Server và CORS cho phép origin của Vite.
- Dùng cấu hình DB development hiện có, tắt seed và email trong tiến trình API.
  Không chạy migration. Lần này kiểm ở mức HTTP.

### Chạy lại bản hiện tại trên máy local — 2026-11-27

- Khởi động API bằng `dotnet run --project backend/GiveAid.Api --launch-profile http`
  tại `http://localhost:5080` và Vite bằng `npm run dev` trong `frontend` tại
  `http://localhost:5173`. Giữ hai tiến trình chạy.
- Health báo `ok`. Trang chủ, chiến dịch Sandbox, `/giveaid/use-of-funds`,
  `/volunteers` và `/admin/funds` trả HTTP 200. API chương trình đọc được 15
  mục từ SQL Server. API sổ Give-AID và sổ chiến dịch 16 trả USD. API quản
  trị sổ quỹ và khu vực chiến dịch trả 401 khi gọi không đăng nhập.
- DB development và DB kiểm thử đã có hai migration `CompleteProjectWorkflows`
  và `ProjectSponsorContact`. Development có 30 bảng nghiệp vụ. Lần chạy này
  không áp dụng migration hoặc ghi dữ liệu nghiệp vụ vào development.
- `dotnet build GiveAid.slnx --no-restore` đạt với 0 cảnh báo và 0 lỗi.
  `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj
  --no-build --no-restore --no-progress` đạt 167/167, không skip, trên
  `GiveAidDB_Tests_20261117_Completion`. Frontend build và lint đạt.
  `npm --prefix frontend test -- --reporter=dot --maxWorkers=2` đạt 236/236.
  Vite báo chunk chính khoảng 956 kB sau khi minify.
- Kiểm tra live lần này ở mức HTTP. Chưa thao tác trực tiếp trên trình duyệt
  hay thực hiện giao dịch PayPal mới.

### Timeline chi tiền và tiến độ công khai — 2026-11-27

- Tab Use of Funds của chiến dịch và `/giveaid/use-of-funds` hiển thị tiền
  quyên góp đã ghi nhận, khoản chi đã công bố, phí đã biết và số dư theo sổ.
  Timeline có bộ lọc Khoản chi và Cập nhật tiến độ. Mỗi mốc hiển thị ngày
  theo giờ Việt Nam, nội dung và đơn vị báo cáo. Khoản chi có số tiền và
  đường tải chứng từ khi bản công khai đã được duyệt.
- Chiến dịch và màn xác nhận quyên góp có đường dẫn mở thẳng báo cáo đúng
  sổ. Trang báo cáo có HTML đọc được trước khi ứng dụng React tải xong.
  Báo cáo hiển thị cờ giao dịch thử nghiệm và thông báo khi còn thiếu phí.
- Admin `/admin/funds` nhập mục đích và kết quả của khoản chi hoặc đăng
  mốc tiến độ với số tiền tự đặt bằng 0. Luồng đối chiếu, xuất bản và
  kiểm soát chứng từ vẫn dùng cùng dịch vụ lưu trữ.
- Build .NET, build frontend và lint đạt. 165 kiểm thử API trên SQL Server
  kiểm chứng tổng chi/phí, quyền truy cập chứng từ và liên kết công khai.
  `npm --prefix frontend test -- --reporter=dot --maxWorkers=2` đạt 236/236.
  Kiểm HTTP local trả 200 cho hai sổ. Chiến dịch mẫu Cặp sách đến trường
  có hai cập nhật tiến độ đã xuất bản. Development chưa có khoản chi đã
  xuất bản. Công cụ điều khiển trình duyệt báo host không khả dụng.

### Donate cạnh Share và tiến độ chiến dịch bằng USD — 2026-11-27

- Trang chi tiết đặt Donate cạnh Share. Checkout USD mở khi API xác nhận
  chiến dịch sẵn sàng. Những chiến dịch chưa nhận được PayPal vẫn có nút
  Donate ở trạng thái tắt và thông báo trạng thái.
- Thẻ chiến dịch, tiến độ, mục tiêu và HTML công khai dùng USD. Số liệu cũ
  dùng dấu ≈ và tỷ giá tham chiếu cố định **25.959 VND/USD** ngày 30/09/2026.
  Số tiền gốc và lịch sử giao dịch vẫn theo đồng tiền đã ghi nhận. Sắp xếp
  theo số tiền gây quỹ dùng cùng tỷ giá để so sánh hai đồng tiền.
  [Nguồn tỷ giá Bộ Ngân khố Hoa Kỳ](https://fiscaldata.treasury.gov/datasets/treasury-reporting-rates-exchange/treasury-reporting-rates-of-exchange)
- Build .NET và frontend, lint, 165 kiểm thử API trên SQL Server và 235 kiểm
  thử frontend đạt. API local đã khởi động lại. Kiểm HTTP xác nhận trang chủ
  có số USD ước tính và chiến dịch Sandbox USD có đường dẫn checkout.
  Computer Use dừng khi không xác định được URL của Chrome trên Windows.

### PayPal cho Give-AID và tổ chức phụ trách chiến dịch — 2026-11-27

- Checkout USD hỗ trợ ví PayPal cho REST App Sandbox đã cấu hình. Card Fields
  chỉ tải khi cấu hình bật và PayPal xác nhận đủ điều kiện. Mỗi khoản dùng
  Merchant ID đã lưu khi tạo quyên góp.
- Admin xem trạng thái Support Give-AID, kiểm tra xác thực REST App và gắn tài
  khoản đã duyệt cho chiến dịch USD của đúng NGO. Khóa đổi bên nhận sau khi
  đã có quyên góp. Khi đối soát, backend đọc order trước, đợi PayPal báo đã
  phê duyệt rồi mới capture. Chỉ ghi Paid sau khi kiểm tra capture và dữ liệu
  order. Nếu đã capture nhưng mất phản hồi, lần kiểm tra sau khôi phục kết quả.
- `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-restore --no-progress`
  đạt 165/165 trên SQL Server `GiveAidDB_Tests_20261117_Completion`, không skip.
  `npm --prefix frontend test -- --reporter=dot --maxWorkers=3` đạt 234/234.
  `npm --prefix frontend run build` và `npm --prefix frontend run lint` đạt.
- PayPal Sandbox xác thực được `Organization`. Đã tạo rồi đọc lại order thử
  `CREATED`, khớp merchant, USD và mã tham chiếu. HTTP local báo chiến dịch 16
  sẵn sàng, hiển thị một lượt đã thanh toán. Support Give-AID chờ tài khoản
  riêng và trang mục đích đã xuất bản. Lần này chưa kiểm thử thanh toán ví từ
  trình duyệt qua capture. Xem [hướng dẫn cấu hình](PAYPAL_SANDBOX_SETUP.md).

### Luồng Donate theo từng chiến dịch — 2026-11-18

- Thẻ ở Home, danh sách chương trình và trang Donate dẫn vào chi tiết chiến
  dịch. Thanh tiến độ chỉ hiển thị số liệu. Nút ủng hộ chiến dịch nằm ở trang
  chi tiết và chỉ hiện khi API checkout báo sẵn sàng. HTML phía máy chủ dùng
  cùng điều kiện.
- Form Donate có tóm tắt bên nhận và số tiền USD, mức chọn nhanh và bố cục
  riêng cho màn nhỏ. Bước thanh toán giữ PayPal Card Fields và màn đối soát
  giao dịch. Đóng biểu mẫu quay lại chiến dịch đang xem.
- Mục Bên nhận trong form sửa chiến dịch có lối thêm tài khoản với NGO điền
  sẵn. Admin lưu và duyệt hồ sơ trong Bên nhận quyên góp, sau đó chọn tài khoản
  đã cấu hình của đúng NGO. Tham khảo [cấu hình Sandbox](PAYPAL_SANDBOX_SETUP.md).
- Frontend 233/233, build và lint đạt. Đã mở thẻ chiến dịch thử trên trình
  duyệt, xác nhận không có đường dẫn Donate trên thẻ, mở form ở chi tiết,
  chọn 25 USD, xem bên nhận, kiểm tra chiều rộng 390 px và đóng về chiến dịch.
  Ảnh lưu trong `artifacts/donate-desktop.jpg` và `artifacts/donate-mobile.jpg`.
- Backend build đạt và 164/164 kiểm thử qua SQL Server test. Sau khi khởi động
  lại API local, kiểm HTML xác nhận danh sách không có link checkout theo
  chiến dịch, chiến dịch Sandbox có link, chiến dịch VND cũ không có link.
  Checkout chiến dịch thử vẫn trỏ tới Organization USD, tổng đã nhận 1 USD.

### Nối PayPal tổ chức và thu thử Sandbox thật — 2026-11-18

- Tạo GiveAid-Organization-Sandbox cho Business Sandbox US sau xác nhận tạo API
  keys/Developer Agreement. Lưu `Organization` trong user-secrets bằng stdin;
  không đưa secret vào source/database/Vite/log, xóa staging sau khi lưu.
- API Admin local tạo NGO thử 7, bên nhận 1, campaign USD 16 (mục tiêu 100 USD).
  Khóa cũ, ID/currency/donation lịch sử giữ nguyên. Script chạy lại giữ cùng ID.
- CUA nghiệm thu thực với PayPal-hosted Card Fields + thẻ thử: donation 50 **Paid**,
  1 USD, Order `8NM38658ST238464D`, Capture `7Y36162997265502B`. Reload thật và
  đối soát lại vẫn 1 USD / 100 USD = 1%, chỉ 1 successful donation.
- Sửa thiếu guest capability cho GET cấu hình PayPal, giới hạn header đúng donation;
  tăng timeout riêng order/capture 45s, hiển thị xác nhận server khi mất response
  nhưng trạng thái đã Paid. Frontend **231/231, 21 files**, build/lint đạt; có test
  header isolation, capture chậm và mất response. Hai script parse/chạy thật đạt.
- Default Application VN không hiển thị Card Fields; chưa nối merchant Give-AID
  riêng, không tuyên bố đã thử hai bên nhận. Chi tiết setup, bằng chứng và phần
  còn lại: [PAYPAL_SANDBOX_SETUP](PAYPAL_SANDBOX_SETUP.md). Toàn bộ là Sandbox,
  không có tiền thật; không gửi email xác nhận thành công trong bài kiểm này.

### Editor trực quan chiến dịch — 2026-11-17

- Hoàn tất form Thêm/Sửa với Tiptap 3.34.0, summary/cover/sidebar/cài đặt,
  ảnh nội dung có progress/alt/caption, draft/preview/publish và giữ bài khi lỗi.
- HTML5 allowlist backend AngleSharp 1.10.4; ArticleImages reuse validator/storage,
  ownership trong transaction, public media chỉ khi bài visible còn tham chiếu;
  preview dùng cùng CampaignArticle với public. Nội dung plain text cũ giữ nguyên.
- Migration CampaignArticleEditor đã áp dụng test + development sau COPY_ONLY /
  CHECKSUM backup và VERIFYONLY. 23 bảng/272 cột/34 FK/76 CHECK/38 NC index;
  15 Description cũ có hash trước/sau bằng nhau, không publish dữ liệu development.
- dotnet build --no-restore: 0 warning/error; dotnet test (SQL Server riêng):
  164/164, 0 skip. npm frontend build/lint đạt; Vitest 224/224 (21 files).
  Lệnh/kết quả, màn hình, cách chạy và chính sách HTML/ảnh xem
  [ARTICLE_EDITOR_20261117.md](ARTICLE_EDITOR_20261117.md).
- Chưa thể nghiệm thu desktop/mobile bằng trình duyệt: Computer Use đã dừng vì
  không xác định được URL Chrome đủ tin cậy. Không tuyên bố jsdom/khung 375 px là
  screenshot/viewport thật. Checklist nghiệm thu còn lại ghi trong tài liệu trên.

### Chọn ảnh bìa và làm lại form tạo/sửa chương trình — 2026-11-16

- Thay ô Địa chỉ ảnh bìa bằng chọn file PNG/JPEG, preview, Đổi ảnh/Bỏ ảnh.
  File tối đa 5 MB và 4096 × 4096; preview local không upload trước khi lưu.
  Xem ảnh managed nháp bằng fetch Bearer rồi blob, không truyền token vào URL
  hoặc gửi auth sang host ảnh ngoài; abort/revoke khi đổi ảnh hoặc rời form.
- Thêm hai endpoint Admin multipart POST /api/admin/programmes/with-cover,
  PUT /api/admin/programmes/{id}/with-cover. Trường form phẳng như JSON cũ,
  thêm coverFile. ProgrammeCoverService tái sử dụng ProgrammeService/Gallery,
  lưu programme + metadata trong cùng SQL transaction, bù xóa file sau rollback
  xác nhận. Nếu commit có kết quả không xác định và rollback không xác nhận,
  giữ bytes để tránh mất ảnh đã commit. SQL/filesystem vẫn không atomic khi
  process crash; orphan không có metadata không được serve qua /api/media.
- Managed cover phải thuộc chính programme. JSON không chọn ảnh mới giữ URL
  cũ hoặc null khi bỏ ảnh. Gallery DELETE trả 409 khi ảnh đang là cover, yêu
  cầu đổi/gỡ cover trước; thay ảnh không tự xóa GalleryImage cũ. Giữ publication
  guard, RowVersion và mọi quy tắc programme/donation. Không thêm schema.
- User hỏi hai ô tìm tổ chức/lĩnh vực và yêu cầu edit trực quan, đầy đủ, bớt thừa.
  Tách ProgrammeEditorForm: nhóm nội dung/lịch/quyên góp bên trái, ảnh/trạng thái/
  lưu bên phải; sidebar sticky desktop, xếp dọc màn nhỏ. Gộp search vào combobox
  chọn NGO/Cause, vẫn tìm kiếm/phân trang server, giữ lựa chọn ngoài trang/ẩn,
  ArrowUp/Down/Enter/Escape và tự cuộn lựa chọn. Không hiện hai ô tìm riêng.
- Tạo mới tự gợi ý slug từ tiêu đề, dừng khi sửa tay; edit giữ slug cũ. Tắt nhận
  tiền thu gọn cấu hình nhưng không xóa dữ liệu; Cancelled tắt và khóa cờ nhận
  tiền. Kiểm thời gian, hiển thị lỗi/focus rõ ràng, giữ form/file khi API lỗi,
  khóa trường khi đang lưu, giữ cảnh báo rời form chưa lưu.
- Frontend: npm run build PASS, ESLint entrypoint preserve-symlinks PASS.
  npm test: 19 files, 220/220 PASS; sau đổi cuộn keyboard, chạy lại file liên
  quan 18/18 PASS. Thêm 12 cover cases + 6 editor cases, giữ test JSON/exact
  decimal/UTC/concurrency và quyền cũ. Không viết test chỉ cho CSS.
- Backend: dotnet build GiveAid.slnx --no-restore PASS, 0 warnings/errors.
  Bộ đầy đủ cuối cùng: 137/137 PASS, 0 failed/skip, 41,034 giây, gồm 6 case
  cover mới (cả commit acknowledgement) trên GiveAidDB_Tests_20261102_dc397007.
  Không dùng development DB, InMemory hoặc SQLite để chứng minh transaction.
- API đã khởi động lại tại 5080, Vite tại 5173; HTTP đọc API/statistics và source
  form mới 200. CUA đã thấy preview ảnh cũ với nút Đổi/Bỏ ảnh trước đổi layout;
  lần kiểm sau Chrome đang ở Home và đã đăng xuất, chưa nghiệm thu trực quan
  bố cục mới/luồng chọn file bằng trình duyệt. UI/API tests trên mô phỏng và
  SQL Server test DB đạt như trên; không đăng bài hoặc upload vào DB development.
- File chính: website/ProgrammeEditorForm.tsx, ProgrammeParentPicker.tsx,
  CoverImagePicker.tsx và CSS tương ứng; backend ProgrammeCoverService,
  WebsiteControllers, ProgrammeService/GalleryService, DTOs; ProgrammeCoverTests.
  Bản trước sửa frontend/docs: artifacts/cover-picker-20261116/source-before.zip.
  Tài liệu API/Decision 63–64 đã cập nhật.

### Chặn mời chiến dịch cũ hoặc không nhận quyên góp — 2026-11-16

- Invite trước đây dùng ProgrammePicker chung lấy mọi chiến dịch public, preset
  không có eligibility gate. Cờ acceptsDonations của API chỉ phản ánh cấu hình,
  chưa kiểm thời điểm mở/đóng gây quỹ. Đã thay riêng bộ chọn của Member Invite.
- Dùng Programme đầy đủ: trạng thái Upcoming/Ongoing, endsAtUtc còn tương lai,
  acceptsDonations=true và fundraisingOpen. Hai query theo trạng thái + cờ nhận
  tiền, lọc thời gian trước khi hiện lựa chọn. Load more giữ các trang đã tải,
  loại trùng, reset khi search; không dùng tổng ứng viên thô làm số mục hợp lệ.
- Preset không đủ điều kiện hiện thông báo và Choose Another Campaign. Khi chọn,
  đọc lại detail thay vì tin snapshot list; refresh khi focus/visibility và timer
  tại hạn gây quỹ/kết thúc hoạt động. Ẩn panel Gmail/copy nếu đã đóng hoặc lỗi đọc.
  Không đổi fundraisingOpen toàn hệ thống, API/schema/payment hoặc dữ liệu SQL.
- File chính: community/InvitationPages.tsx, Community.test.tsx, styles.css.
  Bản trước sửa: artifacts/invite-eligibility-20261116/source-before.zip.
- npm run build pass; ESLint entrypoint với preserve-symlinks pass; npm test:
  18/18 files, 202/202 tests pass. Thêm 11 case cho list eligibility, 7 loại preset
  không hợp lệ, trang sau/search, list cũ khác detail, và hết hạn khi panel đang mở.
  Giữ test Gmail URL/không gửi tự động và legacy Admin retry hiện có.
- HTTP read-only: API trả 8 ứng viên theo status/flag, 7 hợp lệ theo ngày tại lúc
  kiểm; không có các hoạt động tham khảo cũ trong danh sách hợp lệ. Vite phục vụ
  source mới HTTP 200. Không gửi email hoặc tạo hàng đợi/lời mời/donation khi kiểm.
  Chưa nghiệm thu thao tác trình duyệt trực quan mới trong lượt này.

### Sửa ảnh lỗi ở cuối thanh tiến độ — 2026-11-16

- Người dùng báo ảnh vỡ tại Campaign Progress After Payment trên /donations/48.
  CUA xác nhận trước sửa đúng trang có biểu tượng ảnh lỗi. HTTP độc lập: GIF/PNG
  trả 200 đúng Content-Type/độ dài; kiểm tra giải mã ảnh gốc không thấy lỗi tệp.
  Chưa xác định nguyên nhân request/decode thất bại trong phiên trình duyệt đó.
- CampaignProgress bổ sung fallback ảnh động sang PNG, bỏ picture/source khi
  chuyển dự phòng để tránh trình duyệt chọn lại nguồn lỗi. Nếu PNG cũng lỗi,
  dùng HeartHandshake inline có sẵn, giữ liên kết Donate và kích thước badge.
  Bỏ lazy loading cho biểu tượng nhỏ. Không tạo/sửa bitmap hoặc dữ liệu quyên góp.
- Build thành công; lint sạch qua Node với preserve-symlinks. 28/28 tests trên
  CampaignProgress, CampaignIntegration và GuestDonations pass. Ba case mới kiểm
  lỗi GIF rồi PNG ở hai layout và chương trình đã ngừng nhận quyên góp. Kiểm tra
  giữ đúng target Donate, progress value và không tạo link cho chiến dịch đóng.
- Sandbox hiện tại chặn lstat thư mục cha khi chạy npm lint/test. Lint chạy được
  bằng entrypoint trực tiếp; test được auto-review cho phép chạy ngoài sandbox.
  Không thay cấu hình sandbox hoặc dependency để khắc phục.
- Chưa xác nhận trực quan sau sửa tại đúng trang: ảnh capture tiếp theo chuyển
  sang cửa sổ Cốc Cốc đang được sử dụng. Đã kết thúc CUA, không thao tác dữ liệu.
  Sửa chung CampaignProgress áp dụng cả trang chiến dịch, thẻ và sau thanh toán.

## Hiện hành 2026-11-11 — popup ảnh/bài viết, đăng nhiều ảnh và sắp xếp bộ ảnh

- /gallery dùng lưới ảnh 4:3 đồng đều, tên/chú thích gọn, lọc chương trình
  qua API công khai. Home dùng chung PublicGalleryGrid; ảnh chính ở trang
  chương trình cũng mở popup “Ảnh và câu chuyện”. Popup có ảnh lớn contain,
  chú thích đầy đủ, thumbnail, ảnh trước/sau và phím mũi tên; đóng X/Esc/
  backdrop, khóa cuộn nền và trả focus khi đóng. Desktop hai cột ảnh/bài viết,
  mobile xếp dọc, nội dung có thể cuộn.
- Bài viết lấy từ mô tả chương trình hoặc content của ProgrammeUpdate liên
  quan, không thêm loại bài viết/gallery table. Vì GalleryResponse hiện chỉ
  có owner ID và tên chương trình, galleryData tra public programmes theo
  tên rồi kiểm ID chính xác; ảnh update phải khớp update ID qua các trang
  updates công khai. Không chọn bài chỉ vì trùng tiêu đề hoặc gọi admin API
  để hiển thị nội dung website. Trang chương trình tái sử dụng dữ liệu đang
  xem; nội dung bài tải khi mở popup, hủy request khi chuyển ảnh/đóng. Thiếu
  bài/ảnh có thông báo thật; văn bản vẫn được React escape.
- /admin/gallery thêm Tải nhiều ảnh: chọn/kéo thả nhiều tệp, preview local,
  bỏ ảnh/đổi thứ tự hàng đợi, chú thích chung và tiến trình từng tệp. Gửi
  tuần tự từng POST multipart cũ, đúng một programmeId; owner bị khóa sau
  khi có ảnh thành công. Lỗi từng tệp hiển thị tại hàng đó; thử lại bỏ qua
  các tệp đã xác nhận thành công. Upload đơn vẫn hỗ trợ programme/update;
  mặc định tự xếp cuối bộ ảnh, có thể tắt để nhập displayOrder tùy chỉnh.
- Sắp xếp ảnh yêu cầu chọn chương trình, tải hết các trang thuộc phạm vi
  hiện tại (programme/update) qua GET cũ, hỗ trợ kéo-thả hoặc nút lên/xuống.
  Chỉ lưu khi bấm Lưu thứ tự, chuẩn hóa displayOrder 0..N-1 bằng PUT cũ và
  chỉ ghi ảnh cần đổi. Đọc lại trước lưu, từ chối ID/thứ tự đã thay đổi,
  dùng chú thích mới nhất để giảm nguy cơ ghi đè. Nếu lưu một phần rồi lỗi,
  báo rõ phần đã lưu; retry chỉ ghi các thứ tự chưa áp dụng. Public giữ
  thứ tự displayOrder rồi id giống backend.
- Không sửa backend/API contract/schema/config/request helper hoặc dữ liệu
  development. GalleryPhoto chỉ chuyển sang file riêng, giữ logic lấy blob
  có Authorization/abort/revoke cũ. Pagination API vẫn pageSize <=50. Source
  trước sửa ở artifacts/gallery-experience/source-before/.
- Kiểm chứng: `npm run build`, `npm run lint` PASS; `npm test` PASS 14 files /
  165 tests. 10 tests mới cho popup/bài theo ID/public-only/nội dung thiếu,
  public filter, thứ tự ổn định, auto append, batch đa trang/retry, sắp xếp
  bảo toàn chú thích/phát hiện stale và partial-save/retry. Tests cũ upload
  programme/update, quyền/blob, modal/error/draft/xóa vẫn pass. Bundle còn
  cảnh báo >500 kB như trước. Một fixture session đặt hạn 2099 gây timer
  overflow, đã sửa fixture thành now+30 phút; không sửa logic auth.
- HTTP /gallery, /admin/gallery, module PublicGallery/GalleryOrganize và
  public gallery API đều 200. API thật có 25 ảnh công khai; đọc 6 ảnh đầu,
  cả 6 tìm được bài/chương trình công khai đúng owner. Đây là smoke chỉ đọc,
  không tải/xóa/sắp xếp ảnh development để kiểm thử.
- CUA inventory mới vẫn báo browser access host unavailable; không tiếp tục
  điều khiển Chrome vì URL detection đã thất bại trước đó. Chưa xác nhận
  trực quan desktop/mobile. Review tại http://localhost:5173/gallery và
  /admin/gallery khi browser provider hoạt động lại.
- Giới hạn API hiện có: nhiều POST/PUT không nằm trong một transaction;
  kiểm tra stale chỉ trước khi lưu, không thay thế RowVersion/atomic batch.
  Không khẳng định retry upload có idempotency nếu mất phản hồi sau server
  đã lưu; hàng đợi chỉ bỏ qua những thành công mà client đã xác nhận.

## Hiện hành 2026-11-11 — thư viện ảnh Admin dùng toolbar và modal

- /admin/gallery thay form cố định bằng toolbar “Danh sách ảnh đã lưu”, tổng
  số ảnh theo bộ lọc hiện tại, combobox chương trình và nút + Tải ảnh lên.
  Giữ nguyên programme/mode/update/revision/error/action, preset từ URL và
  cách lọc theo chương trình/bản cập nhật. ProgrammePicker dùng ở trang khác
  không đổi; combobox riêng gọi đúng API programmes với pageSize=6/search,
  gộp các trang trong dropdown qua Xem thêm, có phím mũi tên/Enter/Escape.
- Modal tải ảnh dùng native dialog: đóng bằng X/Hủy/Esc/backdrop, khóa cuộn
  nền và chặn đóng khi đang gửi. File input vẫn là nguồn FormData gốc, hỗ trợ
  kéo-thả, preview local có revoke object URL, tên/dung lượng, đổi/xóa file.
  Chú thích tối đa 300 ký tự, thứ tự mặc định 0. Giữ mode chương trình/update
  dưới mục mở rộng và UpdatePicker cũ. Thành công vẫn form.reset/refresh,
  đồng thời đóng modal; lỗi giữ file và bản nháp để thử lại.
- Thẻ ảnh Admin dùng ảnh 4:3 object-cover, badge thứ tự, tiêu đề 2 dòng,
  chú thích duy nhất tối đa 3 dòng và hai nút Sửa/Xóa. Form sửa chuyển sang
  modal riêng, vẫn PUT caption/displayOrder cũ; modal nằm ngoài feed để bản
  nháp/thông báo lỗi không bị mất khi action.run làm mới danh sách. Delete
  giữ confirmDelete và bước xác nhận riêng như trước. Public gallery giữ
  phần hiển thị, API và xác thực ảnh cũ.
- GalleryUi.tsx và gallery-admin.css chỉ phục vụ giao diện mới. Pagination
  bổ sung type=button để phân trang UpdatePicker trong modal không submit
  form tải lên; page/onChange và truy vấn không đổi.
- Đối chiếu AST với snapshot: 4 lời gọi request (đối số/payload) trước/sau
  giống nhau; GalleryPhoto, AdminGalleryPage, PresetGallery và UpdatePicker
  giữ nguyên toàn bộ thân hàm. Không sửa backend, request helper, model,
  schema, config hoặc dữ liệu. Snapshot: artifacts/admin-gallery-modal/source-before/.
- Kiểm chứng: frontend build/lint PASS, 13 files / 155 tests PASS. Có 7
  regression tests mới: thẻ tĩnh/count, dropdown tìm kiếm/tải thêm/bàn phím,
  đóng/reset modal/focus, preview local/cleanup, multipart kéo-thả, busy/lỗi/
  retry upload và giữ bản nháp sửa khi API lỗi. Tests upload programme/update,
  quyền truy cập, authenticated blob và xác nhận xóa cũ vẫn pass sau cập nhật
  thao tác mở modal. Build còn cảnh báo bundle >500 kB như trước.
- HTTP /admin/gallery, GalleryPages/GalleryUi ở 5173 và health API 5080 đều
  200; đây chỉ là readiness, không phải kiểm chứng UI đã đăng nhập. Chưa
  xác nhận trực quan desktop/mobile vì browser host/URL detection đã bị chặn
  ở lượt trước; không chạy thao tác ghi/xóa dữ liệu development để thử UI.

## Điều chỉnh Home 2026-11-11 — banner giới thiệu trước chiến dịch

- Theo ảnh và yêu cầu tiếp theo, thứ tự đầu Home là HeroSection →
  FeaturedProgrammes → các phần khác. Banner trẻ em/giới thiệu ở đầu;
  chiến dịch nổi bật nằm ngay dưới banner, giữ thẻ gọn vừa triển khai.
- Đồng bộ cấp heading: banner h1, phần chiến dịch h2; giữ kích thước chữ.
- `npm run build` và `npm run lint` PASS; build chỉ có cảnh báo chunk
  >500 kB đã tồn tại. Không thêm test cho thay đổi thứ tự hiển thị; không
  chạy lại browser automation đang bị chặn nhận diện URL ở lượt trước.

## Hiện hành 2026-11-11 — chiến dịch nổi bật ở đầu Home và thẻ chiến dịch gọn

- Home đặt FeaturedProgrammes ngay dưới navbar, trước ảnh/nội dung giới thiệu;
  tiêu đề chính “Chiến dịch gây quỹ nổi bật”, liên kết xem tất cả. Lấy 3 chiến
  dịch acceptsDonations=true, sort=most-funded qua API hiện có; không thêm cờ
  featured hoặc sửa dữ liệu. Bỏ spotlight lớn lặp lại trong HeroSection; giữ
  ảnh giới thiệu, nội dung và CTA, chuyển heading giới thiệu thành h2.
- ProgrammeCard dùng chung cho Home, danh sách chiến dịch/Donate/Events và các
  nơi liên quan: ảnh bo góc tỷ lệ 6:5, thanh gây quỹ trong suốt phủ cuối ảnh,
  số tiền/% và nút biểu tượng ủng hộ; tên tối đa 2 dòng, tên NGO, trạng thái/
  thời hạn ngắn bên dưới. Không còn mô tả dài, ngày/địa điểm và hàng nút lớn
  trên thẻ; nội dung đầy đủ vẫn ở trang chi tiết. Desktop 3 cột từ 900px,
  tablet 2 cột, mobile 1 cột; chiều rộng Home/listing tối đa 1160px.
- CampaignProgress có chế độ compact riêng; trang chi tiết giữ thông tin
  đầy đủ. Số tiền/count từ API, progress giới hạn 0–100 nhưng % hiển thị thực;
  chỉ chiến dịch đang nhận quyên góp có link Donate, giữ AppLink mở popup và
  đích programme. Hỗ trợ bàn phím, reduced motion và ảnh chưa xuất bản.
- Kiểm chứng: `npm run build` PASS (cảnh báo chunk >500 kB như trước),
  `npm run lint` PASS, `npm test` PASS 13 files / 148 tests. HTTP Home,
  /programmes, module CampaignCard và truy vấn featured mới đều 200 ở
  frontend 5173 / backend 5080; giữ hai server chạy.
- Giới hạn: Browser access host unavailable; khi chọn cửa sổ Chrome Give-AID,
  Computer Use dừng vì không xác định chắc chắn URL trên Windows. Không tiếp
  tục UI automation, chưa xác nhận trực quan desktop/mobile hoặc chụp ảnh QA.
  Mở http://localhost:5173/ và /programmes để review trực quan khi công cụ
  trình duyệt hoạt động lại. Không sửa backend/schema/config/dữ liệu.
- Bản sao source trước sửa: artifacts/home-campaign-first/source-before/.

## Hiện hành 2026-11-10 — Hỗ trợ thành viên theo giao diện nhắn tin

- /admin/queries dùng hộp thư hai cột: danh sách hội thoại bên trái, nội dung
  bên phải; avatar chữ, tiêu đề, trích tin cuối, ngày hoạt động và trạng thái.
  Tìm theo tên thành viên/tiêu đề, lọc trạng thái, phân trang 12 hội thoại;
  hội thoại hoạt động gần nhất lên đầu. Trên mobile chuyển giữa danh sách và
  tin nhắn bằng nút quay lại, giữ bộ lọc trong URL.
- Tin thành viên/Admin tách trái/phải, ghi người gửi/ngày/giờ, văn bản thuần;
  tải 30 phản hồi mới nhất và tải thêm tin cũ theo nhu cầu, loại trùng và sắp
  theo thời gian. Vùng tin nhắn cuộn riêng; ô trả lời và trạng thái luôn ở cuối/
  đầu vùng hội thoại. Yêu cầu gốc có thể mở xem ngay cả khi chưa tải hết lịch sử.
- Giữ bản nháp riêng từng hội thoại khi chuyển trong hộp thư; Enter gửi,
  Shift+Enter xuống dòng, không gửi khi đang ghép dấu IME. Chặn gửi rỗng,
  giới hạn 4000 ký tự, giữ bản nháp khi lỗi/409 và lấy RowVersion mới để thử lại.
  Đóng hội thoại ẩn ô soạn, Admin có thể mở lại. Tự làm mới mỗi 15 giây khi
  tab hiển thị; không kéo người đang đọc tin cũ về cuối.
- API list bổ sung LastReplyPreview/AtUtc/IsAdmin bằng SQL projection, tìm tên
  dành cho Admin; member list giữ owner scope và thứ tự cũ. Không đổi bảng,
  migration, quyền truy cập hay dữ liệu development; không giả trạng thái
  online/đã đọc/phân công. User tiếp tục dùng trang hỏi đáp trong website.
- Kiểm chứng: frontend build/lint PASS; 13 files / 148 tests PASS (4 test mới
  cho chuyển hội thoại/bản nháp, 409/IME, lịch sử và bộ lọc). Backend build
  0 warnings/errors; 115 tests PASS, 0 skip trên SQL Server test DB riêng,
  có test tên thành viên/thứ tự hoạt động/trích tin mới nhất và owner scope.
- Runtime mới artifacts/support-inbox-build/GiveAid.Api.dll tại 5080,
  Development, email/seed tắt (exec session 13317); frontend 5173.
  Smoke chỉ đọc: 13 hội thoại Admin, tìm theo tên trả 5 kết quả, detail/replies
  đọc được và đủ trường preview, User gọi admin list nhận 403; route UI HTTP 200.
- Giới hạn: browser access host chưa khả dụng, chưa xác nhận trực quan bằng
  screenshot. Build có cảnh báo bundle >500 kB như trước; không có lỗi build.

## Hiện hành 2026-11-09 — User dùng tài khoản ngay trên website, Admin không có hồ sơ

- Theo điều chỉnh của người dùng, chỉ Admin dùng dashboard/sidebar riêng.
  /user tự chuyển tới /user/profile; MemberLayout giữ navbar/footer website,
  5 liên kết hồ sơ/quyên góp/tham gia/hỏi đáp/mời bạn. Không gọi API tổng quan
  member hoặc hiển thị KPI/dashboard cho User; xóa component MemberDashboardPage.
- Hồ sơ là một thẻ thông tin/form gọn: email/ngày tham gia, 4 trường cá nhân,
  2 cột desktop/1 cột mobile, nút lưu rõ ràng; giữ RowVersion và thông báo lưu/lỗi.
  Không có sidebar hay card tổng quan kiểu Admin.
- Header Admin chỉ hiển thị danh tính, website và đăng xuất. Navbar/footer công
  khai của Admin trỏ về quản trị thay vì hồ sơ; /user/profile của Admin redirect
  /admin. Admin vẫn dùng được luồng thanh toán donation cá nhân đã mở từ website.
- Đăng nhập mặc định theo role: Admin /admin, User /user/profile; giữ đích tác vụ
  được yêu cầu trước đăng nhập. Navbar có nút tài khoản nhanh mobile, bỏ Register
  ở header khi đã đăng nhập. Đường dẫn/phân quyền các hoạt động riêng giữ nguyên.
- Frontend build/lint PASS; 13 files / 144 tests PASS, gồm kiểm tra role redirect,
  không có profile link cho Admin, User giữ navbar/footer và không gọi dashboard.
  Chỉ sửa frontend, không đổi API/schema/dữ liệu và không chạy lại backend suite. Giới hạn visual
  QA vẫn là browser host chưa khả dụng; các module/CSS/route mới HTTP 200 ở 5173.

## Hiện hành 2026-11-09 — giao diện quản trị và thành viên mới

- Shell riêng cho /admin và /user: sidebar xanh theo nhóm chức năng, header tài
  khoản, liên kết hồ sơ/website/đăng xuất, footer gọn; menu thu gọn trên mobile.
  Trang công khai và popup Donate tiếp tục dùng layout/luồng đã có. Branding
  trong sidebar đồng bộ SiteSettings qua context, kể cả sau sửa thiết lập.
- Admin dashboard: tổng tiền Paid, lượt thành công, chương trình Ongoing, tài
  khoản; biểu đồ 7 ngày UTC+7; việc chờ duyệt/hỏi đáp/payment Processing/trang
  nháp; 5 khoản mới nhất; trạng thái chương trình; số NGO/partner active; tách
  tiền theo chương trình/quỹ chung. Không giả số tăng trưởng/chi tiêu.
- Member dashboard: số tiền Paid/lượt của chính tài khoản, đăng ký/hỏi đáp,
  quyên góp gần đây, hoạt động đang/sắp diễn ra, thông tin cá nhân. Hồ sơ có
  thẻ thông tin và form 2 cột, phản hồi lưu, giữ RowVersion. Admin users có
  avatar chữ, vai trò/trạng thái/ngày tham gia; mở rộng phone/nghề/đơn vị, tìm
  tên/email và phân trang trên API. Không thêm chức năng sửa quyền/khóa user.
- API mới read-only: GET /api/admin/dashboard (Admin), GET /api/dashboard/me
  (subject hiện tại). Aggregate SQL/projection giới hạn, decimal string/long
  string, Paid-only và guest count; Pending hết hạn giữ đúng quy tắc open attempt.
  Không tạo bảng/migration, không chỉnh dữ liệu development.
- Kiểm chứng: frontend build/lint PASS; 13 files / 141 tests PASS. Backend build
  0 warnings/errors; 114 tests PASS, 0 skip trên SQL Server test DB riêng. Test mới
  kiểm exact decimal, paid/general/guest, expiry, 7 ngày, 401/403 và owner scope;
  UI tests kiểm totals/retry/empty/member privacy/menu/logout/member details.
- Live API: admin có 15 tài khoản, Paid 1202950000.00 VND; khớp endpoint stats
  hiện có; 7 daily buckets/5 recent rows. Member demo Paid 925000.00 VND; gọi
  admin dashboard bị 403. Các request này chỉ đọc dữ liệu; không nhập demo mới.
- Runtime API đã khởi động bản mới từ artifacts/dashboard-build/GiveAid.Api.dll
  tại 5080 (exec session 66869), Development, email/seed tắt; frontend 5173. Route
  /admin, /user, CSS và health HTTP 200. Build frontend còn cảnh báo bundle >500kB.
- Chưa xác minh trực quan desktop/mobile vì browser access host unavailable.
  Đăng nhập rồi mở /admin hoặc /user để review; chi tiết phạm vi/số liệu ở
  docs/WORKSPACE_DASHBOARD.md. Không có ảnh UI mới hoặc tuyên bố browser QA pass.

## Hiện hành 2026-11-09 — bàn tay vẫy gọi và trái tim nảy trong lòng bàn tay

- Theo phản hồi icon chuyển động khó thấy, tạo animation v2 từ các lớp raster
  hiện có: bàn tay xoay quanh cổ tay qua cung 28 độ, trái tim đặt sát lòng bàn
  tay rồi nảy 18px trên canvas 160px và nén nhẹ khi hạ xuống. Hai nhịp/3 giây.
- CampaignProgress chuyển sang GIF/static PNG v2; giữ badge, đường dẫn Donate,
  reduced-motion và toàn bộ dữ liệu tiến độ. V1 và GIF gốc được giữ lại.
- Đã xem contact sheet và 6 khung ở kích thước hiển thị 40px. Kiểm giải mã GIF:
  60 frames, loop vô hạn, 3 giây, alpha trong suốt, thay đổi frame và không cắt
  hình ở mép canvas. Bản 80px 58973 bytes. Script/report v2 trong artifacts.
- Build/lint PASS; Vite phục vụ module dùng v2, GIF và PNG HTTP 200 đúng MIME.
  Không chạy lại test suite vì chỉ đổi animation assets/đường dẫn ảnh; cảnh báo
  bundle >500 kB cũ. Chưa kiểm tra trên trang live qua trình duyệt.

## Hiện hành 2026-11-09 — icon động trên thanh tiến độ quyên góp

- Gắn GIF bàn tay nâng trái tim xanh vào badge tròn 48px ở đầu phải thanh tiến
  độ trong CampaignProgress dùng chung: thẻ chiến dịch, Home, chi tiết và tóm
  tắt sau thanh toán. Giữ nguyên số liệu và native progress/accessibility label.
- Với chiến dịch còn nhận quyên góp, bấm badge mở popup đúng chương trình qua
  AppLink; các chiến dịch khác hiển thị icon trang trí. Picture dùng static PNG
  khi prefers-reduced-motion: reduce; ảnh trang trí alt rỗng, kích thước cố định.
- Build/lint PASS; 12 files / 136 tests PASS. Vite phục vụ module, GIF và PNG
  HTTP 200 với MIME đúng. Cảnh báo bundle >500 kB cũ; không thay backend/DB.
  Chưa kiểm tra trực quan do browser host không khả dụng trong phiên này.

## Hiện hành 2026-11-09 — icon bàn tay nâng trái tim màu xanh

- Theo GIF tham khảo do người dùng cung cấp, tạo minh họa mới bằng ImageGen,
  màu xanh #356859/sage của theme; thêm chuyển động bằng Node.js: trái tim
  nhịp hai lần, nâng nhẹ, bàn tay dịch nhẹ và tia sáng. Không sửa GIF gốc.
- Assets ở `frontend/public/images/icons/hand-heart-giveaid-v1*`: GIF 80/160px,
  animated WebP và static PNG. GIF 60 frames/3 giây/loop vô hạn, nền trong suốt;
  bản 80px 67426 bytes, bản 160px 148215 bytes. Chưa thay component website.
- Đã giải mã kiểm số frame/duration/loop/alpha và thay đổi frame, xem contact
  sheet 6 thời điểm trên nền kem/xanh và xem bản GIF nhỏ. Static URL trả HTTP
  200 image/gif. Không chạy build/test suite vì chỉ thêm assets, không sửa app.
- Prompt và hướng dùng PNG cho reduced motion nằm trong README cùng assets;
  script/source/validation/contact sheet ở `artifacts/giveaid-heart-icon/`.

## Hiện hành 2026-11-09 — thu gọn popup quyên góp trong một màn hình

- Theo yêu cầu tiếp theo, bỏ vùng cuộn trong popup và chiều cao tối thiểu theo
  viewport của panel tóm tắt. Giảm padding/gap, thu gọn minh họa và đoạn giới thiệu.
- Số tiền và các mức chọn nhanh cùng hàng; tên/email cùng hàng; lời nhắn một dòng.
  Chọn đích bằng select thay lưới thẻ, giữ tìm kiếm, phân trang và lựa chọn khi
  chuyển trang. Chuyển loại đích vẫn xóa lựa chọn cũ, tránh gửi nhầm mục đích.
- Mobile ưu tiên form, ẩn panel tóm tắt; màn hình thấp giảm khoảng cách và dùng
  bố cục ngang khi có đủ chiều rộng. Không thay API/payment hoặc dữ liệu.
- Build/lint PASS; 12 files / 136 tests PASS; cập nhật thao tác chọn đích trong
  test theo select mới. Vite phục vụ form compact HTTP 200. Cảnh báo bundle cũ.
  Chưa xác minh trực quan các kích thước viewport vì browser host không khả dụng.

## Hiện hành 2026-11-09 — quyên góp trong popup

- Các CTA Donate Now ở navbar/footer/Home, danh sách/chi tiết chiến dịch, lĩnh vực
  và lịch sử quyên góp mở dialog trên trang đang xem. AppLink giữ location nền;
  đóng quay lại trang và bộ lọc cũ, Back/Forward được hỗ trợ. Link trực tiếp
  `/donate/new` và `/user/donations/new` mở popup trên danh sách chiến dịch.
- Native dialog nằm trên navbar, làm mờ nền, chứa focus; background inert và ẩn
  khỏi accessibility tree; khóa scroll nền, đóng bằng X/Escape/nền ngoài popup.
  Không đóng bằng X/Escape khi yêu cầu tạo khoản đang gửi; khôi phục scroll/focus.
- Form hai cột màu kem/xanh GiveAid, responsive một cột trên mobile, chọn nhanh
  6 mức tiền, lời nhắn, thông tin người ủng hộ, ẩn danh và xem trước số tiền/đích.
  Giữ API, guest capability, idempotency và bước thanh toán thẻ mẫu hiện có.
  Panel bên phải là tóm tắt; không thêm QR/ngân hàng hoặc thu tiền thật.
- Build/lint PASS; 12 files / 136 tests PASS, gồm 3 test popup navigation/direct
  link/chọn tiền và 133 test hiện có. Vite phục vụ route/module mới HTTP 200;
  backend health HTTP 200. Cảnh báo bundle >500 kB cũ; không thay backend/DB.
- Chưa kiểm tra trực quan desktop/mobile: công cụ trình duyệt báo browser access
  host unavailable. Mở `http://localhost:5173`, bấm Donate Now để xem kết quả.

## Hiện hành 2026-11-09 — footer ở đáy trang khi nội dung ngắn

- Sửa PublicLayout trong `frontend/src/App.tsx` thành flex theo cột, chiều cao
  tối thiểu 100dvh (có 100vh dự phòng); main giãn chiếm khoảng trống còn lại.
  Footer nằm ở đáy viewport với trang ngắn và sau nội dung với trang dài.
  Áp dụng chung cho public/member/admin, giữ nguyên nội dung và giao diện footer.
- `npm run build`, `npm run lint`: PASS; `npm test -- --reporter=dot`:
  11 files / 133 tests PASS. Cảnh báo bundle >500 kB đã có trước.
- Vite trả HTTP 200 cho App.tsx và đang phục vụ layout mới. Không thay backend/DB.
  Chưa kiểm tra trực quan: browser access host unavailable; fallback Computer Use
  bị dừng vì không xác định chắc chắn URL Chrome trên Windows. Tải lại `/contact`
  để xem trên màn hình lớn; chưa có xác nhận trực quan desktop/mobile.

## Hiện hành 2026-11-09 — khởi chạy backend và frontend local

- Theo yêu cầu người dùng, chạy API bằng `dotnet run --project backend/GiveAid.Api
  --launch-profile http --no-restore` và frontend bằng `npm run dev` trong `frontend`.
- Hai process chạy nền: API `http://localhost:5080`, frontend `http://localhost:5173`.
  Đặt `Email__Enabled=false`, `Database__SeedReferenceData=false` cho phiên chạy.
- Kiểm tra HTTP thực tế: `/api/health` trả 200/status ok; `/api/programmes` trả 200
  và frontend trả 200. Không sửa source/schema hoặc nhập thêm dữ liệu.
- Log ở `artifacts/server-start/20261109-170829/`. Không chạy test suite vì chỉ
  khởi chạy dịch vụ; chưa kiểm tra giao diện trực quan. Mở frontend để sử dụng.

## Hiện hành 2026-11-05 — hoàn thiện 8 mục About trong CMS

- User chỉ rõ About us và 7 liên kết con đang có placeholder. Đã biên tập nội
  dung tiếng Việt cho about-us, what-we-do, our-mission, our-team,
  career-with-us, our-achievements, our-supporters, read-about-us.
- Manifest data/showcase/about-content.json; script Update-AboutContent.ps1
  dùng API CMS hiện có, JWT admin demo local và RowVersion; giữ title/slug/
  published timestamp. Guard chỉ thay placeholder gốc, không ghi đè nội dung
  biên tập riêng. Plan trước apply, snapshot body trước sửa trong artifacts.
- Apply lần đầu cập nhật 8 trang; lần hai cập nhật 0, bỏ qua 8 trang đã đúng.
  Cả 8 public API trả đúng nội dung (900–1446 ký tự/trang), không còn placeholder.
  Our Team/Supporters vẫn lấy 4 hồ sơ đội ngũ và 6 partners hiện có từ backend.
- Không tuyên bố tác động xã hội/quan hệ hợp tác từ dữ liệu DEMO. Trang thành
  tựu mô tả khả năng sản phẩm; nội dung rõ thanh toán giả lập và hồ sơ hư cấu.
- Không đổi frontend/C#/schema hoặc logic nghiệp vụ, nên không chạy lại
  build/test suite. Kiểm tra thực tế qua API apply/readback/idempotency.
  Chưa kiểm tra trực quan trình duyệt (native pipe không khả dụng như trước).
- Xem /about và /about/:slug; tải lại trang để nhận nội dung mới. File thay đổi:
  manifest, script, WORKFLOW_DEMO.md, PROGRESS/DECISIONS. Checkpoint tài liệu
  ở artifacts/about-content/source-before; dữ liệu cũ ở before-*.json.

## Hiện hành 2026-11-05 — bộ dữ liệu đầy đủ cho luồng demo

- Thêm --workflow vào ContentImport hiện có, plan mặc định/apply rõ ràng,
  chỉ DB local GiveAidDB_Development, không migration/seed startup. Dùng các
  service hiện có cho đăng ký tài khoản, bootstrap admin mới, chương trình,
  update/gallery, partner/team, hỏi đáp/registration và donation/payment Mock.
- DB sau cùng: 14 users, 6 NGOs, 15 programmes (13 public), 6 partners có logo,
  40 donations/39 attempts, 13 queries/22 replies, 13 registrations, 27 updates,
  28 gallery, 4 team. Tên/miền email demo rõ ràng; không người/tài trợ thật.
  35 Paid demo mới, 12.450.000 VND; các trạng thái khác không cộng tiền.
- Fingerprint các bản ghi cũ của 16 bảng không đổi; apply lại +0 mọi bảng.
  Credentials ngẫu nhiên lưu local artifacts/workflow-demo, không in vào log/
  commit hoặc thêm hardcode mật khẩu. Không SMTP/Invitations mới.
- HTTP exercise 32 checks PASS lần đầu: checkout server-confirmed/replay,
  cập nhật tổng/lượt, câu hỏi/admin reply, registration/admin approve, privacy,
  ẩn draft/media, pagination/filter và 6 logo. Lần hai 30 checks, không tạo trùng.
- Tool build PASS; frontend build/133 tests PASS; backend 113 tests PASS trên
  SQL Server test DB riêng. Không đổi component, schema hoặc logic nghiệp vụ.
  Chưa xác minh trực quan do native pipe không khả dụng như lượt trước.
- Xem docs/WORKFLOW_DEMO_REPORT.md và data/showcase/WORKFLOW_DEMO.md. Hướng dẫn
  tại /pages/demo-workflow; /programmes/demo-cap-sach-den-truong là luồng chính.
  Tài khoản: artifacts/workflow-demo/DEMO_ACCOUNTS.md. Checkpoint cùng thư mục.

## Hiện hành 2026-11-05 — khôi phục kết nối API local

- User gặp “Chưa kết nối được máy chủ”. Kiểm tra: frontend 5173 đang listen,
  backend 5080 không có process listen; SQL Server service vẫn chạy.
- Khởi động lại API bằng `dotnet run --project backend/GiveAid.Api
  --launch-profile http --no-build --no-restore`, với Email__Enabled=false và
  Database__SeedReferenceData=false. Không sửa source, migration hoặc dữ liệu.
- Kiểm tra thực tế: health ok; programmes 6/6, settings/statistics/ngos và
  detail saigonchildren HTTP 200; ảnh cover HTTP 200 image/jpeg. CORS trả đúng
  cả origin localhost:5173 và 127.0.0.1:5173. Frontend localhost HTTP 200.
- API đang chạy http://localhost:5080; frontend http://localhost:5173 hoặc
  http://127.0.0.1:5173. Tải lại trang để request lại dữ liệu.
  Không chạy lại build/tests vì không đổi mã. Checkpoint tài liệu ở
  artifacts/server-restart/source-before.

## Hiện hành 2026-11-05 — ảnh phủ hero, chữ và CTA đè lên ảnh

- Theo chỉnh sửa mới, ảnh phủ toàn bộ khối giới thiệu thay bố cục hai cột.
  Tiêu đề, mô tả và hai CTA nằm trên ảnh; giữ đúng nội dung và route hiện có.
- Cover neo mép trên, khung bo góc; scrim xanh từ token --hero-scrim giúp đọc
  chữ sáng. Mobile đặt nội dung ở dưới với gradient dọc; chiều cao tự tăng
  khi nội dung cần, CTA wrap và giữ focus inverse. Không đổi bitmap gốc.
- Build/lint PASS; 11 files / 133 tests PASS. Warning bundle >500 kB cũ.
  Vite trả HTTP 200, có hero overlay/copy và CSS cover/mobile tương ứng.
  Chưa xác minh trực quan trình duyệt do kết nối native pipe không khả dụng
  đã ghi nhận ở lượt trước. Mở http://127.0.0.1:5173/ để xem.
- Checkpoint: artifacts/home-hero-overlay/source-before. File sửa: HeroSection,
  styles.css, theme.css, README ảnh, PROGRESS và DECISIONS. Không backend/DB.

## Hiện hành 2026-11-05 — đưa ảnh vào khối giới thiệu Home

- Theo chỉnh sửa mới: xóa thanh thông báo “A little care…” khỏi Navbar, xóa state
  dismiss không còn dùng. Menu mobile tính chiều cao theo header 63 px mới.
- Chuyển ảnh trẻ em vào cùng grid với “Make a difference…”: chữ/CTA bên trái,
  ảnh bên phải từ 1024 px; màn nhỏ xếp chữ/CTA rồi ảnh. Giữ nguyên tỷ lệ ảnh
  1020 × 680 ở mọi kích thước, bo góc 20 px, không phủ chữ/màu lên ảnh.
- Nội dung/route CTA và campaign spotlight API giữ nguyên. Không đổi DB/backend.
- Build/lint PASS; 11 files / 133 tests PASS. Build và toàn bộ tests đã chạy lại
  sau chỉnh chiều cao menu mobile, đều PASS. Warning bundle >500 kB cũ.
  HTTP Home 200; Vite phục vụ Hero có ảnh, Navbar không còn announcement và
  chiều cao menu mới 63 px.
  Chưa xác minh trực quan trình duyệt (native pipe không khả dụng ở lượt trước).
- Checkpoint: artifacts/home-hero-layout/source-before. File sửa: Navbar.tsx,
  HeroSection.tsx, styles.css, README asset và hai tài liệu tiến độ/quyết định.

## Hiện hành 2026-11-05 — banner Home theo ảnh người dùng chọn

- Đã dùng đúng tệp `Downloads/image007-4283-1727942706.webp` (1020 × 680)
  làm banner ngay dưới navbar. Asset local `frontend/public/images/home/`
  giữ nguyên bytes/màu ảnh, có alt, kích thước dự phòng và ưu tiên tải cao.
- Mobile giữ đủ ảnh; desktop neo phía trên, tỷ lệ 1.9 để giữ khuôn mặt.
  Dot grid chỉ nằm trong phần nội dung dưới ảnh. Giữ tiêu đề/CTA/spotlight API,
  không đổi backend, DB, donation hoặc Gmail. Provenance ghi trong README asset.
- `npm run build`, `npm run lint`: PASS; `npm test -- --reporter=dot`:
  11 files / 133 tests PASS. Warning bundle >500 kB đã có trước.
- Vite chạy tại http://127.0.0.1:5173/; ảnh trả HTTP 200 image/webp.
  Ảnh trong dist giữ cùng SHA256 với bản gốc. Chưa xác minh trực quan desktop/
  mobile trong trình duyệt: Computer Use native pipe không kết nối được sau retry.
  Có thể mở Home tại URL trên và kiểm tra lại ở 390 px/desktop.
- File sửa: HeroSection.tsx, styles.css, asset/README mới, PROGRESS/DECISIONS.
  Checkpoint: artifacts/home-children-banner/source-before.

## Hiện hành 2026-11-05 — ảnh và nội dung công khai có nguồn

- User yêu cầu thêm ảnh/dữ liệu thật để xem. Trước: 2 programmes mẫu, 0 gallery/
  updates. Đã thêm 2 NGO tham khảo, 4 hoạt động nguồn chính thức và 10 ảnh gallery
  (6 ảnh Pexels được phép dùng) trên cả 6 programmes. Caption ghi minh họa/credit,
  mô tả có source và không nhận là ảnh của NGO/hoạt động đó. Không tuyên bố partnership.
- Nguồn: saigonchildren annual report 2024/programme nghề; BASF Phương Ninh
  20/05/2025 và Ba Chúc 19/03/2026; Blue Dragon Walk 14/09/2025. Mục tham khảo
  Completed, donation disabled, không target/window, không nhập money/history giả.
- Tool tools/GiveAid.ContentImport: plan mặc định, --apply rõ ràng, chỉ local DB
  GiveAidDB_Development, reuse GalleryService.Upload/ImageUpload/EF/entities.
  Không migrate/create/drop/seed DB; không auth/account/email/payment mới.
  Snapshot public rows trước sửa. Run1 +2/+4/+10; run2 +0/+0/+0. Fingerprint
  Donations/PaymentTransactions giống hệt trước/sau. Không tạo Updates tác giả giả.
- Frontend resolve /api/media covers qua VITE_API_BASE_URL trên Card/Hero/Impact/
  Gallery, bỏ cover trùng gallery và giữ credit. Hai regression tests thêm.
- Build/lint PASS, 133/133 frontend tests PASS, warning bundle >500 kB cũ.
  Tool build/plan và import real SQL PASS. API kiểm 6 programmes, 10 gallery,
  4 reference không nhận donation, 10 managed image URLs HTTP200/jpeg.
- Đã xem 6 file ảnh. Chrome tab hiện có không thao tác được vì coordinate geometry
  unavailable/user input detected; dừng GUI và không khẳng định browser QA mới.
  Mở /programmes hoặc /gallery, tải lại để xem. Không chạy lại backend suite vì
  không sửa backend logic. Backend data/media đã kiểm live.
- Sources/config/demo: data/showcase/README.md. Report/files/results:
  docs/CONTENT_SHOWCASE_REPORT.md; artifacts/content-showcase/ chứa checkpoint,
  snapshots, financial fingerprints và logs. Không có migration.


## Hiện hành 2026-11-05 — palette kem / xanh trầm / đào

- Audit CSS vars + Tailwind hardcode + index.html selection; thêm theme.css làm
  nguồn role tokens, thay trực tiếp màu ở styles.css và các component/header/
  footer/Home/cards/form/directory/admin. Không tạo theme overlay chồng override.
- Primary xanh/chữ trắng, secondary outline/quiet, danger, disabled; selected tabs/
  targets, progress track/value, control border/focus/inverse, warning/processing/
  success/error, meta/favicon/selection đồng bộ. Giữ ảnh không overlay/filter,
  font/spacing/radius/grid/breakpoint/nội dung/routes/API và payment.
- PASS npm run build, npm run lint; 131/131 frontend tests (11 files). Warning
  bundle >500 kB cũ. Không chạy lại SQL/backend vì không sửa backend/DB.
- Audit AST TS/TSX loại trừ className/gradient: không khác behavior/text/API.
  17/17 cặp token contrast đạt ngưỡng: chữ ≥4,5, control/focus ≥3. Không suy ra
  toàn website đạt WCAG từ kiểm token. Metadata/favicon giữ literal cần thiết.
- Chrome desktop xem Home/header/hero/cards và detail/footer; responsive 390×634
  xem menu/submenu/listing/detail tabs/footer. Phát hiện mobile Donate còn đào và
  sửa primary xanh. Không thấy overflow ở vùng quan sát. Đã đóng DevTools trả về
  desktop. Chưa trực quan mọi checkout/account/admin/error/modal hoặc điện thoại
  vật lý. Không nhập console, đăng nhập/gửi mail/tạo donation/xóa data để test màu.
- Report + toàn bộ file: docs/THEME_REFINEMENT_REPORT.md. Checkpoint/log/contrast/
  AST audit tại artifacts/warm-theme/. Token chỉnh tại frontend/src/theme.css.


## Hiện hành 2026-11-05 — Gmail sharing thay form member SMTP

- Chiến dịch public có Chia sẻ cạnh Donate, Gmail tab mới từ anchor target=_blank,
  tiêu đề/nội dung tiếng Việt/link từ campaign thật, không to/cc/bcc. Copy cùng URL;
  chỉ báo Đã sao chép sau clipboard success, giữ manual fallback/timeout/close.
- /user/invitations chỉ Chia sẻ Give-AID và chọn chiến dịch public; dùng chung
  CampaignShare, giữ query preset và guard/return login. Không gọi API Invitations
  hoặc settings/history/retry SMTP trong luồng mới. Backend/admin legacy, DB và
  payment không đổi. Không migration/dependency mới.
- Thêm VITE_PUBLIC_SITE_URL (origin public, fallback current origin), URL chỉ /
  hoặc /programmes/:slug, không mang query/hash/token. Menu mobile neo trong vùng
  campaign actions/card, giới hạn width theo parent; không backdrop/scroll lock.
- npm run build và npm run lint PASS; 131/131 tests frontend PASS (11 files).
  Bundle >500 kB warning hiện có. Không chạy lại backend tests vì không sửa backend.
- Check URL thực từ API 5080 cho hai campaign id1/id2: đúng title/slug/link, không
  recipient. React DOM kiểm hai route với guest/member, đổi campaign, donate link,
  home/picker/preset/unavailable, copy denied/unavailable/stalled và Gmail prevented.
- Computer-use: Chrome member, mở campaign1 → Chia sẻ cạnh Donate → tab Gmail,
  trực quan xác nhận title/body/link và To trống; copy thành công trên trang.
  Campaign2 mở đúng menu/URL, nhưng click Gmail bị tool dừng vì không xác minh
  current browser URL đủ chắc chắn. Dừng UI ngay, không bypass. Chưa xác nhận draft2,
  mobile viewport hoặc guest trực quan; guest/member đã qua tests DOM. Không bấm Send,
  không điền recipient hoặc xóa draft/tab người dùng.
- Report/config/demo: docs/GMAIL_SHARING_REPORT.md, COMMUNITY_AND_MEDIA.md.
  Checkpoint/log/live URL evidence: artifacts/gmail-sharing/. Demo hiện 127.0.0.1;
  cần đặt VITE_PUBLIC_SITE_URL thành địa chỉ frontend public thật rồi restart/build.


## Hiện hành 2026-11-05 — hoàn thiện email mời bạn bè

- Audit: đã có Invitations (đủ cột/enum), API auth/owner/admin, queue SQL lock,
  SMTP local plain text và form/history/picker. Tái sử dụng tất cả; không migration,
  không sửa database development hay payment, không tạo tài khoản người nhận.
- Bổ sung SMTP ngoài opt-in AllowExternalDelivery + STARTTLS + frontend HTTPS;
  From nền tảng, HTML encode + multipart HTML/plain text, URL origin/slug do backend
  tạo. Guest receipt giữ local-only. Mặc định Email:Enabled=false; normal API được
  khởi động lại ở chế độ tắt email và không seed.
- Quota/cooldown cấu hình có validation startup, giữ SQL sender lock, ba attempts,
  backoff/claim/lease cũ. Thêm settings auth trả quota và thông báo cấu hình an toàn,
  không trả host/password. Không bảo đảm inbox/read/exactly-once.
- Form có lỗi cạnh trường, chặn submit trùng cả khi cùng tick, pending label,
  Accepted riêng Sent, giữ draft khi lỗi; history auto refresh khi đang xử lý.
  Sửa lỗi AuthPage chuyển /user làm mất return target sau login; test giữ đúng slug.
- PASS: dotnet build GiveAid.slnx --no-restore (0 warning/error);
  dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build
  --no-restore --no-progress: 113/113, 0 skipped, SQL Server test DB riêng
  GiveAidDB_Tests_20261102_dc397007, 25,994 giây. Không dùng InMemory/SQLite.
  Frontend npm run build, npm run lint PASS; npm test -- --reporter=dot:
  123/123 PASS. Bundle >500 kB vẫn là warning hiện có.
- Local TCP SMTP capture: accepted/rejected DATA, multipart general/programme,
  escaping, link/From, hai worker/lease, max retries, hosted worker tự gửi và
  SQL Sent đã kiểm chứng. UI tests kiểm accepted/failure/quota/inline validation,
  double submit, return-after-login và polling. Không gửi địa chỉ thật; external
  TLS/auth/provider/inbox/email-client render và mobile browser chưa nghiệm thu.
- Checkpoint/log/.eml tổng hợp: artifacts/invitations-completion/. Hướng cấu hình,
  demo và giới hạn trong docs/COMMUNITY_AND_MEDIA.md; danh sách file và báo cáo
  trong docs/INVITATIONS_REPORT.md. Cần SMTP host/port/user/password/From/origin
  do người triển khai cung cấp để xác minh delivery thật sau này.


## Hiện hành 2026-11-05 — sửa Share Campaign bị treo

- Người dùng cung cấp ảnh Windows Share che trang, không thoát/bấm được. Source
  gọi navigator.share() và báo Sharing completed sau promise, không phản ánh
  chắc chắn người dùng đã gửi link. Computer Use tìm thấy cửa sổ explorer Share
  ở Busy; thử Escape bị timeout, sau đó accessibility không đọc được popup/Chrome.
  Chưa xác nhận popup hệ thống cũ đã đóng, không kill Chrome/Explorer của người dùng.
- Thay native picker bằng CampaignShare inline panel, chỉ public campaign URL.
  Có Close, Escape, toggle trigger và click ngoài; không backdrop/scroll lock,
  trả focus khi đóng. Copy Link là thao tác riêng, chỉ báo copied khi writeText
  thành công; timeout 2,5s/denied/unavailable đều cho sao chép thủ công. Close
  luôn dùng được khi copy pending, bỏ qua kết quả đến trễ sau khi đóng/unmount.
- Giữ layout/checkout/backend/DB. Thêm 7 regression tests và cập nhật integration
  test chia sẻ theo luồng mở panel → Copy Link. Toàn bộ 118/118 frontend test PASS,
  build/lint PASS; còn warning bundle >500 kB. Không chạy lại SQL vì không sửa backend.
- Module Vite CampaignShare HTTP 200 và không còn navigator.share trong production
  source. Evidence/checkpoint: artifacts/share-campaign-fix/. Không khẳng định
  nghiệm thu trực quan panel mới vì native popup/công cụ UI đang không phản hồi.
- Để bỏ popup cũ còn mở: chọn cửa sổ Share, Alt+F4 rồi tải lại campaign. Bản mới
  không mở lại picker hệ thống. Không gửi link/email hoặc thay cấu hình hệ thống.



## Hiện hành 2026-11-05 — Campaign Listing & Detail integration

- Hoàn thiện luồng Home → /programmes → /programmes/:slug → donation checkout;
  giữ route và design tokens, không sao chép branding Thiện Nguyện. Source đã có
  listing/detail/history/gallery trước sửa; chỉ tách/hoàn thiện và tái sử dụng.
- Listing grid 3/2/1 cột, đủ image/NGO/category/Paid goal-progress/count/deadline;
  search/category/NGO/status/sort/page từ server và đồng bộ URL. Detail grid
  67%/33%, sidebar sticky, recipient NGO từ API, gallery thumbnails, public share,
  bốn tab Story/Updates/Donations/Fund Utilization và loading/empty/error states.
- API programme query thêm 4 sort; public history/CSV dùng chung advanced filters
  theo khoảng tiền và ngày UTC. Public DTO vẫn không lộ donor contact/token;
  anonymous không searchable theo tên thật. Bổ sung NgoSlug/ProgrammeSlug chỉ đọc.
- Guest checkout giữ capability/idempotency/payment logic. Preset target khóa theo
  campaign; sau GET donation xác nhận Paid mới tải lại public totals/count, không
  cộng tiền client. Sửa lỗi refresh khi focus làm mất tab: opt-in giữ dữ liệu chỉ
  cùng path/session; đổi slug vẫn reset form/gallery/recipient/tab theo campaign.
- Build frontend PASS (còn warning JS chunk ~566,90 kB), lint PASS, 111/111 frontend
  test PASS; backend build PASS 0 warning/error, 102/102 SQL test PASS, 0 skip,
  ngày 2026-11-05 trên DB test hiện có GiveAidDB_Tests_20261102_dc397007.
- HTTP smoke: 20 endpoint API và frontend 200; CORS đúng 127.0.0.1:5173, public
  donation JSON/CSV không có các trường riêng tư được kiểm tra. Evidence và
  checkpoint tại artifacts/campaign-integration/; báo cáo/file sửa tại
  [CAMPAIGN_INTEGRATION_REPORT.md](CAMPAIGN_INTEGRATION_REPORT.md).
- Visual QA: lượt 04 đã quan sát listing desktop và detail width 940px; lượt đó bị
  ngắt trước ảnh 390px. Lượt 05 Computer Use chặn do không xác định URL Chrome đủ
  chắc chắn; chưa nghiệm thu đầy đủ mobile và bản UI cuối qua browser. DOM tests
  không thay bằng chứng pixel/thiết bị thật; không bypass chặn.
- Fund Utilization chưa có expense/document backend; tab và sidebar ghi rõ chưa
  công bố. Không tạo schema/module chi tiền, không giả lập dữ liệu tài chính hoặc
  tài khoản ngân hàng. Giữ nguyên DB/model/auth/roles/provider.
- Server local đã bật lại: http://127.0.0.1:5173/programmes, API localhost:5080,
  email/seed tắt trong process, PID tại servers.json. Không thay secret/connection,
  không publish/push/gửi email thật hoặc sửa ZIP submission cũ.

Các mục dưới đây là lịch sử trước lượt Campaign Integration.


## Hiện hành 2026-11-04 — đồng bộ UI/UX và tích hợp Give-AID

- Đã hoàn thiện source theo yêu cầu mới: audit toàn frontend, bỏ nội dung fintech,
  demo/AI/testimonial giả; giữ palette/font/bố cục section, mega-menu và card style.
  Chi tiết 9 mục và file sửa: [UI_REFINEMENT_REPORT.md](UI_REFINEMENT_REPORT.md).
- Public landing/directory/campaign/CMS/partners/gallery/navigation đã đồng bộ.
  Events dùng lịch programme; privacy/terms dùng CMS và fallback rõ khi chưa công bố.
  Giữ luồng guest/account donation, mock payment, auth/roles và admin/community.
- Bổ sung API chỉ đọc /api/statistics, /api/programmes/{slug}/donations và /export.
  Paid-only, anonymous không lộ tên/search riêng tư; DTO/CSV không có contact/token.
  Giữ decimal(18,2), không sửa schema/entity/migration/provider/connection/secret.
- Fund Utilization có tab và timeline, ghi Not published cho kê khai chi/chứng từ;
  chưa có backend expense/documents, không tự thêm hệ thống giải ngân hoặc mock data.
- Kiểm chứng mới: frontend build PASS (còn cảnh báo JS chunk >500 kB), lint PASS,
  102/102 test frontend PASS; backend build 0 warning/error, 101/101 SQL test PASS,
  0 skip trên DB test hiện có GiveAidDB_Tests_20261102_dc397007. Hai aggregate test
  cũ đổi sang baseline + scenario delta để không giả định DB trống; không xóa data nền.
- HTTP smoke mới: 26 API endpoint 200 (kể cả 10 CMS page, donation list/export),
  frontend 200, CORS đúng localhost:5173. Evidence ở artifacts/ui-refinement/.
  Snapshot nguồn trước sửa và manifest đã giữ; thư mục vẫn không phải Git repository.
- Computer Use dừng vì không xác định được URL Chrome Windows đủ chắc chắn.
  Chưa có visual QA/screenshot desktop/tablet/mobile; test DOM/focus không thay
  cho browser nghiệm thu. Không bypass chặn. Bước tiếp: mở trình duyệt được hỗ trợ
  để nghiệm thu responsive và xuất bản nội dung pháp lý đã duyệt nếu cần.
- Giữ Vite/API chạy localhost:5173/5080 cho người dùng xem; session/PID trong
  artifacts/ui-refinement/servers.json. Email/seed tắt ở process khởi chạy mới.
  Không publish/push, gửi email thật hoặc sửa gói ZIP submission cũ.

Các mục bên dưới là lịch sử trước lượt đồng bộ UI này.


## Hiện hành 2026-11-04 — hoàn thiện 08 theo yêu cầu mới, staging đã kiểm giải nén

Người dùng giao hoàn chỉnh phần chưa hoàn thành và bổ sung rõ giai đoạn 08:
coverage R01–R15/E01–E03 theo evidence, guest mới nhất, schema/ERD, demo Admin/User,
ZIP giải nén/chạy theo README, backup full restore/upload và ảnh minh chứng thật.
Phạm vi 08 hiện đã được giao; các câu “chưa chuyển 08” phía dưới là lịch sử.

### Đã hoàn thành và kiểm chứng mới

- Git vẫn chưa là repository. Snapshot 195 file trước sửa ở artifacts/phase08/
  before.json và source-before. Không sửa production backend/frontend, migration,
  entity/schema, connection/JWT bền vững hoặc lockfiles. Thêm manifest EF CLI pin
  10.0.11; `dotnet tool restore` thành công. Giữ Ngos/Partners độc lập.
- Build chuẩn `dotnet build GiveAid.slnx --no-restore`: 0 warning/error.
  `verify-database.ps1 -RunTests -LogPrefix phase08-20261104`: **100/100 pass,
  0 skip**, SQL Server test DB thật; chạy trước dữ liệu ngoài fixture xuất hiện.
  Frontend `npm test`: **94/94, 7 files**; lint/build pass, 64 modules.
  Lệnh build đầu thử UseAppHost=false không phù hợp xUnit v3, đã thất bại;
  bỏ override và build chuẩn thành công, không thay project để né lỗi.
- EF has-pending-model-changes: không drift. Export mới vào artifact khớp byte
  nội dung Current.sql sau guard; SQL reference có 16 bảng/184 cột. Kiểm SVG đủ
  bảng/guest fields, drawio overview/finance đủ cột và UserId nullable ở type cell.
  SQL metadata 16/184/19 FK/70 CHECK/30 NC index, constraints enabled/trusted,
  Partners FK=0. InitialCreate/176 cột giữ lịch sử. Sửa hướng dẫn xuất initial
  để chốt migration đích, tránh xuất Current đè file lịch sử.
- Bổ sung SETUP, PROJECT_REPORT, REQUIREMENT_COVERAGE (18 yêu cầu, màn/API/test/gap),
  TASK_SHEET, ALGORITHMS, GUI_AND_INTERFACES, REVIEW_AND_STATUS, BACKUP_RESTORE,
  SUBMISSION_CHECKLIST; cập nhật README/ARCHITECTURE. Certificate, phân công,
  status/feedback là khung chờ dữ liệu thật, không giả chữ ký/ngày gửi/mentor.
- Demo tạo trên DB clone riêng `GiveAidDB_Submission_49938f8ef528443e9d2d73d79470829f`:
  bỏ QA users chỉ trên clone, bootstrap admin tổng hợp, đăng ký/login User, tạo
  NGO/programme/cause/Result và donation có nhãn MINH HỌA. Không lấy donation
  development. Live API kiểm create replay cùng Id/token, payload khác 409,
  hai guest độc lập, thiếu/cross capability 404, Failed → retry → Paid, replay
  payment cùng Id; account history chỉ own. Tổng programme 400000.00, successful=2,
  account donor=1. Một ảnh tham chiếu gốc upload qua API, caption nói rõ minh họa,
  không dùng làm ảnh minh chứng app. Logs demo-workflow*.log/json, không raw token.
- Backup cuối SQL thật `GiveAid_Demo_Illustrative.bak`, COPY_ONLY/CHECKSUM,
  VERIFYONLY, full restore WITH MOVE vào DB GUID mới không REPLACE và DBCC CHECKDB
  pass. Bản restore cuối `GiveAidDB_RestoreCheck_ab692f720d0f4cc0aee9ef70b3fe1fb1`:
  Users=2, Ngos=4, Causes=10, Programmes=4, Donations=3, Payments=3, Result=1,
  Gallery=1; bytes/hash đối chiếu ImageUrl đúng. Backup SHA và upload manifest ở
  BACKUP_RESTORE và backup-verification-final.json. Các DB clone được giữ review.
- Các lần chuẩn bị backup đầu đã full restore nhưng không xuất file được vì OS
  access denied ở SQL backup folder/OPENROWSET. Khắc phục bằng quyền SQL service
  trên riêng artifact GUID mới, không ACL toàn cục; không coi các lần fail là pass.
  Probe cuối nhầm cột FileName đã sửa thành ImageUrl và kiểm lại thành công.
- `scripts/Build-Submission.py` tạo staging ZIP allowlist, không bin/obj/node_modules/
  dist/local .env/secrets; có source/docs/original/ERD, backup, upload, credential
  demo riêng và curated evidence. ZIP CRC/hash manifest và giải nén kiểm khớp.
  Gói đầu STAGING_GIVE-AID_20261104_080838_132943 dùng để verification thực tế.
- Trên bản giải nén mới: tool restore, NuGet locked restore, backend build 0/0,
  `npm ci --no-audit` (264 packages), 94 frontend tests, lint/build đều pass.
  Node 20.19.5, .NET 10.0.303, npm ngoài sandbox 11.12.1 (trong sandbox 10.8.2).
  Đây là thư mục sạch trên cùng Windows host/caches, không gọi là máy sạch vật lý.
  Log path ban đầu tính sai nên pipeline fail; chạy lại với log tuyệt đối đã pass.
- Chạy API 5090/web 5179 từ chính source đã giải nén, cấu hình process-only vào
  restore demo, copy upload theo README. Kiểm HTTP/Admin/User/own history/guest
  capability/Paid/Result/public media SHA/CORS/API base. Tạo thêm guest 1.23 qua
  API rebuild, replay, pay Succeeded, lookup Paid và cross capability 404; aggregate
  400001.23 rồi cleanup chính fixture ID+email+target trên restore DB, trở về
  400000.00. `extracted-verification.json` PASS, không browser E2E. Probe URL module
  ban đầu kiểm request.ts đã sửa đúng client.ts chứa base URL rồi kiểm lại pass.

### Dữ liệu và việc còn lại

SELECT sau giữ development Users=0/Donations=1/Payments=1 và schema cũ. Test DB
hiện Users=3/Donations=1/Payments=1: có user và guest Paid xuất hiện ngoài tag
fixture trong lúc làm việc (timestamps sau full suite). Chỉ đọc phân loại, giữ
nguyên; không cleanup hoặc chạy thêm suite giả định baseline rỗng trên dữ liệu
này. Demo/package verification đều trên clone/restore riêng. QA session chính
post-guest-qa vẫn CleanedUp=false, không claim bản ghi ngoài scope.

Browser desktop/mobile/E2E và ảnh app thực còn chờ công cụ; không dùng ảnh dựng,
ERD hoặc ảnh tham chiếu thay thế. Coverage/GUI checklist giữ gap rõ. Chốt lại ZIP
sau cập nhật hồ sơ/evidence và kiểm bản cuối; receipts/hash đặt cạnh gói. Credential
Admin/User/link guest demo chỉ nằm artifact/submission/DEMO_ACCESS.local.md trong
gói. Batch/Group/thành viên–mã SV/mentor/lịch lớp/feedback/chữ ký chưa cung cấp.
Không tự upload portal, gửi email hoặc nộp final. Bước tiếp theo: browser QA/ảnh,
điền thông tin thật, review checklist rồi người dùng quyết định nộp.

## Tiếp tục ngày 2026-11-04 — runtime khôi phục, guest cleanup đã kiểm thực tế

- Đọc AGENTS/spec/decisions/progress và prompts 07/08, đối chiếu source/config.
  Git vẫn không phải repository. So với manifest 195 file post-guest-qa/before.json,
  chỉ khác Browser-QaSession.ps1, PROGRESS.md và TEST_REPORT.md đã ghi ở lượt trước;
  production source/config/lockfiles không có thay đổi trong checkpoint này.
- SELECT chỉ đọc mới: cả hai DB giữ hai migrations InitialCreate/GuestDonations,
  16 bảng/184 cột/19 FK/70 CHECK/30 NC index, constraints trusted/enabled,
  Partners FK=0. Development Users=0/Donations=1/Payments=1 được bảo toàn;
  test Users=2 (admin QA cũ + admin phiên đang chờ), Donations=0/Payments=0.
  Logs: artifacts/phase07-browser/resume-20261104-before-*.log.
- Lúc bắt đầu không còn listener 5080/5087/5173/5174, SQL Server vẫn Running.
  Khởi chạy lại API/web development và QA bằng binaries/dependencies sẵn có,
  email/seed tắt, không init/migrate/reset DB. StartApi dùng lại session hiện có;
  bootstrap kiểm admin active đã tồn tại rồi return, không tạo thêm/đổi tài khoản.
  Các capability/JWT cũ của process QA trước không được giả định còn hiệu lực.
  HTTP mới cả bốn URL health/frontend đều 200. Logs/PID launcher mới ở
  artifacts/phase07-browser/post-guest-qa/runtime-20261104.json; không dùng PID cũ.
- Kiểm runtime helper cleanup bằng probe có tag/session riêng trên test DB:
  tạo cause, guest donation 12.34 và mock payment Succeeded qua API. Khi metadata
  thiếu GuestDonationIds, Cleanup exit 1 đúng guard ngoài scope, transaction rollback;
  GET còn Paid + 1 payment và counts không đổi. Ghi đúng donation ID rồi Cleanup
  exit 0, SQL xác nhận cause/donation/payment của probe đều hết, counts
  Users:Causes:Donations:Payments về 2:9:0:0. Admin hai phiên và session browser
  chính giữ nguyên. Không lưu raw token/thẻ trong evidence, không gửi mail thật.
  Script/evidence ignored: post-guest-qa/verify-guest-cleanup-20261104.ps1 và
  guest-cleanup-result-20261104.json. Đây là API/SQL/helper verification, không UI E2E.
- Browser host vẫn unavailable; Chrome ban đầu chưa mở. Sau mở Chrome và lấy
  cửa sổ hiện hành, nhập URL QA thành công; Return + getAXState lại bị runtime
  dừng vì không xác định URL Windows đủ chắc chắn để enforce policy. Dừng UI input,
  không bypass, chưa xác minh QA render. Không thao tác Codex UI hoặc đổi browser
  security/settings. Không có E2E/mobile pass mới.
- Chỉ thêm evidence ignored và cập nhật hai tài liệu; không sửa production code,
  schema/config/secrets. Không chạy lại build/test suites: 100 backend/94 frontend
  vẫn là bằng chứng lịch sử 2026-11-03, không phải kết quả chạy mới ngày hôm nay.

Bước kế tiếp vẫn là 07: browser desktop/mobile và programme → donation → result
trên phiên post-guest-qa/session.json. Hai runtime development 5173/5080 và QA
5174/5087 giữ chạy. Cần mở http://localhost:5174/ trực tiếp trong Chrome, để trang
tải ổn định trước khi quan sát lại; nếu URL detector vẫn dừng trên trang đã tải,
cần khôi phục công cụ browser trước khi nghiệm thu. Chưa chuyển 08/đóng gói nộp.

## Hiện hành 2026-11-03 — guest donation đã triển khai, 07 còn QA toàn dự án

**Phiên QA 07 đang để sẵn sau lượt tiếp tục:** frontend http://localhost:5174,
API http://localhost:5087 trên test DB; cả hai HTTP 200. Session
`artifacts/phase07-browser/post-guest-qa/session.json`, tag
`qa07-d745fa8f2c3c4a898276ecdb30bcad46`, CleanedUp=false, GuestDonationIds rỗng.
Chỉ tạo admin tổng hợp mới; chưa User/Other/NGO/programme/donation cho phiên này.
Giữ server/session để mở trực tiếp URL QA ở Chrome rồi tiếp tục; không bootstrap
lại/đổi JWT của session đang chạy. Development 5080/5173 cũng HTTP 200, giữ nguyên.
Browser provider vẫn không có; Ctrl+T qua Computer Use bị runtime dừng vì không
xác định URL đủ chắc chắn. Không có E2E/browser QA mới được kết luận pass.

Lượt tiếp tục kế tiếp: Chrome có tab mới trống, đã nhập URL QA vào thanh địa chỉ;
Enter + quan sát lại bị runtime dừng với cùng lỗi URL. Không có input sau đó,
không tạo thêm fixture/đổi code/schema/dữ liệu, không chạy lại tests. QA session
trên vẫn giữ nguyên. Cần dán URL http://localhost:5174/ vào Google Chrome và để
trang tải xong trước lượt quan sát tiếp; việc công cụ tự điều hướng vẫn bị chặn.

Yêu cầu mới cho donate không đăng nhập đã thực hiện trên DB/backend/frontend/tests.
Giữ Admin/User và 16 bảng, Ngos/Partners độc lập; không claim theo email. Lịch sử
account, community và admin vẫn giữ phân quyền. Tài liệu: GUEST_DONATIONS.md.

Kiểm mới: backend build 0 warning/error, **100/100 backend tests pass, 0 skip**
trên SQL Server test DB riêng; frontend **94/94 tests, 7 files pass**, build/lint
pass, 64 modules. Model khớp snapshot. Local SMTP kiểm acceptance/rejection,
Paid không đảo khi SMTP lỗi. Frontend tests là mocks, không phải browser E2E.

Migration `20261103102147_GuestDonations` đã áp dụng cả test/development hiện có;
**16 bảng, 184 cột, 19 FK, 70 CHECK, 30 NC index**, FK/CHECK enabled/trusted,
Partners FK=0. Test backfill thực tế giữ donation Paid 13.37 và payment cũ rồi
cleanup đúng fixture. Counts tại SELECT guest-after giữ nguyên: development Users=0; test
Users=1/admin QA cũ; 2 Ngos/9 Causes/2 Programmes/10 ContentPages/1 SiteSettings,
các bảng khác=0. Counters có thể tăng, không tuyên bố phục hồi chúng.

Sau đó người dùng tự tạo một guest donation trên development. SELECT guest-final
ghi Donations=1, UserId NULL và snapshot đủ, Payments=0, Users=0; test vẫn sạch như
baseline. Đây là dữ liệu người dùng đang thử, không phải fixture của Codex, giữ
nguyên và không cleanup. Browser quan sát checkout guest đang mở/không login và
validation thẻ mẫu, không nhập/chỉnh/gửi thay dữ liệu đang dở của người dùng.

Development đã backup COPY_ONLY/CHECKSUM trước migration, VERIFYONLY thành công.
Backup test hợp lệ mới là sau migration; lệnh backup đầu sai đường dẫn đã thất bại,
không dùng làm bằng chứng backup trước migration test. Chưa thử full restore.

Runtime giữ cho người dùng: frontend http://localhost:5173, API
http://localhost:5080 đã khởi chạy lại sau nâng cấp, email/seed tắt. Metadata/logs
ở `artifacts/guest-donations/development-runtime.json`; kiểm lại PID trước điều
khiển process. Không tự dừng runtime này để QA; dùng cổng/test DB riêng. Git chưa
là repository; lưu 182 source-before files/manifest trong artifacts/guest-donations.

**07 vẫn còn desktop/mobile/E2E toàn dự án**, chưa chuyển 08. Các số liệu 89/85 và
176 cột dưới đây thuộc nhật ký trước guest; không phải hiện trạng mới. Chi tiết
thay đổi guest và lệnh thật ở mục guest donation cuối nhật ký.

## Tóm tắt trước thay đổi guest, 2026-11-03 — lịch sử giai đoạn 07

**Runtime đang để người dùng sử dụng:** sau báo lỗi mất kết nối, đã khởi chạy API
development `http://localhost:5080` và frontend `http://localhost:5173`, giữ chạy
theo yêu cầu sử dụng website. Không tự dừng các process này khi resume QA; dùng
cổng QA riêng. Chi tiết PID/log và kiểm chứng ở mục khắc phục mất kết nối bên dưới.

Đã thực hiện `prompts/06-community-media.md` sau yêu cầu tiếp tục của người dùng:
interest/review/reapply, hội thoại hỗ trợ, invitation queue và SMTP capture local,
gallery upload/publication, giao diện user/admin. **01–06 hoàn tất source/API/UI
và kiểm chứng bằng lệnh**. Đã bắt đầu 07, thêm integration workflow API/SQL và
`docs/TEST_REPORT.md`; **07 chưa hoàn tất** vì browser desktop/mobile bị công cụ
dừng trước khi kiểm chứng đầy đủ UI. Người dùng đã đồng ý QA browser trên test DB.

Bộ đầy đủ gần nhất ở 07, trước resume: backend build **0 warning/0 error**, **89/89 test
pass, 0 fail/skip**, gồm một integration workflow mới và 88 case cũ với SQL test DB.
Frontend build/lint thành công, **85/85 test pass**, 63 modules; frontend là mocks.
Log bộ test đầy đủ gần nhất: `artifacts/phase07/integration-backend-tests.log`.
Lượt resume đầu chạy lại backend build: 0 warning/0 error. **Lượt tiếp tục mới
nhất đã kiểm một phần desktop UI**: trang chủ error → retry thành công, đăng nhập
admin, điều hướng quản trị và tạo NGO. Phát hiện/sửa email NGO tùy chọn gửi chuỗi
rỗng thay vì null; thử lại qua browser thành công. Frontend build/lint và **85/85
tests pass mới** sau sửa; backend tests không chạy lại. Computer Use timeout khi
mở chương trình và khi lấy lại binding, nên chưa có E2E hoặc mobile QA hoàn chỉnh.

SELECT mới trước/sau resume xác nhận development `GiveAidDB_Development` và test
`GiveAidDB_Tests_20261102_dc397007` trên localhost giữ initial migration và 16 bảng
nghiệp vụ; 9 Causes, 2 Ngos, 2 Programmes, 10 ContentPages, 1 SiteSettings.
Development Users=0; test Users=1 là admin QA cũ khớp session đã có trong artifacts,
được giữ nguyên; mọi bảng nghiệp vụ khác=0. Đây là thay đổi hiện trạng so với log
07 trước ghi test Users=0. User-secrets vẫn trỏ development qua Windows Authentication, có
JWT key; không sửa hoặc xuất secret. Giữ nhánh **đã tạo bằng Code First, nay là DB
hiện có**; không create/drop/migration update/SQL init hoặc ghi dữ liệu development.
Test DB có ghi/rollback hoặc cleanup dữ liệu test đúng scenario; counters có thể
tăng. Ngos và Partners vẫn độc lập. Chưa có Git repository để xem Git diff.

| Giai đoạn | Trạng thái |
| --- | --- |
| 00 Kiểm tra môi trường | Hoàn tất; giới hạn kết nối/DB lúc đầu đã được giải quyết ở bước 02 |
| 01 Scaffold | Hoàn tất build/test và HTTP smoke; kiểm tra giao diện trực tiếp chưa thực hiện được |
| 02 Data model/database | Hoàn tất; nhật ký bước 02 ghi nhận SQL Server development/test đã kiểm chứng, 35/35 test pass |
| 03 Auth/NGO/lĩnh vực | Hoàn tất source/API/UI và kiểm thử bằng lệnh; 47 backend + 22 frontend test pass; browser QA chưa thực hiện |
| 04 Website/CMS/programme | Hoàn tất source/API/UI và kiểm thử bằng lệnh; 55 backend + 38 frontend test pass; browser QA chưa thực hiện |
| 05 Donation/payment | Hoàn tất source/API/UI và kiểm chứng bằng lệnh; 71 backend + 61 frontend tests pass; browser QA chưa thực hiện |
| 06 Community/gallery/email | Hoàn tất source/API/UI và kiểm chứng bằng lệnh; 88 backend + 85 frontend tests pass; SMTP local capture đã kiểm, chưa browser QA |
| 07 Integration/QA | Đang thực hiện: 89 backend pass ở bộ trước; 85 frontend pass mới sau sửa email NGO; desktop kiểm trang chủ/login/tạo NGO, phần còn lại và mobile/E2E chưa hoàn tất vì Computer Use timeout |
| 08 Documentation/submission | Chưa bắt đầu |

## Môi trường thực tế

Kết quả lấy từ lệnh chạy tại máy này, không kế thừa kết quả của môi trường tạo bộ file.

| Thành phần | Kết quả thực tế |
| --- | --- |
| Thư mục đang mở | `C:\Users\adsvi\Downloads\GiveAid_Codex_Starter` |
| Gốc dự án có `AGENTS.md` | `C:\Users\adsvi\Downloads\GiveAid_Codex_Starter\GiveAid` — chạy các bước sau tại đây |
| OS | Windows x64, OS version `10.0.22631`, RID `win-x64` theo `dotnet --info` |
| .NET SDK | Đang chọn `10.0.303`; còn có `10.0.204`, `10.0.302`; MSBuild `18.6.14` |
| ASP.NET Core/.NET runtime | Có `10.0.8`, `10.0.10`, `10.0.11`; host `10.0.11` |
| Node.js | `v20.19.5` |
| npm | `10.8.2` |
| Git | `2.51.0.windows.1` |
| EF CLI | `dotnet ef --version`: `10.0.11`; global tool `dotnet-ef 10.0.11`; chưa có local tool manifest |
| SQL CLI | `sqlcmd` và `bcp` đều chạy được, phiên bản `16.0.1000.6` |
| SQL Server service | `MSSQLSERVER` trên localhost; bước 02 truy vấn engine `16.0.1210.3` và tạo DB development/test riêng |
| LocalDB | `SqlLocalDB versions`: SQL Server 2025 `17.0.4025.3`; `SqlLocalDB info` liệt kê `MSSQLLocalDB` |
| SSMS | Có SSMS 20.2.1, product version `20.2.37.0`, xác nhận bằng registry và `Ssms.exe`; không có trong PATH |
| SQL PowerShell | Có module `SQLPS 16.0`; không tìm thấy module `SqlServer` bằng `Get-Module -ListAvailable` |
| SqlPackage | Không tìm thấy trong PATH hoặc các đường dẫn `DAC\bin\SqlPackage.exe` đã kiểm tra dưới hai thư mục Microsoft SQL Server trong Program Files |

SSMS nằm tại `C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE\Ssms.exe`.
Không thiếu .NET SDK, Node, npm, Git, SQL CLI hoặc SSMS cho bước dựng nền.
`SqlPackage`/module `SqlServer` chưa tìm thấy trong phạm vi kiểm tra, không bắt buộc
cho bước 01 và chưa được cài thêm. Sau scaffold đã cài dependency npm với
`--engine-strict`, build/test thành công trên Node 20.19.5. Backend build/test
thành công; bước 02 đã xác nhận restore NuGet ở locked mode.

Giới hạn kiểm tra:

- `Get-CimInstance Win32_OperatingSystem` bị `Access denied` (`0x80041003`, exit 1).
  Thông tin OS ở trên lấy từ `dotnet --info`, không suy đoán tên edition Windows.
- `SqlLocalDB info MSSQLLocalDB` in lỗi truy cập cấu hình registry của instance.
  Tiến trình được công cụ gọi báo exit 0 nhưng nội dung là lỗi; chưa xác minh
  trạng thái/chủ sở hữu instance, không coi đây là kiểm tra thành công và không tự khởi động/sửa instance.
- SMTP và upload storage chưa có cấu hình dự án; chưa kiểm tra gửi email/lưu tệp.

## Kiểm kê ban đầu — giai đoạn 00

```text
GiveAid/
  AGENTS.md, README.md, .editorconfig, .gitignore
  backend/                 .gitkeep
  frontend/                .gitkeep
  tests/                   .gitkeep
  database/
    README.md
    reference/             GiveAidDB_SQLServer.sql
    exports/               .gitkeep
  docs/                    đặc tả, quyết định, kiến trúc, tiến độ, database reference, workflow
    diagrams/              ERD draw.io và PNG
    original/              đề bài và biểu mẫu gốc
  prompts/                 00–08, resume và fix-error
```

- Đã kiểm kê cả file ẩn. Chỉ có 35 file của bộ khởi động; chưa có `.sln`/`.slnx`,
  `.csproj`, source C#, `package.json`, lockfile, cấu hình Vite/TypeScript,
  `global.json`, `appsettings*`, `.env*`, launch config, Docker config hay migration.
- `.editorconfig`: UTF-8, LF, indent 2; C# indent 4. `.gitignore` đã loại build output,
  dependencies, secret/local config, DB backup/data file và upload/artifact.
- `git status --short --branch` và `git rev-parse --show-toplevel` tại `GiveAid`
  đều trả native exit **128**: `not a git repository`. Thư mục đang mở bên ngoài
  cũng không phải Git repository. Không có trạng thái nhánh/working tree để báo sạch/bẩn.
- Chưa chạy `git init`, commit hoặc cấu hình danh tính Git. Nhiệm vụ này chỉ sửa
  `docs/PROGRESS.md`; không sửa source/config/SQL tham chiếu.

## Bằng chứng database ban đầu — giai đoạn 00

- Không tìm thấy cấu hình kết nối trong file dự án. Tìm theo các tên thông dụng
  như `ConnectionStrings`, `Server=`, `Data Source=`, `Database=`, `UserSecretsId`,
  `SQLCONNSTR`, `DB_CONNECTION` không có kết quả cấu hình.
- Đã kiểm tra **tên** biến môi trường ở scope Process/User/Machine cho GIVE-AID,
  connection strings, DB/SQL Server và SQLCMD; không tìm thấy tên phù hợp. Không in
  giá trị secret. Chưa có project/UserSecretsId để ánh xạ user-secrets của ứng dụng.
- Dịch vụ `MSSQLSERVER` đang chạy và script có tên `GiveAidDB` chỉ là bằng chứng có
  SQL Server/script tham chiếu, **không chứng minh GiveAidDB đã được tạo hoặc trống**.
- Chưa có connection string được cấu hình để kiểm tra; chưa mở kết nối, chạy
  `SELECT`, SQL init, migration, seed hay lệnh thay đổi dữ liệu/schema.
- Đề xuất **Code First nếu xác nhận DB development trống** ở giai đoạn 02. Trước
  khi áp dụng migration cần xác định server/database/auth qua local secrets và
  kiểm tra DB chỉ đọc. Nếu phát hiện DB đã có bảng/dữ liệu, dùng nhánh existing DB
  trong `database/README.md`; không chạy initial migration tạo lại bảng và không
  chạy SQL reference cùng với initial migration trên một DB.

## Đối chiếu 16 bảng tham chiếu

Đã đọc `docs/DATABASE_REFERENCE.md` và `database/reference/GiveAidDB_SQLServer.sql`.
Đối chiếu tĩnh bằng PowerShell regex/`Compare-Object`: tên bảng/cột, SQL type,
NULL/NOT NULL, các marker PK/FK/UQ và danh sách FK khớp; không phát hiện sai khác
trong phạm vi đối chiếu này. Đây chưa phải kiểm chứng schema đang chạy trên SQL Server.

| Bảng | Cột trong tài liệu | Cột trong SQL | FK trong SQL | CHECK trong SQL |
| --- | ---: | ---: | ---: | ---: |
| Users | 13 | 13 | 0 | 4 |
| Ngos | 12 | 12 | 0 | 2 |
| Causes | 9 | 9 | 0 | 3 |
| Partners | 9 | 9 | 0 | 2 |
| Programmes | 19 | 19 | 2 | 8 |
| ProgrammeRegistrations | 10 | 10 | 3 | 3 |
| ProgrammeUpdates | 11 | 11 | 2 | 3 |
| GalleryImages | 7 | 7 | 2 | 3 |
| Donations | 17 | 17 | 3 | 10 |
| PaymentTransactions | 16 | 16 | 1 | 11 |
| SupportQueries | 8 | 8 | 1 | 3 |
| QueryReplies | 5 | 5 | 2 | 1 |
| Invitations | 11 | 11 | 2 | 4 |
| ContentPages | 10 | 10 | 1 | 3 |
| TeamMembers | 9 | 9 | 0 | 2 |
| SiteSettings | 10 | 10 | 0 | 4 |
| **Tổng** | **176** | **176** | **19** | **66** |

SQL khai báo **29 nonclustered index**, đếm riêng với 16 clustered PK.
Cả 19 FK dùng `ON DELETE NO ACTION ON UPDATE NO ACTION`.
`Partners` không có FK đi ra/đi vào; không có bảng hoặc liên kết Ngos–Partners.

Các điểm cần giữ nguyên khi thực hiện giai đoạn 02:

- Donations: `ProgrammeId XOR GeneralCauseId`; GalleryImages:
  `ProgrammeId XOR ProgrammeUpdateId`.
- Tiền `decimal(18,2)`, CHECK VND; thời gian UTC `datetime2(3)`;
  `RowVersion` là concurrency token kiểu `rowversion`.
- Donation Paid = 2; Payment Succeeded = 3. Unique filtered index giữ tối đa
  một attempt thành công (`Status = 3`) và một attempt mở (`CompletedAtUtc IS NULL`)
  cho mỗi donation; giữ unique `(Provider, ProviderReference)` khi
  `ProviderReference IS NOT NULL`.
- Giữ scope idempotency `(UserId, IdempotencyKey)` của Donations và
  `(DonationId, IdempotencyKey)` của PaymentTransactions, cùng collation BIN2
  được chỉ rõ trong script; registration unique `(ProgrammeId, UserId)`.
- `Users.NormalizedEmail` unique; `SiteSettings.Id` singleton bằng 1, không identity;
  không thêm các bảng auth mặc định ngoài 16 bảng nghiệp vụ.
- Script có seed mẫu (9 Causes, 2 Ngos, 2 Programmes, 10 ContentPages, 1 SiteSettings),
  không seed user/donation/payment. Seed và self-check trong script chưa được chạy.

## Nhật ký giai đoạn

### 00 — Kiểm tra khởi đầu, 2026-11-02

Đã đọc `AGENTS.md`, `README.md`, `docs/PROJECT_SPEC.md`, `docs/DECISIONS.md`,
`docs/ARCHITECTURE.md`, bản tiến độ ban đầu, `database/README.md`, hai file database
tham chiếu và prompt 00/01 để xác định ranh giới nhiệm vụ. Prompt 01 chỉ được đọc
để đề xuất bước sau, chưa thực hiện.

| Lệnh/kiểm tra đã chạy | Kết quả |
| --- | --- |
| `Get-Location`; `Get-ChildItem -Force -Recurse`; `rg --files --hidden` | Xác định gốc dự án ở thư mục con `GiveAid`, kiểm kê 35 file, chưa có app |
| `Get-Content -Encoding UTF8` các tài liệu và hai config hiện có | Đã đọc; giữ nguyên các quyết định dự án |
| `git status --short --branch`; `git rev-parse --show-toplevel` | Native exit 128, chưa có Git repository |
| `dotnet --info`; `node --version`; `npm --version`; `git --version` | Đều exit 0, phiên bản ghi ở bảng môi trường |
| `Get-Command` cho `sqlcmd`, `bcp`, `SqlLocalDB`, `SSMS`, `sqlpackage`, `dotnet-ef` | Tìm thấy SQL CLI/LocalDB/EF; SSMS và sqlpackage không có trong PATH |
| `sqlcmd -?`; `bcp -v`; `SqlLocalDB versions`; `SqlLocalDB info` | Exit 0, lấy phiên bản và tên LocalDB; không kết nối DB |
| `SqlLocalDB info MSSQLLocalDB` | Output lỗi cấu hình registry; chưa xác minh trạng thái instance dù lệnh gọi báo exit 0 |
| `dotnet ef --version`; `dotnet tool list --global`; `dotnet tool list --local` | Exit 0; EF CLI 10.0.11 có sẵn, chưa có local tool |
| `Get-Service` lọc SQL Server; đọc registry uninstall, kiểm tra `Ssms.exe`; `Get-Module -ListAvailable` | Exit 0; có MSSQLSERVER đang chạy, SSMS 20 và SQLPS 16.0 |
| Kiểm tra đường dẫn DAC bằng `Test-Path`/`Get-ChildItem` | Không tìm thấy SqlPackage trong các vị trí đã nêu; không quét toàn máy |
| `Get-CimInstance Win32_OperatingSystem` | Exit 1, Access denied; không cần kết quả này để xác nhận toolchain |
| `rg -l` tìm cấu hình kết nối; `[Environment]::GetEnvironmentVariables` theo scope, chỉ lọc tên | Không có file cấu hình/tên biến phù hợp; `rg` không có match (exit 1), không phải lỗi đọc SQL |
| PowerShell `Get-Content -Raw`, `[regex]::Matches`, `Compare-Object` trên Markdown/SQL | Exit 0; khớp 16 bảng/176 cột/19 FK, đếm 66 CHECK/29 nonclustered index |
| `Get-FileHash -Algorithm SHA256` trước/sau cập nhật; đọc lại UTF-8 và kiểm tra xuống dòng | Vẫn 35 file, chỉ `docs/PROGRESS.md` đổi nội dung; không thêm/xóa file; UTF-8, LF, có newline cuối file |

Chỉ thay đổi `docs/PROGRESS.md`. Chưa có ứng dụng/test project để build hoặc chạy
test; chưa kiểm chứng SQL engine, invariant tiền/concurrency hay luồng API/UI.
Không scaffold, cài dependency, chạy SQL/migration, sửa schema hoặc xóa dữ liệu.

### 01 — Scaffold ứng dụng, 2026-11-02

Thực hiện theo `prompts/01-foundation.md` sau yêu cầu tiếp tục của người dùng.
Đã hoàn tất source và kiểm chứng bằng lệnh, trong phạm vi nền ứng dụng.

File và hành vi chính:

- `GiveAid.slnx` chứa API và test project. `global.json` chọn SDK `10.0.303`,
  không dùng preview, cùng runner `Microsoft.Testing.Platform` cho xUnit v3/4.
- `backend/GiveAid.Api`: Controllers → HealthService → DTO, ProblemDetails,
  các thư mục dự kiến theo kiến trúc. `GET /api/health` trả `status: ok`,
  `service: GIVE-AID API`, timestamp UTC và `Cache-Control: no-store`.
  Health không cần DB và không tiết lộ cấu hình kết nối.
- CORS Development allowlist `http://localhost:5173`, `http://127.0.0.1:5173`;
  Production mặc định không cấp origin. Profile `http` không tự mở browser.
- `appsettings.json` để connection string rỗng, `appsettings.Example.json` chỉ có
  placeholder. Có `UserSecretsId` và hỗ trợ `ConnectionStrings__GiveAid` theo
  ASP.NET Core; chưa đặt connection string thật hoặc đọc secret để kết nối DB.
- `frontend`: một React app với public layout và route `/user`, `/admin` cùng các
  trang con. Menu tiếng Việt ánh xạ Home/Donate/Help Centre/About us/Our Partners/Register.
  Trang chờ nội dung không giả lập dữ liệu quyên góp, tài khoản hoặc quyền admin.
- API client đọc `VITE_API_BASE_URL` (mặc định `http://localhost:5080`), validate
  JSON/UTC, timeout 8 giây, hủy request khi unmount. Health UI có loading,
  success/error, retry và thông báo tiếng Việt khi response JSON hỏng.
- CSS responsive, focus/skip link và reduced motion; không tải font/ảnh ngoài.
  Thư mục backend/frontend/tests đã được scaffold nên bỏ các `.gitkeep` ban đầu;
  giữ nguyên tài liệu, sơ đồ và SQL tham chiếu.
- Pin dependency trực tiếp, có `packages.lock.json` cho cả hai project .NET và
  `frontend/package-lock.json`. README đã ghi lệnh restore/build/test/chạy hai terminal.

Phiên bản đã dùng:

| Thành phần | Phiên bản |
| --- | --- |
| SDK / target framework | 10.0.303 / net10.0 |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.11 |
| Microsoft.NET.Test.Sdk / xunit.v3 / VS adapter | 18.11.0 / 4.0.2 / 4.0.1 |
| React / React DOM / React Router DOM | 19.3.1 / 19.3.1 / 7.18.5 |
| Vite / @vitejs/plugin-react / TypeScript | 7.3.7 / 5.2.0 / 5.9.3 |
| Vitest / ESLint / typescript-eslint | 4.1.12 / 9.39.5 / 8.72.1 |

Kết quả thực tế:

| Lệnh/kiểm tra | Kết quả |
| --- | --- |
| `dotnet new sln --name GiveAid --format slnx`; `dotnet sln GiveAid.slnx add ...` | Exit 0; solution có API và test project |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0, 0 warning/0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` | Exit 0, 6/6 pass, không skip; health UTC/no DB/no-store, CORS allow/deny/Production, 404 ProblemDetails |
| `npm install` và các lần cập nhật dependency, bật `--engine-strict` ở lần cập nhật cuối | Cài thành công; tạo lockfile, tương thích engine Node thực tế |
| `npm run build` trên source cuối | Exit 0; TypeScript và Vite 7.3.7 pass, 43 modules; CSS/JS production được xuất vào `frontend/dist` |
| `npm run lint` | Exit 0, không có lỗi/warning được in |
| `npm test` | Exit 0; Vitest 4.1.12, 2 test files/11 tests pass, không skip |
| `dotnet run --project backend/GiveAid.Api --launch-profile http --no-build --no-restore` | API chạy thật ở `http://localhost:5080`, Development |
| `npm run dev` | Vite chạy thật ở `http://localhost:5173`, strict port |
| `curl.exe` gọi API với Origin frontend | HTTP 200, JSON đúng contract, UTC, `Access-Control-Allow-Origin: http://localhost:5173`, `no-store` |
| `curl.exe` gọi frontend | HTTP 200, HTML tiếng Việt và entry module đúng; chưa phải kiểm chứng JavaScript trên browser |
| `npm audit`, cập nhật package và `npm audit fix --engine-strict` không dùng force | Ban đầu 23 cảnh báo có high/critical; cuối còn 12 moderate thuộc chuỗi dependency lint, 0 high/critical; audit fix exit 1 do còn cảnh báo |
| `git status --short --branch` cuối giai đoạn | Native exit 128; vẫn chưa có repository, chưa init/commit |
| Đối chiếu SHA-256 của 35 file đầu vào | Chỉ README/PROGRESS đổi nội dung và bỏ 3 `.gitkeep` ở thư mục đã scaffold; các tài liệu khác, đề gốc, sơ đồ và SQL tham chiếu giữ nguyên |

Giới hạn và các lỗi đã xử lý:

- Restore .NET trong sandbox bị từ chối đọc cấu hình NuGet trong user profile.
  Lệnh xin chạy ngoài sandbox chưa nhận được kết quả thành công; dependency
  assets/lock có trên đĩa và build/test `--no-restore` đã pass. **Chưa xác nhận
  `dotnet restore GiveAid.slnx --locked-mode` hoặc clean restore trên máy mới.**
- npm trong sandbox bị chặn registry/cache; Node build bị `EPERM` khi resolve
  đường dẫn user profile. Cài package, build/lint/test/dev đã chạy thành công
  ngoài sandbox sau quyền công cụ tương ứng. Không coi lỗi sandbox là lỗi source.
- Runner VSTest ban đầu không phù hợp xUnit/MTP; đã chọn MTP trong `global.json`
  và xác minh lệnh `dotnet test --project ...` thật. Không dùng cú pháp positional
  `dotnet test GiveAid.slnx` cho runner này.
- Review phát hiện stylesheet mất dấu phân tách khi reformat; đã thay bằng CSS
  hợp lệ trước build cuối. JSON hỏng đã được đổi sang thông báo tiếng Việt và có test.
- Cảnh báo audit còn lại liên quan `minimatch` trong ESLint/typescript-eslint.
  npm đề xuất force downgrade công cụ; chưa áp dụng thay đổi phá tương thích.
  ESLint 9.39.5 cũng báo hết hỗ trợ. Cần chọn bộ lint được hỗ trợ và tương thích
  trong lần bảo trì dependency kế tiếp; chưa khẳng định audit sạch.
- Đã chuẩn bị Chrome nhưng **người dùng dừng Computer Use bằng Escape** trước
  khi mở ứng dụng. Không tiếp tục thao tác UI; chưa có kiểm tra giao diện trực
  tiếp, mobile viewport hoặc ảnh minh chứng. UI health được kiểm bằng tests mock;
  live HTTP health/CORS/frontend được kiểm riêng bằng curl như bảng trên.
- Đã dừng hai server kiểm tra do nhiệm vụ tạo ra. Chạy lại theo hai terminal trong
  README. Chưa có auth thật, CRUD, email, payment hoặc kiểm thử SQL Server.

DB vẫn **chưa xác minh**; chưa tạo entity/DbContext/migration hoặc gọi SQL.
Giữ 16 bảng nghiệp vụ và Ngos–Partners độc lập; không tự đổi schema/dữ liệu.

### 02 — EF model và database, 2026-11-02

Thực hiện theo `prompts/02-database.md` sau yêu cầu tiếp tục. Đã đọc lại AGENTS,
spec/decisions/architecture/progress, database workflow, DATABASE_REFERENCE và
toàn bộ SQL reference. Git vẫn chưa được khởi tạo (native exit 128).

**Bằng chứng chọn nhánh và DB thực tế**

- Source connection string ban đầu rỗng; chưa có file user-secrets của project
  hoặc tên biến kết nối phù hợp ở Process/User/Machine.
- `sqlcmd -S localhost -E -d master` kết nối chỉ đọc thành công ngoài sandbox,
  trả SQL Server `16.0.1210.3`. Quyền VIEW ANY DATABASE và CREATE ANY DATABASE đều
  bằng 1; truy vấn `sys.databases WHERE name LIKE N'GiveAid%'` không có dòng nào.
  Có đủ bằng chứng chọn Code First cho target mới, không suy đoán từ service.
- Preflight xác nhận `GiveAidDB_Development` chưa tồn tại ngay trước migration.
  EF đã tạo mới DB/collation và áp dụng `20261102131249_InitialCreate`.
  Không chạy SQL init reference, baseline giả, migration Down hoặc DROP DB.
- DB test mới độc lập: `GiveAidDB_Tests_20261102_dc397007`. Không dùng development
  DB để ghi dữ liệu kiểm thử. Giữ DB test sau kiểm chứng để review; không tự drop.
- Kết nối Windows Authentication của development đã lưu bằng user-secrets:
  `ConnectionStrings:GiveAid`, không có mật khẩu SQL hoặc kết nối thật trong source.
  API tiếp tục không mở DB/migrate/seed khi startup hoặc gọi health.

**Source và cấu hình đã tạo/cập nhật**

- `Entities/`: đủ 16 entity, 176 scalar properties; enum backing `byte` theo mã SQL.
  Ngos/Partners không có liên kết. PasswordHash và navigation được JsonIgnore;
  API nghiệp vụ tương lai vẫn phải dùng DTO.
- `Data/GiveAidDbContext.cs` và 16 `Data/Configurations/*Configuration.cs`:
  map schema dbo, identity/singleton, SQL types/length/precision/nullability,
  collation BIN2, tên default/PK/FK/CHECK, NO ACTION và 29 index có filter/include/
  key order tương đương reference. Tắt convention tự tạo thêm index FK.
- `UtcDateTimeConverter` giữ UTC; RowVersion dùng IsRowVersion. Bool/enum có default
  được gửi tường minh khi ghi để false/code không hợp lệ không bị thay bởi default.
- `DatabaseConfiguration` đăng ký DbContext và design-time factory; cấu hình lấy
  từ appsettings/user-secrets/env. Không thêm middleware/endpoint tự migrate.
- `ReferenceDataSeeder` dùng cả UseSeeding/UseAsyncSeeding dưới migration lock;
  chỉ đăng ký khi Development và `Database:SeedReferenceData=true`. Natural key
  làm seed lặp không trùng và giữ nội dung admin đã sửa. Ngày chương trình tính
  tương đối từ UTC lúc seed; không dùng HasData chứa thời gian động trong snapshot.
- Seed tương đương: 9 Causes, 2 Ngos mẫu, 2 Programmes mẫu, 10 ContentPages,
  1 SiteSettings; không seed user/hash/password/donation/payment. User phục vụ
  test dùng PasswordHasher thật và rollback, không tạo tài khoản demo tồn tại.
- `Data/Migrations/20261102131249_InitialCreate*` và model snapshot; SQL export
  `database/exports/GiveAidDB_InitialCreate.sql` được tạo sau khi engine đã pass.
  Export idempotent chỉ có schema/history, không chạy callback seed. Header guard
  dành cho client stop-on-error (`sqlcmd -b`); file SQL reference giữ nguyên.
- Thêm `DataModelTests.cs`, `SchemaReference.cs`, `SqlServerDatabaseTests.cs` trong
  test project hiện có. SQL tests có guard tên `GiveAidDB_Tests_*`, skip có lý do
  nếu thiếu `GIVEAID_SQLSERVER_TEST_CONNECTION`; các phép ghi dùng transaction rollback.
- EF Core SqlServer/Design `10.0.11`; pin transitive PKCS `9.0.21` theo bản vá của
  [Microsoft advisory](https://github.com/advisories/GHSA-846f-f764-76mx).
  Hai NuGet lockfiles được cập nhật. README gốc, database README và Data README
  đã có lệnh chạy/kiểm tra và phân biệt schema export với seed.

**Kết quả đã chạy thật**

| Lệnh/kiểm tra | Kết quả |
| --- | --- |
| Kiểm cấu hình source, user-secrets file tồn tại và tên biến môi trường | Chưa có kết nối ban đầu; không in giá trị secret |
| `sqlcmd` readonly version/quyền/danh sách database/preflight | Exit 0; localhost 16.0.1210.3, target chưa tồn tại |
| `dotnet restore GiveAid.slnx` | Exit 0 sau chạy ngoài sandbox; cảnh báo PKCS ban đầu được vá |
| `dotnet restore GiveAid.slnx --locked-mode` cuối bước | Exit 0; hai project restore thành công, không cảnh báo |
| `dotnet ef migrations add InitialCreate --project backend/GiveAid.Api --output-dir Data/Migrations --no-build` | Exit 0; review được 16 CreateTable, 176 cột, 19 FK, 66 CHECK, 29 index |
| `dotnet ef database update --project backend/GiveAid.Api --no-build`, Development | Exit 0 trên development và test target mới; migration và seed đúng |
| `dotnet build GiveAid.slnx --no-restore` cuối source | Exit 0, 0 warning/0 error |
| `dotnet ef migrations has-pending-model-changes --project backend/GiveAid.Api --no-build` | Exit 0; model hiện tại khớp migration snapshot |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` với test connection | Exit 0; 35/35 pass, 0 fail/skip; SQL Server thật |
| Truy vấn sys.tables/columns/FK/CHECK/index và so sánh test với reference | Đúng 16 bảng nghiệp vụ/176 cột/19 FK/66 CHECK/29 nonclustered index; type/nullability/identity/default names/collation/filter/include/sort và NO ACTION khớp; constraints enabled/trusted |
| Test seed lặp và giữ trang About đã biên tập | Pass, không trùng; thay đổi test rollback |
| SQL negative tests và unique indexes | Pass: XOR Donation/Gallery, amount/currency, enum, unique registration, donation/payment idempotency, một open/success attempt, provider reference theo provider |
| Test UTC/RowVersion/explicit false | Pass: UTC roundtrip, stale writer bị chặn, false không bị DB default true thay thế |
| Kiểm tra DB test sau test | Users=0, Donations=0, PaymentTransactions=0; 2 seed Programmes giữ nguyên |
| `dotnet ef migrations script --idempotent ... --output database/exports/GiveAidDB_InitialCreate.sql` | Exit 0; schema-only export, không ghi đè reference |
| `sqlcmd -b -d <testDB> -i database/exports/GiveAidDB_InitialCreate.sql` | Exit 0 khi chạy lại; script idempotent tương thích engine/test DB đã có migration |
| `dotnet user-secrets set ConnectionStrings:GiveAid ... --project backend/GiveAid.Api` | Exit 0; lưu cấu hình development ngoài source |

**Điều kiện môi trường và giới hạn**

- SQL auth trong sandbox ban đầu lỗi security package/encryption; chạy ngoài
  sandbox kết nối Windows Authentication thành công. NuGet trong sandbox vẫn
  không đọc được cấu hình user profile; restore ngoài sandbox đã pass cả locked mode.
- SqlClient với `TrustServerCertificate=False` bị từ chối bởi chuỗi chứng chỉ SQL
  localhost tự ký. Chỉ các kết nối development/test cục bộ dùng
  `Encrypt=True;TrustServerCertificate=True`; không đổi cài đặt TLS hệ thống/server,
  không đổi mẫu kiểm tra chứng chỉ cho server khác.
- Chưa làm auth/CRUD/financial service/payment/email hoặc UI nghiệp vụ. Các tests
  này chứng minh database constraints/concurrency, không thay validation ownership,
  snapshot amount/đích nhận, state machine và gateway idempotency của bước sau.
- Không sửa frontend trong bước 02 và không thao tác browser. Giới hạn kiểm tra
  giao diện do người dùng dừng Computer Use ở bước 01 vẫn được giữ nguyên.
- Chưa thử clean restore trên máy khác hoặc deployment production. Native SQL
  reference chưa được chạy trực tiếp; schema được tạo bằng EF migration và đã đối chiếu.
- Git chưa init/commit. Không sửa đề gốc/ERD/SQL reference, không thêm Ngos–Partners
  hoặc bảng auth ngoài thiết kế, không xóa dữ liệu/database có sẵn.

### Resume — đối chiếu hiện trạng, 2026-11-02

Người dùng chọn **chỉ đối chiếu và cập nhật tiến độ; chưa triển khai giai đoạn 03**.
Đã đọc lại AGENTS, PROJECT_SPEC, DECISIONS, toàn bộ PROGRESS, prompt resume/03
và đối chiếu source/config thực tế. Chỉ sửa `docs/PROGRESS.md`; không sửa source,
package/lockfile, cấu hình, SQL reference hoặc schema/dữ liệu.

**Source, Git và cấu hình**

- `git status --short --branch` và yêu cầu xem diff tại thư mục đang mở lẫn gốc
  `GiveAid` đều báo `not a git repository`. Chưa có nhánh Git hoặc diff để đánh
  giá sạch/bẩn; không init, commit hay cấu hình danh tính Git. Dùng SHA-256 đối
  chiếu các file dự án trước/sau cập nhật tài liệu.
- Backend có HealthController/HealthService, 16 DbSet/configuration và initial
  migration `20261102131249_InitialCreate`; chưa có auth/JWT, register/login/profile,
  API admin/users hoặc NGO/Cause CRUD. `Program.cs` chưa đăng ký authentication/
  authorization. `User.Role` mặc định User và JsonIgnore PasswordHash chỉ là
  bảo vệ ở model, chưa thay thế được validation/DTO/phân quyền của bước 03.
- Frontend mới có route/layout và trang chờ; `/user`, `/admin` chưa có guard.
  API client chỉ gọi health; chưa có form/API thật cho tài khoản, NGO hay lĩnh vực.
- `appsettings.json` vẫn để connection string rỗng; config Example chỉ có
  placeholder. Kiểm tra user-secrets không in giá trị kết nối xác nhận file tồn
  tại, có key `ConnectionStrings:GiveAid`, target là localhost /
  `GiveAidDB_Development`, Windows Authentication. Không có tên biến môi trường
  GIVEAID/ConnectionStrings/ASPNETCORE_ENVIRONMENT/DOTNET_ENVIRONMENT tại scope
  Process/User/Machine trong lần kiểm tra này.
- SDK/Node/npm hiện tại vẫn là `10.0.303` / `v20.19.5` / `10.8.2`.

**Kiểm chứng mới trong lượt này**

| Lệnh/kiểm tra | Kết quả thực tế |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` | Exit 0; runner báo total 18, succeeded 9, skipped 9, failed 0. Thiếu `GIVEAID_SQLSERVER_TEST_CONNECTION` nên SQL facts/theories bị skip trước khi mở DB; các theory chưa được mở rộng thành từng SQL case |
| `npm run build` tại `frontend` | Exit 0; TypeScript/Vite 7.3.7, 43 modules |
| `npm run lint` tại `frontend` | Exit 0 |
| `npm test` tại `frontend` | Exit 0; 2 test files, 11/11 test pass |
| `sqlcmd -S localhost -E -C -b -l 5 -d master -Q <SELECT version/database>` | Exit 0 ngoài sandbox; engine `16.0.1210.3`, hai DB development/test ONLINE |
| `sqlcmd` cùng server/auth, `-d GiveAidDB_Development` và `-d GiveAidDB_Tests_20261102_dc397007`, chỉ SELECT metadata/history/count | Cả hai exit 0; kết quả chi tiết bên dưới |

Hai DB hiện có đều chứa migration `20261102131249_InitialCreate`, ProductVersion
`10.0.11`; mỗi DB có 16 bảng nghiệp vụ, 176 cột, 19 FK, 66 CHECK và 29 nonclustered
index (không tính EF history). Số CHECK/FK disabled hoặc untrusted đều bằng 0;
Partners có 0 FK đi ra/đi vào. Đây là kiểm tra số lượng/trạng thái hiện tại,
không thay thế đối chiếu đầy đủ type/default/filter/index từng cột của bước 02.

| Dữ liệu đếm chỉ đọc | Development | Test hiện có |
| --- | ---: | ---: |
| Causes | 9 | 9 |
| Ngos | 2 | 2 |
| Programmes | 2 | 2 |
| ContentPages | 10 | 10 |
| SiteSettings | 1 | 1 |
| Users | 0 | 0 |
| Donations | 0 | 0 |
| PaymentTransactions | 0 | 0 |

**Giới hạn và bảo toàn**

- Không chạy SQL integration tests có ghi/rollback; kết quả 35/35 đầy đủ vẫn là
  bằng chứng lịch sử ở bước 02. Không restore/install/audit dependency hoặc chạy
  lại EF model-drift CLI trong lượt này; kết quả tương ứng trước đây không được
  coi là mới kiểm chứng lại.
- Sandbox ban đầu chặn đọc user-secrets và Windows Authentication của SQL;
  lần kiểm tra ngoài sandbox được duyệt đã đọc cấu hình và SELECT thành công.
  Các giá trị false đi kèm lỗi Access denied ban đầu không chứng minh thiếu secret.
  Frontend lint/test cũng cần chạy lại ngoài sandbox do Node EPERM ở user profile.
- Truy vấn metadata đầu tiên lỗi cú pháp do alias `RowCount`; đổi sang `RecordCount`
  rồi chạy lại thành công trên cả hai DB. Các truy vấn đều chỉ đọc.
- Không chạy migration/seed/SQL init, tạo/drop DB hoặc thao tác dữ liệu; giữ Ngos
  và Partners độc lập. Không sửa/lưu lại secrets hay môi trường bền vững.
- Chưa kiểm tra browser/mobile trực tiếp, SMTP/upload, auth/CRUD hoặc nghiệp vụ
  donation/payment. Giới hạn giao diện và audit dependency ở bước 01 vẫn còn.
- Build/test tạo lại output được ignore; đối chiếu hash các file dự án xác nhận
  chỉ `docs/PROGRESS.md` đổi nội dung trong lượt resume.

### 03 — Tài khoản, NGO và lĩnh vực, sau lượt resume

Thực hiện theo prompt 03 sau yêu cầu tiếp tục của người dùng. Đọc lại hướng dẫn,
spec/decisions/progress và kiểm source/config trước sửa. Git vẫn chưa là repository;
không có diff/nhánh Git, không tự init/commit. Lưu manifest SHA-256 và bản gốc các
file được sửa tại `artifacts/phase03/` (ignored) để đối chiếu khi chưa có Git.

**Backend và bảo toàn dữ liệu**

- Thêm `AccountsController`/`AdminUsersController`, `AccountService`, `TokenService`,
  DTO validation và JWT bearer `10.0.11`; cập nhật hai NuGet lockfiles. Register
  mặc định User, từ chối role/field lạ; email normalize và unique index, password
  dùng PasswordHasher thật, hỗ trợ rehash khi cần. Login lỗi chung 401; login/
  register giới hạn 20 request/phút/IP/instance. Không thêm bảng Identity.
- JWT HS256 kiểm issuer/audience/signature/expiry, thời hạn 30 phút. Kiểm lại
  IsActive/Role từ DB mỗi authenticated request. Profile chỉ lấy user từ `sub`,
  không chấp nhận user id/role/email để sửa; RowVersion cũ trả 409. DTO không lộ
  hash/normalized email/navigation; admin list dùng projection không select hash.
- Bootstrap admin là lệnh `--bootstrap-admin` Development riêng, không chạy
  trong startup thường, không promote/ghi đè user đã có. Script
  `scripts/Initialize-DevelopmentAuth.ps1` tạo key qua stdin tới user-secrets;
  tùy chọn `-BootstrapAdmin` hỏi credentials bằng secure prompt, truyền qua env
  tiến trình rồi khôi phục. Không hardcode credentials thật trong source/SQL.
- `DirectoryService` và controllers public/admin cho NGO/Cause: phân trang có
  giới hạn, tìm tên, thứ tự ổn định, slug unique, lỗi 400/401/403/404/409. DELETE
  là ẩn, PUT khôi phục IsActive; bảo toàn FK/dữ liệu. Public không trả inactive;
  NGO detail có endpoint programme thuộc đúng NGO, cause active và status
  Upcoming/Ongoing/Completed, không lộ draft/cancelled. Mô tả plain text, URL
  http/https; không thêm upload/rich HTML của giai đoạn sau.
- Thêm ProblemDetails nghiệp vụ/concurrency/unique, validation tiếng Việt và
  no-store cho API auth/admin. Thiếu signing key hợp lệ: login/register 503 trước
  khi tạo user; health vẫn chạy không cần DB/key.
- Không sửa Entities, EF configurations/migration/snapshot, SQL reference/export,
  sơ đồ hoặc đề gốc; hash các file có sẵn ngoài phạm vi thay đổi vẫn khớp. Không
  tạo/drop DB hoặc gọi migration update/seed. Ngos và Partners tiếp tục độc lập.

**Frontend**

- Thêm register/login/profile, route guard user/admin, header hồ sơ/đăng xuất;
  profile dùng RowVersion và xử lý stale/retry. Session chỉ trong memory, hết hạn/
  401 thì xóa; không lưu bearer token trong localStorage/sessionStorage.
- `/ngos`, `/ngos/:slug`, `/causes`, `/causes/:slug` dùng API thật; NGO detail hiển
  thị programme có phân trang. Admin có list/search/form thêm/sửa/ẩn/khôi phục
  NGO/Cause và danh sách users. Loading/empty/error/retry, validation và CSS
  responsive kế thừa giao diện sẵn có; plain text được escape khi render.
- API client gửi Bearer, timeout/cancel, xử lý 400/401/403/409/429, không xóa phiên
  mới do response 401 của request cũ. Frontend lockfile/dependency giữ nguyên.
- Các màn CMS/programme/partners/donation/email ngoài 03 vẫn là trang chờ; không
  mở rộng sang prompt 04–06 hoặc làm giả dữ liệu/nghiệp vụ.

**Kết quả chạy thật trên source cuối**

| Lệnh/kiểm tra | Kết quả |
| --- | --- |
| `dotnet restore GiveAid.slnx --locked-mode` | Exit 0; restore hai project thành công với JWT đã pin |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet ef migrations has-pending-model-changes --project backend/GiveAid.Api --no-build`, Development | Exit 0; model khớp snapshot, không áp dụng migration |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` với `GIVEAID_SQLSERVER_TEST_CONNECTION` tới DB test hiện có | Exit 0; **47/47 pass, 0 fail/skip**; log cuối ở `artifacts/phase03/backend-tests.log` |
| `npm run build` tại frontend | Exit 0; TypeScript + Vite 7.3.7, 49 modules |
| `npm run lint` | Exit 0 |
| `npm test` | Exit 0; 3 test files, **22/22 pass** |
| `powershell -NoProfile -File scripts/Initialize-DevelopmentAuth.ps1`, chạy hai lần | Exit 0; lần đầu tạo key development, lần sau giữ nguyên; connection vẫn trỏ localhost/GiveAidDB_Development, không tạo admin |
| `dotnet run --project backend/GiveAid.Api --no-build --no-restore --no-launch-profile -- --bootstrap-admin --environment Production` | Bị từ chối đúng bằng InvalidOperationException Development-only, không mở DB/tạo user; không coi native nonzero này là test pass của lệnh bootstrap production |
| `dotnet run --project backend/GiveAid.Api --no-build --no-restore --launch-profile http` | API thật chạy Development ở `http://localhost:5080`; đã dừng sau smoke |
| HTTP health với Origin localhost:5173 | 200, CORS đúng origin |
| HTTP public NGO list `pageSize=1`, detail/programmes và Cause list | 200; list NGO total=2/items=1/pageSize=1; NGO đầu có 1 programme công khai; Causes total=9 |
| HTTP anonymous `/api/auth/me`, `/api/admin/users`, `/api/admin/ngos`, `/api/admin/causes` | Đều 401 |
| HTTP `/api/ngos?page=0`, `/api/ngos?pageSize=51` | Đều 400 |
| SQL SELECT history/schema/count trên cả development và test sau test | Migration vẫn `20261102131249_InitialCreate`/EF 10.0.11; mỗi DB 16 bảng/176 cột/19 FK/66 CHECK/29 NC index; Partners FK=0; dữ liệu mẫu giữ số lượng như trước; Users/Donations/PaymentTransactions=0 |

`Phase03ApiTests.cs` kiểm HTTP thật qua WebApplicationFactory với SQL Server
connection/transaction riêng cho mỗi scenario, rollback khi kết thúc. Bao gồm
invalid/duplicate email/password/role injection, hash, login, 401/403, JWT sai
signature/issuer/audience/expired/subject, khóa user/đổi role, profile ownership và
stale RowVersion, admin bootstrap/rate limit/missing key, nhiều NGO và quan hệ
programme, phân trang/slug/order/soft-delete/khôi phục. Bộ SQL constraint/concurrency
cũ cũng chạy lại. Không dùng InMemory/SQLite để khẳng định hành vi SQL Server.
Rollback giữ dữ liệu test; identity/rowversion counters của SQL Server có thể tăng.

**Lỗi đã phát hiện, giới hạn và cách chạy**

- Lượt đầu 46/47 backend pass: query DTO tham số tên `page` trùng query key Page
  khiến MVC nhận prefix sai và dùng mặc định. Đổi tên tham số thành `query`, giữ
  assertions phân trang và kiểm HTTP thật; bộ cuối 47/47 pass.
- Script PowerShell đầu dùng UTF-8 không BOM có dấu, PowerShell 5 parse sai trước
  khi chạy. Đổi các chuỗi CLI sang ASCII, chạy setup thật và kiểm idempotency.
- Chưa browser/mobile QA trực tiếp, chưa chạy end-to-end trong browser. Frontend
  22 tests dùng mocks; backend integration dùng HTTP TestServer + SQL thật và
  public smoke dùng live Kestrel. Tiếp tục tôn trọng lần người dùng dừng Computer
  Use trước đây, không tự thao tác lại browser trong lượt này.
- Chưa chạy interactive secure prompt `-BootstrapAdmin` với credentials người
  dùng chọn trên development DB. Logic bootstrap đã kiểm qua service/SQL rollback,
  CLI Production guard đã kiểm thật; DB development chưa có tài khoản demo.
- JWT chưa có refresh/token revocation riêng; logout chỉ xóa phiên trình duyệt.
  NGO/Cause không có RowVersion trong schema nên ghi theo lần lưu cuối; không
  thêm schema để mở rộng cơ chế concurrency. Chi tiết trong DECISIONS 17–18.
- Không chạy lại npm audit/clean restore trên máy mới; giới hạn dependency audit
  ở bước 01 vẫn còn. Không gửi email, publish/push/commit hoặc sửa Git identity.
- Hướng chạy và API contract: `docs/AUTH_AND_DIRECTORY.md`; README đã cập nhật.
  Chạy script setup với `-BootstrapAdmin` để tự chọn tài khoản admin, rồi chạy API
  và frontend theo hai terminal. Không chạy lại init/migration cho DB hiện có.

### 04 — Website, programme và CMS, 2026-11-03

Sau yêu cầu tiếp của người dùng, đã đọc lại AGENTS/spec/decisions/progress, prompt
04, source/config và ràng buộc EF. Git vẫn chưa là repository (status exit 128),
không có diff/nhánh để báo sạch/bẩn, không tự init/commit. Lưu manifest/bản gốc
source trước sửa ở `artifacts/phase04/` (ignored). Preflight SELECT xác nhận cả
development và test target cũ có migration `20261102131249_InitialCreate`, mỗi
DB 2 programme, 0 users; giữ nhánh DB hiện có được tạo bằng Code First.

**Backend đã thực hiện**

- `WebsiteDtos.cs`, `ProgrammeService`, `WebsiteContentService`, controllers
  public/admin và helper RowVersion. Không thêm package hoặc generic repository.
  Programme admin tạo/sửa/hủy, DTO validate tên/slug/NGO/Cause, status, lịch UTC,
  currency VND, target decimal(18,2), cửa sổ gây quỹ đủ hai mốc. Chuẩn hóa xuống
  millisecond, từ chối cửa sổ bị co về cùng thời điểm ở datetime2(3).
- Đổi NGO/Cause bị chặn khi có bất kỳ donation nào, cả Pending; check và write
  cùng transaction ngắn, dùng UPDLOCK/HOLDLOCK cho programme/donation range. Không
  gọi dịch vụ ngoài transaction, không đổi schema tài chính hoặc đích donation.
- Public programme chỉ Upcoming/Ongoing/Completed khi NGO/Cause active, có
  filter tên/NGO/Cause/status/acceptsDonations, phân trang/thứ tự ổn định; detail
  đầy đủ, list mô tả tối đa 240 ký tự bằng SQL SUBSTRING. Draft/cancelled/parent
  ẩn không đọc được qua public detail hoặc updates.
- Aggregate SQL chỉ Donations Paid đúng ProgrammeId, sum decimal, distinct
  UserId. Không cộng general cause/Pending; chưa có donation/payment endpoint.
  Target/raised trong JSON là chuỗi decimal, tránh mất chính xác ở JavaScript.
- CMS pages, Partners, TeamMembers, SiteSettings singleton; admin có list/form/
  detail API và thao tác chỉnh sửa. DELETE programme chuyển Cancelled/tắt nhận
  donation; page/update là unpublish; partner/team là ẩn. Không xóa bản ghi/FK.
  Settings PUT create/update singleton, không có thao tác xóa cấu hình.
- Programme updates Progress/Result, author từ token, không cho edit qua URL
  programme khác. Publication time do server đặt; public chỉ IsPublished với
  PublishedAtUtc đã tới. Admin đọc/sửa được draft. Programme/update/page/settings
  dùng RowVersion sẵn có, stale 409; partner/team không có RowVersion nên lần
  lưu cuối có hiệu lực. Lỗi/DTO giữ contract tiếng Việt, admin API kiểm role.
- Nội dung programme/page/update là plain text, không rich HTML; ảnh/logo dùng
  URL http/https. Không tạo uploader hoặc giả vờ có file đã upload.

**Frontend đã thực hiện**

- Home có programme từ API; `/programmes` có filter và pagination, detail có
  lịch, tiền/donor/tỷ lệ thật và timeline. Bộ chọn NGO/Cause có tìm kiếm/phân
  trang, không cắt lựa chọn ở 50 mục đầu. `/donate` giới thiệu programme có cấu
  hình gây quỹ và dẫn tới lĩnh vực, chưa thu tiền/giả lập kết quả thanh toán.
- About và đủ bảy mục con, Help/Contact đọc trang published; Team/Supporters/
  Partners dùng dữ liệu active. SiteSettings cấp tên/logo header, email footer
  và thông tin liên hệ; lưu settings tải lại branding trong phiên hiện tại.
- Admin programme list/new/edit/cancel; update list/form với publish/unpublish;
  CMS page list/form, Partners, TeamMembers và Settings. DTO/guard/API thật,
  loading/empty/error/retry và phục hồi khi stale; DateTime-local đổi UTC khi gửi.
- Tiền giữ dạng chuỗi khi gửi, format phần nguyên bằng BigInt và giữ phần lẻ;
  percentage làm tròn để hiển thị, nhãn không chặn >100%. Nội dung render text
  node, không dangerouslySetInnerHTML. Health monitor chuyển từ Home sang admin
  overview; bỏ các định nghĩa placeholder đã được thay bằng trang thật.
- Giữ giao diện xanh/kem và CSS responsive sẵn có. Chỉ Gallery, donation/payment/
  cộng đồng/email ngoài giai đoạn 04 còn chờ; không làm dữ liệu kết quả giả.

**Kết quả chạy thật trên source cuối**

| Lệnh/kiểm tra | Kết quả |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` với test connection cũ | Exit 0; **55/55 pass, 0 fail/skip**, log cuối `artifacts/phase04/backend-tests.log` |
| `dotnet ef migrations has-pending-model-changes --project backend/GiveAid.Api --no-build`, Development | Exit 0; model khớp snapshot, không áp dụng migration |
| `npm run build` tại frontend | Exit 0; TypeScript/Vite 7.3.7, 53 modules |
| `npm run lint` | Exit 0 |
| `npm test` | Exit 0; 4 test files, **38/38 pass** |
| Live API Kestrel ở localhost:5080, health với Origin localhost:5173 | 200, CORS đúng; đã dừng server thử sau smoke |
| HTTP programme list `pageSize=1&status=Upcoming`, detail và updates | 200; total=2/items=1, RaisedAmount=`0.00` dạng string, donor=0, updates=0 |
| HTTP page about-us / partners / team / settings | 200; About published, Partners/Team=0, SiteName=GIVE-AID đúng dữ liệu hiện có |
| HTTP anonymous admin programmes/pages/partners/team/settings | Đều 401 |
| HTTP programme status Unknown/pageSize=51, page chưa tồn tại | Lần lượt 400/400/404 |
| SELECT history/schema/count hai DB sau tests | Cùng initial migration; mỗi DB 16 bảng nghiệp vụ, 176 cột, 19 FK, 66 CHECK, 29 NC index; Partners FK=0 |
| SELECT số bản ghi | Cả hai giữ 9 Causes/2 Ngos/2 Programmes/10 ContentPages/1 SiteSettings; các bảng nghiệp vụ còn lại đều 0 |

8 SQL facts mới trong `Phase04ApiTests.cs` cộng 47 tests trước: API permissions,
timeline/target/currency/UTC và cửa sổ quá nhỏ, filter/slug, RowVersion stale,
chỉ Paid và distinct nhiều donor, loại quỹ chung, khóa đích với Pending/Paid,
draft/future/parent ẩn, publish/unpublish, cross-programme edit, partner/team
CRUD/ẩn, settings stale. HTTP scenarios dùng TestServer + SQL test transaction
rollback. Một test kiểm nhánh programme tự mở transaction/commit rồi đọc bằng
connection khác, finally xóa đúng dòng test có slug ngẫu nhiên. Test DB giữ dữ
liệu mẫu; identity/rowversion counters có thể tăng, không khẳng định phục hồi.

16 frontend tests mới trong `Website.test.tsx` cộng 22 tests trước: public filter,
funding/timeline, About links và escape nội dung, Contact/settings, retry khi
page chưa công bố, form programme giữ nguyên decimal/đổi UTC, stale 409, page
publish, settings lưu hai lần bằng version mới/cập nhật branding, result update,
role guard; test tiền lớn xác nhận không mất chữ số decimal(18,2).

**Lỗi đã sửa, giới hạn và bảo toàn**

- Backend lượt đầu 52/54: fixture gọi HTTP method không tồn tại (405 hợp lệ) và
  tạo PaidAt trước CreatedAt do DB default chậm hơn test clock (CHECK chặn đúng).
  Sửa fixture theo method thật và thời gian hợp lệ; không nới API quyền hoặc SQL
  constraint để làm test pass. Bộ cuối 55/55 đã chạy lại.
- Frontend ban đầu lỗi đóng/mở option trong JSX; đã sửa trước build cuối. Test
  filter phát hiện label chứa cả search input và select; tách label cho từng
  control rồi kiểm lại thao tác lọc, build/lint và toàn bộ 38 tests pass.
- Live SQL review cho thấy Math.Min trong excerpt có thể kéo mô tả dài về client;
  thay bằng SUBSTRING độ dài cố định được SQL xử lý và chạy lại bộ SQL tests.
- Không sửa Entities, EF configurations/migrations/snapshot, reference/export SQL,
  sơ đồ/đề gốc, package/lockfile, secrets hoặc connection. Không create/drop DB,
  migration update/seed, ghi development data hoặc tự tạo tài khoản admin.
  Source manifest đối chiếu trước/sau trong artifacts; không dùng chat cũ làm
  bằng chứng test mới. Ngos và Partners vẫn độc lập.
- Chưa browser/mobile QA hoặc E2E trong browser; giữ giới hạn lần người dùng dừng
  Computer Use trước đây. Frontend tests là mocks; API smoke trực tiếp và SQL
  tests được ghi riêng. Chưa kiểm payment concurrency/gateway của 05, không suy
  diễn test aggregate/khóa đích thành luồng thanh toán hoàn tất.
- Không chạy install/restore/npm audit ở 04 do dependency không đổi. Giới hạn
  audit/clean restore/production trước đây giữ nguyên. Không gửi email, upload,
  publish/push/commit hoặc cấu hình Git identity.
- Hướng dẫn/API contract: `docs/WEBSITE_AND_CMS.md`; README và DECISIONS 19–21
  đã cập nhật. Chạy API/frontend theo hai terminal; admin bootstrap theo tài liệu
  03 nếu chưa tự chọn tài khoản. Giữ DB đã có, không chạy init/migration lại.

### Resume — chỉ đối chiếu và cập nhật tiến độ, 2026-11-03

Đã đọc AGENTS, PROJECT_SPEC, DECISIONS, toàn bộ PROGRESS và prompt 05 để đối
chiếu phạm vi. Sau khi phát hiện code 05 trên đĩa khác trạng thái tài liệu, hỏi
phạm vi tiếp theo; người dùng chọn chỉ đối chiếu, không hoàn thiện 05 lần này.

**Source, Git và cấu hình thực tế**

- `git status --short` và yêu cầu xem diff tại thư mục ngoài lẫn gốc `GiveAid`
  đều báo `not a git repository` (status exit 128). Không có nhánh/diff để kết
  luận sạch/bẩn; không init/commit. Lưu manifest 158 file và bản PROGRESS trước
  sửa tại `artifacts/resume-20261103/` (không gồm dependencies/build/artifacts).
- So SHA-256 với `artifacts/phase05/before.json`: 9 file cũ đã đổi, 10 file mới,
  không thiếu file baseline. Các thay đổi này đã có trước lượt resume, được giữ
  nguyên; entities, EF configurations/migrations/snapshot, SQL, package/lockfiles
  và tài liệu vẫn khớp baseline 05 trước khi cập nhật PROGRESS lần này.
- Backend có `DonationsController`, `DonationDtos`, `DonationService`,
  `PaymentService`, `FinancialLock`, `MockPaymentGateway`, đăng ký trong Program.
  Source có donation XOR/idempotency/hash, ownership, payment reservation/khóa
  SQL, gateway ngoài transaction, retry/reconcile/cancel, user history và admin
  thống kê. Đây là kết quả đọc source, không phải nghiệm thu toàn bộ nghiệp vụ.
- Frontend có `donations/CreateDonation.tsx`, `DonationPages.tsx`,
  `shared/donations.ts`, routes user/admin và link từ programme/cause. Có form
  thẻ mock, retry/reconcile, lịch sử/thống kê. Chưa có frontend test riêng cho 05.
- Appsettings chung vẫn để connection/JWT rỗng; user-secrets chứa cấu hình
  development đúng localhost/`GiveAidDB_Development`, Windows Authentication,
  có signing key. Không có tên biến GIVEAID/ConnectionStrings/environment override
  ở Process/User/Machine trong lần kiểm tra này. Không sửa secrets/config.
  API startup không gọi migrate/seed; hook seed Development chỉ dành cho lệnh
  migration/initialization. Partner entity/config/UI không có liên kết NGO.

**Kiểm chứng mới trong lượt này**

| Lệnh/kiểm tra | Kết quả thực tế |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress`, chủ động bỏ test connection trong process và khôi phục sau lệnh | Exit 0; total 49, **15 pass, 34 skip, 0 fail**; SQL tests skip trước khi kết nối, không chạy ghi/rollback/cleanup DB |
| `npm run build` tại frontend | Exit 0; TypeScript/Vite 7.3.7, 56 modules |
| `npm run lint` | Exit 0 sau chạy ngoài sandbox |
| `npm test` | Exit 0 sau chạy ngoài sandbox; 4 test files, **38/38 pass** |
| Đọc metadata user-secrets, không xuất connection string/key | Xác nhận target/auth/key configured; lần sandbox bị Access denied, lần ngoài sandbox thành công |
| `sqlcmd -S localhost -E -C -b -l 5 -t 10 -d <development hoặc test> -i artifacts/resume-20261103/readonly-check.sql` | Cả hai exit 0, chỉ SELECT; log `development-select.log` và `test-select.log` cùng thư mục artifacts |

Cả hai DB ở engine `16.0.1210.3`, migration `20261102131249_InitialCreate`/EF
`10.0.11`; mỗi DB 16 bảng nghiệp vụ, 176 cột, 19 FK, 66 CHECK, 29 nonclustered
index. Không FK/CHECK disabled hoặc untrusted; Partners FK=0. Đếm từng bảng:
Causes=9, Ngos=2, Programmes=2, ContentPages=10, SiteSettings=1; 11 bảng khác=0,
bao gồm Users/Donations/PaymentTransactions. Đây là đối chiếu metadata/count,
không thay cho SQL financial/concurrency tests hoặc kiểm tra toàn bộ nội dung.

**Bằng chứng lịch sử, giới hạn và bảo toàn**

- Log 05 có sẵn ghi 70/70 pass, 0 skip. Source test 05 có 10 SQL facts + theory
  5 case (15 trường hợp), guard DB `GiveAidDB_Tests_*`, tạo dữ liệu commit thật
  qua HTTP rồi cleanup theo tag ngẫu nhiên. Không chạy lại các case này vì lượt
  hiện tại chỉ đối chiếu; không suy diễn log cũ thành kết quả trên source mới.
- Lint/test sandbox và thử Node trực tiếp bị `EPERM lstat C:\Users\adsvi` trước
  khi chạy suite; chạy ngoài sandbox đã pass. Script đọc metadata ban đầu gặp
  lỗi PowerShell adapter của SqlConnectionStringBuilder; dùng setter/getter .NET
  rồi xác nhận thành công, không đổi cấu hình hay xuất secret.
- Chưa chạy live Kestrel/browser/mobile/E2E, EF model-drift CLI, restore/install/
  audit dependency, SMTP/upload. Không tạo admin, migration/seed/init, create/drop
  DB, ghi dữ liệu, gửi email, publish/push/commit hoặc sửa source/dependencies.
- Chỉ cập nhật `docs/PROGRESS.md` trong các file dự án; artifacts chứa bản trước
  và bằng chứng đối chiếu. Giữ toàn bộ code 05 có sẵn, dữ liệu và nhánh DB hiện có.

### 05 — Hoàn thiện donation/payment trên code hiện có, 2026-11-03

Người dùng yêu cầu tiếp tục sau đề xuất ở lượt resume; thực hiện đúng
`prompts/05-donations-payments.md`, không chuyển sang 06. Đọc lại AGENTS/spec/
decisions/progress, prompt, source/config và constraints thực tế trước sửa.
Git status vẫn exit 128, không có repository/diff. Manifest 158 file và bản gốc
các file liên quan ở `artifacts/phase05-completion-20261103/` trước khi thay đổi.

**Phần có sẵn đã review và kiểm chứng lại**

- Backend có donation create/list/detail/cancel, user ownership và admin lookup/
  statistics; DTO input từ chối field lạ, XOR, amount dương decimal(18,2), VND,
  message/anonymity và idempotency hash. Long Id/money trả string. Transaction
  application lock theo user/key bảo vệ double-click create, hash khác trả 409.
- Payment reserve theo thứ tự target rồi donation, kiểm amount/currency/owner/
  expiry/trạng thái; commit attempt trước gọi gateway ngoài transaction. Apply
  khóa donation, kiểm snapshot/result/reference rồi cập nhật payment + Paid cùng
  transaction ngắn. Replay/duplicate reconcile không tạo thêm lần thành công.
- Mock chỉ bốn thẻ mẫu, validate holder/number/Luhn/expiry/CVV/Credit–Debit ở server;
  chỉ brand/last4 được lưu, không raw PAN/CVV/holder. Recovery từ reservation đã
  commit hoạt động với server khác, không lệ thuộc process mutex hoặc raw card.
- Failed retry trên donation cũ với key mới. Unknown/mismatch/timeout giữ attempt
  mở; chặn retry/hủy/expiry, đối soát thủ công bằng body rỗng qua server. Attempt
  hợp lệ đã mở có thể settle sau hạn/cửa sổ đóng. Không có API client đặt Paid.
- Programme aggregate chỉ Paid đúng ProgrammeId, distinct UserId, không cộng quỹ
  chung/Failed/Pending. UI hiển thị phần trăm >100%; không tự đóng khi đạt mục tiêu.

**Thay đổi trong lượt này**

- Thêm `frontend/src/donations/Donations.test.tsx`: 23 case tích hợp routes/forms
  với HTTP mocks, dùng bigint Id vượt ngưỡng số nguyên an toàn của JavaScript và
  số tiền decimal tối đa để kiểm không mất chữ số. Bao gồm guard, XOR/preset/
  đổi target, input tiền, giữ key khi mất phản hồi, explicit new intent, xóa ô thẻ,
  không lưu storage, server quyết định Paid, failed retry, unknown/reconcile,
  cancellation, search/pagination, admin statistics và tỷ lệ >100%.
- Regression test ban đầu phát hiện khi chuyển trực tiếp giữa hai khoản Failed,
  readyCount/paymentKey vẫn thuộc component cũ nên bỏ qua xác nhận retry cho
  khoản mới. Sửa `DonationPages.tsx` để nội dung checkout có key theo donation Id
  và mode user/admin; reset intent/notice/retry khi đổi khoản. Không thay chính
  sách server hoặc schema để làm test pass.
- Thêm SQL fact `Funding_CountsPaidDistinctDonorsAndSettlesAnOpenAttemptAfterExpiry`
  trong `Phase05PaymentTests.cs`: cùng donor trả nhiều donation, Failed từ donor
  khác, general cause và Processing không cộng vào tổng; vượt mục tiêu vẫn đúng,
  attempt đang mở settle sau hai ngày mà không đổi đích/số tiền hay tạo attempt mới.
- Thêm `docs/DONATIONS_AND_PAYMENTS.md`: API/DTO/status/error, thẻ mẫu, chạy thử,
  idempotency/recovery và giới hạn. README cập nhật tính năng, lệnh và test safety;
  DECISIONS 22–24 ghi hành vi đã kiểm. Không thêm dependency/abstraction/schema.

**Kết quả chạy mới trên source cuối**

| Lệnh/kiểm tra | Kết quả thực tế |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` với test connection hiện có trong process | Exit 0; **71/71 pass, 0 fail/skip**, gồm 55 case trước + 16 case 05; log `artifacts/phase05-completion-20261103/final-backend-tests.log` |
| `dotnet ef migrations has-pending-model-changes --project backend/GiveAid.Api --no-build`, Development | Exit 0; model khớp snapshot, không áp dụng migration |
| `npm run build` tại frontend | Exit 0; TypeScript/Vite 7.3.7, 56 modules |
| `npm run lint` | Exit 0 |
| `npm test` | Exit 0; **5 test files, 61/61 pass**, gồm 38 case trước + 23 case 05 |
| Kestrel tạm `localhost:5085`, GET health với Origin `localhost:5173` | 200; CORS đúng, server do lượt này tạo đã dừng sau smoke |
| GET donations/admin donations/admin statistics không token | 401 cả ba, không lộ dữ liệu |
| GET programmes `pageSize=1` | 200; total=2/items=1, raisedAmount=`0.00` dạng string |
| SELECT trước/sau hai DB | Cùng initial migration/EF 10.0.11; mỗi DB 16 bảng/176 cột/19 FK/66 CHECK/29 NC index; Partners FK=0, FK/CHECK enabled/trusted; số bản ghi từng bảng giữ nguyên |

Trước khi bổ sung tests, bộ SQL hiện có cũng đã chạy lại **70/70 pass, 0 skip**
trong lượt này. Lượt frontend mới đầu có 21/22 pass, một lỗi regression nêu trên;
sau sửa và thêm case >100%, toàn bộ 61 tests pass. Không dùng kết quả cũ trong chat
hoặc log phase05 trước resume làm bằng chứng mới.

**Dữ liệu, giới hạn và hướng chạy**

- User-secrets được đọc chỉ để xác nhận target development/JWT và suy ra connection
  test bằng cách thay catalog trong bộ nhớ. Test connection được set trong process
  rồi khôi phục; không đổi secret/connection bền vững. SQL tests guard tên test DB,
  race scenarios commit/cleanup đúng tag ngẫu nhiên; các tests cũ chủ yếu rollback,
  có kiểm seed idempotency trong transaction test. Không seed lại development.
- SELECT sau test: cả hai DB Causes=9, Ngos=2, Programmes=2, ContentPages=10,
  SiteSettings=1; mọi bảng nghiệp vụ còn lại=0, gồm Users/Donations/PaymentTransactions.
  Không khẳng định identity/rowversion counters được phục hồi sau tests.
- Không sửa production backend services/controllers/DTOs hiện có, Entities, EF
  configurations/migrations/snapshot, SQL reference/export, package/lockfile,
  secrets, sơ đồ hay đề gốc. Không create/drop DB, migration update/SQL init,
  tạo admin development, gửi email, upload, publish/push/commit hoặc sửa Git identity.
- Lệnh dùng user-secrets/SQL Windows Auth và Node chạy ngoài sandbox theo quyền
  công cụ để tránh giới hạn đã kiểm ở lượt trước. Không install/restore/npm audit
  lần này vì dependency không đổi; giới hạn audit/clean restore/production giữ nguyên.
- Chưa browser/mobile QA hoặc E2E thật trong browser; không tiếp tục UI sau lần
  người dùng đã dừng Computer Use. Frontend tests là mocks; SQL HTTP tests và
  live public/permission smoke được ghi riêng. Chưa gateway thật/polling worker,
  refund/giải ngân/recurring donation hoặc chức năng 06.
- Chạy API/frontend bằng hai terminal trong README, đăng ký User khi tự thử,
  admin bootstrap chỉ khi người dùng chọn tài khoản. Thẻ mẫu và hợp đồng trong
  `docs/DONATIONS_AND_PAYMENTS.md`; giữ nguyên DB hiện có, không init/migration lại.

### 06 — Cộng đồng, gallery và email capture local, 2026-11-03

Thực hiện sau yêu cầu tiếp tục, đúng prompt 06. Đọc lại AGENTS/spec/decisions/
progress, prompt, entities/configurations, source/UI/config hiện có trước sửa.
Git vẫn không phải repository (status exit 128), không có Git diff/nhánh để báo
sạch/bẩn, không init/commit. Manifest 160 file và bản source trước sửa được giữ
ở `artifacts/phase06/source-before/` cùng `before.json`.

**Backend và dữ liệu**

- `CommunityDtos.cs`, `CommunityControllers.cs`, services Registration/
  SupportQuery/Invitation/Gallery; đăng ký DI, worker Email mặc định tắt. Input
  JSON từ chối field lạ, DTO scope owner/admin và no-store, validation tiếng Việt,
  pagination/thứ tự ổn định. Không serialize entity hoặc navigation nhạy cảm.
- Interest chỉ programme visible, Upcoming/Ongoing và chưa kết thúc; độc lập
  donation window. Transaction khóa programme giữ unique row/user/programme.
  Double-click Pending cùng message trả hàng cũ, reapply Cancelled cần RowVersion,
  reset review và giữ Id/ngày gốc. Không tự ghi đè Approved/Rejected. Admin reviewer
  lấy từ token; User hủy Pending/Approved. Stale update 409.
- SupportQueries/Replies giữ original và lịch sử, owner/admin mới đọc/phản hồi.
  Closed chặn reply; user follow-up mở Open, admin reply InProgress; admin đổi
  trạng thái với RowVersion. Root write và reply chung transaction, buộc update
  root kể cả cùng timestamp để không lọt stale writer. List excerpt bằng SQL.
- Invitation quota bền vững 5/user/giờ, duplicate recipient/programme trong 10 phút
  bị chặn bằng DB application lock. Recipient/email/message/optional programme
  validate; worker kiểm lại sender/parent trước gửi. Pending/Sending/Sent/Failed
  theo enum cũ, SQL claim row/lease 2 phút, SMTP ngoài transaction, tối đa 3 lượt,
  backoff 1/5 phút. Mất lease chuyển failure chưa rõ, chỉ retry sau kiểm capture;
  không tự resend unknown, không hứa exactly-once giữa SMTP và DB.
- `SmtpInvitationMailer` chỉ SMTP loopback, mặc định Email.Enabled=false; chỉ Sent
  sau SMTP chấp nhận DATA, lỗi provider được che bằng thông báo cố định. Không
  lưu/log SMTP password/provider exception. Worker opt-in chạy mỗi 5 giây, không
  tự migrate/seed. Không có thao tác client tùy ý đặt Sent.
- Upload đúng owner XOR programme/update, PNG/JPEG <=5 MB và <=4096 mỗi chiều;
  kiểm MIME/đuôi/chunks/CRC/zlib hoặc JPEG frame/scan markers, từ chối active formats,
  spoof/truncated/append/oversize. Dùng filename GUID, lưu ngoài wwwroot, không lấy
  đường dẫn từ tên client. Bù xóa file mới khi DB save lỗi; giữ file sau metadata
  commit nếu response lỗi. Metadata caption/order theo lần ghi cuối vì schema
  không có RowVersion; owner không đổi. Delete là admin action rõ ràng, xóa row
  rồi managed file, có thể cần cleanup orphan nếu filesystem lỗi/crash.
- Public listing **và URL bytes** đều kiểm publication/time/parent. Draft/future/
  unpublish/NGO ẩn không lộ bytes; admin được xem qua bearer fetch. File response
  no-store, nosniff và sandbox CSP. Không static-serve thư mục upload.

**Frontend và công cụ chạy thử**

- Thay các trang chờ bằng registrations, queries/detail, invitations và gallery;
  thêm admin nav/routes tương ứng. Programme detail có interest/invite links và
  gallery gồm ảnh programme cùng updates đủ điều kiện. Selector có search/paging;
  interest chặn programme đã kết thúc cả UI và API. Không có dữ liệu kết quả giả.
- Conversation có original/history, status admin, reply form giữ draft khi stale
  rồi tải version mới. Invitations hiển thị trạng thái từ server, retry chỉ khi
  đủ điều kiện, refresh thủ công. Gallery upload multipart, chọn đúng programme/
  update, sửa caption/order, xóa có xác nhận; preview draft qua bearer/blob trong
  memory rồi revoke, không đưa token vào URL hoặc public hóa files.
- API client giữ multipart boundary do browser tạo, hỗ trợ blob qua cùng cơ chế
  auth/timeout/error. Test mới phát hiện lỗi 429 cũ luôn bảo chờ một phút, không
  đúng quota invitation theo giờ; đã sửa để giữ thông báo thực từ server. Tách
  hook action ra file riêng để hết cảnh báo Fast Refresh; sửa dấu đóng CSS grid.
- `scripts/Start-LocalEmailCapture.ps1`: bind 127.0.0.1, mặc định port 1025, lưu
  `.eml` tên GUID dưới artifacts/email-capture, không relay. Mode `-Port 1026 -Once`
  đã chạy thực với Net.Mail.SmtpClient và địa chỉ tổng hợp `.invalid`: SMTP accepted,
  file 301 bytes, cả client/capture exit 0 rồi tự dừng. Không sửa user-secrets.
- Tài liệu API/policy/SMTP/storage/backup: `docs/COMMUNITY_AND_MEDIA.md`; README và
  DECISIONS 25–28 cập nhật. Backup phải có cả DB và bytes trong Storage:RootPath.

**Kiểm chứng mới trên source cuối**

| Lệnh/kiểm tra | Kết quả thực tế |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` với SQL test connection trong process | Exit 0; **88/88 pass, 0 fail/skip** (71 case trước + 17 case 06); log `artifacts/phase06/reviewed-final-backend-tests.log` |
| `dotnet ef migrations has-pending-model-changes --project backend/GiveAid.Api --no-build`, Development | Exit 0; model khớp snapshot, không áp dụng migration |
| `npm run build` | Exit 0; TypeScript/Vite 7.3.7, 63 modules |
| `npm run lint` | Exit 0; không warning/error |
| `npm test` | Exit 0; **6 files, 85/85 pass** (61 case trước + 24 case 06) |
| Local TCP SMTP capture trong SQL tests | SMTP 250/550 kiểm Sending trước ACK và Sent/Failed sau ACK; có `.eml` tổng hợp trong artifacts/phase06 |
| Script capture `-Port 1026 -Once` + SMTP client loopback | Hai process exit 0; thư tổng hợp ghi thật dưới artifacts/email-capture, 301 bytes; không relay |
| Kestrel tạm localhost:5086, Email.Enabled=false; HTTP Origin localhost:5173 | Health/gallery 200/CORS đúng; gallery count=0; invalid page 400, missing image 404; private user/admin routes 06 401; đã dừng và xác nhận không còn listener |
| SELECT metadata/history/count hai DB trước/sau | Giữ migration InitialCreate/EF 10.0.11, 16 bảng/176 cột/19 FK/66 CHECK/29 NC index, Partners FK=0, constraints trusted/enabled; số bản ghi từng bảng giữ nguyên |

17 backend case mới gồm 15 case SQL/SMTP/filesystem và 2 case chặn adapter tắt/
host ngoài không cần DB. SQL cases dùng test target guard cũ, HTTP connections
commit thật cho concurrency/queue, cleanup chỉ parent/user có tag ngẫu nhiên,
file bytes trong thư mục temp riêng được kiểm prefix và dọn không recursive.
Kiểm cả hai writers cùng RowVersion/time, quyền user/admin, reapply một hàng,
quota race, retry/lease/parent visibility, public/draft bytes và compensation.
Frontend 24 cases là mocks, không được coi là E2E browser.

Lượt backend đầu 85/85 pass trước khi bổ sung SMTP rejection/auth/hidden parent;
bộ cuối 88/88 đã chạy lại sau review JPEG headers. Frontend mới đầu 22/23 pass do
regression thông báo 429 nêu trên; sau sửa và thêm case closed programme, toàn bộ
85/85 pass. Không nới quyền/constraint/schema để làm tests pass.

**Bảo toàn và giới hạn**

- Không sửa Entities, EF configurations/migration/snapshot, SQL reference/export,
  package/lockfiles, secrets/connection hoặc tài liệu gốc/sơ đồ. Không create/drop
  DB, migration update/SQL init, seed lại development, tạo admin development,
  gửi email ra ngoài, publish/push/commit hoặc cấu hình Git identity.
- SELECT sau tests: cả hai DB 9 Causes/2 Ngos/2 Programmes/10 ContentPages/1
  SiteSettings; mọi bảng khác=0, gồm registrations/queries/replies/invitations/
  gallery/users/donations/payments. Test identity/rowversion counters có thể tăng;
  không tuyên bố khôi phục counters hoặc đã backup/restore toàn bộ DB/files.
- SMTP/local capture test chỉ dữ liệu tổng hợp; không bật worker trên DB development
  hoặc gửi lời mời từ dữ liệu user thật trong lượt này. Hành vi dispatcher+adapter
  được kiểm SQL/TCP; chu kỳ worker khi người dùng bật runtime còn cần QA khi tự thử.
- Chưa browser/mobile/E2E thật; giữ việc người dùng đã dừng Computer Use, không tự
  mở browser lại. Không install/restore/audit dependency vì không đổi package;
  giới hạn audit, clean restore và production trước đây giữ nguyên. Email thực,
  image re-encoding/resize, backup/restore hoặc automatic orphan sweep chưa làm.
- Hướng chạy API/frontend giữ hai terminal trong README. Khi thử email thêm terminal
  capture và env Email__Enabled/Host/Port theo tài liệu, xóa env sau thử; không
  đổi connection development sang test và không chạy init/migration lại.

### 07 — CLI/API tích hợp đã kiểm, browser bị công cụ dừng, 2026-11-03

Người dùng yêu cầu tiếp tục và chọn kiểm cả browser desktop/mobile trên test DB
riêng. Đã đọc lại hướng dẫn/prompt/source/config; lưu manifest 179 file và bản
source gốc ở `artifacts/phase07/`. Git vẫn chưa là repository; không init/commit.

- Thêm `Phase07IntegrationTests.cs`: Admin tạo NGO/Cause/programme qua HTTP API,
  User thanh toán 100.25, khoản 50.50 Failed rồi retry, thêm general cause 25;
  programme chỉ cộng 150.75/distinct donor=1, history đúng owner, wrong owner 404,
  User admin route 403, anonymous 401. Admin tạo Result draft rồi publish bằng
  version; public chỉ thấy sau publish. Statistics tách programme/general cause.
  Cleanup chỉ children/đích theo slug ngẫu nhiên của scenario và user tag riêng.
- Kiểm mới: `dotnet build GiveAid.slnx --no-restore` exit 0, 0 warning/error;
  `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build
  --no-restore --no-progress` với test connection exit 0, **89/89 pass, 0 skip**;
  log `artifacts/phase07/integration-backend-tests.log`. Frontend `npm run build`,
  `npm run lint`, `npm test` exit 0; 63 modules, 6 files/**85/85 pass**. Không
  suy diễn HTTP mocks hoặc API workflow thành E2E browser.
- SELECT trước/sau cả hai DB: migration/schema/count giữ như bảng ở trên;
  Users/Donations/Payments/Community/Gallery đều 0, seeds giữ nguyên. Không sửa
  connection/secrets/schema/dependency hoặc tạo lại DB. Không chạy EF model drift,
  restore/install/audit lại; không chuyển bằng chứng lịch sử thành kết quả mới.
- Browser inventory trả `The browser access host is unavailable`. Dùng skill
  Computer Use để chọn Chrome Windows làm đường thay thế; trước khi có input,
  runtime tự dừng turn vì không xác định URL browser đủ chắc chắn để enforce policy.
  Đã dừng mọi UI input; không bypass, không mở QA window/server hoặc browser account
  fixtures. Đây là giới hạn công cụ, không phải người dùng rút ủy quyền QA.
- `docs/TEST_REPORT.md` ghi R01–R15/E01–E03, nguồn/test liên quan, kết quả mới,
  giới hạn và bước khôi phục. Không có ảnh hoặc số liệu QA browser giả. Chưa sửa
  production source, tạo demo admin development, gửi email ra ngoài hoặc push/publish.

### Resume 07 — thử khôi phục browser và bảo toàn hiện trạng, 2026-11-03

Đọc AGENTS/spec/decisions/progress/prompt 07; đối chiếu source/config và manifest
`artifacts/phase07-browser/before.json`: không phát hiện file trong manifest đổi
nội dung trước sửa. Git tại workspace và gốc GiveAid đều không phải repository;
không có Git diff/nhánh để kết luận sạch/bẩn. Manifest hiện trạng và bản tài liệu
trước sửa ở `artifacts/phase07-browser/resume/`.

- `dotnet build GiveAid.slnx --no-restore`: exit 0, 0 warning/0 error. Không chạy
  lại tests; 89 backend/85 frontend pass ở trên là kết quả bộ đầy đủ trước resume.
- Script kiểm DB đã review chạy với `-LogPrefix resume-before` và `resume-after`:
  cả hai exit 0. Hai DB giữ engine 16.0.1210.3, InitialCreate/EF 10.0.11,
  16 bảng/176 cột/19 FK/66 CHECK/29 NC index, Partners FK=0; constraints trusted/
  enabled. Logs `artifacts/phase07-browser/resume-{before,after}-*.log`.
- Test DB có sẵn một Admin active mang email tag
  `qa07-3f953b62cf0f4e428bc8f162fa578c26`, khớp session.json cũ; chỉ đọc xác nhận,
  không sửa/xóa/reset password hay tái sử dụng để đăng nhập. Development Users=0.
- Tạo session mới `qa07-710025a40da04016bf54e76f21847bc0` bằng
  `scripts/Browser-QaSession.ps1 -Mode StartApi -SessionFile artifacts/phase07-browser/resume/session.json`.
  Guard đúng test DB hiện có, bootstrap đúng một admin tổng hợp mới, JWT ngẫu nhiên
  chỉ trong process, seed/email tắt. API listen localhost:5087; Vite listen
  localhost:5174 với VITE_API_BASE_URL=http://localhost:5087. Không chạy Prepare,
  không tạo User/Other, NGO/programme/donation/result cho phiên này.
- Browser inventory vẫn báo `The browser access host is unavailable`. Computer Use
  mở Chrome bằng executable đã xác minh, chọn Guest qua screenshot sau lỗi
  `coordinate input geometry is unavailable`, lấy lại binding khi cửa sổ thay đổi.
  Quan sát được Guest/new tab và trang lỗi kết nối localhost:5174 trước khi server
  chạy. Sau khi server chạy, reload rồi yêu cầu quan sát thì runtime trả:
  `Computer Use has been stopped for this turn because it could not determine
  the current browser URL on Windows with enough confidence to enforce policy.`
  Dừng mọi UI input; không đổi công nghệ để bypass. API có SELECT public sau reload,
  nhưng không đủ bằng chứng giao diện render hoặc E2E. Không tạo ảnh QA giả.
- Dừng hai process server đã tạo; xác nhận không còn listener 5087/5174.
  Script Cleanup với đúng SessionFile mới exit 0, CleanedUp=true; chỉ dọn session
  mới. SELECT sau cleanup giữ nguyên số bản ghi của baseline mới: test Users=1,
  development Users=0, các seeds và bảng khác như trước. Admin QA cũ còn nguyên.
  Identity/rowversion counters có thể tăng; không tuyên bố phục hồi counters.
- Script bị ExecutionPolicy chặn ở lần gọi trực tiếp; chạy process PowerShell
  `-NoProfile -ExecutionPolicy Bypass -File`, không sửa policy bền vững. Sandbox
  chặn đọc user-secrets và Node lstat user profile; các lệnh cần thiết chạy lại
  ngoài sandbox qua công cụ được duyệt. Không in/lưu giá trị secret development.

Chỉ cập nhật PROGRESS/TEST_REPORT và evidence ignored; production source, configs,
schema, SQL reference, lockfiles, dữ liệu development và secrets giữ nguyên.
Không create/drop/migrate/init DB, gửi email, publish/push/commit hoặc chuyển 08.
07 vẫn chưa hoàn tất; blocker là xác định URL của Computer Use, không phải thiếu
ủy quyền browser. Chrome Guest do lượt này mở chưa được đóng vì runtime dừng UI.

### Resume 07 lần 2 — sửa lỗi NGO qua browser, 2026-11-03

Người dùng yêu cầu tiếp tục. Đọc lại hướng dẫn/đặc tả/quyết định/tiến độ/prompt 07,
kiểm source/config và Git. Chưa có repository; đối chiếu manifest trước resume
chỉ có hai tài liệu đã sửa ở lượt trước, source/config không đổi. Manifest mới,
bản tài liệu trước sửa, source-before và diff từng file được lưu ở
`artifacts/phase07-browser/resume2/`; source-before đối chiếu SHA-256 khớp baseline
trước khi dùng làm bằng chứng diff. Không init/commit hay đổi Git identity.

**Browser thực tế và lỗi đã sửa**

- Browser provider vẫn không khả dụng, nhưng lần này Computer Use đọc được URL
  `http://localhost:5174/` và screenshot Chrome Guest đang mở. Trang chủ có thông
  báo không kết nối được API và nút Thử lại, không phải dữ liệu thành công giả.
- Kiểm DB chỉ đọc trước chạy; tạo session riêng
  `qa07-5182ea7687834c48a7f24290f4cd3e43` bằng Browser-QaSession, API 5087/Vite 5174
  trỏ test DB hiện có, seed/email tắt. Chỉ bootstrap admin tổng hợp mới; không dùng
  tài khoản QA cũ hoặc tạo tài khoản development. Không chạy Prepare.
- Click Thử lại tải được hai programme seed và tiền/donor=0. Đăng nhập admin mới
  qua form thật, thấy khu vực thành viên, đi sang quản trị; xem health và NGO list.
- Tạo NGO chỉ có name/slug/description, để email liên hệ tùy chọn trống: UI trả
  `Email chưa hợp lệ hoặc dài quá 254 ký tự.` Đối chiếu frontend payload gửi `""`,
  trong khi `[EmailAddress]` của DTO cho phép null; service đã chuẩn hóa optional.
  Sửa riêng payload NGO trong DirectoryPages.tsx thành trim/email hoặc null,
  dùng chung create/update, không nới API validator hay đổi schema.
- Tăng assertion của case create NGO hiện có trong App.test.tsx để kiểm email
  null. Chạy trước sửa source: 12/13 pass, đúng 1 fail `expected '' to be null`.
  Sau sửa chạy toàn bộ frontend tests: 6 files, 85/85 pass; lint/build exit 0,
  63 modules. Logs thật ở resume2/frontend-{tests,lint,build}.log.
- Qua browser thử Lưu lại form đã giữ nguyên dữ liệu: NGO mới xuất hiện công khai
  trong admin list (3 NGO tổng cộng, NGO mới Id=206). Đây là kiểm UI/API/SQL thực,
  không phải frontend mocks. Không thay seeds hoặc Partners.
- Khi mở danh sách programme, `get_window_state` timeout. Refresh listWindows,
  chọn lại đúng window rồi getApp vẫn timeout cùng lỗi. Dừng UI theo recovery
  của skill; không thử input/bypass sau lần khôi phục thất bại. Không tạo programme,
  donation, result, User/Other hoặc ảnh gallery; chưa chạy mobile/E2E đầy đủ.
  Một số AX trả state cũ ngay sau navigation; chỉ dùng state đã quan sát lại để
  kết luận kết quả. Không sửa menu dựa trên href cũ trong AX khi source/refresh
  xác nhận href quản trị đúng.

**Bảo toàn, kiểm chứng và giới hạn**

- Dừng đúng hai server mới; xác nhận không có listener 5087/5174. Cleanup chỉ
  session mới exit 0, CleanedUp=true; xóa admin/NGO mới theo đúng tag. Chrome Guest
  còn mở vì helper quan sát không phục hồi được.
- SELECT trước/sau logs `artifacts/phase07-browser/resume2-{before,after}-*.log`
  khớp hoàn toàn cho từng DB: development Users=0, test Users=1/admin QA cũ;
  2 Ngos/9 Causes/2 Programmes/10 ContentPages/1 SiteSettings, các bảng khác=0.
  Giữ InitialCreate/EF 10.0.11, 16 bảng/176 cột/19 FK/66 CHECK/29 NC index,
  Partners FK=0; constraints enabled/trusted. Không khẳng định phục hồi counters.
- Chỉ sửa hai file frontend nêu trên và PROGRESS/TEST_REPORT, thêm evidence ignored.
  Không đổi backend, secret/config bền vững, connection, package/lockfiles, SQL,
  entities/migration/schema; không init/create/drop/seed DB, gửi email hoặc publish.
- Không chạy lại backend build/tests ở lượt này vì chỉ sửa frontend; 89 backend
  pass là bằng chứng bộ 07 trước, không đổi thành kết quả mới. Desktop mới kiểm
  một phần, loading/empty/native validation các trang khác, mobile và E2E còn lại
  chưa được nghiệm thu. Hướng chạy bình thường giữ trong README, không dùng lại
  session CleanedUp=true; phiên QA kế tiếp cần SessionFile mới.

### Khắc phục thông báo mất kết nối khi người dùng mở website, 2026-11-03

- Người dùng báo `Chưa kết nối được máy chủ. Vui lòng thử lại.` Kiểm source API
  client, launch profile, Vite/env examples và cấu hình thật: frontend mặc định
  gọi localhost:5080, API profile http dùng đúng cổng đó; chưa có .env.local.
  Git vẫn không phải repository. Không thay production source/config để che lỗi.
- Kiểm ngoài sandbox xác nhận không có listener trên 5080/5087/5173/5174;
  MSSQLSERVER Running. Hai server QA trước đã dừng sau cleanup, tab cũ còn mở nên
  không còn API nhận request. Đây là nguyên nhân runtime, không phải DB cần tạo lại.
- Khởi chạy background Hidden API bằng `dotnet run --project backend/GiveAid.Api
  --no-build --no-restore --launch-profile http`, frontend bằng Node/Vite trên
  localhost:5173, strictPort, VITE_API_BASE_URL=http://localhost:5080 trong process.
  Email/seed tắt qua env của process, khôi phục env của shell sau launch. Không
  thay secret/connection/config bền vững, bootstrap user, migrate/init hoặc seed DB.
- Kiểm mới: health/programmes?pageSize=1/ngos?pageSize=1/settings đều HTTP 200;
  health ok, programmes/ngos total=2. API trả Access-Control-Allow-Origin đúng
  http://localhost:5173. Frontend HTML và module API client HTTP 200, module trỏ
  API 5080. Đây là HTTP smoke, không thay E2E hoặc mobile QA còn thiếu.
- Giữ server chạy cho người dùng: API launcher PID 10436, API listener PID 7512,
  frontend/listener PID 30840. Log và session metadata ở
  `artifacts/local-development-bc185a4119fd4467a8c9e93eb3ba9239/`, gồm
  api.log/api-error.log/frontend.log/frontend-error.log/http-checks.json/session.json.
  Các PID chỉ đúng phiên hiện tại, kiểm lại trước khi điều khiển process.
- Người dùng mở **http://localhost:5173/** để dùng bản development. Tab cổng 5174
  thuộc QA cũ đã dừng, không dùng nó để kết luận bản development mất kết nối.
  Không chạy lại build/tests vì không sửa source; chỉ cập nhật PROGRESS và logs.

### Guest donation — thay đổi nghiệp vụ theo yêu cầu mới, 2026-11-03

- Đọc attachment/AGENTS/spec/decisions/progress/database/source/config/SQL/ERD trước
  sửa. Git không phải repo; không init/commit. Snapshot 182 file và manifest tại
  `artifacts/guest-donations/source-before/`, `before.json`.
- Donations.UserId nullable; DonorName/Email snapshot bắt buộc. Thêm guest scope/
  access hash/expiry và receipt status/SentAt/lease (8 cột). Index user/key lọc
  non-NULL, thêm unique guest scope/key. Giữ FK, XOR, VND/decimal/RowVersion và
  financial attempt indexes. Migration backfill JOIN Users trước NOT NULL, kiểm
  dữ liệu chưa hoàn chỉnh; Down từ chối tự xóa snapshots/guest data.
- Guest API riêng cấp checkout ký HMAC/nonce 256 bit, hạn 24h, application lock +
  scope/key/canonical payload. Replay hồi phục cùng donation/capability; khác
  payload 409. Access token riêng Id, chỉ SHA-256 lưu DB, hạn 30 ngày, header và
  constant-time verification. Invalid/missing/expired/cross-donation 404, không
  email lookup/claim/tự tạo User. Account API vẫn JWT/owner, admin giữ role.
- Account snapshot không đổi theo profile; requests cũ không gửi contact giữ
  định dạng RequestHash cũ để replay. Guest endpoints giới hạn 60/IP/phút/instance,
  size/length/amount/XOR/unknown fields được kiểm phía server.
- Guest pay/reconcile/cancel kiểm capability rồi dùng cùng PaymentService; giữ
  reserve/gateway/apply, server quyết định kết quả, không lưu PAN/CVV. Receipt
  gửi sau Paid transaction, SMTP local opt-in; Sending lease, Sent chỉ sau DATA
  ACK, Failed không đảo Paid. Retry cần token, không outbox/worker/exactly-once mail.
- Frontend `/donate/new` và alias `/user/donations/new` cho guest; user điền sẵn
  contact. Guest detail `/donations/:id` không guard login; capability từ fragment
  được bỏ khỏi address rồi lưu sessionStorage theo tab/Id. API headers/credentials
  omit, không cookies/localStorage. Giữ scope/intent khi lỗi mạng và token khi
  reload. Đăng nhập/đăng ký sau đó không gộp lịch sử khách.
- RaisedAmount gồm mọi Paid programme; SuccessfulDonationCount là lượt thành công.
  DonorCount/PaidDonorCount chỉ distinct account UserId khác NULL; UI hiển thị lượt
  quyên góp thành công, không coi email chưa xác minh là người ủng hộ xác thực.
- Đồng bộ AGENTS/spec/decisions 29–32/DATABASE_REFERENCE, database README, prompts
  02/05/07 và payment docs; thêm GUEST_DONATIONS.md. SQL reference/Current export
  đầy đủ, InitialCreate export giữ lịch sử. Drawio cập nhật donation/nullable FK/
  rules; render SVG/PNG mới từ SQL 16/184/19 và xem ảnh thật kiểm layout/clipping.

| Kiểm chứng mới | Kết quả |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0, 0 warning/error |
| `Upgrade-GuestDonations.ps1 -Mode Test` | Áp dụng test DB; Paid 13.37/payment/idempotency giữ nguyên, snapshot backfill đúng; cleanup fixture riêng |
| `Upgrade-GuestDonations.ps1 -Mode RunTests` | Exit 0; **100/100 pass, 0 skip**, 11 guest cases + 89 case trước |
| `npm test` | Exit 0; **94/94 pass, 7 files**, 10 guest cases mới; bỏ 1 assertion login cũ đã bị yêu cầu thay thế |
| `npm run build`; `npm run lint` | Exit 0; 64 modules, lint không warning/error |
| `dotnet ef migrations has-pending-model-changes --project backend/GiveAid.Api --no-build` | Exit 0, model khớp snapshot |
| `dotnet ef migrations script --idempotent ... --output database/exports/GiveAidDB_Current.sql` | Exit 0, giữ guard target development/test; chưa chạy SQL init/reference |
| Backup development trước nâng cấp + test sau nâng cấp | COPY_ONLY/CHECKSUM + VERIFYONLY thành công; backup-verification.log, chưa full restore |
| `Upgrade-GuestDonations.ps1 -Mode Development` | Exit 0, migration nối tiếp, không seed/tạo lại DB |
| SELECT pre/post hai DB | Giữ counts, schema 16/184/19/70/30, constraints trusted/enabled, Partners FK=0 |
| Live HTTP 5080 + frontend 5173 | Health/settings/programmes 200/CORS đúng; successfulDonationCount có thật; guest checkout 200, thiếu token 404, account/admin anonymous 401; frontend /donate/new 200 |

Logs ở `artifacts/guest-donations/`; SELECT logs prefix guest-before/guest-after
trong artifacts/phase07-browser. HTTP smoke development chỉ đọc/cấp checkout trong
bộ nhớ, không tạo donation development. Không ghi token thực vào application logs/artifacts.

Các lần chưa pass đã xử lý: fixture migration đầu thiếu ProviderReference của
Succeeded, transaction rollback đúng constraint rồi sửa fixture. Backend lượt đầu
94/100 do 5 raw SQL fixtures thiếu snapshot và seed test giả định Users=0; bổ sung
fixtures/assert baseline bảo toàn admin QA cũ, không nới constraints. Frontend cũ
còn assertion login/count/payload cũ; đồng bộ yêu cầu và thêm guest tests. Guest UI
test cần chờ detail tải xong trước nhập thẻ; sau sửa 94/94. Lint sửa 2 unused
bindings. Build đầu apphost bị khóa bởi API đang chạy; dừng đúng process workspace,
build sạch và khởi chạy lại cho người dùng.

Backup đầu sai đường dẫn thiếu separator, VERIFYONLY phát hiện; development chỉ
nâng sau backup đúng/verify thành công. Test đã nâng trước backup hợp lệ mới,
không báo có backup trước test migration. Fixture/backfill/cleanup/counts kiểm
độc lập. Không restore/drop/reset DB, đổi secret/connection bền vững, install
dependency, gửi email ngoài loopback, push/publish hoặc tạo admin development.
Receipt crash giữa SMTP ACK/ghi Sent có thể cần kiểm capture trước retry sau
lease; acceptance local không phải delivery thật. Browser/mobile toàn workflow
còn thiếu, tách khỏi SQL HTTP/frontend mocks. Mở /donate/new thử guest, đăng nhập
để prefill và xem account history; hướng chạy chi tiết GUEST_DONATIONS.md.

### Tiếp tục 07 sau guest — chuẩn bị session và chặn ở browser URL, 2026-11-03

- Đọc lại hướng dẫn/spec/decisions/progress/prompt và source/config. Git chưa là
  repo; đối chiếu 195 file với checkpoint guest không có thay đổi trước sửa.
  Snapshot/manifest ở `artifacts/phase07-browser/post-guest-qa/`.
- Phát hiện Browser-QaSession cleanup cũ chỉ chọn donations qua UserId, chưa xử
  lý guest; guard `UserId NOT IN` cũng không bắt NULL. Cập nhật helper QA: guard
  migration GuestDonations/184 cột, metadata GuestDonationIds, cleanup guest chỉ
  theo ID đã ghi và đồng thời kiểm UserId NULL/email tổng hợp/target sở hữu bởi
  tag. Bản ghi guest khác trên target làm transaction rollback; không dùng email
  để claim ownership. Dùng NOT EXISTS để tránh SQL NULL khiến guard bỏ lọt.
  PowerShell parser exit 0; nhánh cleanup guest chưa được thử với guest fixture
  trong lượt bị chặn này, không báo đã pass runtime cleanup.
- SELECT preflight hai DB exit 0: schema 16/184/19 FK/70 CHECK/30 NC index,
  constraints trusted/enabled, Partners FK=0. Development hiện Users=0,
  Donations=1/PaymentTransactions=1 do người dùng thử; test Users=1/admin QA cũ,
  Donations/Payments=0. Không chạm dữ liệu development hoặc admin QA cũ.
- StartApi với SessionFile mới `post-guest-qa/session.json` tạo đúng một admin
  tổng hợp tag mới ở trên và listen 5087; Vite QA listen 5174, API base 5087;
  seed/email tắt, JWT ngẫu nhiên chỉ trong process, không migration/DB init.
  Sau bootstrap, test có thêm admin session này; session chưa cleanup vì giữ
  cho QA kế tiếp. GuestDonationIds=[], chưa gọi Prepare hoặc tạo đích/donation.
- Cua inventory: browser host unavailable. GetApp đọc được Chrome đang hiển thị
  trang donate development, không thao tác dữ liệu trên tab đó. Yêu cầu Ctrl+T
  rồi quan sát trả `Computer Use has been stopped for this turn because it could
  not determine the current browser URL on Windows with enough confidence to
  enforce policy.` Dừng input, không bypass; chưa xác minh tab QA được mở.
- HTTP readiness mới: 5087/health, 5174/, 5080/health, 5173/ đều 200; lưu
  `post-guest-qa/http-readiness.json`. Giữ hai server QA để người dùng mở trực tiếp
  URL ổn định; development vẫn chạy. Tool process sessions QA: API 41988, Vite
  13389 (đây không phải Windows PID; phải kiểm lại khi dùng).
- Chỉ sửa helper QA và PROGRESS/TEST_REPORT; production backend/frontend, DB
  schema/config/secrets/lockfiles không đổi. Không chạy lại build/tests source
  không đổi; 100 backend/94 frontend pass vẫn là bằng chứng guest trước lượt này.
  Không ảnh chứng minh/E2E giả, không chuyển giai đoạn 08.

## Bước tiếp theo — tiếp tục giai đoạn 07, chưa chuyển 08

Khôi phục browser provider/Computer Use xác định được URL và quan sát ổn định rồi
tiếp tục desktop/mobile và E2E UI trên test DB với SessionFile mới, dữ liệu tổng
hợp riêng và cleanup đúng tag. Tiếp tục phần programme → donation → result;
login admin/tạo NGO đã kiểm một phần, chưa thay cho toàn workflow E2E.
Người dùng đã đồng ý phạm vi browser lần này; không yêu cầu lại cùng ủy quyền khi
công cụ phục hồi. Sửa lỗi thực tế và cập nhật TEST_REPORT/evidence trước khi báo
07 hoàn tất. Không tự đóng gói/submission của 08 hoặc tạo tài khoản admin thật.

Phiên QA đã sẵn ở http://localhost:5174/: mở URL này trực tiếp trên Chrome rồi
tiếp tục để tránh bước tab trống đang làm URL detector dừng. Dùng lại SessionFile
đang chạy; không đụng tab/dữ liệu development. Sau mỗi guest create QA, ghi đúng
Id vào GuestDonationIds, dùng email `${Tag}-guest@example.invalid` và target có
tag sở hữu. Khi kết thúc phiên, chạy Cleanup đúng SessionFile, kiểm counts/test
fixtures và dừng riêng hai server QA; không dừng development.

### Khởi chạy development — 2026-11-11

- Chạy `dotnet run --project backend/GiveAid.Api --launch-profile http` tại gốc GiveAid; API listen http://localhost:5080 trong Development.
- Chạy `npm run dev` tại frontend; Vite sẵn sàng tại http://localhost:5173/.
- Kiểm tra HTTP: `/api/health`, `/api/programmes` và frontend `/` đều trả 200; endpoint programmes đọc dữ liệu thành công.
- Giữ hai server chạy cho người dùng. Không sửa source/config hoặc chạy migration; chưa kiểm tra các luồng UI trong lượt khởi chạy này.

### Mục 5 — nội dung công khai tiếng Anh / Admin tiếng Việt, 2026-11-15

- Đọc AGENTS/spec/decisions/progress, README, database workflow và mã thực tế.
  Ưu tiên yêu cầu mới: public và member bằng tiếng Anh, Admin bằng tiếng Việt.
  Thư mục chưa có Git; không tạo commit/checkpoint giả.
- Thêm catalogue UI `frontend/src/locales/en.json`, `ui.ts`; sửa copy chiến dịch,
  Gmail/copy, form donation/payment/auth/profile, gallery, registrations/queries,
  navbar/404 và trạng thái. Nội dung CMS/Admin nhập giữ nguyên văn. Không có
  selector EN/VI hoặc cột ngôn ngữ trong schema cũ, không tạo selector giả.
- Backend có catalogue English cho ProblemDetails/validation, frontend gửi
  Accept-Language theo khu vực; `/api/admin` luôn tiếng Việt. Catalogue được
  embed với WithCulture=false để không bị MSBuild tách nhầm thành satellite.
  SMTP invitation/guest receipt có nội dung English; không bật email thật.
- Các form Admin ghi rõ Công khai · tiếng Anh, trạng thái nháp/xuất bản/ẩn và
  xác nhận ảnh hưởng cụ thể. Email reserved của seed không xuất hiện như kênh
  liên hệ hoạt động trên website. Giữ tên riêng và ghi rõ Simulation/illustration.
- SQL local: kiểm kê và backup nội dung, áp dụng 108 bản ghi bằng
  `scripts/Apply-EnglishContent.ps1 -Apply`, đối chiếu exact-value và transaction.
  Chạy lại plan `ChangedRecords=0/ReviewedRecords=108`. Không thay lịch, số tiền,
  trạng thái chiến dịch, snapshot giao dịch hoặc schema; không migration/reset.
  Seeder và nguồn import About/catalogue/workflow đồng bộ English, không rerun import.
- Dùng Admin API thật lưu FAQ Help Centre ID 9, public GET hai lần và kết nối SQL
  độc lập đều khớp. Tạo hai chính sách chưa duyệt dưới dạng draft: Privacy ID 12,
  Terms ID 13; public API đều 404. Không sửa qua UI vì Computer Use bị chặn.
- Kiểm tra cuối: `dotnet build GiveAid.slnx --no-restore`, build ContentImport
  thành công (0 warning/error); `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress`
  với GIVEAID_SQLSERVER_TEST_CONNECTION tới DB riêng
  `GiveAidDB_Tests_20261102_dc397007`: **125/125 pass, 0 skip**.
  Frontend build/lint pass; **173/173 tests pass**. Vite còn cảnh báo chunk >500 kB.
  Kiểm live frontend 5173 HTTP 200, public campaign list/detail và lỗi English.
- Browser host không khả dụng; chọn Chrome trả “Computer Use has been stopped
  ... could not determine the current browser URL ... enough confidence to
  enforce policy”. Dừng Computer Use, không bypass. Chưa xác minh thao tác
  campaign/donation/Gmail hay Admin-save/public-reload bằng trình duyệt thật,
  chưa ảnh QA desktop/mobile. Bằng chứng unit/API/SQL không thay browser E2E.
- Danh sách mục cần Admin bổ sung cùng URL, file quan trọng và cách QA tiếp:
  `docs/ENGLISH_CONTENT_REVIEW.md`. Bằng chứng/log/backups ở
  `artifacts/english-review/`, manifest `data/english-content-review.json`.
  Giữ API 5080 và Vite 5173 để người dùng kiểm tra; không gửi mail thật hoặc publish.

### Phân tích lại UI/UX và SEO — 2026-11-15

- Theo yêu cầu phân tích/đề xuất, rà source public/Admin, donation/auth/CMS,
  CSS responsive, tokens, metadata, bản build và HTML GET của 7 route local.
  Kết quả ở `docs/UI_UX_SEO_REVIEW.md`; bằng chứng HTTP ở
  `artifacts/ui-ux-seo-review/public-html.json`.
- Xác nhận các khoảng trống: đổi chiến dịch làm tháo form cục bộ; lỗi form chưa
  gắn theo ô; Home 11 section; bộ lọc nhiều tầng; target trên card chỉ sr-only;
  session mất khi reload; metadata chung; phân trang chỉ button; CMS body một p;
  chưa có sitemap/robots riêng trong source; bản JS khoảng 674 kB trước nén.
- Modal overflow hidden là rủi ro cần QA bàn phím/zoom/mobile, chưa báo là lỗi
  clipping đã quan sát. HTML local Vite trả 200 cả URL sai/robots/sitemap;
  không suy ra deployment production khi chưa có domain/cấu hình thực tế.
- Đối chiếu hướng dẫn chính thức Google Search Central, web.dev, W3C và Open
  Graph; dẫn nguồn ngay trong báo cáo. Không gán điểm Lighthouse, thứ hạng SEO,
  mức tăng chuyển đổi hoặc kết quả Core Web Vitals chưa đo.
- Browser access host vẫn unavailable, đã kết thúc phần CUA; không screenshot
  hoặc browser E2E mới. Chỉ thêm báo cáo/bằng chứng, không sửa app hoặc SQL trong
  lượt phân tích. Không chạy lại build/test vì không đổi mã ứng dụng.

### Triển khai UI/UX và SEO sau yêu cầu “bắt đầu sửa” — 2026-11-15

- Giữ bản source trước sửa trong `artifacts/ui-ux-seo-improvements/source-before.zip`.
  Sửa donation giữ draft trong bộ nhớ, đổi đích trong popup, cảnh báo bỏ bản nhập,
  focus/lỗi cạnh ô và fallback cuộn; giữ idempotency/capability, không lưu contact
  hoặc thẻ vào browser storage. Thay phiên/đăng xuất và thành công xóa draft.
- Home gộp 6 nhóm, giữ banner đầu; Donate desktop là link + nút menu riêng;
  card có target/count và CTA chữ; More Filters, link phân trang; sửa Opens on.
  CMS có đoạn/heading/link plain text và Admin preview/cảnh báo chưa lưu.
- Thêm public document service/controller, hosting HTML/robots/sitemap động từ
  dữ liệu public và Vite dev/preview middleware; dynamic metadata trên SPA;
  permalink update kiểm đủ parent/publication. HTTP 404 thật, escape nội dung,
  canonical bỏ token/query không cần; mode học tập mặc định noindex và sitemap
  rỗng. Không migrate/seed/import, sửa database development hoặc gửi mail thật.
- Tách chunk Admin/gallery, vendor; built app dùng API cùng origin nếu không
  cấu hình riêng. Entry cuối ~421 kB, còn React/motion riêng ~51/139 kB; không
  báo tổng payload chỉ có entry hoặc khẳng định Core Web Vitals đã đạt.
- Build/lint frontend pass; **179/179 tests pass**. Backend build 0 warning/error;
  SQL test DB `GiveAidDB_Tests_20261102_dc397007`: **129/129 pass, 0 skip**.
  HTTP QA cả dev5173/preview4173/APIhost5080 đúng metadata/status/asset/robots/
  sitemap. Compiled-js DOM smoke pass, không request ghi dữ liệu.
- Browser host vẫn unavailable: chưa screenshot/mobile/Lighthouse/browser E2E.
  HTML trước JS là fallback đọc trực tiếp SQL, React thay root khi khởi động;
  chưa SSR hydration và chưa đo chuyển layout/CLS. Auth vẫn memory-only; không
  tự thêm refresh token/cookie hoặc lưu JWT vào localStorage. Cảnh báo Admin chưa
  chặn mọi trường hợp Back. Chi tiết/giới hạn tại `docs/UI_UX_SEO_IMPLEMENTATION.md`.
- Giữ API5080, Vite5173 và preview4173 chạy. Không publish/deploy hoặc mở index
  production; cần domain/nội dung duyệt để cấu hình AllowIndexing khi vận hành.

### Quản lý người đăng ký theo chiến dịch và liên hệ — 2026-11-15

- Theo câu hỏi tiếp nối về số người đăng ký và thông tin tự liên hệ, thêm trang
  Admin riêng: bộ chọn chiến dịch tìm kiếm/phân trang dùng component có sẵn,
  URL giữ programmeId/search/status/page, link “Người đăng ký” trong danh sách
  chương trình. Member vẫn ở trang đăng ký cũ và được thông báo bằng tiếng Anh
  rằng Admin dùng tên/email/phone trong hồ sơ để liên hệ về đăng ký.
- Admin API list bổ sung summary tổng/chờ duyệt/đã duyệt/từ chối/đã hủy. Summary
  tính trước lọc trạng thái/phân trang, sau lọc chiến dịch và từ khóa; danh sách
  có totalCount riêng theo bộ lọc hiện tại. Cùng một thành viên chỉ một đăng ký
  mỗi chiến dịch theo unique index hiện có; tất cả chiến dịch có thể đếm một
  thành viên nhiều lần. Không coi Đã duyệt là đã có mặt/hoàn thành.
- Hiển thị tên, email, phone hồ sơ hiện tại, lời nhắn, ngày đăng ký và xử lý.
  Mở Gmail/mailto có bản nháp tiếng Anh, sao chép email, tel nếu số hợp lệ; phone
  thiếu hiển thị “Chưa cung cấp”. Phone bổ sung vào Admin response, bị bỏ khỏi
  member registration response. Không đổi schema/migration/dữ liệu development,
  không gửi mail thật hay thay đổi chính sách duyệt/concurrency.
- Lint/build frontend pass; 181/181 frontend tests. Backend build 0 warning/error;
  131/131 SQL Server tests pass, 0 skip trên GiveAidDB_Tests_20261102_dc397007.
  Test mới kiểm summary nhiều trang/trạng thái/chiến dịch, email/phone search,
  đổi số liệu sau duyệt, cập nhật phone, quyền Admin/owner và không lộ phone qua
  registration API thành viên. Lần đầu fixture test thiếu reviewer cho trạng thái
  Approved/Rejected nên bị CHECK chặn; đã sửa fixture đúng invariant rồi chạy lại
  toàn bộ. Không nới constraint của database.
- GET live bằng tài khoản Admin demo: programmeId=11 có tổng3, approved2,
  cancelled1, pending0/rejected0; đối chiếu đầy đủ trang và từng bộ lọc trạng
  thái. Cả3 chưa cung cấp phone. Không sửa bản ghi hoặc gửi thư trong live check.
  Bằng chứng/log tại artifacts/registration-management. Chưa có kiểm tra trình
  duyệt trực quan mới do browser host unavailable từ lượt trước.
- API đã restart bản mới tại5080 (session24287), Vite5173 tiếp tục chạy.

### Khởi chạy dự án local — 2026-11-16

- Chạy `dotnet run --project backend/GiveAid.Api --launch-profile http` và
  `npm run dev` trong frontend. API tại http://localhost:5080, Vite tại
  http://localhost:5173; giữ hai tiến trình chạy cho người dùng.
- Kiểm tra HTTP: `/api/health` trả status `ok`; trang chủ frontend và
  `/api/programmes?page=1&pageSize=1` đều trả 200, xác nhận API đọc được dữ liệu.
- Không thay mã ứng dụng hoặc cấu hình/database; không chạy lại bộ test vì
  yêu cầu chỉ khởi chạy. Chưa kiểm tra giao diện bằng trình duyệt trong lượt này.

### Tối ưu Story / Updates / Donations / Fund Utilization — 2026-11-16

- Theo ảnh tham khảo và yêu cầu thao tác đơn giản, chuyển bốn tab thành một
  thẻ nền sáng, tab gạch chân có icon; giữ palette và English public. Tab có
  focus bàn phím, phím mũi tên/Home/End và panel ARIA có ID ổn định.
- Story: thông tin nhanh về mục tiêu/ngày/địa điểm, phần mô tả dễ đọc, thẻ cập
  nhật mới nhất và các liên kết tham gia. Updates: timeline thẻ gọn, ngày công
  bố, nhãn Progress/Result, đọc đầy đủ qua permalink hiện có; trạng thái rỗng rõ.
- Donations: một hàng tìm kiếm tên/Enter và More filters; bộ lọc phụ thu gọn,
  Apply filters/Clear all, xóa bộ lọc trả focus vào tìm kiếm và về trang 1.
  Bảng có avatar/chữ cái tên công khai, số tiền nổi bật, ngày/giờ gọn, phân
  trang số và export tại tiêu đề. Mobile gộp ngày dưới tên, giữ số tiền bên phải.
  CSV vẫn theo bộ lọc đã áp dụng trên mọi trang; giữ chính xác decimal và ẩn danh.
- Fund Utilization: trạng thái Awaiting report, thông báo chưa có báo cáo,
  ba chỉ số Not published và liên hệ tổ chức; bản tóm tắt sidebar đồng bộ.
  Không dựng số tiền chi/biểu đồ/chứng từ khi chưa có dữ liệu.
- Mã chính: frontend/src/website/CampaignTransparency.tsx, CampaignDetail.tsx,
  CampaignTimeline.tsx và campaign-transparency.css. Dọn các CSS cũ tương ứng
  khỏi styles.css. Bản trước sửa: artifacts/campaign-transparency-20261116/source-before.zip.
- Kiểm tra sau sửa cuối: npm run build, npm run lint thành công; npm test:
  17/17 files, 183/183 tests pass. Bổ sung kiểm tra phân trang/reset/tìm rỗng,
  export disabled khi rỗng và quan hệ ARIA; các test export/filter/ẩn danh cũ vẫn pass.
- HTTP live: frontend route /programmes/demo-kham-suc-khoe-cong-dong trả 200,
  stylesheet mới trả 200; API donations trả 5 bản ghi/tổng 5 và health status ok.
  Giữ API5080 và Vite5173 chạy. Không đổi backend/schema/config/database/payment.
- Chưa nghiệm thu trực quan desktop/mobile bằng trình duyệt: browser access host
  unavailable; chọn Chrome qua Computer Use bị dừng vì không xác định chắc chắn
  URL để áp dụng policy. Đã dừng Computer Use, không dùng đường khác để vượt chặn.
  Kiểm tra responsive hiện chỉ ở mức CSS/source và test DOM, không có screenshot mới.

### Bỏ hai dòng ghi chú cuối Donations — 2026-11-16

- Theo yêu cầu người dùng, xóa hai dòng “Anonymous names and all contact details
  stay private.” và “Simulation · Payments on this website do not charge real money.”
  khỏi tab Donations trong CampaignTransparency.tsx; bỏ icon import/CSS không còn dùng.
- npm run build và npm run lint thành công. Chỉ thay nội dung hiển thị, giữ xử lý
  ẩn danh và thanh toán hiện có; không thêm test cho thay đổi văn bản đơn giản này.

### Bỏ thanh thông báo Learning environment — 2026-11-16

- Theo yêu cầu người dùng, xóa dòng “Learning environment · Payments are simulated.
  No real money is charged.” khỏi PublicLayout trong frontend/src/App.tsx; bỏ CSS
  environment-notice không còn dùng trong styles.css.
- npm run build và npm run lint thành công. Chỉ đổi phần hiển thị; cấu hình
  indexing/SEO và nghiệp vụ thanh toán giữ nguyên. Không thêm test cho việc xóa văn bản.

### Danh sách chức năng dạng Excel — 2026-11-16

- Theo yêu cầu người dùng, tạo outputs/usecases-20261116/GiveAid_Danh_sach_UseCase.xlsx
  gồm 69 use case và 6 cột: mã, tên, tác nhân chính, trạng thái, mô tả và màn hình.
  Đối chiếu routes, trang chức năng, Controllers và các quyết định/tiến độ hiện hành.
- Trạng thái: 62 đã triển khai, 4 thanh toán mô phỏng, 2 phụ thuộc cấu hình email,
  1 chỉ hiển thị tình trạng báo cáo quỹ. Không ghi nhận thanh toán thật, quản lý
  khoản chi, khóa hoặc đổi vai trò tài khoản là các chức năng UI đã có.
- Tạo bằng artifact-tool trong runtime được cấp. Có Excel Table/filter, cố định
  7 hàng/2 cột, dropdown và 4 quy tắc màu trạng thái. COUNTA khớp 69 bản ghi duy nhất.
- Render/kiểm tra trực quan các vùng của worksheet và ghi chú, sửa tiêu đề không
  hiển thị ở bản render đầu. Bản cuối không cắt chữ, lỗi công thức scan 0 kết quả.
  Kiểm ZIP/XML xác nhận 69 dòng, bộ lọc A7:F76, freeze panes và conditional formatting.
- Chỉ thêm artifact và ghi tiến độ, không sửa ứng dụng hoặc dữ liệu nghiệp vụ.

### Tối ưu khu vực User và My Activities My Questions — 2026-11-16

- Thu gọn phần chào tài khoản, avatar chữ cái và tab ngang trong MemberLayout /
  auth/member-area.css, mobile cuộn riêng thanh điều hướng. Giữ website/navbar/footer
  và 5 trang cá nhân, không đưa thành viên sang layout quản trị.
- My Activities hiển thị lịch sử trước, thẻ trạng thái và ngày ngắn, lời nhắn thu gọn,
  liên kết chiến dịch và hủy/đăng ký lại theo cờ máy chủ. Form native dialog mở khi
  bấm Register Your Interest hoặc từ link có programme, giữ draft khi đóng/mở lại.
- Bộ chọn hoạt động tìm trong Upcoming/Ongoing hiện có, lọc endsAtUtc tại client,
  gộp không trùng và có Show more qua các trang API. Không đưa Completed/đã kết thúc
  thành hàng loạt lựa chọn bị vô hiệu hóa. API vẫn quyết định điều kiện đăng ký.
- My Questions hiển thị danh sách hội thoại gọn với trạng thái và bản xem trước.
  New Question mở dialog, giữ draft khi đóng hoặc lỗi gửi; nội dung plain text.
  Hội thoại thành viên dùng message bubbles, nút Refresh, ô trả lời gọn và trạng
  thái đã đóng. Lỗi hiển thị riêng success; giữ reply draft và tải version mới khi 409.
- MemberCommunityUi.tsx, MemberCommunityHooks.ts và member-community.css dùng chung
  dialog/focus/Escape/khóa cuộn, bộ lọc, ngày và trạng thái. Search/status/page lưu
  URL; mở hội thoại rồi quay về giữ bộ lọc. Không lưu draft vào browser storage.
- Build và lint cuối thành công, không warning lint. npm test: 17/17 files,
  188/188 tests pass. Thêm 5 test cho dialog/draft/focus, lọc hoạt động đủ điều kiện,
  giữ bộ lọc khi điều hướng, lỗi gửi và refresh hội thoại đóng. Một lượt test đầu
  thiếu nhãn accessible Interests / Message sau khi thêm Optional; đã sửa aria-label
  rồi chạy lại toàn bộ. Hai warning Fast Refresh được xử lý bằng tách file hooks.
- HTTP read-only trên User demo: login OK, registrations total 2, queries total 5,
  hai bộ lọc Upcoming/Ongoing trả 4/4 mục trước kiểm ngày client; CSS mới HTTP 200.
  Không tạo/hủy đăng ký, gửi câu hỏi/phản hồi hoặc sửa dữ liệu development khi kiểm.
- CUA: browser access host unavailable. Native Chrome đọc được AX nhưng click lỗi
  coordinate input geometry is unavailable; ảnh capture không xác nhận được màn
  hình member. Chọn Cốc Cốc bị dừng do chưa hỗ trợ browser URL policy enforcement.
  Đã kết thúc CUA, không vượt chặn. Chưa có nghiệm thu trực quan desktop/mobile mới.
- Source trước sửa: artifacts/member-ux-20261116/source-before.zip. Giữ Vite5173 /
  API5080 để người dùng xem /user/registrations và /user/queries. Không đổi backend,
  schema/payment, quyền riêng tư hoặc cơ chế phiên đăng nhập.

### Hoàn thiện 6 luồng theo yêu cầu mới — 2026-11-17

- Đọc AGENTS/spec/decisions/progress/database reference, SQL, code/API/screens;
  đối chiếu nội dung đề NGO-website.doc qua các đoạn văn bản binary và Student Guide.
  Giữ .NET 10, EF Core SQL Server, React/Vite/TypeScript và auth/guest hiện có.
- Triển khai recipient approval + snapshot, USD/PayPal Sandbox hosted fields,
  hai phạm vi báo cáo; giữ VND/GeneralCause lịch sử, mặc định tắt tạo/thanh toán
  mock mới. Progress từng campaign lọc đúng Paid và currency của campaign.
- Thêm CampaignPartners, FundEntries với original/redacted riêng, tuyển dụng/CV
  private, application transitions và interview SMTP lưu trước khi gửi, retry/đổi lịch.
  UI public/member EN và Admin VI; dùng theme và CMS hiện có. Không thêm NGO portal.
- Hai migration CompletionWorkflows và UsdSiteSettings đã áp dụng trên DB test
  mới GiveAidDB_Tests_20261117_Completion và development sau COPY_ONLY/checksum backup.
  22 bảng / 265 cột / 32 FK / 76 CHECK / 36 NC index; không xóa/quy đổi dữ liệu cũ.
  Dừng default seed ở EF Development; không thêm dữ liệu công khai giả cho module mới.
- dotnet build GiveAid.slnx --no-restore -v quiet: pass 0 warning/error.
  dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build
  --no-restore --no-progress: 155/155 pass, không skip, SQL Server thật.
  npm --prefix frontend run build / run lint: pass, không warning lint.
  npm --prefix frontend test -- --reporter=dot: 217/217 pass, 20 files.
- SQL tests mới kiểm hai recipients, replay/concurrent capture, decline/mismatch/
  lost response, reports/progress, sponsors, private/public evidence, phí không
  trừ hai lần, CV giả/quá 5MB/IDOR/trùng/quá hạn, screening, lịch/email fail/retry/
  reschedule. SMTP loopback catcher thật nhận thư. PayPal dùng adapter cục bộ,
  không có giao dịch hoặc Recent Activity đã xác minh trên Sandbox.
- HTTP development xác nhận 3 trang mới 200 và API checkout disabled khi thiếu
  recipient/purpose, volunteer list rỗng. CUA browser host unavailable; Chrome
  minimized, getApp không lấy được state. Chưa có nghiệm thu/ảnh desktop-mobile.
- Liệt kê Simulation/placeholder tại artifacts/completion-20261117/content-review.txt;
  giữ toàn bộ bản ghi chờ chủ dự án duyệt. Hero do user cung cấp cần xác nhận quyền.
- Bàn giao chi tiết, cách kiểm UI/Sandbox/cấu hình còn thiếu: docs/COMPLETION_20261117.md.
  Schema/rollback/backup: docs/DATABASE_COMPLETION.md. Source-before.zip và test logs
  ở artifacts/completion-20261117. Không tự push, gửi mail thật, publish hoặc nộp bài.
