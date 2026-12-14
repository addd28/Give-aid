using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class PublicFundsTimelineTests
{
    [SqlServerFact]
    public async Task TimelineScopesPublishedExpensesOutcomesPhotosAndReceiptsToThisCampaign()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var s = await CompletionScenario.Open();
        await using var other = await FinancialScenario.Open();
        using var visitor = s.Factory.CreateClient();
        await using var db = s.Inner.Context();
        var now = s.Inner.Clock.GetUtcNow().UtcDateTime;
        var entries = new List<FundEntry>();
        var updates = new List<ProgrammeUpdate>();
        FundEntry Entry(string title, double age, int? campaign, string kind = "Expense", decimal amount = 10m,
            bool reconciled = true, bool published = true, string currency = "USD")
        {
            var entry = new FundEntry { ProgrammeId = campaign, Kind = kind, Title = title, Description = title + " details",
                Amount = kind == "CampaignUpdate" ? 0m : amount, Currency = currency, ReportedBy = "Campaign organization",
                OccurredAtUtc = now.AddDays(-age), UpdatedAtUtc = now, UpdatedByUserId = s.Admin.User.Id,
                IsReconciled = reconciled, IsPublished = published, PublishedAtUtc = published ? now.AddDays(-age) : null };
            entries.Add(entry); return entry;
        }
        ProgrammeUpdate Update(string title, double age, int campaign, bool published = true, ProgrammeUpdateType type = ProgrammeUpdateType.Result)
        {
            var update = new ProgrammeUpdate { ProgrammeId = campaign, Title = title, Content = title + " achieved",
                IsPublished = published, PublishedAtUtc = published ? now.AddDays(-age) : null, UpdateType = type,
                CreatedByUserId = s.Admin.User.Id, CreatedAtUtc = now.AddDays(-10) };
            updates.Add(update); return update;
        }
        var oldExpense = Entry("Books purchased", 4, s.Inner.ProgrammeId);
        oldExpense.DocumentKey = "private-original.pdf";
        oldExpense.PublicDocumentKey = "pending-public-copy.pdf";
        var expense = Entry("Classroom desks", 1, s.Inner.ProgrammeId, amount: 15.25m);
        expense.PublicDocumentKey = "approved-public-copy.pdf"; expense.DocumentPublicApproved = true;
        Entry("Ledger outcome", 3, s.Inner.ProgrammeId, kind: "CampaignUpdate");
        Entry("Transfer excluded from activity", .5, s.Inner.ProgrammeId, kind: "Transfer", amount: 5m);
        Entry("Draft expense", 1, s.Inner.ProgrammeId, reconciled: false, published: false);
        Entry("Unpublished reconciled expense", 1, s.Inner.ProgrammeId, published: false);
        var future = Entry("Future publication", -1, s.Inner.ProgrammeId);
        future.PublicDocumentKey = "future-public-copy.pdf"; future.DocumentPublicApproved = true;
        Entry("Other campaign expense", 1, other.ProgrammeId);
        Entry("Give-AID ledger expense", 1, null);
        Entry("Historical VND expense", 1, s.Inner.ProgrammeId, currency: "VND");
        var outcome = Update("100 children received books", 2, s.Inner.ProgrammeId);
        var draftOutcome = Update("Draft outcome", 1, s.Inner.ProgrammeId, published: false);
        var futureOutcome = Update("Future outcome", -1, s.Inner.ProgrammeId);
        var otherOutcome = Update("Other campaign outcome", 1, other.ProgrammeId);
        Update("Preparation progress", 1, s.Inner.ProgrammeId, type: ProgrammeUpdateType.Progress);
        try
        {
            db.FundEntries.AddRange(entries); db.ProgrammeUpdates.AddRange(updates); await db.SaveChangesAsync(ct);
            foreach (var update in new[] { outcome, draftOutcome, futureOutcome, otherOutcome })
                db.GalleryImages.Add(new GalleryImage { ProgrammeUpdateId = update.Id, ImageUrl = $"/api/media/result-{update.Id}.jpg",
                    Caption = update.Title + " photo", DisplayOrder = 0, CreatedAtUtc = now });
            await db.SaveChangesAsync(ct);
            var report = (await visitor.GetFromJsonAsync<FundReport>($"/api/accountability/funds?programmeId={s.Inner.ProgrammeId}", ct))!;
            Assert.Equal("USD", report.Currency); Assert.Equal("25.25", report.Spent); Assert.Equal("5.00", report.Transfers);
            Assert.Equal(new[] { "Classroom desks", "100 children received books", "Ledger outcome", "Books purchased" }, report.Timeline.Select(x => x.Title));
            Assert.True(report.Timeline.Single(x => x.Id == expense.Id).HasDocument);
            Assert.False(report.Timeline.Single(x => x.Id == oldExpense.Id).HasDocument);
            var result = report.Timeline.Single(x => x.Id == -outcome.Id);
            Assert.Equal($"/programmes/{s.Inner.ProgrammeSlug}/updates/{outcome.Id}", result.DetailsUrl);
            Assert.Equal($"/api/media/result-{outcome.Id}.jpg", Assert.Single(result.Photos!).ImageUrl);
            Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/accountability/documents/{future.Id}", ct)).StatusCode);
            var html = (await visitor.GetFromJsonAsync<PublicDocument>($"/api/site-document?path=%2Fprogrammes%2F{s.Inner.ProgrammeSlug}%3Ftab%3Dfunds", ct))!.Html;
            Assert.Contains("View receipt", html); Assert.Contains("$15.25", html); Assert.Contains("Read details", html);
            Assert.Contains($"/api/media/result-{outcome.Id}.jpg", html);
            Assert.DoesNotContain("Draft outcome", html); Assert.DoesNotContain("Other campaign", html); Assert.DoesNotContain("private-original", html);
        }
        finally
        {
            var updateIds = updates.Select(x => x.Id).Where(x => x > 0).ToArray();
            var entryIds = entries.Select(x => x.Id).Where(x => x > 0).ToArray();
            await db.GalleryImages.Where(x => x.ProgrammeUpdateId != null && updateIds.Contains(x.ProgrammeUpdateId.Value)).ExecuteDeleteAsync(CancellationToken.None);
            await db.ProgrammeUpdates.Where(x => updateIds.Contains(x.Id)).ExecuteDeleteAsync(CancellationToken.None);
            await db.FundEntries.Where(x => entryIds.Contains(x.Id)).ExecuteDeleteAsync(CancellationToken.None);
        }
    }
}
