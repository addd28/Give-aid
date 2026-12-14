# Rà soát và đồng bộ Give-AID — 2026-11-04

## Kết quả audit trước khi sửa

Đã đối chiếu routes, navigation constants, 10 section trang chủ, modal, footer,
directory, public CMS/programmes, auth/profile, donation/guest checkout,
community, admin editors, API client/DTO/services và CSS/assets hiện hành.
Snapshot source trước chỉnh sửa: `artifacts/ui-refinement/source-before/`.
Thư mục này không phải Git repository; không init Git hoặc ghi đè checkpoint cũ.

| Nhóm | Phát hiện | Hướng xử lý |
| --- | --- | --- |
| Chỉ thay nội dung | Meta title/description “Time is money”, Veloce; fintech sitemap, corporate navigation | Nội dung Give-AID; giữ typography, palette, mega-menu và grid |
| Đổi ý nghĩa | Hero workspace, corporate card bento, workflow silos, ROI calculator, AI advisor, global banking | Campaign overview, khám phá lĩnh vực, hành trình quyên góp, thống kê thật, cộng đồng |
| Cần API | Logo grid và testimonials giả; ticker tự tăng; số liệu savings/yield | NGO/partner/campaign/gallery hiện có; bổ sung thống kê chỉ đọc và lịch sử công khai |
| Loại bỏ phần không phù hợp | Demo modal báo gửi email/sandbox không có request; AI trả preset sau timeout; fake certifications/uptime | CTA điều hướng thật; không mô phỏng thành công |
| Giữ nghiệp vụ | Guest capability, auth/roles, decimal money, payment attempt/idempotency, admin CRUD, CMS publication, community/gallery | Không đổi schema, provider, token hoặc quyền |

Public pages hiện pha trộn tiếng Anh/Vietnamese: landing tiếng Anh, các màn nghiệp
vụ tiếng Việt. Ưu tiên tiếng Anh cho public discovery/navigation; bảo toàn validation
và nghiệp vụ tài khoản/quản trị đã có. Nội dung CMS/NGO/campaign do API quản lý,
không tự dịch hoặc ghi lại dữ liệu database.

## Khoảng trống backend ban đầu

- Không có public aggregate endpoint; không lấy thống kê admin để phục vụ khách.
- Không có public donation list/report. Cần DTO riêng, chỉ Paid, ẩn tên anonymous,
  không lộ email/UserId/donation code/capability/payment metadata.
- Không có expense records, amounts, supporting documents hoặc utilization API.
  Không thể suy chi quỹ từ tiền đã nhận; không thêm hệ thống giải ngân song song.
- Events sử dụng lịch hoạt động programme đã có; không có module event độc lập.
- Privacy/terms dùng CMS hiện có; không bịa chính sách đã được tổ chức phê duyệt.

## 1. Nội dung còn sót đã phát hiện

Ngoài từ khóa Ramp, audit tìm thấy Corporate Cards, Expense Management, Procure to
Pay, Treasury yield/APY, NetSuite/ERP, AI agents, Glass/Stack, employee headcount,
ROI giả định, Breville demo, 85.000 doanh nghiệp, testimonial không có nguồn,
uptime 99.999% và chứng nhận SOC/PCI/ISO không có bằng chứng. Meta còn Veloce và
“Time is money”. Các hình minh họa dạng thẻ ngân hàng/ledger cũng sai nghiệp vụ.

## 2. Nội dung đã chuyển sang Give-AID

- Hero: thông điệp thiện nguyện, Explore Campaigns/Learn More/Donate Now và một
  campaign thực từ API; bỏ ticker tự tăng, email doanh nghiệp và quà demo.
- Bento: chiến dịch, NGO, lĩnh vực, hoạt động và lịch sử tài khoản; giữ grid
  2 card lớn + 3 card nhỏ, hover, typography và bảng màu hiện có.
- Advisor: tìm chiến dịch theo tiêu đề và lĩnh vực thực; không còn AI preset.
- Workflow: ba bước tìm hiểu, hỗ trợ, theo dõi; không còn giả lập ERP/reimbursement.
- Impact: campaign Completed và cập nhật Progress/Result đã công bố từ API;
  không dựng testimonial hoặc gắn tên công ty ngoài hệ thống.
