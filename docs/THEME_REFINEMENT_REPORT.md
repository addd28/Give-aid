# Give-AID — bảng màu ấm, 2026-11-05

## Phạm vi và cách áp dụng

Audit trước sửa: styles.css có bộ biến Give-AID cũ, nhưng nhiều utility Tailwind
ở Navbar/Footer/Home vẫn hardcode đen, trắng và vàng chanh. index.html cũng đặt
màu body/selection cũ. Không thêm lớp CSS phủ màu toàn site: thay trực tiếp các
khai báo/component hiện có, dùng token theo vai trò tại frontend/src/theme.css.

- Canvas #FAF7F0, card/form #FFFDF9, vùng nhẹ #DCE8DD, heading/primary #356859,
  body #293B34, muted #56665D. Đào #E7AA8D dùng cho badge/icon/trang trí nhỏ.
- Primary xanh/chữ trắng và hover/pressed; secondary viền xanh, quiet không viền;
  disabled nền/chữ riêng, không làm mờ bằng opacity; xóa ảnh dùng danger đỏ.
- Form/control border #7B8F80; divider giữ #D7DED5. Chữ lỗi #A9433E trên #FBEAE7,
  nút xóa vẫn #B64B45/chữ trắng. Bổ sung warning/processing/success token và áp dụng
  các trạng thái hiện có (HealthStatus, processing-notice, retry-payment).
- Selected tabs/targets xanh/chữ trắng; active menu/tab có underline bên cạnh màu.
  Progress có track xanh nhạt và phần đạt xanh trầm cho WebKit/Firefox.
- Focus xanh trên nền sáng, focus kem trong các vùng theme-inverse. Theme-inverse
  đổi heading/muted/focus cho hero panel/footer để không có chữ xanh trên nền xanh.
- Navbar desktop/mobile, dropdown, public cards, directory/detail/checkout/form,
  account/admin và share panel dùng token chung. Desktop Donate là primary,
  Register là secondary; mobile Donate cũng primary. Footer xanh, chữ kem/sage.
- Selection text và browser theme-color/favicon đồng bộ. Metadata HTML và favicon
  SVG độc lập dùng literal màu tương ứng vì không đọc CSS variables của document.
- Giữ font/spacing/grid/breakpoint/radius/nội dung/handler/route/API/payment. Không
  thêm overlay/filter lên ảnh chương trình, không thay image URL hoặc ảnh dữ liệu.
  Không chỉnh backend/database, không migration/dependency mới.

## File thay đổi

- frontend/index.html
- frontend/public/favicon.svg
- frontend/src/App.tsx
- frontend/src/community/GalleryPages.tsx
- frontend/src/community/RegistrationPages.tsx
- frontend/src/components/layout/Footer.tsx
- frontend/src/components/layout/NavBadgeIcon.tsx
- frontend/src/components/layout/Navbar.tsx
- frontend/src/components/sections/ActivityGallerySection.tsx
- frontend/src/components/sections/BottomCtaSection.tsx
- frontend/src/components/sections/CauseExplorerSection.tsx
- frontend/src/components/sections/CommunitySection.tsx
- frontend/src/components/sections/GivingJourneySection.tsx
- frontend/src/components/sections/HeroSection.tsx
- frontend/src/components/sections/ImpactSection.tsx
- frontend/src/components/sections/NgoSection.tsx
- frontend/src/components/sections/StatisticsSection.tsx
- frontend/src/components/sections/WaysToGiveSection.tsx
- frontend/src/data/navigationData.ts
- frontend/src/directory/DirectoryPages.tsx
- frontend/src/donations/DonationPages.tsx
- frontend/src/styles.css
- frontend/src/theme.css
- frontend/src/website/AdminContent.tsx
- frontend/src/website/AdminProgrammes.tsx
- docs/PROGRESS.md
- docs/DECISIONS.md
- docs/THEME_REFINEMENT_REPORT.md (mới)

## Kiểm chứng

- npm run build: PASS; warning bundle >500 kB đã có trước, không phải lỗi build.
- npm run lint: PASS.
- npm test -- --reporter=dot: 131/131 PASS, 11 files (kết quả cuối trong log).
- Audit AST TypeScript của các TS/TSX thay đổi: sau khi bỏ className và giá trị
  gradient trang trí, không khác handler/text/route/API. Evidence source-audit.json.
- Kiểm tương phản 17 cặp role: tất cả đạt ≥4,5:1 cho chữ thông thường hoặc ≥3:1
  cho viền/focus. Đây là audit token, không tuyên bố toàn website đạt chứng nhận
  WCAG hay mọi tổ hợp background đều đã được kiểm trên trình duyệt.
- Chrome desktop: quan sát Home/header/hero/cards/heading và footer/detail tabs.
- Chrome DevTools responsive 390 × 634: Home/header Donate, menu/submenu/icon,
  listing campaign card, detail tabs/content/footer dùng bảng màu mới; không thấy
  tràn ngang ở các vùng được xem. Sửa phát hiện mobile Donate còn đào thành xanh.
  Đóng DevTools, trả Chrome về desktop sau kiểm tra. Không gõ/lệnh trong console.
- Chưa nghiệm thu trực quan mọi form checkout/account/admin, trạng thái lỗi/xóa,
  mọi modal hoặc máy điện thoại vật lý. Các vùng đó dùng cùng CSS tokens; luồng
  chức năng được kiểm bằng bộ test DOM hiện có. Không đăng nhập, tạo quyên góp,
  gửi email hoặc xóa dữ liệu để nghiệm thu màu.
- Không chạy lại backend tests vì không thay backend/DB.

## Tương phản token

| Vai trò | Chữ/viền | Nền | Tỷ lệ | Ngưỡng |
| --- | --- | --- | --- | --- |
| body | #293B34 | #FAF7F0 | 11.092:1 | 4.5:1 |
| muted | #56665D | #FFFDF9 | 5.984:1 | 4.5:1 |
| heading | #356859 | #FAF7F0 | 5.992:1 | 4.5:1 |
| primary | #FFFFFF | #356859 | 6.411:1 | 4.5:1 |
| hover | #FFFFFF | #2B5549 | 8.406:1 | 4.5:1 |
| pressed | #FFFFFF | #24473D | 10.276:1 | 4.5:1 |
| accent | #293B34 | #E7AA8D | 5.952:1 | 4.5:1 |
| success | #356859 | #DCE8DD | 5.077:1 | 4.5:1 |
| error | #A9433E | #FBEAE7 | 5.064:1 | 4.5:1 |
| delete | #FFFFFF | #B64B45 | 5.145:1 | 4.5:1 |
| warning | #7A4B00 | #FFF1D6 | 6.636:1 | 4.5:1 |
| processing | #356859 | #EDF2EE | 5.659:1 | 4.5:1 |
| footer | #FAF7F0 | #356859 | 5.992:1 | 4.5:1 |
| footer-secondary | #DCE8DD | #356859 | 5.077:1 | 4.5:1 |
| input-border | #7B8F80 | #FFFDF9 | 3.398:1 | 3:1 |
| focus | #356859 | #FAF7F0 | 5.992:1 | 3:1 |
| focus-inverse | #FAF7F0 | #356859 | 5.992:1 | 3:1 |

Checkpoint trước sửa, log build/lint/test, contrast.json và source-audit.json nằm
ở artifacts/warm-theme/. Không có file ảnh QA được lưu; quan sát thực tế qua
Computer Use trong phiên làm việc. Chỉnh palette tiếp theo tại theme.css; cập
nhật HTML theme-color và favicon nếu đổi màu thương hiệu.
