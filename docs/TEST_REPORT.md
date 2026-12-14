## Sửa lỗi Share Campaign — 2026-11-05

Kết quả mới ngày 2026-11-17: build backend 0 warning/error; 155/155 backend
tests trên SQL Server riêng, không skip; frontend build/lint thành công và
217/217 tests qua 20 files. Chi tiết log và giới hạn tại
[COMPLETION_20261117](COMPLETION_20261117.md). Chưa xác minh PayPal Recent Activity
hoặc desktop/mobile bằng browser. Các kết quả giai đoạn cũ bên dưới là lịch sử.


- Frontend build và lint PASS; 118/118 test PASS, 10 file.
- Regression mới: không gọi native share kể cả khi API có sẵn; đóng bằng nút,
  Escape/toggle/click ngoài và trả focus; copy chỉ thành công sau clipboard write;
  denied/unavailable/timeout cho manual copy; đóng khi đang copy và bỏ kết quả trễ.
- HTTP module CampaignShare 200, production source không còn navigator.share hoặc
  thông báo Sharing completed. Không thay backend/DB nên không chạy lại SQL tests.
- Computer Use đã thấy popup Windows Share Busy, Escape timeout và mất accessibility
  của popup/Chrome; chưa xác nhận popup cũ đóng hoặc nghiệm thu panel mới qua UI.
- Log/checkpoint: artifacts/share-campaign-fix/. Popup cũ cần đóng bằng hệ điều hành
  trước khi reload trang; luồng mới chỉ dùng inline panel, không mở native picker.

---

## Campaign Integration — kết quả ngày 2026-11-05

| Kiểm tra | Kết quả |
| --- | --- |
| Frontend build / lint | PASS / PASS; Vite warning JS >500 kB |
| Frontend tests | 111/111 PASS, 9 file |
| Backend build | PASS; 0 warning/error |
| SQL Server integration | 102/102 PASS, 0 skip, test DB riêng hiện có; 2m34s |
| HTTP smoke | 20 API endpoint HTTP 200; frontend 200; CORS đúng 127.0.0.1:5173 |
| Public donor fields | Không phát hiện các trường riêng tư trong JSON/CSV kiểm tra; SQL test bảo vệ anonymous/search |
| Browser visual QA | Listing desktop và detail 940px quan sát ở lượt 04; bản UI cuối/mobile chưa nghiệm thu đầy đủ vì Computer Use chặn URL Chrome ở lượt 05 |

Bao phủ mới: server sorting/filter/paging, URL state và reset trang, card → detail,
đổi slug/ID không trộn campaign, 4 tab/keyboard, gallery selection, public share,
advanced donation filters/CSV nhất quán, loading/error, guest checkout đúng ID,
POST response chưa đủ để tự Paid, refresh totals/count sau GET Paid, giữ active
Tab khi focus refresh. Bộ cũ vẫn kiểm payment/guest capability/ownership/concurrency,
admin/public publication, community/gallery và schema SQL Server.

Không tạo/migrate/seed/drop DB hoặc thêm dữ liệu minh họa vào DB development để QA.
Chi tiết API và file sửa: [CAMPAIGN_INTEGRATION_REPORT.md](CAMPAIGN_INTEGRATION_REPORT.md).
Evidence: artifacts/campaign-integration/{frontend-build.log,frontend-lint.log,
frontend-tests.log,backend-build.log,backend-tests.log,http-smoke.json,before.json}.

---

## Cập nhật UI/UX Give-AID — 2026-11-04

Kết quả mới cho source sau đồng bộ UI (không phải kết quả gói staging cũ):

| Kiểm tra | Kết quả |
| --- | --- |
| Frontend build / lint | PASS / PASS; Vite còn cảnh báo bundle >500 kB |
| Frontend regression + refinement | 102/102 PASS, 8 file |
| Backend build | PASS, 0 warning/error |
| SQL Server integration | 101/101 PASS, 0 skip, DB test riêng hiện có |
| HTTP API / frontend / CORS | 26 endpoint API HTTP 200; frontend HTTP 200; localhost:5173 |
| Trực quan desktop/tablet/mobile | Chưa nghiệm thu, Computer Use không xác định được URL Chrome |

