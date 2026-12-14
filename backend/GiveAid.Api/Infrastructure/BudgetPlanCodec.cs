using System.Text.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;

namespace GiveAid.Api.Infrastructure;

public static class BudgetPlanCodec
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static FundAllocationPlan? ParseAndNormalize(string? json, string fallbackCurrency = "USD")
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        FundAllocationPlan? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<FundAllocationPlan>(json, JsonOptions);
        }
        catch
        {
            throw new ApiProblemException(400, "Invalid budget allocation plan format.");
        }
        return Normalize(parsed, fallbackCurrency);
    }

    public static FundAllocationPlan? TryDeserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var parsed = JsonSerializer.Deserialize<FundAllocationPlan>(json, JsonOptions);
            return parsed is { Items.Count: > 0 } ? parsed : null;
        }
        catch
        {
            return null;
        }
    }

    public static FundAllocationPlan? Normalize(FundAllocationPlan? input, string fallbackCurrency = "USD")
    {
        if (input is null || input.Items is null || input.Items.Count == 0) return null;
        if (input.Items.Count > 20)
            throw new ApiProblemException(400, "A budget plan can include at most 20 allocation items.");

        var currency = string.IsNullOrWhiteSpace(input.Currency) ? fallbackCurrency : input.Currency.Trim().ToUpperInvariant();
        if (currency is not ("USD" or "VND")) currency = fallbackCurrency;

        if (input.TotalBudget < 0 || input.TotalBudget > 9999999999999999.99m)
            throw new ApiProblemException(400, "Total planned budget must be a non-negative amount.");

        var normalizedItems = new List<FundAllocationItem>(input.Items.Count);
        decimal totalPct = 0m;
        decimal sumAmounts = 0m;

        foreach (var raw in input.Items)
        {
            var title = (raw.Title ?? "").Trim();
            if (title.Length == 0)
                throw new ApiProblemException(400, "Each budget allocation item requires a title.");
            if (title.Length > 150) title = title[..150];

            if (raw.Percentage < 0 || raw.Percentage > 100)
                throw new ApiProblemException(400, "Allocation percentages must be between 0% and 100%.");
            if (raw.Amount < 0 || raw.Amount > 9999999999999999.99m)
                throw new ApiProblemException(400, "Allocation amounts must be non-negative.");

            var pct = decimal.Round(raw.Percentage, 2, MidpointRounding.AwayFromZero);
            var amt = decimal.Round(raw.Amount, 2, MidpointRounding.AwayFromZero);
            if (amt == 0 && pct > 0 && input.TotalBudget > 0)
                amt = decimal.Round(input.TotalBudget * pct / 100m, 2, MidpointRounding.AwayFromZero);
            else if (pct == 0 && amt > 0 && input.TotalBudget > 0)
                pct = decimal.Round(Math.Min(100m, amt / input.TotalBudget * 100m), 2, MidpointRounding.AwayFromZero);

            totalPct += pct;
            sumAmounts += amt;

            var phase = string.IsNullOrWhiteSpace(raw.Phase) ? null : raw.Phase.Trim();
            if (phase is { Length: > 80 }) phase = phase[..80];

            var desc = string.IsNullOrWhiteSpace(raw.Description) ? null : raw.Description.Trim();
            if (desc is { Length: > 600 }) desc = desc[..600];

            normalizedItems.Add(new FundAllocationItem(title, pct, amt, phase, desc));
        }

        if (totalPct > 100.05m)
            throw new ApiProblemException(400, "Total allocation percentage cannot exceed 100%.");

        var totalBudget = input.TotalBudget > 0
            ? decimal.Round(input.TotalBudget, 2, MidpointRounding.AwayFromZero)
            : decimal.Round(sumAmounts, 2, MidpointRounding.AwayFromZero);

        var summary = string.IsNullOrWhiteSpace(input.Summary) ? null : input.Summary.Trim();
        if (summary is { Length: > 400 }) summary = summary[..400];

        return new FundAllocationPlan(totalBudget, currency, summary, normalizedItems);
    }

    public static string? Serialize(FundAllocationPlan? plan) =>
        plan is { Items.Count: > 0 } ? JsonSerializer.Serialize(plan, JsonOptions) : null;
}
