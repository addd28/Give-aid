using GiveAid.Api.Services;
using Microsoft.Extensions.FileProviders;

namespace GiveAid.Api.Infrastructure;

public static class FrontendHosting
{
    public static void MapGiveAidFrontend(this WebApplication app)
    {
        var dist = Path.GetFullPath(app.Configuration["Website:DistPath"] ?? Path.Combine(app.Environment.ContentRootPath, "..", "..", "frontend", "dist"));
        if (app.Configuration.GetValue("Website:ServeFrontend", true) && Directory.Exists(dist))
            app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(dist),
                OnPrepareResponse = context => { if (context.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase)) context.Context.Response.Headers["X-Robots-Tag"] = "noindex"; } });
        app.MapGet("/robots.txt", (HttpContext context, PublicDocumentService documents) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Text($"User-agent: *\nAllow: /\nSitemap: {documents.Origin}/sitemap.xml\n", "text/plain");
        }).AllowAnonymous();
        app.MapGet("/sitemap.xml", async (HttpContext context, PublicDocumentService documents, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Text(await documents.Sitemap(ct), "application/xml");
        }).AllowAnonymous();
        app.MapGet("/index.html", () => Results.Redirect("/", permanent: true));
        app.MapFallback(async context =>
        {
            if (context.Request.Path.StartsWithSegments("/api")) { await Results.Problem(statusCode: 404).ExecuteAsync(context); return; }
            if (context.Request.Method is not ("GET" or "HEAD")) { context.Response.StatusCode = 405; return; }
            context.Response.Headers.CacheControl = "no-store";
            var templatePath = Path.Combine(dist, "index.html");
            if (!File.Exists(templatePath) || !app.Configuration.GetValue("Website:ServeFrontend", true))
            { context.Response.StatusCode = 503; await context.Response.WriteAsync("Build the Give-AID frontend before serving the website."); return; }
            var documents = context.RequestServices.GetRequiredService<PublicDocumentService>();
            PublicDocument document;
            try { document = await documents.Build(context.Request.Path + context.Request.QueryString, context.RequestAborted); }
            catch (Exception) when (!context.RequestAborted.IsCancellationRequested)
            {
                document = new PublicDocument(503, "Give-AID temporarily unavailable", "Please try again shortly.", documents.Origin + context.Request.Path,
                    null, false, documents.AllowIndexing, "<main><h1>Temporarily unavailable</h1><p>Please try again shortly.</p></main>");
            }
            context.Response.StatusCode = document.StatusCode;
            context.Response.ContentType = "text/html; charset=utf-8";
            if (!document.Indexable) context.Response.Headers["X-Robots-Tag"] = "noindex, follow";
            if (context.Request.Method == "HEAD") return;
            await context.Response.WriteAsync(PublicDocumentService.Inject(await File.ReadAllTextAsync(templatePath, context.RequestAborted), document), context.RequestAborted);
        });
    }
}