- ROI: thống kê Paid thật trong bản cài đặt, đếm NGO active và trạng thái campaign;
  ghi rõ tiền đang được mô phỏng, không diễn giải số tiền demo thành tác động thực.
- Global/receipts: tham gia cộng đồng, lịch sử tài khoản và gallery được công bố.
- Footer/meta: Give-AID, sitemap đúng nghiệp vụ, contact từ SiteSettings,
  privacy/terms qua CMS với thông báo rõ nếu tài liệu chưa được công bố.
  Không tự bịa social links hoặc chính sách được tổ chức phê duyệt.

## 3. Component và design system

Giữ font Plus Jakarta Sans/IBM Plex Mono, các design token, màu solar/smolder,
dot-grid hero, dusk gradient, rounded cards, section spacing và motion/hover.
Đổi tên các section sai nghiệp vụ; bỏ DemoModal và dữ liệu testimonial/preset giả.
Thêm SectionFrame dùng chung và CampaignProgress dùng cả hero, card và detail.
Money vẫn định dạng bằng BigInt để giữ decimal(18,2); Number chỉ dùng cho thanh
progress/nhãn phần trăm. Dùng lại DataState/Pagination, bổ sung nhãn tiếng Anh.

Navbar giữ mega-menu/drawer, thay toàn bộ nội dung/đích đến. Desktop bắt đầu tại
1280px để tránh nhồi menu ở tablet; mobile có khóa cuộn, vòng focus, Escape trả
focus và đóng khi resize sang desktop. Thêm focus-visible và reduced-motion CSS.
Donation History/Fund Utilization có tab semantics và hỗ trợ phím mũi tên/Home/End.

## 4. Trang và routing đã đồng bộ

Trang chủ, /donate, /programmes, /programmes/:slug, /ngos, /ngos/:slug,
/causes, /causes/:slug, /about và các trang con, /help, /contact, /partners,
/gallery, /events, /privacy, /terms. Events tái sử dụng programme với mặc định
Upcoming; card hiển thị thời gian và địa điểm. Filter/search/page đồng bộ URL.
Các route tài khoản/quản trị và guest donation cũ được giữ nguyên.

Public discovery/navigation dùng tiếng Anh. Dữ liệu CMS/NGO/programme giữ ngôn ngữ
của nội dung do admin quản lý; form nghiệp vụ tài khoản/thanh toán/quản trị vẫn
tiếng Việt theo nền dự án, có khai báo lang phù hợp. Không tự dịch/ghi lại DB.

## 5. Tích hợp API

| Chức năng | Endpoint | Kết quả |
| --- | --- | --- |
| Campaign listing/detail/progress | GET /api/programmes, /api/programmes/{slug} | Dùng dữ liệu Paid/goal/NGO thật, không fallback mock |
| NGO/cause/detail/campaigns của NGO | GET /api/ngos, /api/causes và các endpoint con hiện có | Kết nối hiện có được bảo toàn, đồng bộ UI |
| Impact/updates | GET /api/programmes/{slug}/updates | Chỉ dữ liệu published qua service hiện có |
| Gallery/partners/contact | GET /api/gallery, /api/partners, /api/settings | Thay dữ liệu marketing hardcode bằng dữ liệu thật |
| Thống kê công khai (mới) | GET /api/statistics | Paid thuộc campaign công khai hoặc cause active; active=Ongoing, completed=Completed, NGO=IsActive |
| Lịch sử công khai (mới) | GET /api/programmes/{slug}/donations | Search, anonymous=true/false, page/pageSize; chỉ Paid |
| CSV công khai (mới) | GET /api/programmes/{slug}/donations/export | Tất cả kết quả theo filter, không chỉ trang đang xem; tối đa 10.000 dòng và báo lỗi nếu vượt |
| Guest/account donation, payment, auth/profile/admin | Endpoint hiện hành | Giữ nguyên service, validation, capability, idempotency và quyền; regression suites pass |

