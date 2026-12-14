# Give-AID: bản local/Sandbox hoàn thiện — 2026-11-30

Website: http://localhost:5173. API: http://localhost:5080.
Public, member, Admin và editor dùng en-US; luồng mới dùng USD chính xác.
Phạm vi nghiệm thu này là website/API với PayPal Sandbox, không phải triển khai
nhận tiền thật. Không có CV hoặc thông tin ứng viên thật trong dữ liệu mới.

## Dữ liệu và các luồng đã chạy

| Luồng | Dữ liệu/đường dẫn hiện tại | Kiểm chứng |
| --- | --- | --- |
| Quyên góp Give-AID | `/support-giveaid`; recipient Give-AID, app key `GiveAid` riêng | Donation **55**, **$2.50 USD**, order `6T566367GE272860C`, capture `7C379588W0664482K`: PayPal trả COMPLETED, khớp amount/currency/merchant. |
| Quyên góp chiến dịch riêng | `/programmes/paypal-sandbox-usd-test`; app `Organization`, merchant khác Give-AID | Donation **50**, **$1.00 USD**, capture `7Y36162997265502B`: giao dịch đã có từ 18/11/2026, được đọc lại từ PayPal và xác nhận COMPLETED ngày 30/11. |
| Chiến dịch đủ điều kiện | Tại thời điểm kiểm có **8**: ID 7, 8, 9, 10, 11, 12, 16, 17 | Tất cả `canPay=true`; đúng cửa sổ nhận USD. ID 16 nhận trực tiếp qua Organization; các campaign còn thiếu tài khoản riêng dùng Give-AID thu hộ và công bố rõ người nhận trước checkout. |
| Chiến dịch không còn nhận | ID 1, 2 hết cửa sổ; 3–6 và 13 đã đóng; draft/canceled không được công khai | Không nằm trong danh sách donate đang mở; checkout bình thường bị khóa. Không mở lại thời gian do người dùng đã đặt. |
| Bài tuyển | **6 posts**, **5 opportunities**; 3 bài đã có được giữ nguyên. Thêm bài demo công khai `/volunteers/4`, bài nháp post 5 và intake đóng post 6 | Bài nháp trả 404 public; intake đóng không nhận đơn. Nội dung mới ghi rõ là demo hư cấu. |
| Thành viên ứng tuyển | Tổng **10 applications**. Bổ sung application 6–10 cho opportunity 4 | Đủ Submitted, Screened, InterviewScheduled, Accepted, Rejected qua API thật, có CV PDF hợp lệ. Không chỉnh hồ sơ đã có của người dùng. |
| Phỏng vấn/email | Application 8 và 9, lịch có giờ UTC+07:00 | Hai thư được mail service gửi qua SMTP **127.0.0.1:10825** và catcher nhận thực tế. Trạng thái Sent chỉ chứng minh SMTP local đã nhận, không phải gửi ra hộp thư Internet. |
| Use of Funds | Campaign 16, tab `?tab=funds`; expense 1 **$0.25** được ghi rõ là mẫu, outcome 29 có ảnh minh họa | Đi đủ Draft → Submit → Reconcile → Publish, tải bản public riêng rồi ApproveEvidence. Public tải đúng bytes bản đã duyệt; bản gốc không mở cho member. |
| Hỏi đáp và hoạt động | **13** support questions, **14** activity registrations đã có | Giữ đủ bốn trạng thái của mỗi luồng; không ghi đè nội dung cũ. |

Tổng dữ liệu hiện tại: 6 posts, 5 openings, 10 applications, 1 sample fund entry,
29 programme updates và 31 gallery images. Số chiến dịch mở thay đổi theo thời
gian đã đặt. Campaign 17 giữ nguyên hạn nhận tiền 20:00 ngày 30/11/2026 giờ Việt Nam.

Hai đơn thử bổ sung **56 ($2.50)** và **57 ($1.25)** vẫn Pending ở lần kiểm cuối:
PayPal báo còn chờ người mua duyệt. Chúng không có capture và không được tính là
thành công. Các xác nhận thành công ở trên chỉ dùng giao dịch 55 và 50 đã được
provider xác minh; không tự gán Paid hoặc dựng lịch sử thanh toán.

## Các màn hình dùng để trình bày

1. Admin `/admin/posts`: xem bài tuyển công khai, bài nháp, intake đã đóng;
   mở editor để xem body định dạng, yêu cầu, số vị trí và deadline.
