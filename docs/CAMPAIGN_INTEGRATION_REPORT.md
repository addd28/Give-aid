# Campaign Listing & Detail — 2026-11-04–05

## Audit trước sửa

- Có hai route độc lập /programmes và /programmes/:slug, dùng API thật, cùng
  ProgrammeCard, CampaignProgress, gallery, timeline và guest/account checkout.
- Listing có filter và server pagination nhưng thiếu sort; page không reset
  khi search/filter đổi và chưa đồng bộ URL, có nguy cơ trang rỗng sai ngữ cảnh.
- Detail đang xếp dọc, có hai tab Donation History/Fund Utilization; chưa có bốn
  tab Story/Updates/Donations/Fund Utilization, sidebar, share hoặc image gallery.
- Donation History đã có API Paid-only, anonymous/search, paging, CSV; cần mở rộng
  bộ lọc thời gian/số tiền bằng cùng query, không xây API/module mới.
- Fund Utilization chưa có expense/document backend hoặc dữ liệu kê khai. Giữ
  trạng thái chưa công bố; không thêm schema hoặc suy tiền chi từ tiền nhận.
- Payment do server xác nhận, guest capability/idempotency đã có. Thiếu link về
  campaign và public totals sau Paid; cần đọc lại campaign thật, không cộng client.
- Không có ảnh tham khảo được đính kèm trong lượt này; áp dụng cấu trúc mô tả của
  người dùng, không sao chép tài sản/branding Thiện Nguyện. Giữ design tokens.

Checkpoint nguồn: artifacts/campaign-integration/source-before/ và before.json.
Không phải Git repository, không tạo Git hoặc ghi đè checkpoint lượt trước.

## Trang và component đã hoàn thiện

- Giữ nguyên route /programmes, /donate, /events và /programmes/:slug. Listing và
  detail vẫn độc lập; PublicWebsite re-export để giữ tương thích các import cũ.
- Tách implementation hiện có thành CampaignListing, CampaignDetail,
  CampaignCard và CampaignTimeline; không giữ bản cũ song song.
- Card có ảnh thật nếu được xuất bản, tên NGO/category, Paid amount/goal/progress,
  số lượt thành công, thời hạn gây quỹ và trạng thái/lịch hoạt động. Khi chưa có
  ảnh, hiển thị rõ chưa công bố thay vì dùng ảnh chiến dịch giả.
- Grid 3/2/1 cột theo breakpoint 1100/640px. Search/category/NGO/status/sort/page
  lưu trong URL; lọc lại đưa về trang 1, reset/back khôi phục đúng lựa chọn.
- Detail desktop dùng grid 2fr/1fr (xấp xỉ 67%/33%), sidebar sticky. Tablet/mobile
  xếp gallery → fundraising/recipient → nội dung. Gallery mở rộng từ gallery đã
  có: cover, ảnh published, thumbnails, pagination; không tạo gallery API mới.
- Bốn tab Story/Updates/Donations/Fund Utilization có ARIA/keyboard; Story mặc
  định, Updates dùng timeline cũ, Donations dùng history/export cũ, Fund
  Utilization dùng phần hiển thị hiện có và trạng thái chưa công bố.
- Share dùng public URL của campaign đang chọn, không đưa guest capability vào
  URL chia sẻ. Sau bản sửa ngày 05, dùng inline panel có Close/Escape/click ngoài
  và Copy Link/manual copy; không gọi native share gây treo trên Windows.
- Sidebar lấy NGO slug từ campaign rồi đọc đúng NGO detail; chỉ hiển thị contact
  đã công khai. Không bịa thông tin tài khoản ngân hàng chưa có trong model.
- Skeleton, empty/error/retry, focus-visible/reduced motion dùng cùng palette,
  typography, button/card/progress hiện có; không đổi nhận diện Give-AID.

## API và donation flow

