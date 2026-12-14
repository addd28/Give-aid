using System.Globalization;

namespace GiveAid.Api.Infrastructure;

public static class MoneyDisplay
{
    public static string Format(decimal amount, string currency = "USD") => currency == "USD"
        ? amount.ToString("C2", CultureInfo.GetCultureInfo("en-US"))
        : currency + " " + amount.ToString("N2", CultureInfo.GetCultureInfo("en-US"));
}
