# Rà soát nội dung công khai tiếng Anh — 2026-11-15

Phạm vi là mục 5 của yêu cầu: sửa dự án hiện có, website công khai bằng tiếng Anh,
Admin bằng tiếng Việt. Không thay schema, quan hệ, số tiền, lịch hoạt động, trạng thái
chiến dịch, quyền truy cập hoặc lịch sử giao dịch. Không gửi thư thật.

## Nội dung đã sửa

- Giữ menu Home, Donate, Help Centre, About Us, Our Partners, Register. Hoàn thiện
  tiếng Anh ở chiến dịch nổi bật, chia sẻ/copy, Gmail, quyên góp khách/thành viên,
  thanh toán mô phỏng, đăng ký/đăng nhập/hồ sơ, thư viện ảnh, đăng ký tham gia,
  hỏi đáp, trang 404, nhãn hỗ trợ đọc màn hình và trạng thái tải/rỗng/lỗi.
- Gmail dùng tiêu đề và nội dung tiếng Anh, giữ nguyên tên chiến dịch và URL công
  khai đã chọn, không điền người nhận. Chỉ Gmail quyết định việc gửi; Give-AID
  không thông báo “đã gửi” khi mới mở bản nháp. Thư SMTP mời và xác nhận quyên góp
  khách cũng được biên tập sang tiếng Anh; không bật cấu hình gửi thư.
- Giao diện chung dùng `frontend/src/locales/en.json` và `locales/ui.ts`, chọn
  tiếng Việt cho `/admin`, tiếng Anh cho website và khu vực thành viên. Dự án
  không có bộ chọn EN/VI hay hai bản nội dung CMS; không thêm bộ chọn giả.
  Nội dung do Admin nhập vẫn hiển thị nguyên văn, không dịch tự động theo từ điển UI.
- API nhận `Accept-Language: en/vi`; catalogue `Infrastructure/ApiMessages.en.json`
  dịch tiêu đề lỗi và lỗi từng trường. API Admin luôn dùng thông báo tiếng Việt.
  Duy trì phản hồi tiếng Việt cho client cũ không gửi ngôn ngữ. Nội dung CMS và
  tên riêng không đi qua bộ dịch thông báo.
- Admin có nhãn trường “Công khai · tiếng Anh”, hướng dẫn giữ tên riêng/số liệu/
  ngày tháng, nút Lưu bản nháp/Xuất bản/Ẩn chiến dịch và xác nhận ẩn có tên bản ghi.
  Ẩn chiến dịch dùng trạng thái Đã hủy theo nghiệp vụ sẵn có; không xóa lịch sử.
- Không đưa các email dành riêng cho kiểm thử (`.invalid`, `.example`,
  `example.com/net/org`) thành địa chỉ liên hệ hoạt động trên website.

## SQL Server và nguồn khởi tạo

Đã đọc nội dung `GiveAidDB_Development` trên localhost, lập bản đối chiếu trước/sau
tại `data/english-content-review.json` và áp dụng bằng
`scripts/Apply-EnglishContent.ps1 -Apply`.

108 bản ghi đã biên tập: 11 trang CMS, 9 lĩnh vực, 6 NGO, 15 chiến dịch,
27 cập nhật, 6 đối tác, 4 hồ sơ đội ngũ, 29 chú thích ảnh và 1 thiết lập website.
Bản sao trước sửa ở `artifacts/english-review/content-backup-*.json`.
Script giới hạn đúng DB local, bảng và trường nội dung; dùng tham số SQL, một
transaction, kiểm tra giá trị trước sửa, khóa hàng khi ghi và bỏ qua giá trị đã
đúng. Nếu Admin đã sửa độc lập thì rollback, không ghi đè. Chạy lại ở chế độ
chỉ đọc sau sửa trả `ChangedRecords: 0` cho cả 108 bản ghi.

