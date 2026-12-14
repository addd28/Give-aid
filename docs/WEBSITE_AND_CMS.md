# Website, programme và CMS — giai đoạn 04

Giai đoạn 04 dùng schema/initial migration hiện có. Không chạy SQL init, migration
update hoặc seed để bật chức năng. Ngos và Partners vẫn độc lập. Chưa có xử lý
donation/payment (05), upload/gallery/email (06).

## Chạy và sử dụng

Tại thư mục `GiveAid`, chạy API và frontend ở hai terminal như README:

```powershell
dotnet run --project backend/GiveAid.Api --launch-profile http
```

```powershell
Set-Location frontend
npm run dev
```

API ở `http://localhost:5080`, UI ở `http://localhost:5173`. Đăng nhập bằng admin
đã bootstrap theo [AUTH_AND_DIRECTORY.md](AUTH_AND_DIRECTORY.md); chưa tạo admin
demo trong DB development. Không đưa credentials vào source.

| Màn hình | Đường dẫn |
| --- | --- |
| Programme public, bộ lọc tên/trạng thái/NGO/lĩnh vực | `/programmes` |
| Chi tiết, tiền Paid, số donor và timeline đã công bố | `/programmes/:slug` |
| Tìm hiểu chương trình có cấu hình gây quỹ/lĩnh vực | `/donate` |
| Giới thiệu và 7 mục con | `/about`, `/about/:slug` |
| Help / Contact / Partners | `/help`, `/contact`, `/partners` |
| Trang CMS khác theo slug | `/pages/:slug` |
| Admin programme | `/admin/programmes` và `/new`, `/:id/edit` |
| Admin cập nhật programme | `/admin/programmes/:id/updates` và `/new`, `/:updateId/edit` |
| Admin nội dung | `/admin/content` và `/new`, `/:id/edit` |
| Admin đối tác / đội ngũ | `/admin/partners`, `/admin/team` và các form new/edit |
| Admin thiết lập | `/admin/settings` |

Home hiển thị programme từ API, không tạo số tiền/donor giả. Health monitor được
đặt trong tổng quan admin. Tên/logo website và email footer lấy từ SiteSettings;
lưu thiết lập sẽ tải lại branding trong phiên hiện tại. Donate chưa có form thu
tiền hoặc nút giả lập thành công; programme detail chỉ giới thiệu cấu hình gây quỹ.

Các slug seed được ánh xạ vào menu: `about-us`, `what-we-do`, `our-mission`,
`our-team`, `career-with-us`, `our-achievements`, `our-supporters`, `read-about-us`,
`help-centre`, `contact-us`. Admin cần giữ các slug này để các liên kết cố định
tiếp tục hoạt động. Our Team hiển thị TeamMembers active; Our Supporters/Partners
hiển thị Partners active. Không tự sinh thông tin đội ngũ/đối tác khi DB trống.

## Quy tắc và API programme

| Method/route | Quyền / kết quả |
| --- | --- |
| GET `/api/programmes` | Public, chỉ Upcoming/Ongoing/Completed và NGO/Cause active |
| GET `/api/programmes/{slug}` | Chi tiết công khai; hidden/draft/cancelled trả 404 |
| GET `/api/programmes/{slug}/updates` | Chỉ cập nhật published, PublishedAtUtc đã tới, parent còn công khai |
| GET `/api/admin/programmes` | Admin, bao gồm draft/cancelled/parent ẩn |
| GET `/api/admin/programmes/{id}` | Admin, dữ liệu đầy đủ và RowVersion để sửa |
| POST `/api/admin/programmes` | Admin tạo, 201 và Location |
| PUT `/api/admin/programmes/{id}` | Admin sửa, bắt buộc RowVersion hiện tại |
| POST `/api/admin/programmes/with-cover` | Admin tạo cùng ảnh bìa, multipart, 201 và Location |
| PUT `/api/admin/programmes/{id}/with-cover` | Admin sửa cùng ảnh bìa, multipart, bắt buộc RowVersion hiện tại |
| DELETE `/api/admin/programmes/{id}` | Admin gửi `{ rowVersion }`, chuyển Cancelled và tắt AcceptsDonations, giữ bản ghi |
| GET/POST `/api/admin/programmes/{id}/updates` | Admin xem cả nháp / tạo update, author từ token |
| GET/PUT/DELETE `/api/admin/programmes/{id}/updates/{updateId}` | Admin xem/sửa/ngừng công bố đúng programme, PUT/DELETE cần RowVersion |

