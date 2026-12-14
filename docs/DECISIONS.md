# Các quyết định hiện hành

67. 2026-11-30 — Theo yêu cầu tích hợp Rich Text cho màn đăng bài, hoàn thiện
    /admin/posts/new và /admin/posts/:id/edit bằng Tiptap 3.34.0 đã có. Tái sử dụng
    schema HTML, upload ArticleImages và renderer allowlist; không thêm thư viện
    hoặc schema. Toolbar icon có nhãn/phím tắt, dùng tiếng Việt ở PostEditor và
    giữ mặc định tiếng Anh cho editor chiến dịch. Thêm xóa định dạng, placeholder,
    đếm từ/ký tự; xem trước trong dialog desktop/điện thoại, không tự lưu/đăng.
    Khóa cả form/công cụ khi lưu, giữ bản nháp khi lỗi, chặn xuất bản HTML trống
    sau sanitizer ở API. Nháp vẫn được thiếu nội dung; ảnh bìa không thay nội dung.

66. 2026-11-17 — Theo yêu cầu editor chiến dịch: thay plain text-only của quyết
    định 20 cho riêng Programme bằng Tiptap OSS 3.34.0, Summary + BodyHtml nullable
    và ArticleImages cho upload trước Save. HTML5 allowlist phía server bằng
    AngleSharp 1.10.4; React allowlist renderer chung preview/public. Giữ Description
    cũ, không chuyển đổi hàng loạt; kho managed public tách CV/chứng từ private.
    Schema 23 bảng/272 cột/34 FK/76 CHECK/38 NC index. Draft và ảnh không public;
    publish theo enum hiện có, không thay luồng donation. Xem ARTICLE_EDITOR_20261117.md
    cho kiểm thử, backup/migration và hạn chế nghiệm thu trình duyệt thực tế.

65. 2026-11-17 — Theo yêu cầu hoàn thiện toàn bộ hiện tại: mở rộng 16 lên 22 bảng,
    dùng USD cho donation mới và PayPal Sandbox Card Fields; không quy đổi VND cũ.
    Bên nhận đã duyệt tham chiếu cấu hình backend; donation snapshot merchant/name/key.
    Quan hệ CampaignPartners độc lập NGO–Partner; FundEntries là sổ báo cáo chi có
    chứng từ private/redacted riêng, không chuyển tiền. VolunteerOpportunities /
    VolunteerApplications tách đăng ký quan tâm; InterviewSchedules có unique ứng
    viên, revision và trạng thái email độc lập. Public/member EN, Admin VI giữ nguyên.
    Runtime không seed/migrate; development EF seed chuyển opt-in để không tạo thêm
    dữ liệu Simulation ngoài ý muốn. Chi tiết, kiểm thử thật và phần chưa xác minh:
    COMPLETION_20261117.md, DATABASE_COMPLETION.md.


64. 2026-11-16 — User yêu cầu làm lại form edit trực quan, đầy đủ và bớt thừa.
    Form programme chia hai cột responsive: nội dung/lịch/quyên góp bên trái,
    ảnh bìa và trạng thái/lưu bên phải. Gộp hai ô Tìm tổ chức/Tìm lĩnh vực vào
    combobox chọn tương ứng, giữ tìm kiếm server, phân trang, keyboard và lựa
    chọn hiện tại kể cả ngoài trang hoặc đang ẩn. Tự gợi ý slug khi thêm mới,
    ngừng tự đổi khi Admin chỉnh tay; edit giữ đường dẫn cũ. Tắt nhận quyên góp
    thu gọn nhưng giữ cấu hình, chọn Cancelled tắt cờ nhận tiền. Giữ mọi trường,
    RowVersion, JSON/multipart và validation phía API; không đổi schema.

63. 2026-11-16 — Theo yêu cầu bấm chọn ảnh thay “Địa chỉ ảnh bìa”, form Admin
    chương trình chọn PNG/JPEG từ máy, xem trước, đổi/bỏ ảnh; chỉ upload khi lưu.
    Tái sử dụng validator/storage/GalleryImage và quyền media hiện có, không thêm
    schema. Hai endpoint Admin multipart `/programmes/with-cover` và
    `/programmes/{id}/with-cover` lưu programme + metadata ảnh trong cùng SQL
    transaction, bù xóa file mới nếu lỗi. Giữ JSON cho trường hợp không đổi ảnh;
    chấp nhận managed URL thuộc chính programme. Chặn xóa GalleryImage đang làm
    ảnh bìa bằng 409 để tránh ảnh vỡ; đổi ảnh không tự xóa file cũ. File preview
    local và ảnh nháp có auth dùng blob URL, hủy/revoke khi đổi hoặc rời trang.