DTO công khai chỉ có donorName (Anonymous Donor nếu ẩn danh), isAnonymous, amount,
currency, paidAtUtc. Không có email, userId, donation code, lời nhắn, token/hash,
idempotency key hoặc payment metadata. Search không thể suy tên thật của anonymous.
CSV quote/escape và vô hiệu hóa các đầu vào có thể thành spreadsheet formula.
Endpoint ẩn campaign không trả list hoặc export. Không sửa entity/migration/schema.

## 6. Backend/dữ liệu còn thiếu

- **Fund utilization chưa triển khai nghiệp vụ đầy đủ:** hiện không có model/service
  cho expense records, declared spending, document-backed spending và supporting
  documents. Tab hiển thị Not published, không dùng số 0 hoặc tiền nhận để suy chi.
  Vẫn có timeline cập nhật published và đường liên hệ. Các contract cần thiết nếu
  được duyệt triển khai sau: GET /api/programmes/{slug}/fund-utilization,
  /expenses và /expenses/{id}/documents; các endpoint này **chưa tồn tại**.
- Privacy/terms: dùng GET /api/pages/privacy-policy và
  /api/pages/terms-and-conditions hiện có theo cấu trúc CMS; cần admin xuất bản nội
  dung đã được duyệt. Route UI đã tồn tại và có fallback giải thích/Contact Us.
- Không có event module độc lập; lịch hoạt động được lấy từ programme hiện có.
- Thanh toán vẫn là mock theo kiến trúc đã chốt. Không thêm gateway hoặc buộc login.

## 7. Danh sách file đã sửa

Danh sách được đối chiếu byte/hash với snapshot trước khi sửa.

| Thao tác | File |
| --- | --- |
| Sửa | `backend/GiveAid.Api/Controllers/WebsiteControllers.cs` |
| Sửa | `backend/GiveAid.Api/DTOs/WebsiteDtos.cs` |
| Sửa | `backend/GiveAid.Api/Services/ProgrammeService.cs` |
| Sửa | `docs/DECISIONS.md` |
| Sửa | `docs/PROGRESS.md` |
| Sửa | `docs/TEST_REPORT.md` |
| Thêm | `docs/UI_REFINEMENT_REPORT.md` |
| Sửa | `frontend/index.html` |
| Sửa | `frontend/src/App.test.tsx` |
| Sửa | `frontend/src/App.tsx` |
| Sửa | `frontend/src/api/request.ts` |
| Sửa | `frontend/src/auth/AccountPages.tsx` |
| Sửa | `frontend/src/community/GalleryPages.tsx` |
| Thêm | `frontend/src/components/CampaignProgress.tsx` |
| Sửa | `frontend/src/components/DataStates.tsx` |
| Sửa | `frontend/src/components/layout/Footer.tsx` |
| Sửa | `frontend/src/components/layout/NavBadgeIcon.tsx` |
| Sửa | `frontend/src/components/layout/Navbar.tsx` |
| Thêm | `frontend/src/components/sections/ActivityGallerySection.tsx` |
| Bỏ | `frontend/src/components/sections/AgentDeepDiveSection.tsx` |
| Bỏ | `frontend/src/components/sections/AiAdvisorSection.tsx` |
| Bỏ | `frontend/src/components/sections/BentoSuiteSection.tsx` |
| Sửa | `frontend/src/components/sections/BottomCtaSection.tsx` |
| Thêm | `frontend/src/components/sections/CauseExplorerSection.tsx` |
| Thêm | `frontend/src/components/sections/CommunitySection.tsx` |
| Thêm | `frontend/src/components/sections/GivingJourneySection.tsx` |
| Bỏ | `frontend/src/components/sections/GlobalScaleSection.tsx` |
| Sửa | `frontend/src/components/sections/HeroSection.tsx` |
| Thêm | `frontend/src/components/sections/ImpactSection.tsx` |
| Bỏ | `frontend/src/components/sections/LogoGridSection.tsx` |
| Thêm | `frontend/src/components/sections/NgoSection.tsx` |
| Bỏ | `frontend/src/components/sections/ReceiptsWallSection.tsx` |
| Bỏ | `frontend/src/components/sections/RoiBannerSection.tsx` |
| Thêm | `frontend/src/components/sections/SectionFrame.tsx` |
| Thêm | `frontend/src/components/sections/StatisticsSection.tsx` |
| Thêm | `frontend/src/components/sections/WaysToGiveSection.tsx` |
| Bỏ | `frontend/src/components/sections/WorkflowChaosSection.tsx` |
| Bỏ | `frontend/src/components/ui/DemoModal.tsx` |
| Sửa | `frontend/src/data/landingData.ts` |
| Sửa | `frontend/src/data/navigationData.ts` |
| Sửa | `frontend/src/directory/DirectoryPages.tsx` |
| Sửa | `frontend/src/donations/Donations.test.tsx` |
| Sửa | `frontend/src/shared/website.ts` |
| Sửa | `frontend/src/styles.css` |
| Thêm | `frontend/src/website/CampaignTransparency.tsx` |
| Thêm | `frontend/src/website/PolicyPage.tsx` |
| Sửa | `frontend/src/website/PublicWebsite.tsx` |
| Thêm | `frontend/src/website/UIRefinement.test.tsx` |
| Sửa | `frontend/src/website/Website.test.tsx` |
| Sửa | `tests/GiveAid.Api.Tests/Phase05PaymentTests.cs` |
| Sửa | `tests/GiveAid.Api.Tests/Phase07IntegrationTests.cs` |
| Thêm | `tests/GiveAid.Api.Tests/PublicTransparencyTests.cs` |

