# GIVE-AID Mobile

Ứng dụng Flutter riêng cho Android và iOS, dùng chung ASP.NET Core API với GIVE-AID. Giao diện công khai và thành viên dùng tiếng Anh như website hiện tại. Admin soạn bài tuyển, duyệt ứng viên, cập nhật lịch và quản lý chiến dịch trên web.

## Màn hình

- **Home** hiển thị đối tác, chiến dịch nổi bật, hoạt động sắp diễn ra, lĩnh vực và số liệu do API cung cấp. Có lối tắt tới bài tuyển và báo cáo sử dụng quỹ.
- **Give** mở ủng hộ GIVE-AID, danh sách chiến dịch, tìm kiếm, lọc theo lĩnh vực hoặc trạng thái và sắp xếp. Chi tiết có tiến độ, lịch sử giao dịch công khai, bài cập nhật, nhà tài trợ, chứng từ đã công bố và liên kết chia sẻ.
- **News** hiển thị bài đã xuất bản từ backend, gồm bài viết, cập nhật chiến dịch và bài tuyển. Có tìm kiếm, lọc, phân trang, đọc bài và chia sẻ.
- **Explore** mở hoạt động, tuyển tình nguyện, danh mục NGO, đối tác, lĩnh vực và thư viện ảnh công khai. Khách xem bài tuyển, thành viên có thể ứng tuyển bằng CV PDF tối đa 5 MB hoặc đăng ký quan tâm tới một hoạt động.
- **Account** mở từ biểu tượng hồ sơ trên thanh trên cùng. Có đăng nhập, đăng ký, sửa hồ sơ, lịch sử quyên góp và đăng ký, hồ sơ ứng tuyển, lịch phỏng vấn, câu hỏi hỗ trợ và mở liên kết quyên góp riêng.

## Bản đồng bộ web/mobile 0.2.0 — November 30, 2026

- Public/member dùng en-US và USD, chung API với website. Donation History và CSV công khai chỉ lấy Paid USD; các bản ghi VND lịch sử vẫn được giữ trong tài khoản theo đúng currency.
- Use of Funds có Amount Raised, Published Expenses, Reported Balance và financial details; timeline Expense/Outcome mới nhất trước, ảnh/caption, Read details và View receipt công khai. Có nút Refresh report.
- Account có **Invite a Friend**: chia sẻ Give-AID hoặc chọn chiến dịch đang mở nhận quyên góp. App kiểm tra lại thời hạn và trạng thái trước mỗi lần copy/share. Chọn Gmail hoặc ứng dụng khác trong share sheet của điện thoại; không tự gửi email.
- **My Activities** có tìm kiếm, lọc trạng thái, chọn hoạt động mới, xem kết quả duyệt, hủy và đăng ký lại khi được phép. Picker lấy cả Upcoming và Ongoing, loại các hoạt động đã kết thúc và vẫn cho tải thêm nếu trang đầu chỉ có dữ liệu cũ.
- **My Questions** có tìm kiếm, lọc trạng thái, xem phản hồi gần nhất và hội thoại; Closed không hiện form gửi tiếp. **Volunteer Applications** có bộ lọc trạng thái và Open or Save CV qua endpoint riêng của chủ hồ sơ. CV PDF dùng native share sheet để mở/lưu, không tạo URL công khai chứa token.
- Trang giao dịch có payment attempts, mã order/capture và tiến độ chiến dịch được tải lại từ API sau Paid. Quay lại app từ trình duyệt sẽ tải lại dữ liệu; việc capture vẫn qua Check payment trên server.
- Các danh sách và nội dung bất đồng bộ tải lại khi app trở lại foreground. Danh sách có pull-to-refresh; thay đổi nội dung trong admin không cần đóng/build lại mobile.

Các file bổ sung: `lib/member_records.dart` quản lý bộ lọc danh sách thành viên;
`lib/campaign_picker.dart` chọn chiến dịch/hoạt động đủ điều kiện;
`lib/invitations.dart` giao diện chia sẻ và kiểm tra lại eligibility.

## Chạy trên Android

Yêu cầu Flutter 3.47.1 / Dart 3.13.1 và Android SDK. Khởi động **API từ source đã cập nhật** trong thư mục gốc `GiveAid`.

```powershell
dotnet run --project backend/GiveAid.Api --launch-profile http
```

