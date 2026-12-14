using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Opt-in local scenarios reuse the application's services; no alternate payment logic.
internal static class WorkflowDemo
{
    private const string Prefix = "demo-flow-v1";
    private const string Marker = "GIVE-AID workflow demo v1";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private static readonly string[] Tables = ["Users", "Ngos", "Causes", "Partners", "Programmes", "ProgrammeUpdates", "GalleryImages",
        "Donations", "PaymentTransactions", "ProgrammeRegistrations", "SupportQueries", "QueryReplies", "Invitations", "TeamMembers", "ContentPages", "SiteSettings"];

    public static void Register(IServiceCollection services, IConfiguration config)
    {
        services.AddGiveAidAuthentication(config);
        services.AddScoped<ProgrammeService>();
        services.AddScoped<WebsiteContentService>();
        services.AddScoped<SupportQueryService>();
        services.AddScoped<RegistrationService>();
        services.AddScoped<DonationService>();
        services.AddScoped<GuestDonationAccess>();
        services.AddScoped<PaymentService>();
        services.AddSingleton<IMockPaymentGateway, MockPaymentGateway>();
    }

    public static async Task Run(IServiceProvider provider, IConfiguration config, IHostEnvironment environment,
        string root, Catalogue catalogue, string[] args)
    {
        if (args.Except(["--workflow", "--apply"]).Any()) throw new InvalidOperationException("Use --workflow [--apply].");
        if (!environment.IsDevelopment()) throw new InvalidOperationException("Development only.");
        // Program.cs has already checked the exact local DB and reviewed photo hashes.
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<GiveAidDbContext>();
        var counts = await Fingerprints(db);
        if (!args.Contains("--apply"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new { Mode = "READ-ONLY PLAN", Database = "GiveAidDB_Development", Before = counts,
                Add = "13 demo accounts (1 admin), 2 fictional NGOs, 9 campaigns (7 public), 6 partners, 4 team profiles, 27 updates, 18 photos, 38 donations / 37 mock attempts, 12 queries / 21 replies, 12 registrations, 1 guide page",
                Rules = "Append only; .example.invalid emails; fictional names marked DEMO; paid only through MockPaymentGateway; no SMTP, schema or startup seed. Use --workflow --apply." }, Json));
            return;
        }

        // A session lock spans service calls, while each payment keeps its own short DB transactions.
        await using var mutex = new SqlConnection(config.GetConnectionString("GiveAid"));
        await mutex.OpenAsync();
        await using (var command = mutex.CreateCommand())
        {
            command.CommandText = "DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=N'GiveAid:WorkflowDemo:v1', @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=0; SELECT @r;";
            if (Convert.ToInt32(await command.ExecuteScalarAsync()) < 0) throw new InvalidOperationException("Another workflow import is running.");
        }
        counts = await Fingerprints(db);
        var artifact = Path.Combine(root, "artifacts", "workflow-demo");
        Directory.CreateDirectory(artifact);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
        await File.WriteAllTextAsync(Path.Combine(artifact, $"before-{stamp}.json"), JsonSerializer.Serialize(counts, Json));
        var statePath = Path.Combine(artifact, "credentials.local.json");
        var state = File.Exists(statePath) ? JsonSerializer.Deserialize<LocalState>(await File.ReadAllTextAsync(statePath), Json)!
            : new LocalState { AnchorUtc = DateTime.UtcNow };
        if (state.Version != Prefix) throw new InvalidOperationException("Unknown local demo state.");
        async Task SaveState() => await File.WriteAllTextAsync(statePath, JsonSerializer.Serialize(state, Json));
        var now = state.AnchorUtc;
        var site = config["Demo:SiteUrl"] ?? "http://localhost:5173";
        if (!Uri.TryCreate(site, UriKind.Absolute, out var siteUri) || !siteUri.IsLoopback || siteUri.Scheme != "http" ||
            siteUri.AbsolutePath != "/" || !string.IsNullOrEmpty(siteUri.Query) || !string.IsNullOrEmpty(siteUri.Fragment) || !string.IsNullOrEmpty(siteUri.UserInfo))
            throw new InvalidOperationException("Demo:SiteUrl must be an http loopback origin.");
        site = site.TrimEnd('/');
        var accounts = services.GetRequiredService<AccountService>();
        var directory = services.GetRequiredService<DirectoryService>();
        var programmes = services.GetRequiredService<ProgrammeService>();
        var content = services.GetRequiredService<WebsiteContentService>();
        var gallery = services.GetRequiredService<GalleryService>();
        var donors = services.GetRequiredService<DonationService>();
        var payments = services.GetRequiredService<PaymentService>();
        var guests = services.GetRequiredService<GuestDonationAccess>();
        var queries = services.GetRequiredService<SupportQueryService>();
        var registrations = services.GetRequiredService<RegistrationService>();
        Console.WriteLine("Applying local demo through existing services. Credentials stay in ignored artifacts/workflow-demo/credentials.local.json.");