Đã đồng bộ seeder tham chiếu, catalogue NGO/hoạt động/ảnh, nội dung About và
nguồn nhập bộ mô phỏng để không tái tạo bản tiếng Việt cũ. Không chạy lại seed,
import dữ liệu, migration hoặc reset DB trong lượt này. SQL reference/export và
backup bàn giao lịch sử không được coi là nguồn dữ liệu đang chạy, không sửa lại.

Các tên riêng như Saigon Children’s Charity CIO, Blue Dragon Children’s Foundation,
Phương Ninh, Ba Chúc, Lào Cai, Tết, tên nhân vật và tác giả ảnh được giữ đúng.
Ngày, ước lượng và số liệu trong bản tham khảo được giữ nguyên cùng URL nguồn đã
có. Việc biên tập dựa trên tài liệu đã lưu trong dự án, không phải cuộc xác minh
độc lập mới về tổ chức hay hoạt động. Không suy ra quan hệ đối tác/quyền gây quỹ.

Nhãn `[DEMO]`/“mẫu” trong các hồ sơ giới thiệu được đổi thành `[Simulation]` với
mô tả rõ tính hư cấu. Bộ dữ liệu học tập vẫn được bảo toàn, không đổi thành hoạt
động thật. Giữ slug cũ để không làm hỏng URL. Các tên/nhãn trong snapshot giao
dịch và tài khoản cũ không bị sửa để bảo toàn lịch sử. Chú thích ảnh 29 chỉ có
`lll` được bỏ trống; không tự viết nội dung cho ảnh chưa được mô tả.

FAQ Help Centre được lưu thêm một mục hướng dẫn xem Updates bằng API Admin.
Đã đọc lại nội dung từ API công khai hai lần và từ một kết nối SQL độc lập.
Hai trang chính sách mới (ID 12, 13) được lưu dưới dạng bản nháp có nhắc việc
biên tập, không công khai văn bản chưa được duyệt.

## Mục Admin cần bổ sung hoặc duyệt

| Vị trí trong Admin | Nội dung còn thiếu |
| --- | --- |
| `/admin/settings` | Email liên hệ thật, điện thoại, địa chỉ và nội dung liên hệ tiếng Anh được xác nhận. Email `.invalid` hiện chỉ là cấu hình thử, không thể nhận thư. |
| `/admin/content/12/edit` | Privacy Policy: cần bản tiếng Anh chính thức được duyệt. Đang là bản nháp. |
| `/admin/content/13/edit` | Terms and Conditions: cần bản tiếng Anh chính thức được duyệt. Đang là bản nháp. |
| `/admin/team` — ID 1–4 | Hồ sơ hiện hư cấu. Cần tên, chức vụ, giới thiệu và ảnh được người thật cho phép công bố. |
| `/admin/partners` — ID 1–6 | Hồ sơ/logo minh họa. Cần xác nhận quan hệ, tên/logo/link và mô tả tiếng Anh được duyệt. |
| `/admin/ngos` — ID 1, 2, 5, 6 | NGO hư cấu. Cần hồ sơ tổ chức đã xác minh nếu thay bộ học tập bằng nội dung vận hành. ID 3, 4 là hồ sơ tham khảo, không xác nhận quan hệ đối tác. |
| `/admin/programmes` — ID 1, 2, 7–15 | Chiến dịch mô phỏng: chưa có căn cứ về hoạt động, dự toán, kết quả thực tế hoặc quyền gây quỹ. ID 14 giữ Draft, ID 15 giữ Cancelled. ID 3–6 là hoạt động tham khảo có nguồn, không nhận quyên góp. |
| `/admin/programmes/:id/updates` | Các bản cập nhật mô phỏng chưa phải kết quả thật; cần nội dung tiếng Anh và minh chứng thực tế trước khi thay bằng tuyên bố vận hành. Các bản nháp cũ vẫn không công khai. |
| `/admin/content` — `our-achievements`, `career-with-us`, `our-supporters` | Cần thành tựu có chứng cứ, cơ hội tham gia thực tế và đối tác được xác nhận. Hiện dùng nội dung tiếng Anh giải thích phạm vi sản phẩm, không bịa thành tích/cơ hội. |
| `/admin/gallery` — ảnh ID 29 | Chưa có chú thích có nghĩa; cần Admin nhập chú thích tiếng Anh đúng ảnh. Các ảnh Pexels còn lại giữ thông tin minh họa và tác giả. |