62. 2026-11-16 — Theo yêu cầu loại chiến dịch cũ/không nhận Donate khỏi Invite,
    bộ chọn trong /user/invitations chỉ nhận Upcoming/Ongoing, chưa kết thúc hoạt
    động và đang mở cửa sổ gây quỹ với AcceptsDonations=true. Kiểm cả preset URL,
    đọc lại detail khi chọn, trở lại tab và đến hạn kết thúc để ẩn Gmail/copy khi
    không còn hợp lệ. Dùng API public hiện có, gộp hai bộ lọc có phân trang và lọc
    thời gian tại client; không đổi nghiệp vụ donation hoặc mốc gây quỹ độc lập.
    Quy tắc này dành riêng lời mời chiến dịch của thành viên. Chia sẻ trang chủ,
    chia sẻ bài viết công khai và lịch sử SMTP Admin giữ nguyên.

61. 2026-11-16 — Theo yêu cầu tối ưu khu vực User, thu gọn tiêu đề và chuyển điều
    hướng thành tab ngang. My Activities/My Questions ưu tiên danh sách và bộ lọc,
    form đăng ký/câu hỏi nằm trong native dialog, giữ nháp trong bộ nhớ trang khi
    đóng/mở lại. Chọn hoạt động đọc hai danh sách Upcoming/Ongoing có phân trang,
    loại chương trình đã kết thúc; vẫn để API kiểm điều kiện và trùng đăng ký.
    Bộ lọc/trang được giữ trên URL, hội thoại có nút Refresh và dùng RowVersion
    hiện có. Giữ English member, Admin inbox riêng và public website layout.
    Không đổi API/schema/dữ liệu, auth persistence hoặc thêm trạng thái đã đọc/online.

60. 2026-11-16 — Theo yêu cầu đơn giản hóa Story/Updates/Donations/Fund Utilization,
    gom nội dung vào thẻ nền sáng với tab gạch chân, hỗ trợ bàn phím và panel ARIA.
    Story có thông tin nhanh, Updates dùng timeline và permalink hiện có. Donations
    có tìm kiếm một hàng, bộ lọc phụ thu gọn, xóa lọc và phân trang số; CSV vẫn theo
    bộ lọc đã áp dụng trên mọi trang. Giữ English public, palette và bảo vệ anonymous.
    Fund Utilization chỉ hiển thị Awaiting report/Not published, không dựng biểu đồ
    chi hoặc dùng 0 thay dữ liệu chưa công bố. Không đổi API/schema/database/payment.

59. 2026-11-15 — Bổ sung thống kê và liên hệ người đăng ký theo chiến dịch theo yêu
    cầu người dùng. Dùng ProgrammeRegistrations/Users hiện có, không đổi schema.
    Admin list trả summary trước lọc trạng thái/phân trang nhưng sau lọc chiến
    dịch/từ khóa; tổng đăng ký gồm cả đã hủy/từ chối, không coi là số đã tham gia.
    Phone chỉ bổ sung vào projection Admin, lấy hồ sơ hiện tại, không sao chép
    thành snapshot. Người dùng chỉ xem đăng ký của mình; giữ nguyên quyền và
    RowVersion. Gmail/mailto/tel mở công cụ để Admin tự liên hệ, không gửi thư
    tự động, không ghi trạng thái đã liên hệ hoặc tạo module giao nhiệm vụ/lịch.

58. 2026-11-15 — User yêu cầu bắt đầu sửa theo audit UI/UX/SEO. Giữ kiến trúc và
    palette, cải thiện donation draft memory-only, đổi target/close/error, Home/
    card/filter/pagination và Admin preview/unsaved warning. HTML fallback và
    metadata đọc dữ liệu public hiện tại, không cache build-time, không phân biệt
    bot; React chưa hydrate fallback. Bổ sung permalink update, dynamic sitemap,
    404 thật và noindex mặc định cho learning environment. Host .NET có thể phục
    vụ dist, Vite dev/preview nối cùng source document service. Không đổi auth
    persistence, schema, invariant tiền hoặc tạo số liệu xác minh giả. Chi tiết
    và giới hạn nghiệm thu: UI_UX_SEO_IMPLEMENTATION.md.

57. 2026-11-15 — Theo yêu cầu mục 5, toàn bộ website công khai và khu vực thành viên
    dùng tiếng Anh, Admin dùng tiếng Việt. Quyết định này thay phần ngôn ngữ
    tài khoản/thanh toán của quyết định 34 và quy tắc UI tiếng Việt chung trong
    AGENTS.md theo yêu cầu mới. Catalogue UI theo khu vực không dịch nội dung
    Admin nhập; schema vẫn một bản nội dung. API dùng Accept-Language cho lỗi,
    Admin luôn tiếng Việt. Nội dung SQL được biên tập bằng patch có kiểm giá trị
    cũ; giữ tên riêng, số liệu, lịch, trạng thái và lịch sử tiền. Giữ bộ học tập
    với nhãn Simulation, chính sách chưa duyệt ở bản nháp. Không thêm bộ chọn
    ngôn ngữ, bảng/cột/migration hoặc quan hệ NGO–Partner. Chi tiết tại
    ENGLISH_CONTENT_REVIEW.md.

1. Làm đầy đủ đề NGO, bổ sung tiến độ gây quỹ, lịch sử quyên góp và cập nhật kết quả.
2. Backend ASP.NET Core Web API + EF Core SQL Server; frontend React/Vite.
   TypeScript là mặc định thực hiện cho code mới, có thể đổi nếu người dùng yêu cầu.