Test mới: API public Paid-only, anonymous name/search, privacy DTO/CSV, pagination,
exact aggregate delta, chống formula injection, hidden programme; frontend charity
content/error states, tìm kiếm, filters, CSV server, tab keyboard, legal fallback,
mega-menu inner-page routes, drawer scroll/focus/Escape. Regression giữ guest checkout,
payment retry/ownership và admin/community. Hai aggregate test cũ đã dùng baseline
cộng delta thay vì giả định DB test không có dữ liệu; không dọn data ngoài fixture.

Evidence: artifacts/ui-refinement/frontend-tests.log, backend-tests.log,
frontend-build.log, frontend-lint.log, backend-build.log, http-smoke.json.
Xem [báo cáo UI/UX](UI_REFINEMENT_REPORT.md) để biết file sửa và backend còn thiếu.
Không suy kết quả HTTP/DOM thành kiểm chứng hiển thị pixel hoặc browser E2E.

---

# Báo cáo kiểm thử GIVE-AID

## Giai đoạn 08 — bộ kiểm mới và kiểm gói giải nén, 2026-11-04

| Kiểm tra thực sự chạy | Kết quả/phạm vi |
| --- | --- |
| Backend build chuẩn | 0 warning/error; lần đầu override UseAppHost=false fail do xUnit yêu cầu apphost, bỏ override rồi pass |
| Full backend tests với test connection | 100/100 pass, 0 fail/skip, SQL Server thật; log phase08-20261104-backend-tests.log |
| Frontend source tests/lint/build | 94/94, 7 files; lint/build exit 0, 64 modules |
| EF/model/export/reference/ERD | Không drift; EF export khớp Current sau guard; reference 16/184, drawio 2 trang donation/type nullable và SVG guest fields khớp |
| Live guest API demo clone | Create replay cùng Id/token, payload khác 409; 2 scope khác nhau, missing/cross capability 404; Failed→retry→Paid, payment replay; account history không claim guest |
| Demo Admin/User/Result/progress/upload | Login thật cả 2 role, programme 400000.00/successful=2/account donor=1, Result public, upload PNG tham chiếu có nhãn minh họa |
| Final SQL backup | COPY_ONLY/CHECKSUM/VERIFYONLY; full restore vào DB mới GUID không REPLACE và DBCC CHECKDB; 16/184/19/70/30, Users2/Ngos4/Causes10/Programmes4/Donations3/Payments3/Result1/Gallery1 |
| Upload backup | File GUID 46148 bytes, SHA-256 và ImageUrl khớp bản restore, được kèm package |
| ZIP/extract integrity | CRC pass, MANIFEST mọi file SHA/size và hash sau giải nén khớp; source allowlist loại outputs/local secrets |
| Dependency/install trong bản giải nén | EF tool restore, dotnet locked restore; npm ci --no-audit 264 packages; backend build 0/0, frontend 94/94/lint/build pass |
| Runtime từ bản giải nén | API5090/web5179, config process-only/restore DB, Admin/User login, guest lookup Paid, User history, Result, media SHA, CORS/API base đều pass |
| New guest trên API rebuild | Create/replay/pay/Paid/lookup, missing/invalid/cross404; own fixture 1.23 cleanup ID/email/target, aggregate trở lại 400000.00 |
| Browser desktop/mobile/E2E/ảnh app | Chưa nghiệm thu đầy đủ; theo dõi riêng bằng GUI checklist, không suy diễn từ API/mocks |

