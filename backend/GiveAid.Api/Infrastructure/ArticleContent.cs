using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using GiveAid.Api.Services;

namespace GiveAid.Api.Infrastructure;

// Rebuild from an HTML5 parse tree. No input attribute or markup is copied wholesale.
public static partial class ArticleContent
{
    private static readonly HashSet<string> Tags = ["p","h2","h3","strong","em","ul","ol","li","blockquote","br","a","figure","figcaption","img"];
    private static readonly HashSet<string> Drop = ["script","style","iframe","object","embed","svg","math","template","form","input","button","textarea","select","video","audio","noscript"];
    [GeneratedRegex(@"\A/api/media/[a-f0-9]{32}\.(png|jpg)\z")]
    private static partial Regex ManagedImage();
    public static bool SafeImage(string? src) => src != null && ManagedImage().IsMatch(src);
    public static bool SafeLink(string? href) => href != null && !href.Any(c => c <= 32 || char.IsControl(c)) &&
        Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0;
    public static string Sanitize(string html)
    {
        if (html.Length > 150000) throw new ApiProblemException(400,"Article content cannot exceed 150,000 characters.");
        var document = new HtmlParser().ParseDocument("<body></body>");
        var nodes = new HtmlParser().ParseFragment(html,document.Body!);
        var result = new StringBuilder();
        foreach (var node in nodes) Write(node,result,0);
        return result.ToString();
    }
    private static void Write(INode node,StringBuilder output,int depth)
    {
        if (depth > 64) throw new ApiProblemException(400,"The content has too many nested levels. Simplify its formatting.");
        if (node is IText text) { output.Append(WebUtility.HtmlEncode(text.Data)); return; }
        if (node is not IElement element) return;
        var tag = element.LocalName;
        if (Drop.Contains(tag)) return;
        tag = tag switch { "b" => "strong", "i" => "em", "div" when !element.Children.Any(x => x.LocalName is "div" or "p" or "h2" or "h3" or "ul" or "ol" or "blockquote" or "figure") => "p", _ => tag };
        if (!Tags.Contains(tag)) { foreach (var child in element.ChildNodes) Write(child,output,depth+1); return; }
        if (tag == "img")
        {
            var src = element.GetAttribute("src");
            if (!SafeImage(src)) throw new ApiProblemException(400,"Article images must be uploaded to the Give-AID image library.");
            var alt = element.GetAttribute("alt") ?? "";
            if (alt.Length > 300) throw new ApiProblemException(400,"Alternative text cannot exceed 300 characters.");
            output.Append("<img src=\"").Append(src).Append("\" alt=\"").Append(WebUtility.HtmlEncode(alt)).Append("\">"); return;
        }
        if (tag == "br") { output.Append("<br>"); return; }
        if (tag == "a")
        {
            var href = element.GetAttribute("href");
            if (!SafeLink(href)) { foreach (var child in element.ChildNodes) Write(child,output,depth+1); return; }
            output.Append("<a href=\"").Append(WebUtility.HtmlEncode(href)).Append("\" target=\"_blank\" rel=\"noopener noreferrer\">");
        }
        else output.Append('<').Append(tag).Append('>');
        foreach (var child in element.ChildNodes) Write(child,output,depth+1);
        output.Append("</").Append(tag).Append('>');
    }
    public static IReadOnlyList<string> Images(string html)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var urls = doc.QuerySelectorAll("img").Select(x=>x.GetAttribute("src")!).Distinct(StringComparer.Ordinal).ToList();
        if (urls.Count > 50) throw new ApiProblemException(400,"An article can contain up to 50 images.");
        return urls;
    }
}