3. Ngos và Partners độc lập: các công ty đồng hành nền tảng, chưa gắn riêng với từng NGO.
4. Chỉ Admin và User. Admin quản lý NGO; chưa có NGO portal/multi-tenant authorization.
5. Giữ 16 bảng nghiệp vụ theo ERD; không thêm bảng trung gian NGO–Partner.
6. Mặc định Code First nếu chưa khởi tạo DB. SQL đã phát hành là reference cho model,
   không phải migration tự động. DB đã có dữ liệu được xử lý theo nhánh existing DB.
7. Programme chỉ có một NgoId và một CauseId. Không đổi hai FK này khi đã có donation.
8. Donation chọn programme hoặc general cause, đúng một FK có giá trị.
9. Gallery image thuộc programme hoặc programme update, đúng một FK có giá trị.
10. Payment mock có validation server; lưu attempt, không lưu raw card number/CVV.
11. IsAnonymous chỉ ẩn tên công khai; người dùng và admin vẫn tra cứu được giao dịch.
12. Chỉ khoản Paid được tính vào tổng tiền. Xem quyết định 29 về cách đếm khách và tài khoản.
13. Chưa làm phân bổ quỹ chung, giải ngân, hoàn tiền, recurring donation, mobile hoặc AI.
14. Email mời có thể chung hoặc gắn ProgrammeId; chưa thêm CauseId cho lời mời.
15. Mục tiêu gây quỹ không tự động đóng nhận tiền; kiểm soát bằng thời gian và admin.
16. Mọi thay đổi quyết định phải ghi ngày, lý do và tác động đến schema/API/UI.
17. 2026-11-02 — Giai đoạn 03 dùng JWT HS256 30 phút, token chỉ giữ trong bộ nhớ
    frontend; tải lại trang cần đăng nhập lại. Kiểm lại IsActive/Role trong DB
    mỗi request đã xác thực để chặn tài khoản bị khóa/quyền cũ. Không thêm refresh
    token store hoặc bảng Identity; health không phụ thuộc khóa JWT/DB. Bootstrap
    admin là lệnh Development riêng dùng secret/env, không chạy khi startup và
    không nâng quyền user đã tồn tại. Tác động: API auth/DTO, guards/forms mới,
    không đổi schema; chưa có logout thu hồi từng token phía server.
18. 2026-11-02 — DELETE NGO/Cause thực hiện ẩn bằng IsActive=false để bảo toàn FK
    và dữ liệu programme/donation; PUT cho phép bật lại. Public chỉ thấy active;
    programme trong NGO detail còn phải thuộc cause active và có status
    Upcoming/Ongoing/Completed. Mô tả NGO/Cause giai đoạn này là plain text, không
    rich HTML; URL chỉ http/https. Tác động API/UI, không đổi schema hoặc liên
    kết Ngos–Partners. NGO/Cause chưa có RowVersion trong ERD nên PUT theo lần
    lưu cuối; optimistic concurrency hồ sơ User vẫn dùng RowVersion đã có.
19. 2026-11-03 — Programme public chỉ Upcoming/Ongoing/Completed, NGO/Cause còn
    active; update/page cần IsPublished và PublishedAtUtc không ở tương lai.
    DELETE programme là Cancelled + tắt nhận donation; DELETE page/update là
    unpublish, partner/team là ẩn để bảo toàn FK/dữ liệu. Settings là singleton
    PUT create/update, không xóa. Dùng RowVersion đã có cho programme/update/
    page/settings; partner/team lưu theo lần ghi cuối. Không đổi schema.
20. 2026-11-03 — Nội dung programme/CMS/update giai đoạn 04 là plain text, render
    bằng React text nodes, không hỗ trợ rich HTML; ảnh chỉ nhập URL http/https.
    Publication time/author do server quyết định. Ngày programme cần UTC có Z,
    chuẩn hóa millisecond để khớp datetime2(3); lịch hoạt động và gây quỹ độc lập.
    NgoId/CauseId không đổi khi có bất kỳ donation nào; check/write chung một
    transaction ngắn có khóa, chưa triển khai payment state machine của 05.
21. 2026-11-03 — Programme API trả targetAmount/raisedAmount dạng chuỗi decimal,
    UI giữ nguyên target khi gửi và định dạng phần nguyên bằng BigInt, tránh mất
    chính xác decimal(18,2) qua Number. Aggregate chỉ từ Paid, donor distinct
    UserId; phần trăm làm tròn để hiển thị, nhãn có thể >100%. Tác động DTO/UI,
    không đổi kiểu SQL hoặc thêm bảng/phân bổ general cause.
22. 2026-11-03 — Giai đoạn 05 dùng donation idempotency theo user/key và SHA-256
    payload canonical (đích, decimal F2, VND, message trim/null, IsAnonymous).
    Hạn donation 30 phút, cắt theo cửa sổ programme; Pending hết hạn chỉ hiển thị
    Expired khi không có attempt mở, chưa có job nền đổi trạng thái hàng loạt.
    Transaction application lock và khóa target/donation bảo vệ create/payment;
    giữ nguyên schema và filtered indexes, không chuyển nhánh database.