List nhận `page` 1–1.000.000, `pageSize` 1–50, `search` tối đa 100 ký tự và
`ngoId`, `causeId`, `status`, `acceptsDonations`. Thứ tự StartsAtUtc rồi Id; list
chỉ lấy 240 ký tự đầu mô tả, detail lấy đầy đủ. Phân trang trả
`{ items, totalCount, page, pageSize }`. Bộ chọn NGO/Cause gộp tìm kiếm ngay trong
ô chọn và có phân trang; không giới hạn lựa chọn vào 50 bản ghi đầu. Hỗ trợ
ArrowUp/Down, Enter, Escape; tìm kiếm không làm mất lựa chọn đã lưu.

Form tạo/sửa chia nhóm nội dung, lịch hoạt động, quyên góp và ảnh bìa/hiển thị.
Tạo mới tự gợi ý slug theo tiêu đề đến khi Admin chỉnh tay; sửa tiêu đề của
programme hiện có không đổi slug. Cờ nhận quyên góp tắt sẽ thu gọn các trường
gây quỹ nhưng giữ giá trị; có nút xem lại cấu hình. Chọn Cancelled tự tắt cờ
nhận quyên góp. Native validation và kiểm lịch trên UI hỗ trợ nhập liệu; API
vẫn quyết định nghiệp vụ, quyền và xung đột RowVersion.

Input programme: `ngoId`, `causeId`, `title`, `slug`, `description`, `coverImageUrl`,
`location`, `startsAtUtc`, `endsAtUtc`, `status`, `acceptsDonations`,
`donationOpensAtUtc`, `donationClosesAtUtc`, `targetAmount`, `currency`, `rowVersion`
(khi sửa). Status thuộc Draft/Upcoming/Ongoing/Completed/Cancelled; slug ASCII
chữ thường/số/dấu gạch ngang và unique. Body/mô tả tối đa 30.000 ký tự; URL
http/https tối đa 500 ký tự, không chứa user-info.

Form Admin dùng nút **Chọn ảnh** thay ô nhập URL, xem trước và đổi/bỏ ảnh trước
khi lưu. PNG không interlace hoặc JPEG, tối đa 5 MB và 4096 × 4096 pixel; server
kiểm byte ảnh bằng cùng validator của Gallery. Chỉ khi chọn ảnh mới, client gửi
multipart đến `/with-cover`: các trường programme phẳng như trên và `coverFile`.
Ngày là chuỗi ISO UTC có Z, số tiền giữ nguyên chuỗi decimal, boolean true/false.
Không chọn ảnh mới vẫn dùng JSON hiện có, giữ URL cũ hoặc gửi null khi bỏ ảnh.

Ảnh mới lưu qua GalleryImage thuộc chính programme; CoverImageUrl nhận đường
dẫn `/api/media/<guid>.png|jpg`. JSON cũng cho phép đường dẫn managed này khi
đúng owner, bên cạnh URL http/https cũ. Programme và metadata ảnh cùng SQL
transaction; lỗi sẽ rollback và bù xóa file mới. Draft/Cancelled/parent ẩn giữ
quyền ảnh riêng như Gallery. Không xóa ảnh cũ khi đổi ảnh bìa; không upload khi
chỉ chọn file hoặc rời form. Không thêm schema/migration.

Lịch hoạt động phải UTC có `Z`, kết thúc không trước bắt đầu. Hai mốc gây quỹ
cùng rỗng hoặc cùng có; đóng phải sau mở ở độ chính xác millisecond. Server
chuẩn hóa xuống millisecond phù hợp datetime2(3); form datetime-local đổi sang
UTC trước gửi. Thời gian hoạt động và gây quỹ độc lập, không ép cửa sổ gây quỹ
nằm trong lịch hoạt động. AcceptsDonations=true cần target >0 và đủ cửa sổ; không
cho bật trên programme Cancelled. Mục tiêu dương, không làm tròn mất phần lẻ,
phù hợp decimal(18,2); currency chỉ VND.