2. Member `/volunteers/4`: đọc vai trò, Apply bằng tài khoản demo và CV PDF.
   `/user/applications` theo dõi đơn của chính mình; Admin `/admin/applications`
   có đủ trạng thái, ghi chú riêng, lịch và CV.
3. `/support-giveaid`: kiểm người nhận Give-AID và USD trước checkout.
   `/admin/donations/55` xem bằng chứng giao dịch thành công bằng tài khoản Admin.
4. `/programmes/paypal-sandbox-usd-test`: xem recipient Organization, quyên góp,
   Donations và Use of Funds. Admin `/admin/donations/50` xem capture chiến dịch.
5. `/admin/donations`: đổi phạm vi Give-AID/chiến dịch. Reconcile một payment đã
   thành công không tăng tổng lần hai. Khoản VND không cộng vào tổng USD.
6. Use of Funds có expense mẫu, View receipt và outcome có minh họa; ảnh ghi rõ
   demo, không được dùng làm bằng chứng đã thực hiện hoạt động cộng đồng thật.

Tài khoản demo và mật khẩu đã có nằm trong tệp local
`artifacts/workflow-demo/credentials.local.json` và `DEMO_ACCOUNTS.md` cùng thư mục.
Không đưa các tệp này hoặc user-secrets vào source/public. My Donations chỉ nhận
khoản thuộc tài khoản; donation khách vẫn cần link riêng, không tự ghép bằng email.

## Chạy lại và kiểm tra

API và Vite đang được giữ chạy. Khi khởi động lại:

```powershell
dotnet run --project backend/GiveAid.Api --launch-profile http -- --Email:Enabled=false --InterviewEmail:BackgroundEnabled=false --Database:SeedReferenceData=false
npm --prefix frontend run dev
```

Preview/apply fixture local:

```powershell
powershell -NoProfile -File scripts/Initialize-CompletionDemo.ps1
powershell -NoProfile -File scripts/Initialize-CompletionDemo.ps1 -Apply -ConfigureRecipients
powershell -NoProfile -File scripts/Test-CompletionReadiness.ps1
```

Apply yêu cầu bản sao lưu đã VERIFYONLY. Script dùng API thật, nhớ ID fixture,
không ghi đè bài/hồ sơ độc lập, không mở lại campaign hết hạn, không chèn Paid.
Đã chạy lại để kiểm không tăng số bản ghi. Các số tiền/currency lịch sử trước
fixture vẫn khớp SHA256; chỉ thêm hai ý định quyên góp Pending mới 56/57.

PDF/ảnh mẫu ở `data/completion-demo`, tạo bằng `tools/create_completion_demo_assets.py`.
Ba PDF đã được render và kiểm trực quan, không chứa dữ liệu cá nhân thật.
Dependencies PDF chỉ dùng cho generator, nằm trong `.tools` đã ignore.

Gửi lại mail demo chỉ dùng catcher local và chế độ tool
`GiveAid.ContentImport --completion-mail --apply`; tool từ chối nếu có thông báo
đang chờ của hồ sơ ngoài fixture. API/background email vẫn tắt. Không gửi Gmail
hoặc SMTP Internet trong quá trình hoàn thiện.

## Kết quả nghiệm thu

- **48 checks** runtime: đủ checkout hợp lệ, capture đúng hai merchant, báo cáo
  theo đúng phạm vi, reconcile không cộng trùng, CV privacy, receipt bytes,
  outcome photo/details, trạng thái tuyển dụng/hỏi đáp/hoạt động.
- Backend SQL Server regression: **180/180 pass**, không skip; build 0 warnings/errors.
- Frontend: **265/265 pass**; ESLint pass; production build pass với advisory
  main bundle >500 kB đã có.
- Backup database đã CHECKSUM/RESTORE VERIFYONLY trước dữ liệu mới. Bằng chứng:
  `artifacts/project-ready-20261130`, gồm `verified-sandbox-payments.json`,
  `readiness-verification.json`, `data-integrity.json`, local `.eml` và test logs.
- Chưa nghiệm thu trực quan website/mobile bằng browser automation vì browser
  access host unavailable và native CUA không xác định chắc URL để thực thi policy.
  Kiểm PDF bằng renderer local đã hoàn tất. Không deploy hoặc chuyển sang PayPal live.