23. 2026-11-03 — Mock payment chỉ nhận bốn số thẻ tổng hợp được hướng dẫn; validate
    server, không lưu/log raw PAN/CVV/holder. Lưu brand/last4 để adapter phía server
    có thể khôi phục từ reservation đã commit. Gọi adapter ngoài DB transaction,
    xác minh snapshot/result rồi ghi payment + Paid trong transaction ngắn. Không
    rõ kết quả thì giữ attempt mở, không retry/hủy/hết hạn; đối soát thủ công qua
    server kể cả sau expiry. Chưa có polling/worker/callback public hoặc gateway thật.
24. 2026-11-03 — Donation/payment bigint Id và mọi amount/statistics trả JSON string;
    UI giữ exact decimal và intent trong phiên component, reset checkout khi đổi
    donation. Retry Failed tạo payment key mới, không tạo donation mới; mất phản
    hồi phải kiểm tra trạng thái, không tự đánh dấu Paid. Chỉ owner/admin xem dữ
    liệu donor; IsAnonymous không ẩn thông tin với hai đối tượng này. Tác động API/
    UI và tài liệu DONATIONS_AND_PAYMENTS; không thêm bảng/cột/dependency.
25. 2026-11-03 — Interest mở khi programme public, Upcoming/Ongoing và chưa EndsAtUtc;
    độc lập lịch gây quỹ, không thêm cột ngoài schema. Unique row/user/programme;
    duplicate Pending cùng message dùng lại hàng cũ. Pending edit/Cancelled reapply
    dùng RowVersion; reapply giữ Id/ngày gốc, reset review. Không tự ghi đè Approved/
    Rejected. User hủy Pending/Approved; admin review từ token, stale 409.
26. 2026-11-03 — Support query/replies là plain text, original/replies không sửa/xóa;
    owner/admin mới đọc hoặc phản hồi. Reply và đổi trạng thái query cha dùng cùng
    transaction + RowVersion, buộc write dù clock trùng millisecond. User follow-up
    mở Open, admin reply thành InProgress; Closed chặn reply, admin được mở lại.
27. 2026-11-03 — Invitations là queue DB trên bảng đã có, quota 5/user/giờ và chặn
    trùng recipient/programme 10 phút bằng transaction lock. Worker opt-in 5 giây,
    claim Sending lease 2 phút, SMTP ngoài transaction, tối đa 3 lượt, backoff 1/5
    phút. Mất lease giữ failure chưa rõ, không tự resend. Sent chỉ sau SMTP acceptance;
    không có exactly-once giữa SMTP/DB. Mặc định tắt, chỉ SMTP loopback capture;
    không cho host ngoài qua cấu hình, không gửi email thật trong giai đoạn này.
28. 2026-11-03 — Gallery upload PNG/JPEG <=5 MB, <=4096 mỗi chiều; kiểm loại/cấu trúc,
    tên GUID, bytes ngoài wwwroot, owner XOR bất biến. Listing và URL bytes đều kiểm
    publication/parent; admin preview qua Bearer/blob, no-store/nosniff/sandbox.
    Caption/order lưu lần cuối vì không có RowVersion. Bù xóa file khi DB save lỗi,
    backup đồng bộ DB + files; không tự sweep orphan. Không đổi schema/dependency
    hoặc liên kết Ngos/Partners. API/flow/giới hạn: docs/COMMUNITY_AND_MEDIA.md.
29. 2026-11-03 — Theo yêu cầu mới, donate không bắt buộc đăng nhập. Giữ 16 bảng/
    Admin–User, Ngos/Partners độc lập. Donations.UserId nullable; DonorName/Email
    snapshot bắt buộc, backfill từ Users qua migration GuestDonations. Schema hiện
    hành 184 cột/19 FK/70 CHECK/30 NC index. Giữ initial migration lịch sử, không
    chạy lại init; Down của migration mới từ chối xóa snapshot tự động.
30. 2026-11-03 — Guest API riêng /api/guest-donations, checkout nonce 256 bit được
    server HMAC-SHA256 ký, hạn 24 giờ. Scope hash + IdempotencyKey có unique filtered
    index riêng; cùng payload trả cùng donation/capability. Access token HMAC theo
    checkout/donation, chỉ SHA-256 lưu DB, hạn 30 ngày; header X-Donation-Access.
    Email link dùng fragment, frontend bỏ fragment và giữ capability trong
    sessionStorage theo tab/donation. Không cookie/credentials nên không thêm
    cookie CORS/CSRF flow. Rate limit 60 requests/phút/IP/instance; reverse proxy
    production cần cấu hình HTTPS, log redaction và giới hạn nhiều instance phù hợp.
31. 2026-11-03 — Không claim/gộp lịch sử bằng email; user id luôn từ JWT khi dùng
    account API. Guest không đọc list/history; admin và owner/capability mới đọc
    snapshot riêng. SuccessfulDonationCount đếm mọi donation Paid; DonorCount và
    PaidDonorCount chỉ distinct UserId khác NULL, không suy ra danh tính từ email.
