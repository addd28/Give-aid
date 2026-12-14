# Bổ sung nội dung và ảnh — 2026-11-05

- Trước sửa: 2 chương trình mẫu, 2 NGO mẫu, GalleryImages=0, ProgrammeUpdates=0.
  Có 1 donation đã có trước. Không thay hoặc xóa giao dịch đó.
- Đã nhập: 2 NGO tham khảo (saigonchildren, Blue Dragon), 4 hoạt động có nguồn
  công khai và 10 ảnh gallery cho tổng 6 chương trình. Dùng 6 ảnh Pexels có license;
  tất cả caption ghi minh họa/tác giả, không nhận là ảnh chứng thực của sự kiện.
- Nội dung gồm kỳ báo cáo đào tạo nghề 2024, phòng học Phương Ninh 2025,
  Blue Dragon Walk 2025 và lớp học Ba Chúc 2026. Nguồn, ngày và credit đầy đủ:
  [data/showcase/README.md](../data/showcase/README.md).
- Các mục nguồn ngoài: Completed, không nhận donation, target/window null, raised
  và successful donations đều 0 trên Give-AID. Không nhập tổng gây quỹ của NGO vào
  thống kê nền tảng. Hồ sơ ghi rõ không xác nhận quan hệ đối tác với Give-AID.
- Tool import opt-in ở tools/GiveAid.ContentImport; dùng GalleryService.Upload/
  ImageUpload/DbContext/entities hiện có, chặn DB khác development local, không
  migration/API/seed/auth/payment logic mới. Không tạo tài khoản, admin hoặc tác giả
  ProgrammeUpdates giả; không gửi email hay thao tác NGO bên ngoài.
- Frontend thêm publicImageUrl cho relative managed cover ở Card/Hero/Impact/Gallery;
  loại ảnh cover trùng gallery và giữ credit caption. Giữ theme/bố cục/checkout.

## Kiểm tra thực tế

| Kiểm tra | Kết quả |
| --- | --- |
| Tool build + plan | PASS; 6 JPEG qua hash và backend validator |
| Import Apply SQL Server development | +2 NGOs, +4 Programmes, +10 GalleryImages |
| Chạy Apply lần hai | +0/+0/+0, không trùng |
| Fingerprint Donations/PaymentTransactions trước/sau | Giống hệt; count/tổng Paid không đổi |
| API programmes/gallery/detail | 6 programmes, 4 references, 10 gallery, source trong detail đúng |
| Tải 10 managed image URLs | HTTP 200, image/jpeg, bytes >1000 |
| npm run build / npm run lint | PASS, warning bundle >500 kB cũ |
| npm test -- --reporter=dot | 133/133 PASS (11 files) |
| Managed cover API origin + gallery dedup/credit | 2 regression tests PASS |
| Trực quan file ảnh | Đã xem 6 file tải về |
| Chrome bản xem trước mới | Chưa xác nhận; tab Give-AID tồn tại nhưng input geometry unavailable/user input detected khi điều khiển |

Không chạy lại backend suite vì không sửa API/backend logic; tool import build
thành công và kiểm chứng ghi/đọc bằng SQL Server/API thực. Không dùng dữ liệu mock
để che lỗi API. Chỉ test React DOM dùng fixture như các test sẵn có.

## File chính

- frontend/src/api/client.ts
- frontend/src/website/CampaignCard.tsx
- frontend/src/community/GalleryPages.tsx
- frontend/src/components/sections/HeroSection.tsx, ImpactSection.tsx
- frontend/src/website/CampaignIntegration.test.tsx
- tools/GiveAid.ContentImport/Program.cs, GiveAid.ContentImport.csproj, packages.lock.json
- data/showcase/catalogue.json, README.md, images/*.jpg (6 file)
- docs/PROGRESS.md, DECISIONS.md, CONTENT_SHOWCASE_REPORT.md

Snapshot, import plan/apply/repeat logs, SQL financial fingerprints, live API
check và frontend test/build/lint logs tại artifacts/content-showcase/. Không
khẳng định đã nghiệm thu browser/mobile mới từ các HTTP/DOM checks. Người dùng
mở /programmes hoặc /gallery và tải lại tab để xem dữ liệu đã nạp.