Coverage từng R01–R15/E01–E03: [REQUIREMENT_COVERAGE](REQUIREMENT_COVERAGE.md).
Evidence source: artifacts/phase08/* và artifacts/phase07-browser/
phase08-20261104-backend-tests.log; bản chọn lọc ở evidence/ trong ZIP.
Extracted verification là thư mục giải nén sạch cùng Windows host, dùng caches
đã có, **không phải clean OS**. npm verification ngoài sandbox 11.12.1, Node
20.19.5, .NET 10.0.303. Audit mạng không chạy trong lượt ci --no-audit; không biến
deprecation hoặc audit lịch sử thành kết quả security audit mới. Không sửa lockfiles.

Các probe fail đã được sửa rồi kiểm lại: log path tương đối sai, UTF-8 script
fixture thiếu BOM trên Windows PowerShell 5, backup file export access denied,
Gallery column probe FileName thay vì ImageUrl, base URL probe request.ts thay
vì client.ts; không sửa production code để né những lỗi helper đó. Những lần fail
vẫn có logs, không được gọi là pass. Full restore cuối và verification cuối đã pass.

Development giữ Users0/Donations1/Payments1. Test có thêm dữ liệu ngoài fixture
trong lúc làm việc: Users3/Donations1/Payments1, được giữ nguyên; full suite đã
chạy trước thay đổi đó. Không dùng DB này để chạy lại checks cần baseline rỗng.
Demo/ZIP dùng clone riêng, không chứa giao dịch development hoặc dữ liệu test
người dùng mới tạo. Browser screenshots và thông tin nhóm còn thiếu giữ staging.

## Kiểm chứng bổ sung ngày 2026-11-04

Không chạy lại suites/build; 100 backend/94 frontend ở phần dưới là kết quả
2026-11-03. So manifest 195 file, chỉ helper QA và hai tài liệu thay từ checkpoint;
không sửa production code/config/schema trong lượt tiếp tục này.

| Kiểm tra thực tế | Kết quả |
| --- | --- |
| Read-only SELECT hai DB hiện có | Hai migrations, 16/184/19/70/30; constraints trusted/enabled, Partners FK=0; development Users=0/Donations=1/Payments=1, test Users=2/Donations=0/Payments=0 |
| Runtime cũ | Bốn cổng không còn listener; MSSQLSERVER Running; khởi chạy lại với email/seed tắt, không migration/reset |
| HTTP sau khởi chạy | 5080/api/health, 5173/, 5087/api/health, 5174/ đều 200 |
| Cleanup guest thiếu ID ghi nhận | Exit 1 đúng guard; transaction rollback, Paid + một payment và counts giữ nguyên |
| Cleanup guest có ID đúng | Exit 0; SQL xác nhận chỉ cause/donation/payment probe đã bị xóa, baseline test 2:9:0:0 phục hồi; admin/session browser chính giữ nguyên |
| Browser E2E/mobile | Chưa pass: browser host unavailable, native Chrome bị runtime dừng tại Return + getAXState vì không xác định URL đủ chắc chắn; dừng UI input |

Probe dùng tag riêng qa07-b0698958e368414389a19c762ea314a1, general-cause guest
12.34/mock payment Succeeded trên test DB, không email thật. Không lưu capability
hoặc raw card trong logs. Evidence: artifacts/phase07-browser/post-guest-qa/
guest-cleanup-result-20261104.json và cleanup-probe-*/expected-rollback.log;
SQL preflight resume-20261104-before-*.log ở thư mục cha. Counts kiểm trước/sau
probe, counter có thể tăng. Đây là API/SQL/helper test, không thay browser QA.
Runtime PID/log mới: post-guest-qa/runtime-20261104.json. 07 chưa hoàn tất, 08 chưa bắt đầu.

## Tiếp tục 07 sau guest — phiên QA đã sẵn, browser URL còn chặn

Lượt tiếp tục kế tiếp không có test pass mới: Chrome hiện tab trống, nhập URL QA
vào address bar thành công; Enter + getAXState bị runtime tự dừng vì không xác
định URL đủ chắc chắn. Dừng input; chưa xác minh trang QA render sau điều hướng.
Không tạo thêm dữ liệu, không đổi production source/schema hoặc chạy lại suites;
session post-guest-qa giữ nguyên để mở URL trong Google Chrome và chờ tải xong
trước lần quan sát tiếp. Đây vẫn là blocker công cụ, không phải thiếu ủy quyền QA.

Source checkpoint guest 195 file đối chiếu không đổi trước sửa. Chỉ cập nhật helper
Browser-QaSession cho schema mới/guest cleanup và hai tài liệu này; chưa chạy lại
backend/frontend suites, không chuyển 100/94 lịch sử thành kết quả mới.

Helper thêm guard GuestDonations/184 cột, GuestDonationIds và lọc guest cleanup
bằng ID + UserId NULL + email tổng hợp + target thuộc tag, chặn mọi donation ngoài
scope bằng NOT EXISTS tránh NULL semantics. Parser PowerShell pass; chưa thực
thi cleanup với guest donation mới ở lượt này, phần đó vẫn cần kiểm thực tế.

