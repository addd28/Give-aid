# Backup, restore và upload bàn giao

## Bản demo hiện hành

Gói staging chứa `database/backup/GiveAid_Demo.bak` thật từ SQL Server 2022,
không phải SQL text đổi đuôi. Dữ liệu lấy từ bản sao của test DB reference-only,
bỏ tài khoản QA **trên bản sao**, tạo Admin/User và dữ liệu **MINH HỌA** qua API.
Không lấy donation development, không đổi connection/nhánh/schema hai DB đang dùng.

Schema: **16 bảng/184 cột/19 FK/70 CHECK/30 NC index**, Ngos/Partners độc lập;
InitialCreate và GuestDonations có history thật. Demo có 2 users (Admin/User),
4 NGOs, 10 Causes, 4 Programmes, 3 Donations, 3 payment attempts, 1 Result và 1
gallery image. Hai donation Paid tổng programme minh họa 400.000 VND, 2 lượt
thành công/1 donor tài khoản; một guest Pending không được cộng. Một Failed
attempt rồi retry thành công cùng donation minh họa luồng lỗi. Không phải tiền,
tổ chức hoặc kết quả hoạt động thực tế.

Admin/User credential ngẫu nhiên riêng và link capability guest demo ở
`submission/DEMO_ACCESS.local.md` trong gói. Không có JWT key/secret production.
Chỉ dùng demo local; JWT key mới do người nhận tạo. Guest link có expiry thật,
sau hạn phải tạo khoản demo mới, không dùng email để phục hồi quyền truy cập.

## Kiểm chứng ngày 2026-11-04

Backup cuối SHA-256:
`C11500BA80FFC4026429B79DF597A6D6A490415BE29873052D82E2C833B0551F`.
COPY_ONLY/CHECKSUM, RESTORE VERIFYONLY WITH CHECKSUM, **full RESTORE WITH MOVE**
không REPLACE vào DB mới và **DBCC CHECKDB** đều đã chạy thành công.
Restore check cuối:
`GiveAidDB_RestoreCheck_ab692f720d0f4cc0aee9ef70b3fe1fb1`.
Metadata/counts và file upload khớp, không chỉ kiểm VERIFYONLY.
Evidence máy tạo: artifacts/phase08/final-demo-restore-corrected.log và
artifacts/submission/database-49938f8ef528443e9d2d73d79470829f/backup-verification-final.json.
Bản sao được giữ để review, không tự drop hoặc restore đè development/test.

Các lần chuẩn bị trước không được gọi là gói cuối: copy từ thư mục backup của
SQL Server và OPENROWSET đều bị OS access denied; không đổi ACL toàn cục. Cách
đã dùng thành công: SQL service Modify trên đúng thư mục artifact GUID mới do
phiên tạo, backup thẳng vào đó. Một phép đối chiếu upload ban đầu dùng nhầm tên
cột FileName đã thất bại; sửa theo schema thực ImageUrl và kiểm lại thành công.
Không đưa các lần thất bại thành test pass. Script `New-SubmissionBackup.ps1`
được guard riêng cho test DB trên máy tạo, tạo baseline demo một admin; dữ liệu
minh họa cuối được bổ sung qua API rồi backup/restore lại như evidence trên.

## Restore trên máy nhận

1. Giải nén ZIP vào thư mục local. Kiểm SHA-256 `.bak` so với trên và manifest.
2. Mở SQL Server 2022 hoặc mới hơn, dùng tài khoản có quyền restore; SQL Server
   cũ hơn bản tạo backup không được giả định tương thích.
3. Chọn tên DB mới, ví dụ GiveAidDB_Demo. Nếu tên đã có, dừng và chọn tên khác;
   không dùng WITH REPLACE. Đặt `.bak` ở thư mục SQL service đọc được. Chỉ cấp
   quyền cho thư mục chứa bản demo nếu cần; không tắt cơ chế bảo vệ server.
4. Chạy RESTORE FILELISTONLY lấy LogicalName của data/log. SSMS Restore Database
   → Device → chọn `.bak`, đổi tên DB và đích files ở trang Files; không ghi đè
   file MDF/LDF hiện có. Hoặc dùng mẫu dưới, thay mọi placeholder trước khi chạy.

```sql
IF DB_ID(N'GiveAidDB_Demo') IS NOT NULL
    THROW 51000, 'Target exists; choose a NEW database name.', 1;
RESTORE VERIFYONLY FROM DISK=N'<ABSOLUTE_BACKUP_PATH>' WITH CHECKSUM;
RESTORE FILELISTONLY FROM DISK=N'<ABSOLUTE_BACKUP_PATH>';
-- Replace logical names using FILELISTONLY, and choose unused physical paths.
RESTORE DATABASE [GiveAidDB_Demo] FROM DISK=N'<ABSOLUTE_BACKUP_PATH>'
WITH MOVE N'<DATA_LOGICAL_NAME>' TO N'<NEW_DATA_MDF_PATH>',
     MOVE N'<LOG_LOGICAL_NAME>' TO N'<NEW_LOG_LDF_PATH>', CHECKSUM, RECOVERY;
DBCC CHECKDB ([GiveAidDB_Demo]) WITH NO_INFOMSGS, ALL_ERRORMSGS;
```

5. Kiểm migrations/schema/counts như trên. Copy toàn bộ `database/uploads/*` sang
   `storage/uploads/` của project hoặc thư mục Storage:RootPath đã cấu hình.
   Giữ nguyên tên GUID, không đổi tên ảnh trong DB. File minh họa hiện có:
   `9746ce29208c453682ee32f2554e794b.png`, 46.148 bytes,
   SHA-256 `08FFD4E0EFAE09D8AB0926196BDDD1B0023A4386D4C1CD9422AAF64B1D46D45C`.
   Ảnh này là tham chiếu form từ tài liệu gốc, không phải screenshot nghiệm thu app.
6. Đặt connection tới DB mới, tạo JWT key local, chạy API/web và login Admin/User
   theo [SETUP](SETUP.md). Không migration/seed lên bản restore. Kiểm public
   `/programmes/demo-tu-sach`, timeline, gallery bytes và User history.

Máy tạo dùng Windows Authentication; không có SQL password để bàn giao. Nếu máy
nhận dùng SQL login, người nhận tự tạo và giữ password ngoài source. Backup này
là dữ liệu minh họa đã có publication, không phải backup production.

## Schema export và backup sau này

`database/exports/GiveAidDB_Current.sql` là schema EF idempotent hiện hành có guard
đích; InitialCreate.sql là lịch sử 176 cột, không thay bản Current sau guest.
Không chạy SQL reference và migration init cùng DB. Không sửa migration history
để bỏ lỗi. Khi có gallery mới, tạo backup DB và snapshot bytes đồng thời lúc app
không ghi file; lưu manifest hash và thử restore một bản riêng. DB backup đơn lẻ
không chứa bytes trong storage. SQL metadata và images đều phải kiểm khi bàn giao.
