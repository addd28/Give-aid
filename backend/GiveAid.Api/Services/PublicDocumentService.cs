using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using GiveAid.Api.Infrastructure;

namespace GiveAid.Api.Services;

public sealed record PublicDocument(int StatusCode, string Title, string Description, string CanonicalUrl,
    string? ImageUrl, bool Indexable, bool AllowIndexing, string Html);

// Read-only HTML for ordinary visitors and crawlers alike. Publication rules come
// from the same services as the React API; nothing is pre-generated or cached stale.
public sealed class PublicDocumentService(ProgrammeService programmes, WebsiteContentService content,
    DirectoryService directory, GiveAidDbContext db, IConfiguration configuration, TimeProvider clock, VolunteerService volunteers,
    RecipientService recipients, CampaignAccountabilityService accountability, EditorialService editorial)
{
    public string Origin
    {
        get
        {
            var value = configuration["Website:PublicBaseUrl"] ?? "http://localhost:5173";
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
                uri.UserInfo.Length > 0 || uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0 ||
                uri.Scheme == "http" && !uri.IsLoopback)
                throw new InvalidOperationException("Website:PublicBaseUrl must be an HTTPS origin (HTTP is permitted only on loopback).");
            return uri.GetLeftPart(UriPartial.Authority);
        }
    }
    public bool AllowIndexing => configuration.GetValue<bool>("Website:AllowIndexing");
    public static string Encode(string? text) => WebUtility.HtmlEncode(text ?? "");
    private static string Paragraphs(string text) => string.Join("", Regex.Split(text, @"\r?\n\s*\r?\n")
        .Select(block => $"<p style=\"white-space:pre-line\">{Encode(block)}</p>"));
    private static bool Simulation(string title) => title.Contains("[Simulation]", StringComparison.OrdinalIgnoreCase) ||
        title.Contains("[DEMO]", StringComparison.OrdinalIgnoreCase) || title.Contains("mẫu", StringComparison.OrdinalIgnoreCase);
    private static string CampaignFunding(ProgrammeResponse row)
    {
        string Money(decimal value) => Encode(MoneyDisplay.Format(value, row.Currency));
        return $"<p>Amount Raised: {Money(row.RaisedAmount)}" +
            (row.TargetAmount is {} amount ? $" · Fundraising Goal: {Money(amount)}" : "") + "</p>";
    }
    private static string FundTimeline(FundReport report)
    {
        string Money(decimal amount) => Encode(MoneyDisplay.Format(amount, report.Currency));
        string Figure(string label, string? amount) => $"<dt>{label}</dt><dd>{(decimal.TryParse(amount, CultureInfo.InvariantCulture, out var value) ? Money(value) : "Pending confirmation")}</dd>";
        var html = new StringBuilder("<section id=\"campaign-transparency\" aria-label=\"Use of funds\">");
        if (report.ContainsSandboxPayments) html.Append("<p>This report includes PayPal Sandbox test payments.</p>");
        html.Append("<dl>").Append(Figure("Amount Raised", report.Received)).Append(Figure("Published Expenses", report.Spent))
            .Append(Figure("Reported Balance", report.Remaining)).Append("</dl>");
        if (report.UpdatedAtUtc is {} updated) html.Append($"<p>Last updated {updated.AddHours(7).ToString("MMM d, yyyy 'at' h:mm tt", CultureInfo.InvariantCulture)} (Vietnam time)</p>");
        if (report.FeesIncomplete) html.Append("<p>Some payment fees are pending confirmation.</p>");
        html.Append("<details><summary>Financial details</summary><dl>").Append(Figure("Refunds", report.Refunds))
            .Append(Figure("Recorded Fees", report.Fees)).Append(Figure("Transfers to Organizations", report.Transfers))
            .Append("</dl>").Append(Paragraphs(report.Source)).Append("</details><h2>Expenses &amp; outcomes</h2><p>Newest first</p>");
        if (report.Timeline.Count == 0) return html.Append("<p>No published activity yet</p></section>").ToString();
        html.Append("<ol>");
        foreach (var entry in report.Timeline)
        {
            var label = entry.Kind == "CampaignUpdate" ? "Outcome" : entry.Kind;
            var date = entry.OccurredAtUtc.AddHours(7).ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            html.Append($"<li><article><p>{date} · {Encode(label)}</p><h3>{Encode(entry.Title)}</h3>");
            if (entry.Kind is "Expense" or "Transfer") html.Append($"<p>{Money(entry.Amount)}</p>");
            if (!string.IsNullOrWhiteSpace(entry.Outcome)) html.Append(Paragraphs(entry.Outcome));
            html.Append(Paragraphs(entry.Description)).Append($"<p>Reported by {Encode(entry.ReportedBy)}</p>");
            if (entry.Kind == "Expense" && entry.HasDocument && entry.Id > 0) html.Append($"<p><a href=\"/api/accountability/documents/{entry.Id}\" target=\"_blank\" rel=\"noopener noreferrer\">View receipt</a></p>");
            if (entry.Kind == "CampaignUpdate")
            {
                foreach (var photo in entry.Photos ?? [])
                    html.Append($"<figure><img src=\"{Encode(photo.ImageUrl)}\" alt=\"{Encode(photo.Caption ?? entry.Title)}\" loading=\"lazy\">" +
                        (string.IsNullOrWhiteSpace(photo.Caption) ? "" : $"<figcaption>{Encode(photo.Caption)}</figcaption>") + "</figure>");
                if (entry.DetailsUrl != null) html.Append($"<p><a href=\"{Encode(entry.DetailsUrl)}\">Read details</a></p>");
            }
            html.Append("</article></li>");
        }
        return html.Append("</ol></section>").ToString();
    }
    private PublicDocument Document(string path, string title, string body, string description, int status = 200,
        bool indexable = true, string? image = null) => new(status, title + " | Give-AID", description,
        Origin + path, image is null ? null : new Uri(new Uri(Origin), image).AbsoluteUri,
        AllowIndexing && indexable && status == 200, AllowIndexing,
        "<header class=\"page-width\"><nav aria-label=\"Main Navigation\"><a href=\"/\">Home</a> · <a href=\"/support-giveaid\">Donate</a> · <a href=\"/posts\">Posts</a> · <a href=\"/volunteers\">Volunteer Opportunities</a> · <a href=\"/donate\">Campaigns</a> · <a href=\"/help\">Help Center</a> · <a href=\"/about\">About Us</a> · <a href=\"/partners\">Our Partners</a> · <a href=\"/register\">Register</a></nav></header>" +
        $"<main id=\"main-content\" class=\"page-width content-page\"><h1>{Encode(title)}</h1>{body}</main>");
    public async Task<PublicDocument> Build(string input, CancellationToken ct)
    {
        if (input.Length > 2000 || !input.StartsWith('/') || input.StartsWith("//") || input.Contains('\\') || input.Contains('#'))
            return Document("/", "Invalid page address", "<p>Please check the page address.</p>", "Invalid page address.", 400, false);
        var split = input.Split('?', 2);
        var path = split[0].TrimEnd('/'); if (path.Length == 0) path = "/";
        var query = QueryHelpers.ParseQuery(split.Length > 1 ? split[1] : "");
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.FirstOrDefault() is "admin" or "user" or "donations" || path is "/login" or "/register" or "/donate/new")
            return Document(path, path == "/register" ? "Register" : path == "/login" ? "Sign In" : "Your Give-AID Account",
                "<p>Use the secure application to manage your account or donation.</p>", "Your private Give-AID account and donation tools.", indexable: false);
        try
        {
            if (path == "/support-giveaid")
            {
                var info = await recipients.Info(null, ct);
                return Document(path, "Donate to Give-AID", "<p>Payment Recipient: " + Encode(info.RecipientName) + "</p>" + Paragraphs(info.Purpose ?? "Support purpose awaiting administrator confirmation.") + "<p>PayPal Sandbox · Test payments only · USD</p>", "Donate to Give-AID directly.", indexable: false);
            }
            if (path == "/posts")
            {
                var rows = await editorial.List(false, null, null, null, new PageQuery { PageSize = 12 }, null, ct);
                var content = string.Join("", rows.Items.Select(post => $"<article><h2><a href=\"{Encode(post.PublicPath)}\">{Encode(post.Content.Title)}</a></h2>{Paragraphs(post.Content.Summary)}</article>"));
                return Document(path, "Posts", content.Length > 0 ? content : "<p>No posts have been published yet.</p>", "Read project updates and volunteer openings from Give-AID.");
            }
            if (parts.Length == 2 && parts[0] == "posts" && int.TryParse(parts[1], out var postId))
            {
                var post = await editorial.Get(postId, false, ct);
                var donate = post.Kind == "CampaignUpdate" && post.ProgrammeId is {} projectId && (await recipients.Info(projectId, ct)).CanPay
                    ? $"<p><a href=\"/donate/new?programme={Encode(post.ProgrammeSlug)}\">Donate to This Campaign</a></p>" : "";
                return Document(post.PublicPath, post.Content.Title, Paragraphs(post.Content.Summary) + ArticleContent.Sanitize(post.Content.BodyHtml) + donate,
                    Excerpt(post.Content.Summary), image: post.Content.CoverImageUrl);
            }
            if (path == "/giveaid/use-of-funds") return Document(path, "Give-AID Use of Funds", FundTimeline(await accountability.Report(null, ct)),
                "Published Give-AID fund reports.", indexable: false);
            if (path == "/volunteers")
            {
                var rows = await volunteers.Opportunities(new PageQuery(), false, null, null, ct);
                return Document(path, "Volunteer Opportunities", rows.Items.Count == 0 ? "<p>No volunteer opportunities have been published yet.</p>" : string.Join("",rows.Items.Select(x => $"<article><h2><a href=\"/volunteers/{x.Id}\">{Encode(x.Title)}</a></h2>{Paragraphs(x.Description)}</article>")), "Find volunteer positions at Give-AID.");
            }
            if (parts.Length == 2 && parts[0] == "volunteers" && int.TryParse(parts[1],out var opportunityId))
            {
                var row = await volunteers.Opportunity(opportunityId,false,ct);
                var post = await editorial.Opening(opportunityId, ct);
                return Document(path, row.Title, Paragraphs(row.Description) + (post is null ? "" : ArticleContent.Sanitize(post.Content.BodyHtml)) +
                    "<h2>Requirements</h2>" + Paragraphs(row.Requirements) + (row.CanApply ? "" : "<p>Applications Closed</p>"),
                    Excerpt(row.Description), image: post?.Content.CoverImageUrl);
            }
            if (path is "/" or "/programmes" or "/donate" or "/events")
            {
                var page = query.TryGetValue("page", out var number) ? int.TryParse(number, out var value) && value is >= 1 and <= 1000000 ? value : 0 : 1;
                if (page == 0) throw new ApiProblemException(400, "Invalid page number.");
                var search = query.GetValueOrDefault("search").ToString();
                var status = query.GetValueOrDefault("status").ToString();
                var sort = query.GetValueOrDefault("sort").ToString();
                if (search.Length > 100 || status.Length > 0 && status is not ("Upcoming" or "Ongoing" or "Completed") ||
                    sort.Length > 0 && sort is not ("soonest" or "newest" or "ending-soon" or "most-funded"))
                    throw new ApiProblemException(400, "Invalid campaign filters.");
                int? Id(string key) => !query.TryGetValue(key, out var id) || id.ToString().Length == 0 ? null :
                    int.TryParse(id, out var result) && result > 0 ? result : throw new ApiProblemException(400, "Invalid campaign filters.");
                var rows = await programmes.List(new ProgrammeQuery { Page = page, PageSize = path == "/" ? 3 : 12,
                    Search = search, Status = status.Length > 0 ? status : path == "/events" ? "Upcoming" : null,
                    AcceptsDonations = path is "/" or "/donate" ? true : null, NgoId = Id("ngoId"), CauseId = Id("causeId"),
                    Sort = path == "/" ? "most-funded" : sort.Length > 0 ? sort : "soonest" }, false, ct,
                    sandboxTestingAvailable: path == "/donate" && await recipients.CampaignSandboxTestRecipient(ct) is not null);
                var title = path == "/" ? "Make a difference with every donation." : path == "/donate" ? "Make a difference today" : path == "/events" ? "Be part of the next activity" : "Find a campaign to support";
                var body = path == "/" ? "<p>Connect with NGOs, support the causes you care about, and follow each campaign's journey.</p><h2>Featured Campaigns</h2>" : "";
                body += rows.Items.Count == 0 ? "<p>No active campaigns yet.</p>" : string.Join("", rows.Items.Select(row =>
                    $"<article><h2><a href=\"/programmes/{Encode(row.Slug)}\">{Encode(row.Title)}</a></h2><p>{Encode(row.NgoName)} · {Encode(row.CauseName)}</p>{Paragraphs(row.Description)}{CampaignFunding(row)}</article>"));
                if (page > 1) body += $"<a href=\"{Encode(path)}?page={page - 1}\">Previous</a> ";
                if (page * rows.PageSize < rows.TotalCount) body += $"<a href=\"{Encode(path)}?page={page + 1}\">Next</a>";
                var filtered = new[] { "search", "status", "sort", "ngoId", "causeId" }.Any(key => query.ContainsKey(key));
                return Document(path + (page > 1 ? $"?page={page}" : ""), title, body,
                    "Explore Give-AID charity campaigns, their organizing NGOs, goals and published progress.",
                    rows.Items.Count == 0 && page > 1 ? 404 : 200, !filtered);
            }
            if (parts.Length >= 2 && parts[0] == "programmes")
            {
                var row = await programmes.Detail(parts[1], ct);
                if (parts.Length == 4 && parts[2] == "updates" && int.TryParse(parts[3], out var id))
                {
                    var update = await programmes.PublicUpdateDetail(row.Slug, id, ct);
                    return Document(path, update.Title, $"<p><a href=\"/programmes/{Encode(row.Slug)}\">{Encode(row.Title)}</a></p>" + Paragraphs(update.Content),
                        Excerpt(update.Content), indexable: !Simulation(row.Title), image: row.CoverImageUrl);
                }
                if (parts.Length != 2) throw new ApiProblemException(404, "Campaign page not found.");
                if (query.GetValueOrDefault("tab").ToString() == "funds")
                    return Document(path, row.Title, FundTimeline(await accountability.Report(row.Id, ct)),
                        "Published spending and progress for " + row.Title, indexable: false, image: row.CoverImageUrl);
                var updates = await programmes.Updates(row.Id, new PageQuery { PageSize = 12 }, false, ct);
                var checkout = await recipients.Info(row.Id, ct);
                return Document(path, row.Title, $"<p>A campaign by {Encode(row.NgoName)}</p>" + CampaignFunding(row) + (row.BodyHtml == null ? Paragraphs(row.Description) : ArticleContent.Sanitize(row.BodyHtml)) +
                    "<h2>Published Updates</h2>" + string.Join("", updates.Items.Select(u =>
                        $"<article><h3><a href=\"/programmes/{Encode(row.Slug)}/updates/{u.Id}\">{Encode(u.Title)}</a></h3>{Paragraphs(u.Content)}</article>")) +
                    (checkout.CanPay
                        ? $"<p><a href=\"/donate/new?programme={Encode(row.Slug)}\">Donate to This Campaign</a></p>" : "") +
                    (checkout.IsCampaignSandboxTest ? "<p>PayPal Sandbox test · USD test funds</p>" : "") +
                    $"<p><a href=\"/programmes/{Encode(row.Slug)}?tab=funds#campaign-transparency\">See how funds are used</a></p>",
                    Excerpt(row.Summary ?? row.Description),
                    indexable: !Simulation(row.Title) && !checkout.IsCampaignSandboxTest, image: row.CoverImageUrl);
            }
            var pageSlug = path switch { "/about" => "about-us", "/help" => "help-centre", "/contact" => "contact-us", "/privacy" => "privacy-policy", "/terms" => "terms-and-conditions", _ => null };
            if (parts.Length == 2 && parts[0] is "about" or "pages") pageSlug = parts[1];
            if (pageSlug is not null)
            {
                var page = await content.PublicPage(pageSlug, ct);
                return Document(path, page.Title, Paragraphs(page.Body), Excerpt(page.Body), indexable: !pageSlug.StartsWith("demo-"));
            }
            if (parts.Length == 2 && parts[0] == "ngos")
            {
                var ngo = await directory.NgoBySlug(parts[1], ct);
                return Document(path, ngo.Name, Paragraphs(ngo.Description ?? "A description has not been published yet."), Excerpt(ngo.Description ?? ngo.Name), indexable: !Simulation(ngo.Name), image: ngo.LogoUrl);
            }
            if (parts.Length == 2 && parts[0] == "causes")
            {
                var cause = await directory.CauseBySlug(parts[1], ct);
                return Document(path, cause.Name, Paragraphs(cause.Description ?? "Explore campaigns supporting this cause."), Excerpt(cause.Description ?? cause.Name), image: cause.ImageUrl);
            }
            if (path is "/ngos" or "/causes")
            {
                var rows = path == "/ngos" ? (await directory.Ngos(new PageQuery { PageSize = 50 }, false, ct)).Items.Select(n => (n.Name, n.Slug, n.Description)) :
                    (await directory.Causes(new PageQuery { PageSize = 50 }, false, ct)).Items.Select(n => (n.Name, n.Slug, n.Description));
                return Document(path, path == "/ngos" ? "NGO Directory" : "Explore Causes", string.Join("", rows.Select(r =>
                    $"<article><h2><a href=\"{path}/{Encode(r.Slug)}\">{Encode(r.Name)}</a></h2>{Paragraphs(r.Description ?? "")}</article>")), "Explore charitable organizations and community causes on Give-AID.");
            }
            if (path == "/partners")
            {
                var rows = await content.Partners(new PageQuery { PageSize = 50 }, false, ct);
                return Document(path, "Together with Give-AID", string.Join("", rows.Items.Select(r => $"<article><h2>{Encode(r.Name)}</h2>{Paragraphs(r.Description ?? "")}</article>")), "Published partner profiles on Give-AID.");
            }
            if (path == "/gallery") return Document(path, "Every photo tells a story.", "<p>Explore published campaign photos and the stories behind them.</p><a href=\"/programmes\">Explore Campaigns</a>", "Published photos and stories from Give-AID campaigns.");
            return Document(path, "Page not found", "<p>The page you are looking for is not here.</p><a href=\"/\">Back to Home</a>", "Page not found.", 404, false);
        }
        catch (ApiProblemException error)
        {
            return Document(path, error.Status == 404 ? "Page not found" : "Check the page address", "<p>This page is unavailable.</p><a href=\"/programmes\">Explore Campaigns</a>", "This page is unavailable.", error.Status, false);
        }
    }
    public static string Excerpt(string value) { var text = Regex.Replace(value, @"\s+", " ").Trim(); return text.Length <= 160 ? text : text[..157].TrimEnd() + "…"; }
    public async Task<string> Sitemap(CancellationToken ct)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        if (AllowIndexing)
        {
            paths.UnionWith(["/", "/programmes", "/donate", "/events", "/ngos", "/causes", "/partners", "/gallery"]);
            var now = clock.GetUtcNow().UtcDateTime;
            var programmes = await ProgrammeService.Visible(db.Programmes.AsNoTracking()).Select(p => new { p.Id, p.Slug, p.Title }).ToListAsync(ct);
            foreach (var row in programmes.Where(p => !Simulation(p.Title))) paths.Add("/programmes/" + row.Slug);
            var ids = programmes.Where(p => !Simulation(p.Title)).Select(p => p.Id).ToArray();
            foreach (var row in await db.ProgrammeUpdates.AsNoTracking().Where(u => ids.Contains(u.ProgrammeId) && u.IsPublished && u.PublishedAtUtc != null && u.PublishedAtUtc <= now)
                .Select(u => new { u.Id, Slug = u.Programme.Slug }).ToListAsync(ct)) paths.Add($"/programmes/{row.Slug}/updates/{row.Id}");
            foreach (var row in await db.Ngos.AsNoTracking().Where(n => n.IsActive).Select(n => new { n.Name, n.Slug }).ToListAsync(ct)) if (!Simulation(row.Name)) paths.Add("/ngos/" + row.Slug);
            foreach (var slug in await db.Causes.AsNoTracking().Where(c => c.IsActive).Select(c => c.Slug).ToListAsync(ct)) paths.Add("/causes/" + slug);
            foreach (var slug in await db.ContentPages.AsNoTracking().Where(p => p.IsPublished && p.PublishedAtUtc != null && p.PublishedAtUtc <= now).Select(p => p.Slug).ToListAsync(ct))
                if (!slug.StartsWith("demo-")) paths.Add(slug switch { "about-us" => "/about", "help-centre" => "/help", "contact-us" => "/contact", "privacy-policy" => "/privacy", "terms-and-conditions" => "/terms", _ => "/about/" + slug });
        }
        if (paths.Count > 50000) throw new InvalidOperationException("A sitemap index is required for more than 50,000 URLs.");
        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">" +
            string.Join("", paths.Order(StringComparer.Ordinal).Select(p => $"<url><loc>{Encode(Origin + p)}</loc></url>")) + "</urlset>";
    }
    public static string Inject(string template, PublicDocument doc)
    {
        template = Regex.Replace(template, @"<title>.*?</title>|<meta\s+[^>]*(?:name=[""'](?:description|robots|giveaid-indexing)[""']|property=[""']og:[^""']+[""'])[^>]*>|<link\s+[^>]*rel=[""']canonical[""'][^>]*>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        var head = $"<title>{Encode(doc.Title)}</title><meta name=\"description\" content=\"{Encode(doc.Description)}\"><meta name=\"robots\" content=\"{(doc.Indexable ? "index,follow" : "noindex,follow")}\"><meta name=\"giveaid-indexing\" content=\"{(doc.AllowIndexing ? "allowed" : "denied")}\"><link rel=\"canonical\" href=\"{Encode(doc.CanonicalUrl)}\"><meta property=\"og:title\" content=\"{Encode(doc.Title)}\"><meta property=\"og:description\" content=\"{Encode(doc.Description)}\"><meta property=\"og:type\" content=\"website\"><meta property=\"og:url\" content=\"{Encode(doc.CanonicalUrl)}\">";
        if (doc.ImageUrl is not null) head += $"<meta property=\"og:image\" content=\"{Encode(doc.ImageUrl)}\">";
        return template.Replace("</head>", head + "</head>", StringComparison.OrdinalIgnoreCase).Replace("<div id=\"root\"></div>", "<div id=\"root\">" + doc.Html + "</div>", StringComparison.Ordinal);
    }
}