Read-only preflight giữ schema 16/184/19/70/30, constraints enabled/trusted,
Partners FK=0. Development trước QA Users=0/Donations=1/Payments=1; test Users=1/
Donations=0/Payments=0. Không sửa các bản ghi đó. Tạo session mới
`qa07-d745fa8f2c3c4a898276ecdb30bcad46` trên test DB, chỉ bootstrap thêm một admin;
chưa User/Other/đích/donation. Metadata GuestDonationIds=[]/CleanedUp=false tại
`artifacts/phase07-browser/post-guest-qa/session.json`.

Browser host vẫn unavailable. Native Chrome đọc được trang donate development;
yêu cầu mở tab mới bằng Ctrl+T rồi quan sát bị runtime tự dừng vì không xác định
URL đủ chắc chắn để enforce policy. Dừng mọi UI input, không bypass; không kết
luận đã kiểm browser QA 5174 hoặc E2E. HTTP readiness 5087 health/5174 frontend
và development 5080 health/5173 frontend đều 200, log http-readiness.json bên cạnh
session. Giữ server QA/session để mở URL http://localhost:5174/ trực tiếp trước
khi tiếp tục; development giữ nguyên. Chưa cleanup session này do phiên còn chờ
QA; các guest donation Id phải được ghi nhận trước cleanup. 07 chưa hoàn tất.

## Guest donation ngày 2026-11-03 — kết quả hiện hành

Yêu cầu mới bỏ login bắt buộc cho donate đã triển khai DB/API/UI. Schema hiện hành
16 bảng/184 cột/19 FK/70 CHECK/30 NC index; InitialCreate và các kết quả 176 cột
trong phần dưới là lịch sử. Ngos/Partners độc lập, admin/community/history vẫn giữ
auth. Migration GuestDonations đã chạy trên test và development hiện có.

| Lệnh | Kết quả mới |
| --- | --- |
| dotnet build GiveAid.slnx --no-restore | Exit 0; 0 warning/error |
| Upgrade-GuestDonations.ps1 -Mode Test | Legacy Paid donation 13.37 + payment giữ nguyên, backfill donor đúng; fixture cleanup đúng scope |
| Upgrade-GuestDonations.ps1 -Mode RunTests | Exit 0; **100/100 pass, 0 skip**, SQL Server thật |
| npm test | **94/94 pass, 7 files**, frontend mocks |
| npm run build / npm run lint | Exit 0; 64 modules / không warning/error |
| EF has-pending-model-changes | Exit 0, model khớp snapshot |
| Upgrade-GuestDonations.ps1 -Mode Development | Exit 0 sau development backup + VERIFYONLY hợp lệ |
| HTTP live | Health/programmes/settings/front 200, CORS đúng; guest checkout 200, thiếu access 404; account/admin anonymous 401 |

| Yêu cầu kiểm tra guest | Bằng chứng đã chạy |
| --- | --- |
| 1. Donate không login | GuestDonations.test.tsx public form → mock Paid; GuestDonationTests anonymous API → SQL Paid |
| 2. Account gắn đúng UserId | GuestEmailNeverClaimsAccount_UserGetsSnapshot; Phase05 ownership |
| 3. Invalid email/amount/target | AnonymousInput_IsValidated (5 cases), frontend invalid email/money và SQL constraints |
| 4. Double click/replay | GuestDoubleClick: đúng 1 Created + 1 OK, cùng Id/token, payload khác 409; SQL unique index thật |
| 5. Hai guest không truy cập nhau | Capabilities_DenyMissingWrongExpiredOtherDonation; scope/key độc lập |
| 6. Token sai/thiếu/hết hạn | Case capability kiểm GET/pay/reconcile/cancel và hết hạn, response không lộ email |
| 7. Không claim theo email | Guest nhập email user: UserId NULL, không nằm trong user history; account snapshot giữ khi profile đổi |
| 8. Failed retry | GuestFailedRetryProcessingAndReplays, Failed → Pending → retry đúng điều kiện |
| 9. Processing/duplicate result | Guest Processing chặn attempt mới, concurrent reconcile chỉ 1 Succeeded; Phase05 race/unknown/mismatch cũ cũng chạy lại |
| 10. Raised + successful count | Guest + user Paid=30.25, successful=2, account donor=1, general cause không cộng programme |
| 11. Migration/backfill | Legacy SQL fixture trước migration Paid/payment 13.37; script assert snapshot/FK/state/amount/key/hash rồi cleanup |
| 12. Admin/personal còn bảo vệ | Capabilities/account ownership, anonymous 401, User admin 403; frontend 5 protected routes |