        var names = new[] { "Quản trị Demo", "Nguyễn Minh Anh", "Trần Hoàng Nam", "Lê Thu Hà", "Phạm Gia Bảo", "Vũ Ngọc Linh", "Đặng Đức Huy",
            "Bùi Khánh Vy", "Đỗ Thành Đạt", "Hồ Bảo Ngọc", "Ngô Minh Quân", "Dương Thảo My", "Đinh Nhật Minh" };
        var users = new List<int>();
        for (var i = 0; i < names.Length; i++)
        {
            var email = i == 0 ? "admin@demo.example.invalid" : $"supporter{i:00}@demo.example.invalid";
            var credential = state.Accounts.SingleOrDefault(x => x.Email == email);
            var existing = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.NormalizedEmail == email.ToUpperInvariant());
            if (credential is null)
            {
                if (existing is not null) throw new InvalidOperationException($"Reserved demo email already exists without local credentials: {email}. No reset performed.");
                credential = new DemoCredential { Email = email, FullName = "[Simulation] " + names[i], Role = i == 0 ? "Admin" : "User",
                    Password = "Aa7!" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)) };
                state.Accounts.Add(credential);
                await SaveState(); // Save before creation so a stopped import can recover.
            }
            if (existing is null)
            {
                if (i == 0)
                {
                    var bootstrap = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
                        ["BootstrapAdmin:Email"] = email, ["BootstrapAdmin:FullName"] = credential.FullName,
                        ["BootstrapAdmin:Password"] = credential.Password }).Build();
                    await accounts.BootstrapAdmin(bootstrap, environment, default);
                }
                else await accounts.Register(Valid(new RegisterRequest { FullName = credential.FullName, Email = email,
                    Password = credential.Password, Occupation = i % 2 == 0 ? "Nhân viên văn phòng (fictional)" : "Sinh viên (fictional)", OrganizationName = Marker }), default);
                existing = await db.Users.AsNoTracking().SingleAsync(x => x.NormalizedEmail == email.ToUpperInvariant());
            }
            if (existing.Role.ToString() != credential.Role || existing.FullName != credential.FullName || !existing.IsActive)
                throw new InvalidOperationException("A demo account was edited. Import does not overwrite its role, name or activity.");
            users.Add(existing.Id);
        }
        var admin = users[0];
        Console.WriteLine("Accounts ready.");

        var ngoIds = new List<int>();
        foreach (var (slug, name, logo) in new[] { ("demo-quy-dong-hanh", "[Simulation] Quỹ Đồng Hành", "dong-hanh"), ("demo-trung-tam-mam-xanh", "[Simulation] Trung tâm Mầm Xanh", "mam-xanh") })
        {
            var ngo = await db.Ngos.AsNoTracking().SingleOrDefaultAsync(x => x.Slug == slug);
            if (ngo is null)
                ngoIds.Add((await directory.SaveNgo(null, Valid(new NgoRequest { Name = name, Slug = slug,
                    Description = "Fictional organisation in the Give-AID learning environment. It supports simulated donation, registration and question workflows. It does not represent a legal entity or real fundraising.",
                    Email = logo + "@demo.example.invalid", Address = "Give-AID learning environment — fictional location", LogoUrl = site + "/images/demo/" + logo + ".svg" }), default)).Id);
            else ngoIds.Add(ngo.Id);
        }

        var specs = new[] {
            new Campaign("demo-cap-sach-den-truong", "School Bags for Children", "education", "Ongoing", 60000000m, -7, 90, 5215023),
            new Campaign("demo-kham-suc-khoe-cong-dong", "Community Health Checks", "health", "Ongoing", 45000000m, -5, 60, 5327586),
            new Campaign("demo-bua-an-cho-em", "Nutritious Meals for Children", "children", "Ongoing", 40000000m, -3, 75, 37138035),
            new Campaign("demo-mam-xanh-khu-pho", "A Greener Neighbourhood", "environment", "Ongoing", 25000000m, -2, 45, 35565132),
            new Campaign("demo-tinh-nguyen-cuoi-tuan", "Weekend Volunteering", "youth", "Upcoming", 30000000m, 21, 50, 31258390),
            new Campaign("demo-khong-gian-hoa-nhap", "Inclusive Learning Spaces", "disabled", "Upcoming", 80000000m, 30, 120, 9687163),
            new Campaign("demo-tet-am-nguoi-cao-tuoi", "A Warm Tết for Older People", "elderly", "Completed", 20000000m, -60, -30, 37138035),
            new Campaign("demo-ky-nang-phu-nu", "Digital Skills for Women", "women", "Draft", 35000000m, 45, 100, 5215023),
            new Campaign("demo-ngay-hoi-viec-lam", "Community Careers Day", "employment", "Cancelled", 50000000m, 15, 16, 31258390)
        };
        var campaignIds = new List<int>();
        foreach (var (spec, index) in specs.Select((x, i) => (x, i)))
        {
            var existing = await db.Programmes.AsNoTracking().SingleOrDefaultAsync(x => x.Slug == spec.Slug);
            int id;
            if (existing is not null) id = existing.Id;
            else
            {
                var causeId = await db.Causes.Where(x => x.Slug == spec.Cause && x.IsActive).Select(x => x.Id).SingleAsync();
                var accepts = spec.Status is "Ongoing" or "Upcoming";
                id = (await programmes.Save(null, Valid(new ProgrammeRequest { NgoId = ngoIds[index % 2], CauseId = causeId,
                    Slug = spec.Slug, Title = "[Simulation] " + spec.Title,
                    Description = $"SIMULATED ACTIVITY — {spec.Title}. This fictional campaign is used to explore Give-AID workflows. Payments are simulated and no real money is charged.\n\nIllustrative goal: connect 100 supporters, prepare resources and plan a safe community activity.\n\nIllustrative plan: assess needs, publish a list of supplies, accept registrations, prepare materials, carry out the activity and review it. The simulated budget is {spec.Goal:N0} VND: 70% for supplies, 20% for organisation and 10% for transport. This is a plan, not an actual expense record or receipt.\n\nExplore public or anonymous giving, history, Gmail sharing, volunteer registration and account questions. Pexels photos are illustrations and do not show this activity.",
                    Location = "Fictional location — no real event is scheduled", StartsAtUtc = now.AddDays(spec.StartDay), EndsAtUtc = now.AddDays(spec.EndDay),
                    Status = spec.Status, AcceptsDonations = accepts, TargetAmount = spec.Goal,
                    DonationOpensAtUtc = accepts ? now.AddDays(-1) : null, DonationClosesAtUtc = accepts ? now.AddDays(spec.EndDay + 7) : null }), default)).Id;
            }
            campaignIds.Add(id);
            foreach (var (photoId, order) in new[] { spec.Photo, catalogue.Photos.First(p => p.Id != spec.Photo).Id }.Select((x, i) => (x, i)))
            {
                var photo = catalogue.Photos.Single(x => x.Id == photoId);
                var caption = $"[Simulation] Illustrative photo; not a real campaign activity. {photo.Author} / Pexels #{photo.Id}.";
                if (!await db.GalleryImages.AnyAsync(x => x.ProgrammeId == id && x.Caption == caption))
                {
                    await using var stream = File.OpenRead(Path.Combine(root, "data", "showcase", photo.File));
                    var upload = new FormFile(stream, 0, stream.Length, "file", Path.GetFileName(photo.File)) { Headers = new HeaderDictionary(), ContentType = "image/jpeg" };
                    await gallery.Upload(Valid(new GalleryUploadRequest { ProgrammeId = id, File = upload, Caption = caption, DisplayOrder = order }), default);
                }
            }
            // Only append a missing cover on a newly created demo row, never edit an existing programme.
            if (existing is null)
            {
                var row = await db.Programmes.SingleAsync(x => x.Id == id);
                row.CoverImageUrl = await db.GalleryImages.Where(x => x.ProgrammeId == id).OrderBy(x => x.DisplayOrder).Select(x => x.ImageUrl).FirstAsync();
                await db.SaveChangesAsync();
            }
            foreach (var (title, body, type, published) in new[] {
                ("[Simulation] Plan and Resource Needs", "The illustrative plan is ready. Members can explore registration, read campaign information and contact the administrator. No real activity or delivery has taken place.", "Progress", true),
                ("[Simulation] " + (spec.Status == "Completed" ? "Workflow Review" : "Preparation Update"), "A fictional update for exploring the administration workflow. Registrations and simulated donations are stored through the existing features. No real funds, expenditure or supporting receipts have been verified.", spec.Status == "Completed" ? "Result" : "Progress", true),
                ("[Simulation] Unpublished Internal Draft", "Fictional content for checking draft access. This draft must not be visible publicly. Administrator action required: add a verified update before publication.", "Progress", false) })
                if (!await db.ProgrammeUpdates.AnyAsync(x => x.ProgrammeId == id && x.Title == title))
                    await programmes.SaveUpdate(id, null, Valid(new ProgrammeUpdateRequest { Title = title, Content = body, UpdateType = type, IsPublished = published }), admin, default);
        }
        Console.WriteLine("Campaigns, updates and galleries ready.");

        var partnerNames = new[] { ("an-nhien", "Nhà sách An Nhiên", "Books and learning materials"), ("nhiep-cau", "Nhịp Cầu Logistics", "Transport of supplies"),
            ("song-lanh", "Phòng khám Sống Lành", "Health guidance"), ("hat-mam", "Hạt Mầm Tech", "Digital support"), ("dong-hanh", "Cộng đồng Đồng Hành", "Volunteers"), ("mam-xanh", "Xưởng Mầm Xanh", "Reusable supplies") };
        foreach (var (p, index) in partnerNames.Select((x, i) => (x, i)))
        {
            var name = "[Simulation] " + p.Item2;
            if (!await db.Partners.AnyAsync(x => x.Name == name))
                await content.SavePartner(null, Valid(new PartnerRequest { Name = name, LogoUrl = site + "/images/demo/" + p.Item1 + ".svg",
                    Description = $"Fictional partner in the Give-AID learning environment. Illustrative role: {p.Item3}. This profile does not confirm real sponsorship, collaboration or contributions. Its logo was created for illustration.", DisplayOrder = index }), default);
        }
        foreach (var (name, role, index) in new[] { ("Minh Hằng", "Campaign Coordinator", 0), ("Quốc Bảo", "Supporter Support", 1), ("Ngọc Mai", "Volunteer Coordinator", 2), ("Anh Khoa", "Platform Operations", 3) })
            if (!await db.TeamMembers.AnyAsync(x => x.FullName == "[Simulation] " + name))
                await content.SaveMember(null, Valid(new TeamMemberRequest { FullName = "[Simulation] " + name, Position = role + " (fictional)", Bio = "Fictional profile for exploring the team directory and administration features. This person is not presented as an actual member of staff.", DisplayOrder = index }), default);

        // Donation/payment services validate target, identity, idempotency and server-confirmed Mock outcomes.
        async Task Donate(int donorIndex, int? campaignIndex, decimal amount, string suffix, bool anonymous = false, string outcome = "paid", bool guest = false)
        {
            var key = Prefix + "-" + suffix;
            var previous = await db.Donations.AsNoTracking().SingleOrDefaultAsync(x => x.IdempotencyKey == key);
            if (previous is not null) return; // Repeated imports never change user-edited or completed demo checkouts.
            var checkout = guests.IssueCheckout().CheckoutToken;
            if (guest) { state.GuestCheckouts[key] = checkout; await SaveState(); }
            var request = Valid(new CreateDonationRequest { ProgrammeId = campaignIndex is {} c ? campaignIds[c] : null,
                GeneralCauseId = campaignIndex is null ? await db.Causes.Where(x => x.Slug == "children").Select(x => (int?)x.Id).SingleAsync() : null,
                Amount = amount, IsAnonymous = anonymous, Message = "[Simulation] Đóng góp giả lập để trải nghiệm luồng chuẩn. Không chuyển tiền thật.", IdempotencyKey = key,
                DonorName = guest ? $"[Simulation] Khách đồng hành {donorIndex:00}" : null, DonorEmail = guest ? $"guest{donorIndex:00}@demo.example.invalid" : null });
            var created = guest ? await donors.CreateGuest(request, checkout, default) : await donors.Create(users[donorIndex], request, default);
            var id = created.Donation.Id;
            if (guest) await guests.RequireDonation(id, created.Donation.GuestAccessToken, default);
            if (outcome == "pending") return;
            if (outcome == "cancelled") { await donors.Cancel(id, users[donorIndex], default); return; }
            StartPaymentRequest Card(string number, string attempt) => Valid(new StartPaymentRequest { IdempotencyKey = key + "-" + attempt, Amount = amount,
                Holder = "GIVE AID DEMO", Number = number, Cvv = "123", ExpiryMonth = 12, ExpiryYear = DateTime.UtcNow.Year + 2 });
            var number = outcome is "failed" or "retry" ? "4000000000000002" : outcome == "processing" ? "4000000000009995" : "4242424242424242";
            var paid = await payments.Start(id, guest ? null : users[donorIndex], Card(number, "attempt1"), default);
            if (outcome == "retry") paid = await payments.Start(id, users[donorIndex], Card("4242424242424242", "attempt2"), default);
            if ((outcome is "paid" or "retry") && paid.Status != "Succeeded") throw new InvalidOperationException("Mock payment did not confirm success.");
        }
        for (var i = 1; i <= 12; i++)
        {
            await Donate(i, 0, 100000m + i * 25000m, $"supporter{i:00}-books", i % 4 == 0);
            await Donate(i, 1 + (i - 1) % 5, 200000m + i * 50000m, $"supporter{i:00}-second", i % 5 == 0);
        }
        for (var i = 1; i <= 6; i++) await Donate(i, 0, 150000m + i * 50000m, $"guest{i:00}-books", i % 2 == 0, guest: true);
        for (var i = 1; i <= 3; i++) await Donate(i, null, i * 100000m, $"general{i:00}");
        await Donate(1, 1, 175000m, "pending", outcome: "pending");
        await Donate(1, 2, 225000m, "failed", outcome: "failed");
        await Donate(1, 3, 275000m, "cancelled", outcome: "cancelled");
        await Donate(1, 0, 325000m, "retry", outcome: "retry");
        // Processing is intentionally unresolved; never counted as a successful donation.
        await Donate(2, 1, 375000m, "processing", outcome: "processing");
        Console.WriteLine("Mock donations ready.");

        var subjects = new[] { "Cách quyên góp không cần tài khoản?", "Vì sao giao dịch mẫu bị từ chối?", "Làm thế nào ẩn tên người ủng hộ?", "Xem lịch sử đóng góp ở đâu?",
            "Đăng ký hỗ trợ chuẩn bị sách", "Cách chia sẻ chiến dịch qua Gmail?", "Có thể thay đổi ca tình nguyện không?", "Khi nào chiến dịch mở nhận ủng hộ?",
            "Tìm bản cập nhật chương trình", "Tổng gây quỹ có tính giao dịch đang xử lý không?", "Tôi muốn hủy đăng ký tham gia", "Xem báo cáo công khai như thế nào?" };
        var answers = new[] { "Khách chọn chiến dịch đang mở, nhập tên/email rồi dùng thẻ mẫu được hướng dẫn. Không dùng thẻ thật.", "Thẻ mẫu đuôi 0002 mô phỏng từ chối; có thể thử lại bằng thẻ mẫu 4242 khi khoản đóng góp còn hạn.",
            "Chọn ẩn danh trước khi xác nhận. Danh sách công khai không hiển thị tên thật hoặc email của người ẩn danh.", "Đăng nhập và mở Quyên góp của tôi; tài khoản chỉ thấy giao dịch của chính mình.",
            "Chọn Register Your Interest ở chiến dịch đang nhận đăng ký, nhập lời nhắn rồi chờ quản trị duyệt.", "Chọn Chia sẻ → Mời qua Gmail. Chọn người nhận và bấm Gửi trong Gmail; website không báo đã gửi.",
            "Bạn có thể gửi yêu cầu tại đây; quản trị sẽ trao đổi trong hội thoại này trước khi bố trí ca mới.", "Xem thời gian nhận quyên góp tại chi tiết chiến dịch. Mọi thời gian trong bộ demo chỉ phục vụ trải nghiệm.",
            "Mở tab Updates ở chiến dịch; chỉ các bản cập nhật đã công bố mới xuất hiện.", "Không. Tổng chỉ tính giao dịch Paid đã được backend xác nhận, không tính Pending/Processing/Failed.",
            "Mở Đăng ký của tôi và chọn Hủy nếu trạng thái hiện tại cho phép.", "Mở tab Donations, lọc dữ liệu rồi xuất báo cáo CSV. Email và dữ liệu riêng tư không được đưa vào báo cáo công khai." };
        for (var i = 0; i < subjects.Length; i++)
        {
            var subject = "[Simulation] " + subjects[i];
            var owner = users[1 + i % 3];
            if (await db.SupportQueries.AnyAsync(x => x.UserId == owner && x.Subject == subject)) continue;
            var row = await queries.Create(owner, Valid(new QueryCreateRequest { Subject = subject,
                Content = $"Câu hỏi mô phỏng của thành viên demo: {subjects[i]} Tôi đang thử chiến dịch {specs[i % 6].Title} và muốn được hướng dẫn thao tác. Không chứa thông tin cá nhân thật." }), default);
            if (i % 4 == 0) continue; // Open, awaiting first reply.
            row = await queries.Reply(row.Id, admin, true, Valid(new QueryReplyRequest { Content = "[Simulation] " + answers[i], RowVersion = row.RowVersion }), default);
            if (i % 4 >= 2)
            {
                row = await queries.Reply(row.Id, owner, false, Valid(new QueryReplyRequest { Content = "[Simulation] Cảm ơn, tôi đã hiểu hướng dẫn và sẽ thực hiện trên môi trường demo.", RowVersion = row.RowVersion }), default);
                row = await queries.Reply(row.Id, admin, true, Valid(new QueryReplyRequest { Content = "[Simulation] Đã ghi nhận. Bạn có thể xem lại hội thoại trong tài khoản.", RowVersion = row.RowVersion }), default);
                await queries.SetStatus(row.Id, Valid(new QueryStatusRequest { Status = i % 4 == 2 ? "Resolved" : "Closed", RowVersion = row.RowVersion }), default);
            }
        }
        for (var i = 1; i <= 12; i++)
        {
            var owner = users[i]; var programmeId = campaignIds[(i - 1) % 6];
            if (await db.ProgrammeRegistrations.AnyAsync(x => x.UserId == owner && x.ProgrammeId == programmeId)) continue;
            var result = await registrations.Register(owner, Valid(new RegistrationRequest { ProgrammeId = programmeId, Message = "[Simulation] Tôi muốn hỗ trợ chuẩn bị và điều phối. Đây là đăng ký thử, không tham gia sự kiện thật." }), default);
            if (i % 4 == 1) await registrations.Review(result.Row.Id, admin, Valid(new RegistrationReviewRequest { Status = "Approved", RowVersion = result.Row.RowVersion }), default);
            else if (i % 4 == 2) await registrations.Review(result.Row.Id, admin, Valid(new RegistrationReviewRequest { Status = "Rejected", RowVersion = result.Row.RowVersion }), default);
            else if (i % 4 == 3) await registrations.Cancel(result.Row.Id, owner, Valid(new CommunityVersionRequest { RowVersion = result.Row.RowVersion }), default);
        }
        if (!await db.ContentPages.AnyAsync(x => x.Slug == "demo-workflow"))
            await content.SavePage(null, Valid(new ContentPageRequest { Slug = "demo-workflow", Title = "Give-AID Simulation Guide", IsPublished = true,
                Body = "This local learning environment contains fictional simulation records.\n\n1. Open Campaigns and choose an upcoming or ongoing activity marked [Simulation].\n2. Read Story, Updates and Donations. Fund Utilization shows only available published information; this environment does not invent expenses or receipts.\n3. Select Donate Now and use the listed test card beginning with 4242 to explore server-confirmed simulated payment. No real money is charged.\n4. Sign in with a learning account to view your history, register your interest, ask questions or share a campaign through Gmail.\n5. An administrator can review questions, registrations, campaigns and partner profiles.\n\nPeople, organisations, partners and outcomes in simulation records are fictional. Sourced reference activities remain separate. Opening a Gmail draft does not send an email." }), admin, default);

        db.ChangeTracker.Clear();
        foreach (var (table, fingerprint) in counts)
            if ((await Fingerprint(db, table, fingerprint.MaxId)).Sha256 != fingerprint.Sha256)
                throw new InvalidOperationException($"Existing {table} rows changed; inspect the preserved before fingerprints.");
        var after = await Fingerprints(db);
        var report = new { Database = "GiveAidDB_Development", Added = after.ToDictionary(x => x.Key, x => x.Value.Count - counts[x.Key].Count),
            ExistingRowsUnchanged = true, PublicDemoSlugs = specs.Where(x => x.Status is not ("Draft" or "Cancelled")).Select(x => x.Slug),
            Guide = site + "/pages/demo-workflow", CredentialsFile = "artifacts/workflow-demo/credentials.local.json",
            Note = "All synthetic; server-confirmed Mock payments only. No migrations, existing-row edits, SMTP or real partnerships." };
        await File.WriteAllTextAsync(Path.Combine(artifact, $"result-{stamp}.json"), JsonSerializer.Serialize(report, Json));
        Console.WriteLine(JsonSerializer.Serialize(report, Json));
    }

    private static T Valid<T>(T value) where T : notnull { Validator.ValidateObject(value, new ValidationContext(value), true); return value; }
    private static async Task<Dictionary<string, RowFingerprint>> Fingerprints(GiveAidDbContext db)
    {
        var result = new Dictionary<string, RowFingerprint>();
        foreach (var table in Tables) result[table] = await Fingerprint(db, table, null);
        return result;
    }
    private static async Task<RowFingerprint> Fingerprint(GiveAidDbContext db, string table, long? maximum)
    {
        if (!Tables.Contains(table)) throw new InvalidOperationException("Unknown table.");
        await using var connection = new SqlConnection(db.Database.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(MAX(CONVERT(bigint,Id)),0), COUNT_BIG(*) FROM dbo.[{table}] WHERE @max IS NULL OR Id<=@max";
        command.Parameters.Add(new SqlParameter("@max", System.Data.SqlDbType.BigInt) { Value = (object?)maximum ?? DBNull.Value });
        long max; long count;
        await using (var reader = await command.ExecuteReaderAsync()) { await reader.ReadAsync(); max = reader.GetInt64(0); count = reader.GetInt64(1); }
        command.CommandText = $"SELECT * FROM dbo.[{table}] WHERE Id<=@max ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES";
        command.Parameters[0].Value = maximum ?? max;
        var serialized = new StringBuilder();
        await using (var reader = await command.ExecuteReaderAsync()) { while (await reader.ReadAsync()) serialized.Append(reader.GetString(0)); }
        return new(max, count, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(serialized.ToString()))));
    }

    private sealed record Campaign(string Slug, string Title, string Cause, string Status, decimal Goal, int StartDay, int EndDay, int Photo);
    private sealed record RowFingerprint(long MaxId, long Count, string Sha256);
    private sealed class LocalState
    {
        public string Version { get; set; } = Prefix;
        public DateTime AnchorUtc { get; set; }
        public List<DemoCredential> Accounts { get; set; } = [];
        public Dictionary<string, string> GuestCheckouts { get; set; } = [];
    }
    private sealed class DemoCredential
    {
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public string Password { get; set; } = "";
    }
}
