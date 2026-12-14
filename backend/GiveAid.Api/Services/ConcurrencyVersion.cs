using GiveAid.Api.Data;

namespace GiveAid.Api.Services;

public static class ConcurrencyVersion
{
    public static void Apply<T>(GiveAidDbContext db, T row, string? version) where T : class
    {
        byte[] bytes;
        try { bytes = Convert.FromBase64String(version ?? ""); }
        catch (FormatException) { throw new ApiProblemException(400, "The data version is invalid. Please reload the page."); }
        if (bytes.Length != 8) throw new ApiProblemException(400, "Please reload the latest information before editing.");
        db.Entry(row).Property("RowVersion").OriginalValue = bytes;
    }
}