SMTP local 2 cases: giữ Paid và Sending trước DATA ACK; SMTP 250 → Sent, 550 →
Failed, Paid giữ nguyên. Capture xác nhận link fragment đúng donation/token,
không dùng query token. Không gửi email thật ra ngoài. Chỉ lưu hash trong DB,
entity serialization không lộ hash/token; guest API không có list/email lookup.

Logs ở artifacts/guest-donations: backend-tests.log, frontend-tests.log,
frontend-build.log, frontend-lint.log, legacy-migration-check.log,
backup-verification.log, live-http-smoke.json. SELECT trước/sau prefix guest-before/
guest-after trong artifacts/phase07-browser: counts giữ nguyên, admin QA cũ còn.
Development Users=0, test Users=1, Donations/Payments=0 sau cleanup; constraints
trusted/enabled. Counter có thể tăng. Backup đầu sai đường dẫn đã thất bại; backup
development hợp lệ được tạo trước nâng cấp, backup test hợp lệ mới là sau nâng
cấp; VERIFYONLY không đồng nghĩa đã thử full restore.

Sau snapshot guest-after, người dùng tự thử trên development: browser đang ở
checkout guest với header Đăng nhập/Đăng ký và validation thẻ mẫu. Chỉ quan sát,
không sửa/gửi dữ liệu dở. SELECT guest-final xác nhận development Donations=1,
guest snapshot đủ, UserId NULL, Users=0/Payments=0; test vẫn Donations=0 và admin QA
cũ. Giữ nguyên donation người dùng, không coi là fixture để cleanup. Đây là UI
observation một phần, chưa phải toàn workflow browser E2E.

Chưa browser/mobile/E2E toàn dự án, clean restore/audit/deployment production.
Frontend mocks và SQL HTTP không được suy diễn thành browser pass. Không thay
schema để nới kiểm tra; source-before/manifest giữ tại artifacts/guest-donations.
Hợp đồng, chạy thử và giới hạn receipt/lease/sessionStorage xem GUEST_DONATIONS.md.

## Các lượt kiểm tra trước guest — bằng chứng lịch sử

Ngày: 2026-11-03. **Giai đoạn 07 chưa hoàn tất**: đã kiểm CLI/API/SQL tích hợp
và một phần desktop UI; mobile và toàn workflow E2E qua UI còn chưa hoàn tất.

## Phạm vi và môi trường

- Đọc lại AGENTS, PROJECT_SPEC, DECISIONS, PROGRESS, prompt 07 và source/config.
  Thư mục chưa là Git repository; không có Git diff/nhánh để kết luận sạch/bẩn.
  Manifest 179 file và bản source trước sửa ở `artifacts/phase07/`.
- .NET 10/EF SQL Server, React/Vite/TypeScript theo lockfiles hiện có. Không
  install/restore/audit dependency hoặc tạo lại DB.
- Development vẫn localhost/`GiveAidDB_Development`; SQL tests chỉ dùng
  `GiveAidDB_Tests_20261102_dc397007` hiện có, Windows Authentication. Test connection
  chỉ đặt trong process rồi khôi phục, không đổi user-secrets development.

## Resume lần 2 ngày 2026-11-03 — desktop một phần, sửa email NGO

Browser provider vẫn không khả dụng nhưng Computer Use đọc được URL/AX/screenshot
Chrome Guest hiện có. Kiểm thực tế trang chủ báo lỗi API, bật API/Vite QA rồi click
Thử lại tải thành công programme seed. Login admin tổng hợp mới qua UI, vào khu
vực thành viên/quản trị và danh sách NGO. Chỉ dùng test DB hiện có; chưa dùng
development hoặc admin QA cũ cho thao tác.

Tạo NGO qua UI khi bỏ trống email tùy chọn bị API từ chối. Form gửi email `""`,
DTO `[EmailAddress]` chấp nhận null. Sửa payload NGO thành email trim hoặc null
trong DirectoryPages.tsx, giữ validator server. Assertion hồi quy trong case
create NGO của App.test.tsx fail trước sửa (12/13 pass, 1 fail `expected '' to be
null`), sau sửa toàn frontend **85/85 pass**, 6 files. `npm run lint` và `npm run
build` exit 0; build 63 modules. Logs mới ở
`artifacts/phase07-browser/resume2/frontend-{tests,lint,build}.log`.

