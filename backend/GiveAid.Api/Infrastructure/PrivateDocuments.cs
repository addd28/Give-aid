using GiveAid.Api.Services;

namespace GiveAid.Api.Infrastructure;

public sealed class PrivateDocuments(IWebHostEnvironment environment, IConfiguration configuration)
{
    private string Root => Path.GetFullPath(configuration["Storage:PrivateRoot"] ?? Path.Combine(environment.ContentRootPath, "..", "..", "storage", "private"));
    public async Task<string> Save(IFormFile file, bool pdfOnly, CancellationToken ct)
    {
        if (file.Length is <= 0 or > 5 * 1024 * 1024) throw new ApiProblemException(400, "File must be between 1 byte and 5 MB.");
        await using var input = file.OpenReadStream(); using var data = new MemoryStream();
        var buffer = new byte[81920]; int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        { if (data.Length + read > 5 * 1024 * 1024) throw new ApiProblemException(400, "File exceeds 5 MB."); await data.WriteAsync(buffer.AsMemory(0, read), ct); }
        var bytes = data.ToArray();
        var pdf = bytes.AsSpan().StartsWith("%PDF-"u8) && System.Text.Encoding.ASCII.GetString(bytes.AsSpan(Math.Max(0, bytes.Length - 1024))).Contains("%%EOF");
        var png = bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10});
        var jpeg = bytes.Length > 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[^2] == 255 && bytes[^1] == 217;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (pdfOnly ? !pdf || extension != ".pdf" || file.ContentType != "application/pdf" :
            !(pdf && extension == ".pdf" && file.ContentType == "application/pdf" || png && extension == ".png" && file.ContentType == "image/png" || jpeg && extension is ".jpg" or ".jpeg" && file.ContentType == "image/jpeg"))
            throw new ApiProblemException(400, pdfOnly ? "Upload a valid PDF CV (maximum 5 MB)." : "Choose a valid PDF, PNG, or JPEG file up to 5 MB.");
        var key = Guid.NewGuid().ToString("N") + (pdf ? ".pdf" : png ? ".png" : ".jpg");
        Directory.CreateDirectory(Root); await File.WriteAllBytesAsync(Path.Combine(Root, key), bytes, ct); return key;
    }
    private string PathFor(string key)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-f0-9]{32}\\.(pdf|png|jpg)$")) throw new ApiProblemException(404, "Document not found.");
        return Path.Combine(Root, key);
    }
    public async Task<(byte[] Bytes, string Type)> Read(string key, CancellationToken ct)
    {
        var path = PathFor(key); if (!File.Exists(path)) throw new ApiProblemException(404, "Document not found.");
        return (await File.ReadAllBytesAsync(path, ct), key.EndsWith(".pdf") ? "application/pdf" : key.EndsWith(".png") ? "image/png" : "image/jpeg");
    }
    public void Delete(string key) { var path = PathFor(key); if (File.Exists(path)) File.Delete(path); }
}
