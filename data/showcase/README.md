# Nội dung tham khảo và ảnh minh họa Give-AID

Bộ nội dung này dùng dữ liệu công khai đã kiểm tra ngày 2026-11-05. Không phải
chiến dịch do Give-AID tổ chức, không xác nhận quan hệ đối tác với NGO và không
ủy quyền Give-AID nhận tiền cho họ. Bốn mục nhập đều Completed và
AcceptsDonations=false, không target/donation window. Không nhập số tiền hoặc
lượt quyên góp ngoài nền tảng vào Donations.

## Nguồn nội dung

- Kỹ năng nghề nghiệp cho thanh niên — saigonchildren 2024: [nguồn chính](https://www.saigonchildren.com/wp-content/uploads/2025/07/EN-Annual-Report-2024.pdf), [giới thiệu chương trình](https://www.saigonchildren.com/what-we-do/getting-ready-for-work/)
- Phòng học mới tại Trường Phương Ninh — 2025: [nguồn chính](https://www.basf.com/vn/en/media/news-releases/vn/2025/05/vn-25-55)
- Blue Dragon Walk 2025 — bước chân vì trẻ em: [nguồn chính](https://www.bluedragon.org/latest-news/the-blue-dragon-walk-has-been-a-huge-success-and-its-still-going/)
- Lớp học và sân chơi mới tại Mẫu giáo Ba Chúc — 2026: [nguồn chính](https://www.basf.com/vn/vi/media/news-releases/vn/2026/03/vn-26-29)

Hồ sơ NGO trỏ tới website chính thức. Thời gian 2024 của mục học nghề là kỳ
báo cáo năm 2024, không phải lịch tuyển sinh. Những sự kiện còn lại dùng ngày
được nguồn nêu; mốc giờ là quy ước toàn ngày tại UTC+7, không khẳng định giờ diễn
ra. Không đưa tài khoản ngân hàng, dữ liệu người thụ hưởng hoặc donor vào bộ dữ liệu.

## Ảnh và quyền sử dụng

Ảnh là ảnh chụp có thật được tải từ Pexels theo [Pexels License](https://www.pexels.com/license/),
chỉ dùng minh họa chủ đề; không phải bằng chứng NGO/người trong ảnh tham gia
Give-AID. Chú thích gallery ghi Ảnh minh họa + tác giả. Không dùng ảnh làm logo,
không giả định người trong ảnh chứng thực nền tảng. Giữ credit và nguồn này nếu
bàn giao bản demo. Ảnh được CDN cung cấp ở width 1600 để nhẹ hơn; không AI tạo ảnh,
không retouch/cắt chỉnh file trong dự án. SHA-256 trong catalogue.json để xác minh
file được review; GalleryService vẫn validate JPEG/size/dimensions khi nhập.

- 31258390.jpg — Teacher Ray You - Get It!: [trang ảnh](https://www.pexels.com/photo/children-engaged-in-classroom-activity-in-vietnam-31258390/); [license](https://www.pexels.com/license/).
- 35565132.jpg — JUAN PABLO PAZ: [trang ảnh](https://www.pexels.com/photo/young-students-studying-in-rural-vietnam-classroom-35565132/); [license](https://www.pexels.com/license/).
- 37138035.jpg — Zsolt Bodnár: [trang ảnh](https://www.pexels.com/photo/culinary-students-in-training-kitchen-37138035/); [license](https://www.pexels.com/license/).
- 9687163.jpg — Ruslan Alekso: [trang ảnh](https://www.pexels.com/photo/people-walking-on-the-street-9687163/); [license](https://www.pexels.com/license/).
- 5215023.jpg — Antoni Shkraba: [trang ảnh](https://www.pexels.com/photo/doctor-checking-the-heart-rate-of-a-man-5215023/); [license](https://www.pexels.com/license/).
- 5327586.jpg — Thirdman: [trang ảnh](https://www.pexels.com/photo/a-person-in-white-long-sleeves-checking-up-the-back-of-the-patient-using-stethoscope-5327586/); [license](https://www.pexels.com/license/).

Sáu file gốc đã tối ưu được dùng ở 10 vị trí gallery. Hai chương trình mẫu cũ
chỉ thêm gallery và cover nếu còn trống; không đổi description, NGO/cause,
fundraising config hoặc giao dịch cũ.

## Nạp lại trên development hiện có

Từ root GiveAid, dùng SDK .NET 10 và cấu hình backend user-secrets/env hiện có:

```powershell
dotnet run --project tools/GiveAid.ContentImport
# Plan/read-only: kiểm cấu hình, hash/ảnh và dữ liệu hiện có.
dotnet run --project tools/GiveAid.ContentImport -- --apply
```

Tool chỉ chấp nhận SQL localhost và database GiveAidDB_Development; không migrate,
seed, tạo DB hoặc HTTP listener/email worker. Tái sử dụng entities/DbContext và
GalleryService.Upload/ImageUpload; file runtime ở Storage:RootPath hoặc mặc định
storage/uploads, metadata vào bảng GalleryImages hiện có. Quá trình ghi trong
transaction + application lock, bỏ qua NGO/programme slug đã có, không ghi đè
nội dung người dùng, và bỏ qua gallery caption đã có. Snapshot trước chạy và
kết quả từng lượt trong artifacts/content-showcase (local/ignored).

Lượt thực tế: thêm 2 NGO, 4 chương trình, 10 gallery records; chạy lại thêm 0/0/0.
Không thay Users/Donations/PaymentTransactions/ProgrammeUpdates. Trong trường hợp
lỗi commit/DB sau khi upload file, transaction DB rollback; có thể còn file mới
chưa được tham chiếu trong storage. Không tự xóa file hiện có để sửa lỗi.

## Xem trên website

- http://127.0.0.1:5173/ — spotlight và gallery lấy từ backend.
- http://127.0.0.1:5173/programmes — 6 chương trình gồm 4 tư liệu + 2 mẫu cũ.
- http://127.0.0.1:5173/gallery — 10 ảnh/chú thích.

Tải lại tab để request dữ liệu mới. API trả relative /api/media/...; frontend
resolve theo VITE_API_BASE_URL. Khi triển khai môi trường khác, cần chuyển cả
metadata database và file storage, không chỉ copy frontend. Không dùng ảnh stock
như ảnh báo cáo thực tế của NGO; thay bằng ảnh được tổ chức cho phép nếu triển khai
hồ sơ chính thức. Không có NGO admin nên chưa tạo bài ProgrammeUpdates với tác giả
không có thật.