Qua browser gửi lại cùng form, vẫn để email trống: NGO mới xuất hiện trong admin
list, Id=206, tổng 3 NGO. Đã kiểm bản sửa qua UI/API/SQL thật. Khi mở programme,
quan sát timeout `computer-use request timed out: get_window_state`; lấy lại
window binding và thử quan sát một lần cũng timeout. Dừng UI theo recovery.
Không có programme/donation/result mới hoặc E2E/mobile pass; các screenshots
quan sát nằm trong kết quả công cụ, không có file ảnh nghiệm thu được xuất.

Session mới `qa07-5182ea7687834c48a7f24290f4cd3e43` và manifest/source-before/diffs
ở `artifacts/phase07-browser/resume2/`. Dừng server, xác nhận không còn listener
5087/5174, Cleanup đúng tag exit 0/CleanedUp=true. DB pre/post logs prefix
`resume2-before`/`resume2-after` trong thư mục cha khớp hoàn toàn: development
Users=0, test Users=1/admin cũ, mỗi DB 2 NGO và seeds/count/schema không đổi.
Không chạy lại backend checks trong lượt chỉ sửa frontend; 89 backend pass phía
dưới vẫn là lịch sử. Không sửa schema/connection/secrets/dependencies hay tạo lại DB.

## Resume đầu ngày 2026-11-03 — browser bị công cụ dừng

Đã kiểm lại source/config và manifest trước sửa, vẫn chưa có Git repository.
`dotnet build GiveAid.slnx --no-restore` exit 0, 0 warning/0 error. Không chạy lại
bộ tests hoặc frontend build/lint/tests trong resume này; 89/89 và 85/85 bên dưới
là bằng chứng bộ đầy đủ trước đó.

SELECT mới trước/sau ở `artifacts/phase07-browser/resume-before-*.log` và
`resume-after-*.log` xác nhận cùng schema/migration/constraints như bảng bên dưới.
Development Users=0; test Users=1 là admin active tổng hợp có trước, email khớp
session tag `qa07-3f953b62cf0f4e428bc8f162fa578c26` cũ. Không sửa/xóa tài khoản
này. Các seeds và bảng khác giữ số lượng cũ. Số Users=0 của test trong phần 07
trước là dữ liệu lịch sử, không phải hiện trạng mới.

Tạo session mới `qa07-710025a40da04016bf54e76f21847bc0` trên đúng test DB đã có
bằng script Browser-QaSession đã review; bootstrap một admin tổng hợp mới, không
ghi development. API listen localhost:5087, Vite localhost:5174 trỏ đúng API QA;
email và seed tắt, JWT ngẫu nhiên chỉ trong process. Không chạy Prepare hoặc tạo
NGO/programme/donation/result. Session metadata ở
`artifacts/phase07-browser/resume/session.json`.

Browser provider vẫn báo `The browser access host is unavailable`. Chrome khách
mở được qua Computer Use; đã quan sát new tab, nhập URL localhost:5174 và thấy
trang ERR_CONNECTION_REFUSED trước khi server chạy. Sau khi API/Vite chạy, reload
rồi yêu cầu quan sát thì runtime tự dừng vì không xác định URL đủ chắc chắn để
enforce policy. Đã dừng mọi UI input. Có query public từ API sau reload, nhưng
**chưa quan sát được UI app, chưa có desktop/mobile/E2E pass hoặc ảnh minh chứng**.
Lỗi tool và ghi nhận lượt này ở `artifacts/phase07-browser/resume/OBSERVATIONS.md`.

Đã dừng hai server và xác nhận không còn listener 5087/5174. Cleanup đúng session
mới exit 0, metadata CleanedUp=true; SELECT sau giữ test Users=1/admin cũ,
development Users=0 và các counts khác như baseline mới. Không phục hồi counters,
không tạo lại DB, sửa connection/secrets/schema/dependencies hoặc gửi email.
Chrome Guest còn mở vì runtime đã dừng UI. Giai đoạn 07 vẫn đang thực hiện.

## Kết quả bộ kiểm tra đầy đủ trước resume