32. 2026-11-03 — Email xác nhận khách chạy ngoài payment transaction, chỉ SMTP local
    opt-in. Donation lưu Pending/Sending/Sent/Failed, lease và SentAt; Sent chỉ sau
    SMTP DATA accepted. SMTP lỗi không đảo Paid. Có endpoint retry với capability;
    không có outbox/worker hoặc exactly-once email, crash giữa SMTP/ghi Sent có thể
    cần retry sau lease, phải kiểm capture để tránh gửi trùng. Không lưu raw token
    để worker gửi lại; JWT key rotation làm checkout cũ không còn dùng được, còn
    access token đã phát vẫn kiểm bằng hash đến hạn.
33. 2026-11-04 — Người dùng giao hoàn thiện các phần còn thiếu và bổ sung yêu cầu
    08 rõ ràng. Chuẩn bị staging có coverage theo evidence, hướng cài từ ZIP và
    demo Admin/User/dữ liệu MINH HỌA; không nộp thay. Demo lấy bản sao test ở lúc
    reference-only, không backup giao dịch development vào bàn giao. Restore dùng
    DB GUID mới, không REPLACE/DROP DB đang dùng; kèm bytes upload/hash. Credential
    demo nằm artifact/submission local trong gói, không có secret production trong
    source. Browser QA/ảnh và thông tin nhóm chưa có phải giữ gap rõ, không suy
    tự động tests/API thành UI hoàn tất. Không đổi schema hoặc Ngos/Partners.

34. 2026-11-04 — Theo yêu cầu đồng bộ UI/UX mới, thay nội dung fintech/demo/AI giả
    bằng nghiệp vụ charity nhưng giữ design tokens, font, mega-menu, grid và hiệu ứng.
    Public discovery dùng tiếng Anh; CMS giữ ngôn ngữ biên tập; form tài khoản/
    thanh toán/quản trị tiếng Việt và có lang thích hợp. Không tự ghi lại DB.
35. 2026-11-04 — Public statistics/history/export là API chỉ đọc trên bảng hiện có.
    Chỉ Paid; campaign phải public, cause phải active khi tính quỹ chung. NGO count
    là NGO active; Completed không mặc nhiên chứng minh thành công tác động xã hội.
    History/search/CSV ẩn tên anonymous và không xuất email/userId/code/token/
    message/payment data. Export theo filter toàn bộ trang, giới hạn 10.000 dòng,
    chống formula injection. Không đổi quyền owner/admin hoặc guest capability.
36. 2026-11-04 — Events tái sử dụng programme activity calendar. Fund Utilization
    không giả lập kê khai/chi/chứng từ khi chưa có backend; hiển thị Not published
    và published updates. Privacy/terms lấy CMS; cần nội dung được duyệt trước khi
    coi là chính sách chính thức. Không thêm bảng hoặc nghiệp vụ chi tiền.

37. 2026-11-05 — Campaign listing/detail vẫn dùng Programme/NGO và route hiện có,
    không thêm chiến dịch cá nhân hoặc module song song. Tách implementation
    thành các component có mục đích rõ, giữ re-export tương thích. Thêm sort
    server và amount/date filters vào query hiện có, áp dụng đồng nhất cho CSV.
    Ngày public donation là UTC calendar day, gồm hết ngày cuối. Không đổi schema.
38. 2026-11-05 — NgoSlug/ProgrammeSlug là tham chiếu chỉ đọc trong DTO hiện có;
    không thay phân quyền hoặc payment logic. Chỉ GET donation Paid mới kích hoạt
    tải lại public amount/count. Refresh cùng path/session được opt-in giữ nội
    dung để không reset tab; khác route/session phải xóa dữ liệu cũ. Fund-use/
    chứng từ và tài khoản ngân hàng chưa có backend không được giả lập trong UI.

39. 2026-11-05 — Hoàn thiện lời mời theo yêu cầu mới: thay giới hạn local-only ở
    quyết định 27 bằng SMTP ngoài opt-in Email:AllowExternalDelivery + STARTTLS
    + frontend HTTPS. Giữ mặc định tắt và test chỉ loopback .invalid. Không đổi
    email receipt khách ở quyết định 32. Quota/cooldown cấu hình qua Invitations;
    vẫn khóa SQL sender, ba attempts/lease/backoff cũ và không exactly-once.
    Form báo Accepted/Pending riêng Sent; settings chỉ kiểm cấu hình, không
    khẳng định SMTP kết nối được. Không đổi 16 bảng, migration hoặc payment.

40. 2026-11-05 — Theo yêu cầu mới, UI Mời bạn đồng hành chuyển sang Gmail draft
    + copy link, cho khách trên campaign public và member chọn homepage/campaign.
    Luồng mới không gọi API Invitations/settings/history/retry, không tạo queue
    row hoặc báo Đã gửi. Giữ backend, dữ liệu và admin history ở quyết định 39.
    Dùng chung CampaignShare; URL/URLSearchParams, không to/cc/bcc, target _blank
    trực tiếp từ click. VITE_PUBLIC_SITE_URL là origin frontend công khai; thiếu/
    không hợp lệ dùng current origin. Share URL chỉ route / hoặc /programmes/:slug,
    không query/hash/token. Giữ donate route/payment, không migration hoặc dependency mới.