| API hiện có | Tích hợp/bổ sung |
| --- | --- |
| GET /api/programmes | Giữ search/causeId/ngoId/status/page/pageSize; thêm sort=soonest/newest/ending-soon/most-funded, có thứ tự Id ổn định |
| GET /api/programmes/{slug} | Bổ sung ngoSlug vào DTO/projection để sidebar liên kết đúng NGO |
| GET /api/ngos/{slug} | Đọc tên/logo/contact/address public của đúng người tổ chức |
| GET /api/gallery?programmeId=… | Gallery campaign gồm ảnh trực tiếp và ảnh update đã xuất bản, giữ kiểm quyền backend hiện có |
| GET /api/programmes/{slug}/updates | Timeline Progress/Result đã published, phân trang server |
| GET /api/programmes/{slug}/donations và /export | Tái sử dụng query; thêm minAmount/maxAmount/fromDate/toDate, validate decimal/ngày và áp dụng cùng bộ lọc cho CSV |
| Donation/account/guest detail | Thêm programmeSlug chỉ đọc trong DTO để quay lại đúng campaign sau Paid |
| Guest/account create/pay/reconcile | Giữ nguyên endpoint, capability, ownership, idempotency và logic thanh toán |

Sort most-funded chỉ tính Paid, không trộn quỹ chung hoặc khoản pending. Sort
ending-soon dùng cửa sổ gây quỹ (fallback lịch hoạt động khi không có) và xếp các
hạn đã qua xuống sau. Bộ lọc ngày quyên góp là ngày UTC, bao gồm hết ngày cuối.
Public history/CSV vẫn không trả contact/userId/donation code/token/payment data;
tên thật anonymous không xuất hiện hoặc trở thành điều kiện tìm kiếm.

Checkout preset được khóa vào campaign đã chọn; vẫn có link chọn campaign khác
và luồng generic chọn programme/cause. Khi đổi slug/id, form/tab/gallery/recipient
được reset theo campaign mới. Không thay guest donation thành bắt buộc đăng nhập.

Giao diện chỉ phát tín hiệu refresh khi GET donation detail xác nhận Paid;
không dùng riêng phản hồi POST payment để đánh dấu thành công hoặc cộng tiền.
Sau Paid, public campaign được tải lại từ server và hiển thị amount/count mới,
kèm link về đúng detail. Refresh khi focus/visibility giữ tab hiện hành, chỉ giữ
dữ liệu cũ của cùng path/session; đổi route hoặc session không dùng lại dữ liệu đó.

## Backend hoặc nội dung còn thiếu

- Chưa có expense records, supporting documents, declared spending hoặc expense
  breakdown API/model. Tab và sidebar ghi chưa công bố; không lấy tiền nhận làm
  tiền chi, không tạo bảng hay module giải ngân ngoài phạm vi.
- Chưa có trường tài khoản ngân hàng nhận tiền trong public NGO model; sidebar
  chỉ hiển thị thông tin tổ chức được API công bố.
- Campaign story hiện là plain-text Description và goal/date/location hiện có;
  không giả lập thêm trường nội dung không có trong DB.
- Dữ liệu local còn các NGO/campaign mẫu; giữ nguyên nhãn minh họa. Không tạo
  campaign/donation trong DB development để làm đẹp ảnh QA.

## Kiểm chứng thực tế

| Kiểm tra | Kết quả |
| --- | --- |
| Frontend tests | 111/111 PASS, 9 file; ngày 2026-11-05 |
| Frontend lint | PASS; ngày 2026-11-05 |
| Frontend production build | PASS ngày 2026-11-05; còn cảnh báo JS chunk 566,90 kB >500 kB |
| Backend build | PASS; 0 warning/error; ngày 2026-11-05 |
| SQL Server tests | 102/102 PASS, 0 skip ngày 2026-11-05; DB test riêng hiện có, không SQLite/InMemory; 2m34s |
| HTTP integration | 20 endpoint API HTTP 200, frontend HTTP 200, CORS đúng 127.0.0.1:5173; 0 phát hiện trường riêng tư trong public donation responses |
| Browser desktop/tablet | Ngày 2026-11-04 đã quan sát listing desktop và detail ở responsive width 940px qua Chrome |
| Browser mobile / nghiệm thu lại UI cuối | Chưa hoàn tất: lượt 04 bị ngắt trước ảnh 390px; ngày 05 Computer Use chặn do không xác định được URL Chrome đủ chắc chắn |