Trong terminal khác, mở máy ảo Android hoặc nối điện thoại bằng USB và bật USB debugging. Nếu `adb` chưa có trong PATH, công cụ nằm trong thư mục `platform-tools` của Android SDK.

```powershell
Set-Location mobile
flutter pub get
adb reverse tcp:5080 tcp:5080
adb reverse tcp:5173 tcp:5173
flutter run -d <device-id>
```

`GIVEAID_API_URL` mặc định là `http://localhost:5080`. `GIVEAID_WEB_URL` mặc định là `http://localhost:5173` và dùng cho các liên kết chiến dịch chia sẻ, điều khoản và liên kết quyên góp của khách. Chạy frontend web khi muốn mở những liên kết này ở máy local.

Nếu dùng URL khác, truyền `--dart-define=GIVEAID_API_URL=https://api.example.org` và `--dart-define=GIVEAID_WEB_URL=https://www.example.org` cho `flutter run` hoặc `flutter build`. Chạy iOS cần macOS/Xcode và API HTTPS mà thiết bị truy cập được.
Xem [hướng dẫn Android của Flutter](https://docs.flutter.dev/platform-integration/android/setup).

## PayPal Sandbox

App tạo quyên góp bằng API, sau đó mở ví PayPal Sandbox trong trình duyệt bằng liên kết phê duyệt do backend trả về. Sau khi phê duyệt hoặc thoát PayPal, quay lại app và bấm **Check payment**. Backend đọc order, kiểm tra phê duyệt và ghi trạng thái khi đối soát thành công. Khách có thể sao chép liên kết riêng để mở lại giao dịch.

API dùng cấu hình bên nhận PayPal Sandbox của từng chiến dịch hoặc GIVE-AID. Nếu bên nhận chưa sẵn sàng, app hiển thị lý do từ API. URL quay lại PayPal cấu hình bằng `PayPal__MobileReturnBaseUrl` trên backend. Development mặc định dùng `http://localhost:5080`. Trên môi trường triển khai, đặt URL HTTPS gốc của API mà trình duyệt thanh toán truy cập được.
Xem [hợp đồng phê duyệt và capture của PayPal](https://developer.paypal.com/sdk/orders/v2/definitions/order/).

## Kiểm tra và build

```powershell
flutter analyze
flutter test
flutter build apk --debug
```

APK debug nằm ở `build/app/outputs/flutter-apk/app-debug.apk`. Bản debug với mặc định localhost kết nối API máy tính qua `adb reverse`. Để chạy độc lập trên điện thoại, build với URL API và website HTTPS của môi trường đích.

## Hướng dẫn đọc code để thuyết trình

### 1. Kiến trúc và cách đồng bộ với web

Mobile được viết bằng **Dart và Flutter**, dựng giao diện bằng widget. Đây là ứng dụng riêng, không nhúng giao diện React của website vào WebView. Web và mobile cùng gọi ASP.NET Core API, API đọc/ghi SQL Server. Vì vậy, bài viết hay kết quả duyệt được cập nhật trên web sẽ xuất hiện trên mobile khi mobile tải lại dữ liệu. Thay đổi CSS hoặc component React không tự đổi giao diện Flutter.

```text
Admin thao tác trên web ──┐
                         ├── ASP.NET Core API ── SQL Server / kho tệp
Người dùng Flutter ──────┘

Một màn hình mobile:
Widget → GiveAidApi → HTTP request → API kiểm tra → JSON → widget hiển thị
```

Mobile hiện phục vụ khách và thành viên. Admin đăng bài, quản lý chiến dịch, duyệt ứng viên và công bố chứng từ bằng dashboard web. Không có màn hình quản trị tương đương trong mobile hiện tại.

### 2. Cây thư mục quan trọng

```text
mobile/
├── lib/
│   ├── main.dart              Điểm khởi chạy, theme, điều hướng bốn tab
│   ├── api.dart               HTTP, đăng nhập, token, upload CV, lỗi API
│   ├── ui.dart                Widget dùng chung, ngày giờ, nội dung HTML
│   ├── money.dart             Parse tiền thành integer cents và định dạng USD
│   ├── home.dart              Trang chủ
│   ├── discover.dart          Tìm kiếm, lọc và chi tiết chiến dịch, cập nhật
│   ├── donation_history.dart  Lịch sử công khai, bộ lọc, xuất báo cáo
│   ├── member_records.dart    Danh sách thành viên, tìm kiếm và lọc trạng thái
│   ├── campaign_picker.dart   Chọn chiến dịch/hoạt động đúng thời hạn
│   ├── invitations.dart       Invite a Friend, copy/share và kiểm tra lại
│   ├── donations.dart         Form quyên góp, checkout, trạng thái thanh toán
│   ├── funds.dart             Use of Funds, số liệu, timeline, receipt, ảnh
│   ├── feed.dart              Danh sách và chi tiết bài viết
│   ├── volunteer.dart         Tuyển tình nguyện, ứng tuyển, lịch phỏng vấn
│   ├── account.dart           Menu tài khoản, đăng nhập/đăng ký, câu hỏi hỗ trợ
│   ├── profile.dart           Thẻ nhận diện, chỉnh sửa hồ sơ, validation, lưu
│   ├── support_ui.dart        Danh sách hội thoại, form tạo câu hỏi, bubble, ô trả lời
│   ├── support_conversation.dart  Tải/gửi tin, phân trang, refresh và trạng thái hội thoại
│   ├── explore.dart           Khám phá, hoạt động, tổ chức, đối tác, lĩnh vực
│   └── gallery.dart           Thư viện ảnh công khai
├── test/                     Kiểm tra widget, API request và định dạng
├── android/                  Cấu hình Android, MainActivity, quyền Internet
├── ios/                      Cấu hình nền tảng iOS
└── pubspec.yaml               Tên app, phiên bản, thư viện phụ thuộc
```

### 3. Màn hình đang nhìn thấy được sửa ở đâu?

Các đường dẫn trong bảng tính từ thư mục `mobile`. Tìm **tên class** bằng tìm kiếm của VS Code sẽ bền hơn nhớ số dòng vì số dòng thay đổi khi sửa code.

| Màn hình hoặc phần giao diện | File / class chính | Sửa ở đây khi muốn |
| --- | --- | --- |
| Logo, thanh trên, tab dưới Home/Give/News/Explore | `lib/main.dart` → `MobileHome`, `_MobileHomeState`, `_Brand` | Đổi nhãn tab, icon, màn hình mở khi bấm tab |
| Màu chủ đạo, kiểu nút, font mặc định | `lib/main.dart` → `GiveAidApp.build`; `lib/ui.dart` → các hằng màu | Đổi phong cách chung cho cả app |
| Nội dung trang chủ | `lib/home.dart` → `Landing` | Đổi thứ tự các khối, tiêu đề, lối tắt |
| Tab Give | `lib/discover.dart` → `GivingPage` | Đổi bố cục khu vực quyên góp và khám phá chiến dịch |
| Danh sách / tìm kiếm chiến dịch | `lib/discover.dart` → `CampaignList`, `_CampaignListState` | Đổi bộ lọc, sắp xếp, hình thức thẻ |
| Chi tiết một chiến dịch | `lib/discover.dart` → `CampaignDetail`, `CampaignContent` | Đổi ảnh bìa, khối tiến độ, vị trí nút quyên góp, nội dung mô tả |
| Bài cập nhật chiến dịch | `lib/discover.dart` → `CampaignUpdates` | Đổi danh sách và phần mở đọc cập nhật |
| Lịch sử ủng hộ công khai | `lib/donation_history.dart` → `CampaignDonations`, `DonationFilters` | Đổi dòng giao dịch, tìm kiếm, bộ lọc USD và xuất CSV |
| Form số tiền và thông tin người ủng hộ | `lib/donations.dart` → `DonationStart`, `_DonationFormState` | Đổi ô nhập, số tiền gợi ý, vị trí người nhận, nút tiếp tục |
| Trang theo dõi giao dịch / PayPal | `lib/donations.dart` → `DonationDetail`, `_DonationDetailState.receipt` | Đổi nhãn trạng thái, tóm tắt tiền, nút mở ví / Check payment |
| Báo cáo Use of Funds | `lib/funds.dart` → `FundsPage`, `FundReportContent`, `FundTimelineItem` | Đổi ba số liệu, timeline, ảnh kết quả, liên kết receipt |
| News / chi tiết bài viết | `lib/feed.dart` → `NewsFeed`, `PostDetail` | Đổi bộ lọc loại bài, thẻ bài, ảnh và phần đọc bài |
| Tuyển tình nguyện / form ứng tuyển | `lib/volunteer.dart` → `OpeningsList`, `OpeningDetail`, `ApplyPage` | Đổi bố cục bài tuyển, nút Apply, thông tin ứng viên, chọn CV |
| Hồ sơ ứng tuyển / phỏng vấn | `lib/volunteer.dart` → `ApplicationsPage`, `ApplicationDetail` | Đổi trạng thái duyệt, thông tin lịch, nút mở link phỏng vấn |
| My Activities | `lib/volunteer.dart` → `RegisterInterest`, `ActivitiesPage`, `ActivityDetail` | Đổi đăng ký hoạt động, lịch sử, chi tiết và thao tác hủy |
| Đăng nhập / đăng ký / menu tài khoản | `lib/account.dart` → `AccountTab`, `AuthPage` | Đổi menu tài khoản và form xác thực |
| Hồ sơ người dùng | `lib/profile.dart` → `ProfilePage`, `ProfileIdentity` | Đổi avatar chữ cái, thông tin tài khoản, form cá nhân/công việc, nút lưu |
| Invite a Friend | `lib/invitations.dart` → `InvitationsPage`, `CampaignInvitation` | Đổi phần chia sẻ Give-AID/chiến dịch; native share sheet chọn Gmail hoặc ứng dụng khác |
| Bộ lọc danh sách thành viên | `lib/member_records.dart` → `MemberRecords` | Đổi chọn trạng thái, tìm kiếm, tổng kết quả và query API |
| Chọn hoạt động / chiến dịch để mời | `lib/campaign_picker.dart` → `EligibleCampaignPicker` | Đổi danh sách lựa chọn; giữ kiểm tra thời hạn bằng `canJoinActivity` / `canInviteCampaign` |
| My Questions / tạo câu hỏi | `lib/account.dart` → `QuestionsPage`, `NewQuestion`; `lib/support_ui.dart` → `SupportCompose`, `SupportConversationTile` | Đổi danh sách, preview, form nhập và nút Submit Question |
| Khung trò chuyện | `lib/support_ui.dart` → `SupportMessageBubble`, `SupportReplyBox`; `lib/support_conversation.dart` → `SupportConversation` | Đổi bubble, thời gian, trạng thái, ô trả lời và xử lý dữ liệu hội thoại |
| Khám phá / NGO / đối tác | `lib/explore.dart` → `ExplorePage` và các class directory | Đổi các lối tắt, danh sách, thông tin tổ chức |
| Cách hiển thị ảnh và bài HTML toàn app | `lib/ui.dart` → `Cover`, `Article` | Đổi crop ảnh, ảnh dự phòng, kiểu chữ nội dung HTML |
| Khung màn hình, card, ô nhập dùng chung | `lib/ui.dart` → `AppPage`, `PageScroll`, `Panel`, `AppField` | Đổi padding, bo góc, khoảng cách hoặc kiểu field ở nhiều màn hình |

### 4. Một màn hình được dựng như thế nào?

Trong Flutter, `build(BuildContext context)` trả về cây widget để dựng giao diện:

```dart
AppPage(
  title: 'Use of Funds',             // Tiêu đề thanh trên
  body: PageScroll(                  // Nội dung cuộn theo chiều dọc
    children: [
      const SectionTitle('Amount Raised'),
      Panel(                         // Card có padding dùng chung
        child: Text(money('1250.00')), // Hiển thị $1,250.00
      ),
    ],
  ),
)
```

- `Text`: chữ; `Icon`: biểu tượng; `Image.network` / `Cover`: ảnh từ server.
- `Column`: xếp dọc; `Row`: xếp ngang; `Wrap`: tự xuống hàng khi thiếu chỗ.
- `Padding` / `SizedBox`: khoảng cách; `Expanded` / `Flexible`: chia chỗ trong hàng hoặc cột.
- `FilledButton`, `OutlinedButton`, `IconButton`: các loại nút. Hàm `onPressed` quyết định thao tác.
- `Form` / `AppField`: nhập và kiểm tra dữ liệu; `TextEditingController` đọc nội dung người dùng nhập.
- `AppPage` giới hạn chiều rộng nội dung, `PageScroll` cho phép cuộn, `ActionFooter` giữ thao tác chính dễ tiếp cận.

**StatelessWidget** dựng giao diện từ dữ liệu/thuộc tính được truyền vào. **StatefulWidget** đi kèm đối tượng `State` để giữ dữ liệu thay đổi, ví dụ bộ lọc đang chọn, số tiền đang nhập hoặc trạng thái đang gửi. `setState()` thông báo Flutter dựng lại phần giao diện tương ứng.

App đang dùng `setState`, `FutureBuilder` / `AsyncContent`, `ValueListenableBuilder` và `ChangeNotifier` trong `GiveAidApi`; không dùng BLoC hoặc Riverpod. `IndexedStack` trong `main.dart` giữ các tab đã mở để khi đổi tab người dùng không mất ngay trạng thái đang xem.

### 5. Bốn ví dụ sửa trực tiếp khi được hỏi

**Đổi một dòng chữ hoặc nút tĩnh:** mở file của màn hình, tìm `Text(...)`, `title`, `label` hoặc `hintText`. Ví dụ nút quyên góp của `CampaignContent` trong `discover.dart`:

```dart
label: const Text('Donate to This Campaign'),
```

Đổi nội dung trong chuỗi để đổi chữ trên nút. Nút vẫn mở form vì `onPressed` gọi:

```dart
showPage(context, DonationStart(api: api, programme: row));
```

`showPage` là hàm điều hướng dùng `Navigator.push` và `MaterialPageRoute` trong `ui.dart`. `programme: row` truyền dữ liệu chiến dịch đang xem sang màn hình tiếp theo.

**Đổi màu hoặc bo góc:** màu dùng chung như `teal`, `canvas`, `edge` nằm đầu `ui.dart`; theme nút, thanh điều hướng và form nằm ở `GiveAidApp.build` trong `main.dart`. Card dùng chung nằm trong `Panel`. Muốn chỉ đổi một card thì sửa `style` / `decoration` ở card đó; sửa theme hay `Panel` sẽ ảnh hưởng nhiều màn hình.

**Đổi số tiền gợi ý:** mở `_DonationFormState` trong `donations.dart`, sửa:

```dart
static const amounts = [10, 25, 50, 100];
```

Đây là các nút chọn nhanh, không phải giới hạn số tiền của server. Nếu cần đổi quy tắc tiền hợp lệ thì kiểm tra cả `money.dart` phía app và validation của API. App gửi chuỗi thập phân như `25.50`, dùng `BigInt` cents khi phân tích tiền; không tự quy đổi VND thành USD.

**Đổi tiêu đề/ảnh thật của một chiến dịch hoặc bài:** tìm đoạn như `Text(row.str('title'))`, `Cover(row.str('coverImageUrl'), api.base)`. Chữ và URL ở đây lấy từ JSON API. Muốn đổi nội dung một bản ghi thì sửa qua CMS/admin web; muốn đổi kích thước, crop, padding, vị trí ảnh thì sửa widget Flutter. `Cover` có ảnh dự phòng nếu URL hỏng. `Article` dùng `HtmlWidget` đọc `bodyHtml`, có bản plain text dự phòng; không phải Rich Text Editor để admin soạn bài trong mobile.

### 6. Luồng gọi API và trạng thái tải dữ liệu

**Nhắn tin hỗ trợ:** `QuestionsPage` dùng bộ lọc server và hiển thị preview phản hồi
gần nhất giống web. `NewQuestion` giữ controller nội dung nháp; phần hiển thị nằm
trong `SupportCompose`. Sau `POST /api/queries` thành công, mở ngay thread theo ID
server trả về. `QuestionThread` giữ controller trả lời và truyền vào
`SupportConversation`; bố cục tin nhắn do `SupportMessageBubble` dựng. Tin mới ở
cuối màn hình, tin đội hỗ trợ bên trái, tin của người dùng bên phải; có tải thêm
phản hồi cũ bằng API phân trang, gộp theo ID để không trùng.

`support_conversation.dart` đọc `/api/queries/{id}` và `/replies`, gửi reply kèm
RowVersion hiện tại. Không xóa draft khi POST lỗi, không tự gửi lại POST; Closed
ẩn composer. Khi route đang hiện và app ở foreground, GET kiểm tra cập nhật mỗi
15 giây; refresh khi quay lại app, dừng timer khi ra nền/dispose. Không giả lập
online/typing/read receipt. Backend kiểm tra chủ sở hữu như web. Các route và
controller nháp cũ được giữ trong `account.dart` để hot reload không làm mất nội
dung đang nhập. Test: `test/support_chat_test.dart`.

**Profile:** `profile.dart` dựng thẻ nhận diện bằng `ProfileIdentity`, avatar
chữ cái bằng `profileInitials`, form bằng `_ProfilePageState.build`. `load()`
gọi `GiveAidApi.refreshProfile()` để đọc hồ sơ mới nhất từ `GET /api/auth/me`.
`save()` kiểm tra tên/số điện thoại rồi gửi bốn trường được phép cùng RowVersion
đến `PUT /api/auth/me`. `api.dart` cập nhật session và secure storage sau khi lưu;
không thay email đăng nhập hoặc tự gán role. `reload()` xử lý tải lại dữ liệu và
`confirmDiscard()` hỏi trước khi bỏ các chỉnh sửa chưa lưu. Test các luồng này
nằm ở `test/profile_test.dart`.

Ví dụ `FundsPage` trong `funds.dart`:

```dart
body: AsyncContent<Json>(
  load: () => api.get(
    '/api/accountability/funds',
    query: {'programmeId': ?programmeId},
  ),
  builder: (report) => FundReportContent(api: api, report: report),
),
```

1. Mở màn hình, `AsyncContent` bắt đầu `Future` và hiện loading.
2. `api.get` ghép URL gốc với endpoint, thêm ngôn ngữ `en-US` và gọi HTTP.
3. API lọc đúng chiến dịch, quyền truy cập và dữ liệu được công bố; trả JSON.
4. Khi có dữ liệu, `builder` nhận `report` để hiển thị. Lỗi có thông báo và nút thử lại.
5. `ResultList` bổ sung tìm kiếm, tổng kết quả, tải thêm và kéo xuống tải lại; đổi `queryKey` sẽ tải lại trang đầu. Không cần viết lại toàn bộ những phần này cho mỗi danh sách.

`Json` là alias `Map<String, dynamic>`. Các hàm `str`, `flag`, `object`, `rows` trong `api.dart` giúp đọc chuỗi, boolean, object và danh sách từ JSON. `row.str('title')` nghĩa là lấy trường `title` của bản ghi, không phải một biến hardcode.

| Chức năng | Endpoint mobile sử dụng | Nơi đọc code |
| --- | --- | --- |
| Chiến dịch đang nhận ủng hộ | `GET /api/programmes?acceptsDonations=true` | `discover.dart` |
| Kiểm tra bên nhận, điều kiện checkout | `GET /api/checkout?programmeId=...` hoặc không có programmeId cho Give-AID | `donations.dart` |
| Tạo quyên góp thành viên | `POST /api/donations` | `_DonationFormState.create` |
| Tạo quyên góp khách | `POST /api/guest-donations/checkout`, sau đó `POST /api/guest-donations` | `_DonationFormState.create` |
| Mở order PayPal trên mobile | `POST /api/paypal/donations/{id}/mobile-order` | `_DonationDetailState.action` |
| Kiểm tra/capture thanh toán | `POST /api/paypal/donations/{id}/capture` | `_DonationDetailState.action` |
| Lịch sử công khai / CSV | `GET /api/programmes/{slug}/donations` và `/export` | `donation_history.dart` |
| Sử dụng quỹ / receipt công khai | `GET /api/accountability/funds?programmeId=...`; `GET /api/accountability/documents/{id}` | `funds.dart` |
| Bài viết và bài tuyển đã đăng | `GET /api/posts`, `GET /api/posts/{id}` | `feed.dart` |
| Tuyển tình nguyện / nộp CV | `GET /api/volunteer-opportunities`; `POST /api/volunteer-opportunities/{id}/applications` | `volunteer.dart`, `GiveAidApi.apply` |
| Hồ sơ ứng tuyển / lịch phỏng vấn | `GET /api/applications`, `GET /api/applications/{id}` | `volunteer.dart` |
| Đăng ký hoạt động | `GET/POST /api/registrations` | `volunteer.dart` |
| Hỗ trợ thành viên | `GET/POST /api/queries`; `GET /api/queries/{id}`; `POST /api/queries/{id}/replies` | `account.dart` |

### 7. Các điểm cần giải thích đúng khi thuyết trình

- **Đăng nhập:** JWT của ứng dụng nằm trong session của `GiveAidApi`, lưu bằng `flutter_secure_storage` trên thiết bị native. Request thành viên thêm Bearer token; backend vẫn kiểm tra chủ sở hữu, vai trò và thời hạn.
- **Khách quyên góp:** không cần tạo tài khoản app. API cấp checkout scope và capability riêng cho giao dịch. App gửi capability bằng header, không đưa vào query API; liên kết riêng lưu capability trong fragment.
- **Thanh toán:** đăng nhập app và đăng nhập PayPal là hai việc khác nhau. PayPal Sandbox cần tài khoản người mua **Sandbox Personal**, khác tài khoản Business của tổ chức nhận tiền. App không chứa Client Secret hoặc Merchant credentials.
- **Hoàn tất giao dịch:** mở ví/phê duyệt chưa đồng nghĩa Paid. `Check payment` nhờ backend kiểm tra capture, tiền, USD và bên nhận rồi tải lại kết quả. Không có đoạn Flutter tự đặt `status = Paid` để giả lập thành công.
- **Bài tuyển và CV:** khách đọc được bài đã công bố; cần đăng nhập để ứng tuyển. CV PDF tối đa 5 MB gửi multipart, backend kiểm tra và lưu riêng, không đăng CV công khai.
- **Xem/lưu CV:** `GiveAidApi.applicationCv` gửi Bearer token đến `/api/applications/{id}/cv`; trả bytes PDF và tên tệp riêng vì native `XFile.fromData` không giữ `name`. `shareFile` chuyển bytes vào native share sheet bằng `fileNameOverrides`; người dùng chọn ứng dụng mở/lưu.
- **Use of Funds:** ba số liệu lấy từ cùng báo cáo API; timeline mới nhất trước, một cột, gồm Expense và Outcome. Receipt chỉ hiện khi có bản công khai; ảnh/caption lấy từ outcome đã công bố. Không tự cộng các dòng timeline để thay số liệu kế toán từ server.
- **VND cũ:** bản ghi lịch sử giữ nguyên. API lịch sử công khai chỉ lấy Paid USD, bộ lọc và CSV cùng phạm vi; đây là lọc dữ liệu hiển thị, không xóa lịch sử trong SQL.

### 8. Cách chạy và kiểm tra sau khi sửa

Khi `flutter run` đang kết nối thiết bị, lưu file rồi bấm `r` trong terminal để **hot reload**. Dùng `R` để **hot restart** khi cần khởi tạo lại state. Thay đổi Gradle, manifest, plugin native hoặc cấu hình lúc khởi chạy thường cần dừng và chạy lại app. Hot reload không tự nạp lại bản ghi API đã được cache trong state; dùng refresh hoặc mở lại màn hình khi muốn lấy dữ liệu mới.

```powershell
cd mobile
flutter analyze
flutter test
flutter devices
flutter run -d emulator-5554
```

`flutter analyze` tìm lỗi kiểu và lint; `flutter test` kiểm tra hành vi với API giả có kiểm soát, không tạo thanh toán PayPal thật. Build APK thành công cũng chưa chứng minh đăng nhập, Internet hoặc PayPal đã hoạt động trên thiết bị; phải chạy và kiểm tra riêng.

### 9. Trình tự trình bày gợi ý trong 5–7 phút

1. Mở cây `mobile/lib`, giới thiệu Flutter → API → SQL, chỉ rõ `main.dart`, `api.dart`, `ui.dart`.
2. Chạy Home → Give → một chiến dịch, chỉ `CampaignContent.build` và `Text(row.str('title'))` để giải thích dữ liệu động.
3. Mở form Donate, chỉ `_DonationFormState`, các controller, validator, recipient và `create()`.
4. Giải thích PayPal mobile-order → người mua duyệt → capture trên server → trạng thái Paid. Chỉ thao tác Sandbox khi có tài khoản người mua hợp lệ.
5. Mở Use of Funds, chỉ `FundReportContent` và `FundTimelineItem`: summary, timeline, receipt và ảnh kết quả.
6. Mở News → bài tuyển → Apply, chỉ `OpeningDetail`, `ApplyPage` và `GiveAidApi.apply`; sang Volunteer Applications để xem kết quả duyệt/lịch.
7. Thử đổi một nhãn nút tĩnh trong Dart rồi hot reload để chứng minh đúng vị trí chỉnh giao diện. Không đổi trạng thái giao dịch hoặc dữ liệu tài chính để tạo kết quả trình diễn.

Mẫu giải thích ngắn: “Phần nhìn thấy trên điện thoại nằm trong các widget Dart. Em sửa bố cục ở hàm build của màn hình, sửa giao diện dùng chung ở ui.dart và theme ở main.dart. Dữ liệu động được lấy bằng GiveAidApi; quyền và nghiệp vụ thanh toán được kiểm tra tại backend. Website và mobile dùng chung dữ liệu nhưng có giao diện riêng.”