41. 2026-11-05 — Theo yêu cầu palette mới, thay UI đen/vàng chanh bằng kem/xanh
    trầm/đào. Role tokens trong frontend/src/theme.css, sửa hardcode tại nguồn,
    giữ cấu trúc hiện có; không CSS override theme chồng nhiều lớp. Tách divider
    và control border (#7B8F80); chữ lỗi #A9433E để đủ contrast; focus inverse kem
    trên vùng xanh. Giữ ảnh, font, kích thước/layout, API/payment/DB và luồng Gmail.
    Không migration/dependency hoặc nghiệp vụ mới.

42. 2026-11-05 — Người dùng yêu cầu thêm ảnh/dữ liệu thật để xem website. Nhập
    nội dung NGO/sự kiện có nguồn công khai dưới dạng tư liệu tham khảo, không
    giả nhận quan hệ đối tác/ủy quyền gây quỹ. Các mục nhập Completed, không
    AcceptsDonations/target/window; giữ nguyên donation/payment cũ. Ảnh Pexels
    có license chỉ minh họa, credit/caption nói rõ không phải ảnh chứng thực.
    Tool opt-in development local, reuse GalleryService/entities, không schema/
    migration/seed startup. Cover managed dùng API origin, không hardcode host.

43. 2026-11-05 — Banner đầu Home dùng chính ảnh trẻ em người dùng chọn và chỉ rõ
    tên tệp image007-4283-1727942706.webp. Lưu local, không thay ảnh khác hoặc
    tạo ảnh AI. Giữ màu tự nhiên, không phủ chữ/lớp màu lên ảnh; mobile đủ khung,
    desktop neo phía trên. Nội dung và CTA hiện có nằm bên dưới. Đây là ảnh
    minh họa Home; không gắn vào hoạt động NGO như bằng chứng thực hiện.

44. 2026-11-05 — Theo yêu cầu tiếp theo, bỏ thanh announcement toàn site và đưa
    ảnh vào cùng khối giới thiệu Home, thay vị trí banner độc lập ở quyết định 43.
    Desktop chia hai cột chữ/ảnh; mobile xếp dọc, ảnh đủ khung. Giữ nội dung,
    CTA, bảng màu và campaign spotlight hiện có.

45. 2026-11-05 — Người dùng chỉ rõ ảnh phải phủ khối hero và các nút đè lên ảnh,
    thay bố cục cạnh nhau ở quyết định 44. Chữ/CTA overlay, ảnh CSS cover,
    scrim xanh để dễ đọc; mobile nội dung ở dưới. Giữ nội dung/route/bitmap gốc.

46. 2026-11-05 — User yêu cầu dữ liệu đầy đủ để chạy luồng chuẩn. Thêm bộ workflow
    demo hư cấu được ghi nhãn rõ, lưu DB development qua service hiện có. Không
    bịa người ủng hộ/tài trợ thật. Admin mới dùng BootstrapAdmin, không nâng
    quyền tài khoản cũ; mật khẩu ngẫu nhiên local. Paid chỉ qua Mock gateway,
    giữ số liệu cũ; các trạng thái/anonymous/guest đủ để thử UX và phân quyền.
    Mode opt-in trong ContentImport, không schema/migration/startup seed/API mới.

47. 2026-11-05 — Bổ sung nội dung 8 trang About qua CMS hiện có theo yêu cầu
    người dùng. Chỉ thay placeholder được xác nhận; snapshot và RowVersion bảo
    vệ nội dung biên tập. Dùng plain text hiện có, không hardcode bài viết vào
    React, không tạo page/API mới. Không dùng số liệu demo làm thành tích xã hội
    thật; danh sách đội ngũ/đồng hành tiếp tục đọc TeamMembers/Partners.

48. 2026-11-09 — Theo yêu cầu popup Donate, giữ các URL tạo quyên góp và form/API
    hiện có, chuyển phần nhập thành native dialog với background location qua
    AppLink. Đóng trở lại trang gốc; trực tiếp/refresh vẫn mở popup trên danh sách
    chiến dịch. Sau tạo chuyển tới chi tiết/thanh toán mẫu hiện có. Panel tóm tắt
    dùng palette GiveAid, không thêm QR hoặc tài khoản ngân hàng từ ảnh tham khảo.
    Không đổi schema/payment/guest access; chọn nhanh số tiền chỉ đổi input form.

49. 2026-11-09 — User yêu cầu popup Donate gọn trong một màn hình, không cuộn phần
    thông tin. Thu gọn form và panel minh họa; dùng select cho đích thay danh sách
    thẻ, vẫn giữ tìm kiếm/phân trang. Mobile chỉ hiển thị phần nhập liệu; màn hình
    thấp có mật độ/bố cục riêng. Không đổi API hoặc luồng thanh toán mẫu.

50. 2026-11-09 — Theo yêu cầu làm lại UI/UX Admin và thông tin User, tách shell
    tài khoản khỏi navbar/footer công khai, menu Admin chia nhóm, member gọn hơn.
    Dashboard đọc database qua GET /api/admin/dashboard và /api/dashboard/me;
    Admin-only và subject owner được kiểm phía API. Tổng tiền/count chỉ Paid,
    giữ tách chương trình/quỹ chung, guest không tự gắn tài khoản theo email.
    Biểu đồ 7 ngày nhóm theo lịch Việt Nam UTC+7; không bịa phần trăm tăng trưởng
    hoặc số tiền đã chi. Không thêm schema/migration hoặc quyền sửa role/tài khoản.
    Hồ sơ cá nhân và bảng thành viên chỉ dùng trường đã có, giữ RowVersion.

51. 2026-11-09 — User làm rõ Admin không cần Hồ sơ của tôi, còn hồ sơ User phải
    là trang trong website và dễ thao tác. Chỉ /admin dùng WorkspaceLayout;
    /user chuyển thẳng /user/profile, dùng navbar/footer công khai và 5 mục tài
    khoản ngang. Bỏ component/dashboard User, giữ các luồng cá nhân đã có.
    Navbar/footer đổi theo role; Admin không có liên kết hồ sơ, truy cập profile
    bằng URL trở về /admin. Đăng nhập mặc định Admin → /admin, User → hồ sơ;
    giữ redirect đến tác vụ được yêu cầu trước. Không đổi API/quyền dữ liệu;
    Admin vẫn hoàn tất được donation cá nhân nếu mở từ website công khai.

52. 2026-11-10 — Hỗ trợ thành viên của Admin chuyển sang hộp thư kiểu ứng dụng
    nhắn tin theo yêu cầu người dùng: danh sách và hội thoại cạnh nhau, mobile
    một vùng tại một thời điểm. Giữ SupportQueries/QueryReplies, trạng thái và
    RowVersion hiện có; trao đổi vẫn riêng giữa owner và Admin. Tìm tên thành
    viên và xếp hoạt động gần nhất chỉ thay danh sách Admin; trích tin cuối
    bằng projection, không tạo schema/migration. Dùng polling 15 giây khi tab
    hiển thị và bản nháp trong bộ nhớ hộp thư; không tuyên bố realtime socket,
    online/đã đọc hoặc phân công nhân viên khi hệ thống chưa có dữ liệu đó.

53. 2026-11-11 — Theo ảnh tham khảo và yêu cầu ưu tiên chiến dịch, Home hiển thị
    3 chiến dịch gây quỹ nổi bật ngay dưới navbar, trước phần giới thiệu. Dùng
    API acceptsDonations=true/sort=most-funded hiện có; bỏ spotlight lớn lặp
    nội dung. Home và danh sách chiến dịch dùng chung thẻ gọn: ảnh 6:5 bo góc,
    thanh số tiền/%/ủng hộ phủ cuối ảnh, tên và thông tin tổ chức ngắn bên dưới;
    bố cục 3/2/1 cột theo màn hình. Giữ palette GiveAid, dữ liệu thực, popup
    Donate và nội dung chi tiết; không thêm API/schema hoặc dữ liệu featured.

54. 2026-11-11 — User làm rõ banner trẻ em và phần giới thiệu vẫn đứng đầu
    Home; chiến dịch nổi bật nằm ngay bên dưới banner. Điều chỉnh thứ tự ở
    quyết định 53, giữ thiết kế thẻ gọn cho Home và danh sách chiến dịch.

55. 2026-11-11 — Theo yêu cầu refactor UI /admin/gallery, thay form cố định
    bằng toolbar và modal tải ảnh; chọn chương trình qua searchable dropdown,
    kéo-thả/xem trước file local, chú thích và thứ tự mặc định 0. Thẻ lưu chỉ
    có ảnh, thông tin tĩnh và Sửa/Xóa; sửa trong modal, xóa vẫn xác nhận riêng.
    Giữ các state nghiệp vụ, hàm refresh/action, API và payload multipart/PUT/
    DELETE hiện có, preset URL và gắn ảnh vào programme/update. Chỉ thêm state
    giao diện; không sửa backend/schema/data hoặc ProgrammePicker trang khác.

56. 2026-11-11 — User yêu cầu ảnh trên website có popup kèm chi tiết bài viết,
    đăng nhanh và sắp xếp hợp lý. Home/gallery/ảnh chương trình dùng popup
    ảnh lớn + bài mô tả chương trình hoặc ProgrammeUpdate công khai đúng ID;
    không thêm gallery post/schema mới hoặc lấy bài private qua Admin API.
    Admin có hàng đợi tải nhiều ảnh vào chương trình qua POST từng tệp cũ,
    tự xếp sau ảnh hiện có, và modal sắp xếp cả bộ ảnh bằng kéo-thả/nút lên
    xuống rồi PUT displayOrder/caption cũ. Giữ upload đơn cho ảnh update và
    thứ tự tùy chỉnh. Chỉ bổ sung UI/client orchestration, không đổi hợp đồng
    API; thông báo thật khi partial failure, không giả tính atomic/idempotent.

57. 2026-11-30 — Theo yêu cầu mới nhất, public/member/Admin và Rich Text Editor
    cùng dùng American English (en-US), thay lựa chọn Admin VI trước đây. Giữ
    nguyên ngôn ngữ nội dung do người dùng gửi. Luồng quyên góp mới dùng USD,
    formatter chung, decimal chính xác phía server và integer cents phía client;
    PayPal nhận currency_code USD và chuỗi hai số thập phân. Chỉ xác nhận Paid
    sau khi server kiểm capture COMPLETED, currency, amount, recipient và reference.
    Không quy đổi Donations/PaymentTransactions lịch sử; các tổng USD loại VND.
    Chỉ cập nhật demo hệ thống khớp snapshot đã duyệt, với mục tiêu USD có chủ đích,
    backup đã VERIFYONLY và hash toàn bộ lịch sử tài chính trước/sau không đổi.
    Give-AID dùng tài khoản Business Sandbox riêng theo lựa chọn của người dùng;
    không lấy merchant Organization thay thế và không coi adapter test là live capture.

58. 2026-11-30 — Theo yêu cầu redesign public Use of Funds, hiển thị ba số liệu
    Amount Raised / Published Expenses / Reported Balance; phí, hoàn tiền và
    chuyển khoản nằm trong Financial details. Timeline một cột, mới nhất trước,
    chỉ Expense đã đối chiếu/xuất bản và Outcome đã xuất bản của campaign đang xem.
    Outcome dùng mốc CampaignUpdate trong sổ công khai và ProgrammeUpdate loại
    Result đã xuất bản; Progress vẫn thuộc Updates. Ảnh chỉ lấy từ gallery gắn
    đúng Result công khai, có caption/link chi tiết. Receipt chỉ dùng bản public
    đã duyệt, mở xem trong tab mới; bản gốc và Admin download giữ quyền cũ.
    Transfer vẫn có trong breakdown tài chính, không lẫn vào timeline công khai.
    Không đổi schema, dữ liệu development hoặc số tiền thanh toán lịch sử.

59. 2026-11-30 — User yêu cầu hoàn thiện dự án với đầy đủ dữ liệu luồng, các
    chiến dịch được phép donate, tuyển tình nguyện viên/ứng tuyển và hai đích
    nhận thành công. Cho phép thêm fixture demo có nhãn rõ tại development;
    dùng API thật cho post, ứng tuyển, xét hồ sơ, lịch, sổ chi và public evidence.
    Không chèn Paid giả, không đổi số tiền/currency lịch sử, không dùng merchant
    Organization thay cho Give-AID. Cấu hình GiveAid riêng được nạp user-secrets,
    các chiến dịch USD đang mở thiếu bên nhận dùng Give-AID collect-on-behalf
    và công bố đúng người nhận. Public donation catalogue lọc cả cửa sổ thời gian.
    Đối chiếu provider xác nhận donation 55 GiveAid $2.50 và donation 50 campaign
    $1.00 có COMPLETED capture, hai merchant khác nhau. Hai ý định mới 56/57
    chưa được PayPal xác nhận duyệt vẫn Pending. Email fixture chỉ chạy SMTP
    loopback, không gửi Internet. Hướng dẫn hiện tại: PROJECT_READY_20261130.md.

60. 2026-11-30 — Theo ảnh và yêu cầu ẩn các khoản VND cũ, public Donation History
    và CSV chỉ lấy Paid USD đúng campaign; tổng lượt, tìm kiếm, bộ lọc và phân
    trang dùng cùng phạm vi. Giữ nguyên bản ghi VND lịch sử trong database và
    luồng lưu trữ riêng. Bộ lọc số tiền public luôn ghi USD. Sửa Search bằng
    flex cố định độ rộng nút, input co giãn và white-space nowrap để không tách chữ.

61. 2026-11-30 — Flutter tiếp tục là app riêng cho khách/thành viên, dùng chung
    ASP.NET Core API và dữ liệu với web; không chuyển dashboard admin vào app.
    Dùng formatter/validator BigInt cents trong mobile, không ước tính chuyển VND
    thành USD. Eligibility và public finance publication/ownership do server kiểm.
    Use of Funds dùng cùng timeline Expense/Outcome, receipt công khai và ảnh/caption.
    Hướng dẫn thuyết trình, bảng tra màn hình/class và ví dụ sửa đặt trong README
    hiện có của mobile. Build/install không được coi là đã kiểm chứng launch,
    UI, PayPal capture hoặc iOS; ghi riêng các kết quả kiểm tra thực tế.

62. 2026-11-30 — Nhắn tin mobile dùng cùng support-query API, quyền chủ sở hữu
    và nhãn trạng thái như web. Điều chỉnh trình bày cho điện thoại bằng bubble
    và tin mới ở cuối; không giả lập realtime presence. GET polling 15 giây chỉ
    khi route hiện ở foreground, có refresh/resume và tải phản hồi cũ. Giữ các
    controller nháp ở route account.dart, tách phần hiển thị/xử lý hội thoại để
    hot reload bảo toàn dữ liệu đang nhập; không tự retry POST lỗi.