Test mới bao gồm sort/filter/page, card mở đúng detail, đổi slug reset dữ liệu,
bốn tab/keyboard, chọn ảnh gallery, public share URL, advanced search/CSV cùng
filter, lỗi/skeleton, guest checkout đúng ProgrammeId, không tự Paid theo POST,
tải totals/count sau server Paid, giữ tab khi refresh/focus. SQL test dùng transaction
rollback và fixture hiện có, kiểm Paid-only sorting, anonymous/privacy, date/amount
filter/validation, export và draft protection. Các test payment/concurrency cũ giữ
nguyên logic, không đổi schema hoặc xóa dữ liệu nền để làm test pass.

Lượt 04 ghi nhận lỗi module ERR_CONNECTION_REFUSED khi Vite cũ chỉ lắng nghe IPv6.
Đã chạy lại Vite trên IPv4 loopback 127.0.0.1; không mở host ra LAN hoặc thay CORS,
secret/config bền vững. Lượt 05 bật lại API/Vite sau khi process cũ đã dừng; email
và seed tắt ở process mới. URL xem source: http://127.0.0.1:5173/programmes.

Không suy test DOM/HTTP thành kiểm chứng pixel trên điện thoại thật. Không bypass
chặn Computer Use. Ảnh/thao tác browser đã quan sát nằm trong lịch sử tool của lượt
04, chưa tạo bộ screenshot bàn giao cho bản cuối. Chưa publish/push hoặc build lại
gói submission cũ.

## File thay đổi

| Thao tác | File |
| --- | --- |
| Sửa | `backend/GiveAid.Api/DTOs/DonationDtos.cs` |
| Sửa | `backend/GiveAid.Api/DTOs/WebsiteDtos.cs` |
| Sửa | `backend/GiveAid.Api/Services/DonationService.cs` |
| Sửa | `backend/GiveAid.Api/Services/ProgrammeService.cs` |
| Thêm | `docs/CAMPAIGN_INTEGRATION_REPORT.md` |
| Sửa | `docs/DECISIONS.md` |
| Sửa | `docs/PROGRESS.md` |
| Sửa | `docs/TEST_REPORT.md` |
| Sửa | `frontend/index.html` |
| Thêm | `frontend/src/api/useCampaignRefresh.ts` |
| Sửa | `frontend/src/api/useResource.ts` |
| Sửa | `frontend/src/community/GalleryPages.tsx` |
| Sửa | `frontend/src/donations/CreateDonation.tsx` |
| Sửa | `frontend/src/donations/DonationPages.tsx` |
| Sửa | `frontend/src/shared/donations.ts` |
| Sửa | `frontend/src/shared/website.ts` |
| Sửa | `frontend/src/styles.css` |
| Thêm | `frontend/src/website/CampaignCard.tsx` |
| Thêm | `frontend/src/website/CampaignDetail.tsx` |
| Thêm | `frontend/src/website/CampaignIntegration.test.tsx` |
| Thêm | `frontend/src/website/CampaignListing.tsx` |
| Thêm | `frontend/src/website/CampaignLoading.tsx` |
| Thêm | `frontend/src/website/CampaignTimeline.tsx` |
| Sửa | `frontend/src/website/CampaignTransparency.tsx` |
| Sửa | `frontend/src/website/PublicWebsite.tsx` |
| Sửa | `frontend/src/website/UIRefinement.test.tsx` |
| Sửa | `frontend/src/website/Website.test.tsx` |
| Thêm | `tests/GiveAid.Api.Tests/CampaignIntegrationTests.cs` |
| Sửa | `tests/GiveAid.Api.Tests/PublicTransparencyTests.cs` |

## Bản sửa tiếp theo: Share Campaign bị treo — 2026-11-05

Thay phần CampaignShare native bằng component CampaignShare.tsx có inline panel;
Close luôn hoạt động kể cả clipboard đang chờ, timeout clipboard 2,5 giây và không
báo thành công trước khi ghi được clipboard. Đã bỏ Sharing completed. Thêm
CampaignShare.test.tsx và điều chỉnh integration test; 118 test frontend/build/lint
PASS. Các số 111 test ở bảng trên là checkpoint Campaign Integration trước bugfix.

File riêng của bugfix: CampaignDetail.tsx, CampaignShare.tsx (mới),
CampaignShare.test.tsx (mới), CampaignIntegration.test.tsx, styles.css và ba tài liệu
PROGRESS/TEST_REPORT/CAMPAIGN_INTEGRATION_REPORT. Backend/DB không thay đổi.
Popup Windows cũ Busy/accessibility không phản hồi; không tuyên bố đã tự đóng được.