## 8. Build và kiểm thử thực tế

| Kiểm tra mới | Kết quả |
| --- | --- |
| npm run build | PASS; TypeScript + Vite production build |
| npm run lint | PASS |
| npm test -- --reporter=dot | 102/102 PASS, 8 file test |
| dotnet build GiveAid.slnx --no-restore | PASS; 0 warning/error |
| dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress | 101/101 PASS, 0 skip; SQL Server test DB riêng hiện có |
| HTTP smoke | 26 endpoint API HTTP 200; frontend HTTP 200; CORS đúng localhost:5173 |
| Public donation privacy | HTTP body không có các trường riêng tư; SQL test xác nhận anonymous, search, paging, CSV, Paid-only, draft protection và exact totals |
| UI state/accessibility tự động | Loading/error, empty/fallback, search navigation, filters, CSV, keyboard tabs, mobile drawer scroll/focus/Escape có test |
| Browser trực quan desktop/tablet/mobile | CHƯA NGHIỆM THU: Computer Use bị dừng do không xác định được URL Chrome trên Windows đủ chắc chắn |

Hai integration test cũ giả định DB test trống nên lỗi khi đã có dữ liệu ngoài
fixture. Đã đổi assert aggregate thành baseline + delta của scenario, giữ nguyên
data nền và các kiểm tra phân quyền/tiền; không dọn DB để làm test pass.
Test mới chạy trong transaction rollback; test payment/community hiện có giữ
cleanup theo random tag như trước.

Log và JSON thực tế: artifacts/ui-refinement/{frontend-build.log,
frontend-lint.log,frontend-tests.log,backend-build.log,backend-tests.log,
http-smoke.json,servers.json,changed-files.json}. API/Vite giữ chạy ở
http://localhost:5080 và http://localhost:5173; không gửi email thật hoặc seed DB.

## 9. Vấn đề còn tồn tại

- Chưa có browser screenshot hoặc nghiệm thu layout thực trên ba kích thước;
  test DOM/CSS review không thay thế việc này. Không thử bypass chặn Computer Use.
- Vite còn cảnh báo bundle JS >500 kB (~555 kB minified); build vẫn thành công.
  Không đổi dependency/lockfile hoặc mở rộng refactor bundling ngoài yêu cầu.
- Dữ liệu development hiện có chứa tổ chức/chương trình minh họa và giao dịch mô
  phỏng. UI không tự thay nội dung đó hoặc coi chúng là kết quả thực ngoài đời.
- Expense/document backend và nội dung pháp lý còn thiếu như mục 6.
- Không build lại gói submission/ZIP cũ, publish, push hoặc gửi thông báo cho ai.

