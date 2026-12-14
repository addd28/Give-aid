using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class ArticleEditorTests
{
    private static CancellationToken Ct=>TestContext.Current.CancellationToken;
    [Fact]
    public void SanitizerKeepsSemanticsAndDropsExecutableMarkupAndDecoration()
    {
        var result=ArticleContent.Sanitize("<h2 style='color:red' onclick='alert(1)'>Heading</h2><h3>Details</h3><p><b>Bold</b> <i>Italic</i><a href='javascript:alert(1)'>Unsafe</a><a href='https://example.invalid/path'>Safe</a></p><ul><li>One</li></ul><blockquote>Quote</blockquote><script>steal()</script><svg onload='bad()'>bad</svg><iframe src='https://example.invalid'></iframe>");
        Assert.Contains("<h2>Heading</h2>",result);Assert.Contains("<strong>Bold</strong>",result);Assert.Contains("<em>Italic</em>",result);Assert.Contains("<ul><li>One</li></ul>",result);
        Assert.Contains("rel=\"noopener noreferrer\"",result);Assert.DoesNotContain("javascript:",result);Assert.DoesNotContain("onclick",result);Assert.DoesNotContain("style=",result);Assert.DoesNotContain("steal",result);Assert.DoesNotContain("<svg",result);Assert.DoesNotContain("iframe",result);
        Assert.Equal(result,ArticleContent.Sanitize(result));
    }
    [Theory]
    [InlineData("data:image/png;base64,AAAA")][InlineData("javascript:alert(1)")][InlineData("https://example.invalid/a.png")][InlineData("/api/applications/1/cv")][InlineData("/api/media/../../../private/cv.pdf")]
    public void SanitizerRejectsImagesOutsideManagedPublicImageStorage(string src)=>Assert.Throws<GiveAid.Api.Services.ApiProblemException>(()=>ArticleContent.Sanitize($"<p>Text</p><img src=\"{src}\">"));

    [SqlServerFact]
    public async Task DraftWithCoverAndInlineFigure_ReloadsPrivatelyThenPublishesSummaryAndArticle()
    {
        await using var s=await ArticleScenario.Open();using var admin=s.Inner.Client(s.Admin);using var visitor=s.Inner.Factory.CreateClient();
        var row=(await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{s.Inner.ProgrammeId}",Ct))!;
        var image=await s.Upload(admin);var html=$"<h2>Our objective</h2><p>Safe <strong>drinking water</strong>.</p><h3>Delivery plan</h3><ul><li>Prepare supplies</li><li>Deliver supplies</li></ul><figure><img src=\"{image}\" alt=\"Volunteers prepare supplies\"><figcaption>Supplies prepared for delivery.</figcaption></figure><p>Follow our updates.</p>";
        using var form=s.Form(s.Input(row,"Draft",html),true);
        var response=await admin.PutAsync($"/api/admin/programmes/{row.Id}/with-cover",form,Ct);response.EnsureSuccessStatusCode();var draft=(await response.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!;
        Assert.Equal("A distinct card summary.",draft.Summary);Assert.Contains("<figcaption>Supplies prepared for delivery.</figcaption>",draft.BodyHtml);
        Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync($"/api/programmes/{row.Slug}",Ct)).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync(image,Ct)).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync(draft.CoverImageUrl,Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync(image,Ct)).StatusCode);
        var reloaded=(await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{row.Id}",Ct))!;Assert.Equal(draft.BodyHtml,reloaded.BodyHtml);Assert.Equal(draft.Summary,reloaded.Summary);
        (await admin.PutAsJsonAsync($"/api/admin/programmes/{row.Id}",s.Input(reloaded,"Ongoing",reloaded.BodyHtml),Ct)).EnsureSuccessStatusCode();
        var published=(await visitor.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{row.Slug}",Ct))!;Assert.Equal(reloaded.BodyHtml,published.BodyHtml);
        Assert.Equal(Phase06CommunityTests.Png,await visitor.GetByteArrayAsync(image,Ct));Assert.Equal(HttpStatusCode.OK,(await visitor.GetAsync(published.CoverImageUrl,Ct)).StatusCode);
        var list=(await visitor.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>($"/api/programmes?search={Uri.EscapeDataString(row.Title)}",Ct))!;var card=list.Items.Single(x=>x.Id==row.Id);Assert.Equal(published.Summary,card.Description);Assert.Null(card.BodyHtml);
        var document=(await visitor.GetFromJsonAsync<GiveAid.Api.Services.PublicDocument>($"/api/site-document?path=%2Fprogrammes%2F{row.Slug}",Ct))!;Assert.Contains("<h2>Our objective</h2>",document.Html);Assert.Contains("<figcaption>",document.Html);
        // Removing a figure revokes its public image access, while the admin retains its bytes.
        (await admin.PutAsJsonAsync($"/api/admin/programmes/{row.Id}",s.Input(published,"Ongoing","<p>Updated story without the image.</p>"),Ct)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync(image,Ct)).StatusCode);
    }
    [SqlServerFact]
    public async Task UploadOwnershipValidationAndStaleSaveCannotReplaceAnExistingArticle()
    {
        await using var s=await ArticleScenario.Open();using var admin=s.Inner.Client(s.Admin);using var another=s.Inner.Client(await s.Inner.Admin());using var visitor=s.Inner.Factory.CreateClient();using var user=s.Inner.Client(await s.Inner.Register());
        foreach(var client in new[]{visitor,user}){using var denied=s.UploadForm();Assert.Equal(client==visitor?HttpStatusCode.Unauthorized:HttpStatusCode.Forbidden,(await client.PostAsync("/api/admin/article-images",denied,Ct)).StatusCode);}
        using(var invalid=s.UploadForm([1,2,3]))Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsync("/api/admin/article-images",invalid,Ct)).StatusCode);
        var image=await s.Upload(admin);var row=(await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{s.Inner.ProgrammeId}",Ct))!;
        Assert.Equal(HttpStatusCode.BadRequest,(await another.PutAsJsonAsync($"/api/admin/programmes/{row.Id}",s.Input(row,"Draft",$"<p>Attempt</p><figure><img src=\"{image}\" alt=\"Owned by another admin\"></figure>"),Ct)).StatusCode);
        (await admin.PutAsJsonAsync($"/api/admin/programmes/{row.Id}",s.Input(row,"Draft","<h2>Saved version</h2><p>Keep this article.</p>"),Ct)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/admin/programmes/{row.Id}",s.Input(row,"Ongoing","<p>Stale overwrite</p>"),Ct)).StatusCode);
        var current=(await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{row.Id}",Ct))!;Assert.Contains("Saved version",current.BodyHtml);Assert.Equal("Draft",current.Status);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync($"/api/admin/programmes/{row.Id}",s.Input(current,"Draft","<p>Unknown file</p><img src=\"/api/media/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.png\">"),Ct)).StatusCode);
    }
    [SqlServerFact]
    public async Task LegacyPlainTextRemainsUntouchedUntilAnExplicitRichEdit()
    {
        await using var s=await ArticleScenario.Open();using var admin=s.Inner.Client(s.Admin);
        var old=(await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{s.Inner.ProgrammeId}",Ct))!;Assert.Null(old.BodyHtml);
        (await admin.PutAsJsonAsync($"/api/admin/programmes/{old.Id}",s.Input(old,"Draft",null),Ct)).EnsureSuccessStatusCode();
        var current=(await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{old.Id}",Ct))!;Assert.Equal(old.Description,current.Description);Assert.Null(current.BodyHtml);
    }
}
internal sealed class ArticleScenario:IAsyncDisposable
{
    public CommunityScenario Inner {get;private set;}=null!;public AuthResponse Admin {get;private set;}=null!;private readonly List<string> images=[];
    public static async Task<ArticleScenario> Open(){var s=new ArticleScenario{Inner=await CommunityScenario.Open()};s.Admin=await s.Inner.Admin();return s;}
    public ProgrammeRequest Input(ProgrammeResponse p,string status,string? html)=>new(){NgoId=p.NgoId,CauseId=p.CauseId,Title=p.Title,Slug=p.Slug,Description=html==null?p.Description:"Our objective. Delivery plan. Follow our updates.",Summary=html==null?null:"A distinct card summary.",BodyHtml=html,CoverImageUrl=p.CoverImageUrl,Location=p.Location,StartsAtUtc=p.StartsAtUtc,EndsAtUtc=p.EndsAtUtc,Status=status,AcceptsDonations=false,TargetAmount=p.TargetAmount,Currency=p.Currency,DonationOpensAtUtc=p.DonationOpensAtUtc,DonationClosesAtUtc=p.DonationClosesAtUtc,RowVersion=p.RowVersion};
    public MultipartFormDataContent UploadForm(byte[]? bytes=null){var f=new MultipartFormDataContent();var b=new ByteArrayContent(bytes??Phase06CommunityTests.Png);b.Headers.ContentType=new("image/png");f.Add(b,"file","article.png");return f;}
    public async Task<string> Upload(HttpClient c){using var form=UploadForm();var r=await c.PostAsync("/api/admin/article-images",form);r.EnsureSuccessStatusCode();var body=await r.Content.ReadFromJsonAsync<JsonElement>();var url=body.GetProperty("imageUrl").GetString()!;images.Add(url);return url;}
    public MultipartFormDataContent Form(ProgrammeRequest input,bool cover){var form=new MultipartFormDataContent();var values=JsonSerializer.SerializeToElement(input,new JsonSerializerOptions(JsonSerializerDefaults.Web));foreach(var p in values.EnumerateObject())if(p.Value.ValueKind!=JsonValueKind.Null)form.Add(new StringContent(p.Value.ValueKind==JsonValueKind.String?p.Value.GetString()!:p.Value.ToString()),p.Name);if(cover){var b=new ByteArrayContent(Phase06CommunityTests.Png);b.Headers.ContentType=new("image/png");form.Add(b,"coverFile","cover.png");}return form;}
    public async ValueTask DisposeAsync(){await using(var db=Inner.Context())await db.ArticleImages.Where(x=>images.Contains(x.ImageUrl)).ExecuteDeleteAsync();await Inner.DisposeAsync();}
}
