# Data

`GiveAidDbContext` map 16 bảng/176 cột/19 FK theo SQL tham chiếu. Configuration giữ
rõ SQL type, tên PK/FK/default/CHECK, collation và 29 index (filter/include/thứ tự).
Không dùng convention tạo thêm index FK hoặc các bảng ASP.NET Identity.

- `UtcDateTimeConverter` chỉ nhận DateTime UTC và gắn Kind.Utc khi đọc datetime2.
- `RowVersion` là concurrency token SQL Server, không phải ngày giờ.
- Bool/enum có SQL default vẫn được gửi tường minh khi EF ghi, tránh biến false
  thành default true hoặc nuốt enum code không hợp lệ.
- Entities không phải API DTO; PasswordHash và navigation không được serialize.

Khóa `ConnectionStrings:GiveAid` lấy qua user-secrets trong Development hoặc
`ConnectionStrings__GiveAid`. Source chỉ có cấu hình rỗng/mẫu;
`appsettings.Example.json` không tự được nạp.

API startup chỉ đăng ký DbContext, không mở kết nối, migrate hoặc seed.
`GiveAidDbContextFactory` dùng cho EF CLI; đặt `DOTNET_ENVIRONMENT=Development`
khi cần nạp user-secrets và `Database:SeedReferenceData` của môi trường development.

`ReferenceDataSeeder` chạy qua UseSeeding/UseAsyncSeeding dưới migration lock,
chỉ được đăng ký khi Development và SeedReferenceData=true. Seed dùng natural key,
không ghi đè nội dung admin đã sửa; dữ liệu mẫu đúng SQL reference, không seed user,
mật khẩu, donation hoặc payment. Thời gian chương trình mẫu tính theo UTC lúc seed.

`Migrations/` quản lý schema Code First. Bản SQL export chỉ chứa schema/history,
không chạy callback seed. Xem `database/README.md` và README gốc để chạy đúng
nhánh DB mới/existing DB và integration tests trên DB riêng.
