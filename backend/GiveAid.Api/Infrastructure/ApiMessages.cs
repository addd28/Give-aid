using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Infrastructure;

public static partial class ApiMessages
{
    private static readonly Dictionary<string, string> English = Load();
    private static Dictionary<string, string> Load()
    {
        using var stream = typeof(ApiMessages).Assembly.GetManifestResourceStream("GiveAid.Api.Infrastructure.ApiMessages.en.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
    }
    public static bool WantsEnglish(HttpContext context) => true;

    // This catalogue applies only to application messages, never to stored CMS content or names.
    public static string ToEnglish(string text) => English.GetValueOrDefault(text) ??
        (VietnameseText().IsMatch(text) ? "We could not complete this request. Please check your information and try again." : text);

    public static void Localize(HttpContext context, ProblemDetails problem)
    {
        var english = WantsEnglish(context);
        context.Response.Headers.ContentLanguage = "en-US";
        if (!english)
        {
            problem.Title = problem.Status switch
            {
                401 => "Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.",
                403 => "Bạn không có quyền thực hiện thao tác này.",
                429 => "Bạn đã thử quá nhiều lần. Vui lòng chờ một phút.",
                _ => problem.Title
            };
            return;
        }
        problem.Title = problem.Status switch
        {
            401 => "Your session is invalid. Please sign in again.",
            403 => "You do not have permission to perform this action.",
            429 => "Too many requests. Please wait a minute and try again.",
            _ => ToEnglish(problem.Title ?? "We could not complete your request.")
        };
        if (problem is ValidationProblemDetails validation)
            foreach (var key in validation.Errors.Keys.ToArray())
                validation.Errors[key] = validation.Errors[key].Select(ToEnglish).ToArray();
    }

    [GeneratedRegex("[À-ÖØ-öø-ỹ]")]
    private static partial Regex VietnameseText();
}