Không còn đoạn tiếng Việt chưa biên tập trong các trường nội dung công khai đã
kiểm kê, ngoài tên riêng cần giữ. Các mục trong bảng thiếu thông tin chính thức/
phê duyệt, không được xem là đã có nội dung vận hành được xác minh.

## Kết quả kiểm tra và giới hạn

- Frontend: `npm run build`, `npm run lint`, **173/173 tests pass**. Có cảnh báo
  Vite về chunk lớn hơn 500 kB; build thành công.
- Backend: `dotnet build GiveAid.slnx --no-restore`, build ContentImport thành công;
  **125/125 tests pass**, không skip, trên `GiveAidDB_Tests_20261102_dc397007`.
  Bộ test mới kiểm lỗi tiếng Anh, ranh giới Admin tiếng Việt, lưu/nạp nội dung CMS
  qua SQL/API và bảo vệ bản nháp; frontend kiểm đổi khu vực ngôn ngữ mà giữ nguyên CMS.
- Luồng chiến dịch → quyên góp → Gmail/copy được kiểm bằng các bài frontend dùng
  API giả lập: đúng chiến dịch/URL, nội dung tiếng Anh, người nhận trống, xử lý
  clipboard chậm/lỗi, tạo quyên góp và nạp lại trạng thái từ server. Backend
  payment/guest/SMTP capture local chạy trong bộ test SQL. Không gửi email thật.
- Kiểm tra live local: API danh sách/chi tiết chiến dịch trả cùng tên tiếng Anh;
  lỗi 404 công khai tiếng Anh; Admin API lưu FAQ → public GET hai lần → SQL độc
  lập khớp; cả hai chính sách nháp trả 404. Bằng chứng:
  `artifacts/english-review/live-api-verification.json`.
- Rà các trường nội dung SQL hiện tại không còn Ramp, Demo, Sample, Lorem ipsum
  hoặc Coming soon, ngoại trừ slug giữ để tương thích. Tổng hợp tại
  `artifacts/english-review/content-audit-summary.json`.
- **Chưa nghiệm thu hai luồng bằng trình duyệt thật hoặc kiểm tra trực quan
  desktop/mobile.** Browser access host không khả dụng; khi chọn Chrome, Computer
  Use dừng với thông báo không xác định được URL trên Windows đủ tin cậy. Đã dừng
  thao tác trình duyệt, không dùng cách khác để vượt giới hạn. Không có ảnh minh
  chứng UI và không đánh đồng unit/API tests với browser E2E.

Để kiểm tra tiếp: mở `http://localhost:5173/programmes/demo-cap-sach-den-truong`,
chọn Donate Now rồi Share → Invite via Gmail/Copy Link. Không bấm Send khi chỉ
kiểm nội dung Gmail. Sau đó đăng nhập Admin hiện có, sửa Help Centre tại
`http://localhost:5173/admin/content/9/edit`, lưu và tải lại `/help` để đối chiếu.
API và Vite được giữ chạy tại 5080 và 5173.

Các log thật, bản sao trước/sau và công cụ biên tập một lần được lưu dưới
`artifacts/english-review/`. Script kiểm live
`scripts/Test-EnglishContent.ps1` dùng tài khoản Admin local đã có, bổ sung FAQ
và tạo chính sách nháp nếu thiếu; không tạo tài khoản hoặc gửi thư.