| Lệnh/kiểm tra | Kết quả |
| --- | --- |
| `dotnet build GiveAid.slnx --no-restore` | Exit 0; 0 warning, 0 error |
| `dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress` với test connection | Exit 0; **89/89 pass, 0 fail/skip**; log `artifacts/phase07/integration-backend-tests.log` |
| `npm run build` tại frontend | Exit 0; TypeScript/Vite 7.3.7; 63 modules |
| `npm run lint` | Exit 0; không warning/error |
| `npm test` | Exit 0; 6 files, **85/85 pass**; HTTP mocks, chưa phải E2E browser |
| SELECT metadata/history/count development và test trước/sau | Cả hai exit 0; schema/count giữ nguyên, chi tiết bên dưới |

EF model-drift CLI, clean restore và npm audit không chạy lại ở 07; kết quả/giới
hạn tương ứng của 06 hoặc các giai đoạn trước là lịch sử, không báo thành kiểm
chứng mới. Chưa khởi chạy API/Vite riêng cho browser trong lượt này.

## Luồng tích hợp API/SQL vừa bổ sung

`tests/GiveAid.Api.Tests/Phase07IntegrationTests.cs` chạy HTTP TestServer với SQL
Server thật, dùng tài khoản/đích ngẫu nhiên trong test DB:

1. Admin tạo NGO, Cause và programme Ongoing nhận donation qua API, mục tiêu 100 VND.
2. User tạo donation 100.25, thanh toán mock Succeeded; tạo khoản 50.50, attempt
   Failed không tăng tổng, retry với key mới thành công trên cùng donation.
3. User trả thêm 25 VND general cause. Public programme chỉ tăng **150.75**, distinct
   donor=1 và vượt mục tiêu; không cộng quỹ chung. History có ba khoản Paid,
   donation retry có hai attempts và đúng một Succeeded.
4. Tài khoản khác không đọc hoặc pay donation của owner (404), history trống;
   User không đọc admin lookup (403), anonymous không đọc history (401).
5. Admin tạo Result draft; public chưa thấy. Publish bằng RowVersion rồi public
   timeline thấy đúng nội dung. Admin statistics tách 150.75 programme và 25 general
   cause, tổng 175.75.
6. Finally chỉ dọn children/đích mang slug ngẫu nhiên của scenario; helper tài
   chính dọn user/fixture thuộc tag riêng. Không đụng seed hoặc development data.

Đây là **integration workflow qua API**, không gọi là E2E browser. 88 case cũ
cũng chạy lại trong cùng bộ 89, gồm SQL constraints/concurrency và SMTP capture.

## Đối chiếu yêu cầu và bằng chứng hiện có

Các file test dưới đây đã chạy trong bộ hiện tại. “Có coverage” không đồng nghĩa
đã thử hết mọi tổ hợp input hoặc đã nghiệm thu UI trên thiết bị thật.