`targetAmount` và `raisedAmount` trong response là **chuỗi decimal**, để giữ đủ
18 chữ số khi qua JavaScript. Input target chấp nhận chuỗi hoặc JSON number;
form giữ chuỗi khi gửi. Định dạng tiền dùng BigInt cho phần nguyên, giữ phần lẻ;
phần trăm chỉ là số hiển thị làm tròn, thanh progress tối đa 100 nhưng nhãn phần
trăm có thể vượt 100. Tổng tiền dùng SQL decimal từ Donations Paid của đúng
ProgrammeId; donor là distinct UserId. General cause/Pending không cộng vào.

Khi đã có bất kỳ donation nào (cả Pending), đổi NgoId hoặc CauseId trả 409.
Check và ghi nằm trong transaction ngắn với khóa programme và donation range
(`UPDLOCK/HOLDLOCK`), không gọi dịch vụ ngoài. Chi tiết hint theo
[SQL Server table hints](https://learn.microsoft.com/en-us/sql/t-sql/queries/hints-transact-sql-table?view=sql-server-ver16).
Đây chưa phải donation/payment state machine hoặc kiểm chứng concurrency gateway
của giai đoạn 05. RowVersion stale trả 409; UI giữ form và cho tải lại.

## CMS và xuất bản

| Tài nguyên | Public | Admin |
| --- | --- | --- |
| ContentPages | GET `/api/pages`, `/api/pages/{slug}` chỉ published đã tới thời điểm | GET/POST `/api/admin/pages`, GET/PUT/DELETE `/{id}` |
| Partners | GET `/api/partners` chỉ active | GET/POST `/api/admin/partners`, GET/PUT/DELETE `/{id}` |
| TeamMembers | GET `/api/team` chỉ active | GET/POST `/api/admin/team`, GET/PUT/DELETE `/{id}` |
| SiteSettings | GET `/api/settings` | GET/PUT `/api/admin/settings`, singleton Id=1 |

Pages: `slug`, `title`, `body` (tối đa 50.000), `isPublished`, `rowVersion` khi sửa.
Update: `title`, `content` (tối đa 30.000), `updateType` Progress/Result,
`isPublished`, `rowVersion` khi sửa. Client không quyết định author hay thời điểm
công bố; server đặt PublishedAtUtc khi công bố, bỏ khi ngừng công bố. Update
không thể chuyển programme qua payload hoặc URL của programme khác. Danh sách
timeline theo PublishedAtUtc/CreatedAtUtc giảm dần rồi Id giảm dần.

DELETE page/update là ngừng công bố, nhận `{ rowVersion }`. Không xóa bản ghi
hoặc gallery FK; PUT khôi phục xuất bản. DELETE partner/team là ẩn; PUT bật lại.
Partner/Team có DisplayOrder >=0, phân trang theo DisplayOrder rồi Id và không
có RowVersion trong schema. Settings giữ singleton, PUT sửa hoặc tạo khi chưa
có; không có thao tác xóa thiết lập. Pages/programme/update/settings dùng
RowVersion sẵn có, không thêm migration.

Nội dung là **văn bản thuần**, lưu và render qua text node React, không nhận
HTML/rich text để thực thi. Không dùng dangerouslySetInnerHTML. Ảnh/logo/bìa
được nhập bằng URL; chưa có upload và không giả vờ đã lưu file.

## Kiểm chứng và giới hạn

Chạy build/lint/test theo README, dùng DB test hiện có
`GiveAidDB_Tests_20261102_dc397007`. Các HTTP scenario dùng TestServer và SQL thật,
phép ghi nằm trong transaction rollback. Một test riêng kiểm programme tự
commit qua service, sau đó xóa đúng bản ghi test có slug ngẫu nhiên trong finally;
không xóa dữ liệu khác hoặc development. Identity/rowversion counters có thể tăng.

Nguồn bằng chứng: `tests/GiveAid.Api.Tests/Phase04ApiTests.cs`,
`frontend/src/website/Website.test.tsx`, kết quả và giới hạn ở `PROGRESS.md`.
Frontend tests dùng HTTP mocks, chưa browser/mobile QA trực tiếp. Không gửi email,
upload file hoặc tiếp nhận thanh toán trong giai đoạn này.
