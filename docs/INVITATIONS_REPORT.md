# Hoàn thiện email mời bạn bè — 2026-11-05

## Có trước khi sửa

- Bảng Invitations đủ sender/recipient/programme/message/status/attempts/time;
  không cần migration, giữ 16 bảng. Không chạy init/migration/seed development.
- API tạo/history/detail/retry xác thực, giới hạn owner, admin theo dõi đã có.
- Form/picker/history, link Invite a Friend từ campaign và guard đăng nhập đã có.
- SQL queue row lock/READPAST, lease, ba attempts và worker; SMTP trước đây chỉ
  loopback plain text, quota 5/giờ và cooldown 10 phút hardcode.

## Đã hoàn thiện

- Tái sử dụng API/module, thêm GET /api/invitations/settings (auth), không tạo
  luồng quản trị/email song song. Limits được cấu hình và kiểm tra khi startup.
- SMTP ngoài opt-in, STARTTLS bắt buộc, frontend HTTPS origin; credential/env/
  user-secrets, From của nền tảng, không nhận SenderUserId/URL từ client.
- Multipart HTML/plain text UTF-8, encode dữ liệu, link public theo slug hoặc /;
  không đăng ký người nhận và không cần login để xem campaign public.
- Form validate cạnh trường, chặn bấm liên tục, trạng thái tiếp nhận rõ, giữ draft
  khi lỗi; lịch sử owner/admin phân trang tự cập nhật trạng thái backend.
- Sửa return-after-login bị Navigate /user ghi đè, giữ programme query.
- Giữ claim/concurrency/backoff/mất lease/ba attempts; lỗi an toàn không chứa
  provider secret. Sent chỉ là SMTP accepted. Không exactly-once/inbox guarantee.
- Giữ payment và guest receipt local-only; không sửa schema.

## File thay đổi

| Nhóm | File |
| --- | --- |
| SMTP/config | backend/GiveAid.Api/Infrastructure/InvitationMailer.cs; Infrastructure/InvitationOptions.cs (mới); Program.cs; appsettings.Example.json |
| API/queue | backend/GiveAid.Api/Services/InvitationService.cs; DTOs/CommunityDtos.cs; Controllers/CommunityControllers.cs |
| Form/history/auth | frontend/src/community/InvitationPages.tsx; auth/AccountPages.tsx; api/request.ts; shared/community.ts |
| Tests | frontend/src/community/Community.test.tsx; tests/GiveAid.Api.Tests/Phase06CommunityTests.cs; InvitationCompletionTests.cs (mới) |
| Tài liệu | docs/COMMUNITY_AND_MEDIA.md; DECISIONS.md; PROGRESS.md; INVITATIONS_REPORT.md (mới) |

## Kiểm chứng thực tế

| Kiểm tra | Kết quả |
| --- | --- |
| dotnet build GiveAid.slnx --no-restore | PASS, 0 warning/error |
| dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress | 113 PASS, 0 fail/skip, SQL Server riêng |
| npm run build / npm run lint | PASS; warning bundle >500 kB hiện có |
| npm test -- --reporter=dot | 123 PASS |
| API auth/owner/IDOR/paging/spoofed sender và URL | PASS |
| Email sai/1001 ký tự/private programme/self-invite | PASS |
| SQL quota/cooldown cấu hình + expiry + concurrent duplicate | PASS |
| SMTP loopback DATA accepted/rejected; Sending/Sent/Failed DB | PASS |
| Hosted worker tự xử lý Pending qua SMTP thật trên loopback | PASS |
| 2 workers, backoff, max3, lost lease không auto resend | PASS |
| Multipart plain/HTML, encoding injection, From, general/programme URL | PASS, .eml tổng hợp được lưu |
| UI form/pending/inline error/quota/failed polling/login-return | PASS qua React DOM tests |

Test SQL dùng GiveAidDB_Tests_20261102_dc397007; fixture dọn dữ liệu của chính
mình, không thao tác DB development. SMTP test dùng TCP loopback .invalid,
không mock kết quả accepted/rejected; các test lỗi/retry khác có fake mailer.
UI dùng fetch fixture + React DOM, chưa nghiệm thu trực quan trình duyệt mobile
hoặc email client. Không suy ra các phần này từ build/test PASS.

Checkpoint trước sửa, log build/lint/test và hai .eml (chương trình/chung) tại
artifacts/invitations-completion/. API dev được chạy lại với email/seed tắt.

## Cấu hình còn cần điền

Để gửi qua provider: Email__Enabled, AllowExternalDelivery, Host, Port, UseSsl,
UserName, Password, FromAddress và PublicBaseUrl HTTPS; theo đúng bảng trong
[COMMUNITY_AND_MEDIA.md](COMMUNITY_AND_MEDIA.md). Chưa có SMTP credential hoặc
địa chỉ thật được chỉ định nên chưa xác minh external TLS/auth/delivery/inbox,
SPF/DKIM/DMARC hoặc render từng client. Không có email thật được gửi trong lượt này.
