# Quy trình database — chọn một đường

Schema hiện hành 2026-11-17: 23 bảng / 272 cột / 34 FK / 76 CHECK / 38 NC index.
Migration CampaignArticleEditor và kiểm chứng: [ARTICLE_EDITOR](../docs/ARTICLE_EDITOR_20261117.md).
Xem [DATABASE_COMPLETION](../docs/DATABASE_COMPLETION.md) trước khi nâng cấp.
Phần 16 bảng bên dưới là lịch sử baseline GuestDonations. Không chạy SQL init
lên database EF đã tồn tại; dùng migration hoặc export current có guard.


## Schema hiện hành sau yêu cầu guest donation

Migration `20261103102147_GuestDonations` nối tiếp InitialCreate, giữ 16 bảng,
hiện 184 cột/19 FK/70 CHECK/30 NC index. Xem
[GUEST_DONATIONS.md](../docs/GUEST_DONATIONS.md) về nullable UserId, snapshot,
backfill, token và các lệnh nâng cấp target hiện có. Không chạy lại init SQL,
không thêm migration history giả hoặc drop DB. Reference SQL/ERD đã cập nhật;
export InitialCreate và số liệu giai đoạn 02 dưới đây là lịch sử.

## Kết quả giai đoạn 02 trên máy này, 2026-11-02

- Nhánh Code First: đã kiểm tra chỉ đọc localhost với quyền xem đầy đủ database;
  trước khi chạy không có DB tên GIVE-AID. Tạo mới `GiveAidDB_Development`,
  collation `Latin1_General_100_CI_AS_SC`, bằng migration `20261102131249_InitialCreate`.
- SQL Server thực tế: `16.0.1210.3`. Schema được kiểm trên engine: 16 bảng nghiệp vụ,
  176 cột, 19 FK, 66 CHECK, 29 nonclustered index. `__EFMigrationsHistory` đếm riêng.
- Seed development: 9 Causes, 2 Ngos mẫu, 2 Programmes mẫu, 10 ContentPages,
  1 SiteSettings; Users/Donations/PaymentTransactions đều bằng 0.
- DB test riêng: `GiveAidDB_Tests_20261102_dc397007`; dữ liệu test ghi trong
  transaction rồi rollback. Không drop database và không sửa DB có sẵn.
- Kết nối development đã lưu bằng user-secrets (Windows Authentication, không có
  mật khẩu SQL trong source). SQL localhost dùng chứng chỉ tự ký nên chỉ kết nối
  development/test tại đây dùng `Encrypt=True;TrustServerCertificate=True`.
  Mẫu cấu hình cho server khác giữ `TrustServerCertificate=False`.

Đã xuất [GiveAidDB_InitialCreate.sql](exports/GiveAidDB_InitialCreate.sql) sau khi
kiểm chứng trên engine. Script schema idempotent từ EF có guard cho DB development/
test và chặn bảng có sẵn chưa có baseline. **Script không tạo DB, không đổi collation
của DB tạo thủ công và không chạy callback seed.** DB đích phải trống với collation
đúng. Khi chạy file dùng `sqlcmd -b -d <TARGET_DB> -i <FILE>` để dừng khi guard báo lỗi;
ưu tiên EF CLI trên nhánh Code First. Không chạy thêm SQL reference lên DB này.

Để xuất lại script từ gốc dự án (cần giữ lại guard ở đầu bản export sau khi xuất):

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet ef migrations script 0 20261102131249_InitialCreate --idempotent --project backend/GiveAid.Api --output database/exports/GiveAidDB_InitialCreate.sql
```

Hướng tạo DB/test DB trên máy khác, seeding và test nằm trong README gốc.
Lệnh trên chỉ xuất migration initial lịch sử. Schema hiện hành dùng
`dotnet ef migrations script --idempotent --project backend/GiveAid.Api --output <REVIEW_OUTPUT.sql>`;
đối chiếu rồi giữ guard target trước khi thay `GiveAidDB_Current.sql`.
Không xuất toàn bộ migrations đè lên file InitialCreate lịch sử.

## A. Chưa chạy SQL: Code First (mặc định)

1. Codex đọc `docs/DATABASE_REFERENCE.md` và `reference/GiveAidDB_SQLServer.sql`.
2. Tạo entities, configuration, DbContext với đủ SQL type, FK, CHECK, filtered indexes.
3. Tạo initial migration và kiểm tra SQL sinh ra. Không dựa vào convention để đoán mọi cột.
4. Áp dụng migration vào DB development đã xác nhận trống; chạy seed tham chiếu phù hợp.
5. Đối chiếu schema hiện hành 16 bảng nghiệp vụ / 184 cột / 19 FK. Bảng EF metadata đếm riêng.
6. Xuất script từ migration vào `exports/` sau khi chạy kiểm chứng trên SQL Server.

Không chạy SQL reference để tạo bảng thêm một lần trên DB Code First.
SQL reference chưa chạy engine tại thời điểm bộ khởi động được tạo.

## B. Đã chạy SQL: kết nối database hiện có

1. Nói rõ trong prompt: DB đã tồn tại, tên server/database và cách cấp connection string
   qua local secrets. Không dán mật khẩu production vào prompt hoặc commit.
2. Codex inspect schema chỉ đọc nếu có kết nối, xác nhận số bảng/cột/FK/index thực tế.
3. Dùng EF reverse engineering để tạo model/config, hoặc map thủ công từ schema đã kiểm tra.
   Chuỗi kết nối lấy từ cấu hình, không ghi trực tiếp vào generated code.
4. Không chạy một initial migration tạo lại những bảng đã tồn tại.
5. Có thể tiếp tục SQL-first trong giai đoạn này. Nếu muốn chuyển sang migrations,
   lập baseline có đối chiếu schema, thử trên bản sao và backup trước; không tự thêm dòng
   __EFMigrationsHistory chỉ để né lỗi. Không tự xóa DB đang có dữ liệu.

## Nguyên tắc chung

- Giữ 16 bảng nghiệp vụ; Ngos và Partners độc lập.
- SQL reference hiện hành có 70 CHECK và 30 nonclustered index; đối chiếu theo định nghĩa, tên
  do EF sinh khác có thể chấp nhận nếu semantics và hiệu quả truy vấn được giữ đúng.
- Migration metadata không phải bảng nghiệp vụ thứ 17.
- `RowVersion` là concurrency token, không map thành DateTime.
- `IdempotencyKey`/mã tham chiếu theo collation và unique scope trong script.
- Chỉ tài khoản triển khai mới cần quyền DDL; app runtime chỉ cần quyền nghiệp vụ.
- Check 3NF/unique/FK không thay validation thẻ, quyền người dùng và transaction service.