| Mã | Source/chức năng | Bằng chứng tự động hiện có | Giới hạn ở 07 |
| --- | --- | --- | --- |
| R01 | App routes/layout/menu responsive | App.test.tsx, Website.test.tsx, Community.test.tsx; browser trang chủ error/retry và điều hướng quản trị | Desktop mới kiểm một phần, chưa mobile/tất cả trang |
| R02 | AccountService/JWT, forms/guards | Phase03ApiTests, App.test.tsx, request.test.ts; browser login admin thành công | Chưa register/user flow đầy đủ qua browser |
| R03 | DirectoryService, NGO list/detail/admin | Phase03ApiTests, App.test.tsx; API workflow và browser tạo NGO email trống sau sửa | Chưa hoàn tất edit/hide/public detail qua browser |
| R04 | Cause API/UI và seed | Phase03ApiTests, SqlServerDatabaseTests; API workflow mới | Chưa browser selector/filter |
| R05 | DonationService, create form | Phase05PaymentTests, Donations.test.tsx; API workflow mới | Chưa browser checkout |
| R06 | Server mock adapter/reserve/apply/reconcile | Phase05PaymentTests: race/replay/unknown/mismatch/retry; workflow mới | Chưa nhập thẻ mẫu qua UI browser |
| R07 | ProgrammeService/admin/public | Phase04ApiTests, Website.test.tsx; workflow mới | Chưa datetime/native browser validation |
| R08 | RegistrationService/user/admin | Phase06CommunityTests, Community.test.tsx | Chưa browser interest/review/reapply |
| R09 | Partners API/UI độc lập NGO | Phase04ApiTests, Website.test.tsx; schema tests | Chưa browser CRUD/ẩn partner |
| R10 | About pages/team/supporters | Phase04ApiTests, Website.test.tsx | Chưa kiểm layout tất cả mục con |
| R11 | Help/Contact/Settings | Phase04ApiTests, Website.test.tsx | Chưa browser editing/branding |
| R12 | Admin users projection/role | Phase03ApiTests, App.test.tsx | Chưa browser member list |
| R13 | Queries/replies owner/admin/history | Phase06CommunityTests, Community.test.tsx | Chưa browser hội thoại/stale |
| R14 | Invitation queue/quota/retry/local SMTP | Phase06CommunityTests, Community.test.tsx; capture artifacts 06 | Chưa bật worker và gửi từ UI browser trên test DB |
| R15 | Gallery upload/managed bytes/publication | Phase06CommunityTests, Community.test.tsx | Chưa browser upload/preview |
| E01 | Paid-only/distinct programme progress | Phase04/05 SQL tests, Donations.test.tsx, workflow mới | Chưa xem tiến độ thật qua browser |
| E02 | Owner history/detail/retry | Phase05PaymentTests, Donations.test.tsx, workflow mới | Chưa browser history và wrong owner |
| E03 | Draft/publish Result/timeline/gallery | Phase04/06 tests, Website.test.tsx, workflow mới | Chưa browser publish → public |

## Database và bảo toàn — bộ kiểm tra 07 trước resume

Trước/sau: cùng migration `20261102131249_InitialCreate`, EF `10.0.11`, engine
`16.0.1210.3`. Mỗi DB giữ 16 bảng nghiệp vụ/176 cột/19 FK/66 CHECK/29 NC index;
Partners FK=0, FK/CHECK enabled/trusted. Counts: 9 Causes, 2 Ngos, 2 Programmes,
10 ContentPages, 1 SiteSettings; mọi bảng nghiệp vụ khác=0, gồm Users/Donations/
Payments/Community/Gallery. Log SELECT ở `artifacts/phase07/before-*.log` và
`after-*.log`. SQL tests có ghi/cleanup riêng; identity/rowversion counters có thể tăng.

Không create/drop/migrate/init/seed development, sửa connection/secrets, tạo admin
development, gửi email thật, push/publish/commit hoặc chỉnh Git identity.

## Browser ở lượt 07 trước resume bị công cụ dừng

Người dùng đã chọn **kiểm cả browser desktop/mobile trên test DB** trong lượt này;
ủy quyền đó vẫn được giữ cho lần tiếp tục. Không phải người dùng từ chối QA.

- Browser inventory báo không có browser provider: `The browser access host is unavailable`.
- Thử đường Windows Computer Use theo skill: chọn đúng Chrome từ inventory,
  chưa gửi input. Lần state đầu thiếu cờ observation hợp lệ, đã sửa yêu cầu rồi
  chọn lại window theo hướng dẫn; lần kế tiếp runtime **tự dừng Computer Use** vì
  không xác định URL browser đủ chắc chắn để enforce policy.
- Thông báo công cụ: `Computer Use has been stopped for this turn because it
  could not determine the current browser URL on Windows with enough confidence
  to enforce policy.` Đã dừng mọi UI input, không thử vượt chặn hoặc dùng công
  nghệ khác để bypass.
- Không có browser E2E, viewport mobile/desktop, ảnh minh chứng, QA account fixture
  dành cho browser hoặc server QA riêng được tạo. Không bịa screenshot/test pass.

## Phần cần tiếp tục để kết thúc 07

Khôi phục browser provider/Computer Use quan sát ổn định, giữ app trỏ test DB
và credentials tổng hợp mới theo SessionFile mới. Tiếp tục từ programme sau phần
login/admin/tạo NGO đã kiểm; chạy toàn workflow qua browser, kiểm mọi public/user/admin
route ở desktop/mobile, loading/empty/error/native validation và điều hướng;
ghi evidence thực, sửa lỗi phát hiện rồi chạy lại checks bị ảnh hưởng. Chỉ sau đó
mới kết luận giai đoạn 07 hoàn tất. Chưa chuyển sang đóng gói/nộp bài của 08.
