using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class CompletionConfiguration : IEntityTypeConfiguration<PaymentRecipient>, IEntityTypeConfiguration<CampaignPartner>,
    IEntityTypeConfiguration<FundEntry>, IEntityTypeConfiguration<VolunteerOpportunity>, IEntityTypeConfiguration<VolunteerApplication>, IEntityTypeConfiguration<InterviewSchedule>
{
    public void Configure(EntityTypeBuilder<PaymentRecipient> b)
    {
        b.ToTable("PaymentRecipients"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150); b.Property(x => x.ConfigurationKey).HasMaxLength(64);
        b.Property(x => x.MerchantId).HasMaxLength(128); b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.ConfigurationKey).IsUnique(); b.HasIndex(x => x.IsGiveAid).IsUnique().HasFilter("[IsGiveAid] = 1");
        b.HasOne<Ngo>().WithMany().HasForeignKey(x => x.NgoId).OnDelete(DeleteBehavior.NoAction);
    }
    public void Configure(EntityTypeBuilder<CampaignPartner> b)
    {
        b.ToTable("CampaignPartners"); b.HasKey(x => new { x.ProgrammeId, x.PartnerId });
        b.Property(x => x.Role).HasMaxLength(100); b.Property(x => x.Description).HasMaxLength(1000); b.Property(x => x.Evidence).HasMaxLength(2000);
        b.HasOne<Programme>().WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.NoAction);
    }
    public void Configure(EntityTypeBuilder<FundEntry> b)
    {
        b.ToTable("FundEntries", t => {
            t.HasCheckConstraint("CK_FundEntries_KindAmount", "([Kind] IN ('Expense','Transfer') AND [Amount]>0) OR ([Kind]='CampaignUpdate' AND [Amount]=0)");
            t.HasCheckConstraint("CK_FundEntries_Public", "[IsPublished]=0 OR [IsReconciled]=1");
            t.HasCheckConstraint("CK_FundEntries_Currency", "[Currency] IN ('USD','VND')");
        }); b.HasKey(x => x.Id);
        b.Property(x => x.Kind).HasMaxLength(24); b.Property(x => x.Title).HasMaxLength(200); b.Property(x => x.Description).HasMaxLength(10000);
        b.Property(x => x.ReportedBy).HasMaxLength(200); b.Property(x => x.DocumentKey).HasMaxLength(64); b.Property(x => x.PublicDocumentKey).HasMaxLength(64);
        b.Property(x => x.Outcome).HasMaxLength(2000);
        b.Property(x => x.ReviewStage).HasMaxLength(24);
        b.Property(x => x.CorrectionReason).HasMaxLength(1000);
        b.Property(x => x.ReconciledAtUtc).HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.PublishedAtUtc).HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.Amount).HasPrecision(18,2); b.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.HasOne<Programme>().WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.ProgrammeId, x.OccurredAtUtc });
    }
    public void Configure(EntityTypeBuilder<VolunteerOpportunity> b)
    {
        b.ToTable("VolunteerOpportunities", t => t.HasCheckConstraint("CK_VolunteerOpportunity_Status", "[Status] IN ('Draft','Published','Closed')")); b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200); b.Property(x => x.Description).HasMaxLength(10000); b.Property(x => x.Requirements).HasMaxLength(5000);
        b.Property(x => x.Location).HasMaxLength(300); b.Property(x => x.TimeCommitment).HasMaxLength(300); b.Property(x => x.Status).HasMaxLength(24);
        b.Property(x => x.RowVersion).IsRowVersion(); b.Property(x => x.DeadlineUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.HasOne<Programme>().WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);
    }
    public void Configure(EntityTypeBuilder<VolunteerApplication> b)
    {
        b.ToTable("VolunteerApplications", t => t.HasCheckConstraint("CK_VolunteerApplication_Status", "[Status] IN ('Submitted','Screened','InterviewScheduled','Accepted','Rejected')")); b.HasKey(x => x.Id);
        b.Property(x => x.FullName).HasMaxLength(150); b.Property(x => x.Email).HasMaxLength(254); b.Property(x => x.Phone).HasMaxLength(25);
        b.Property(x => x.Motivation).HasMaxLength(4000); b.Property(x => x.CvKey).HasMaxLength(64); b.Property(x => x.Status).HasMaxLength(24);
        b.Property(x => x.InternalNotes).HasMaxLength(5000); b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.HasIndex(x => new { x.OpportunityId, x.UserId }).IsUnique();
        b.HasOne(x => x.Opportunity).WithMany().HasForeignKey(x => x.OpportunityId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
    }
    public void Configure(EntityTypeBuilder<InterviewSchedule> b)
    {
        b.ToTable("InterviewSchedules", t => t.HasCheckConstraint("CK_Interview_EmailStatus", "[EmailStatus] IN ('Pending','Sending','Sent','Failed','NeedsReview')")); b.HasKey(x => x.Id);
        b.HasIndex(x => x.ApplicationId).IsUnique();
        b.Property(x => x.Mode).HasMaxLength(24); b.Property(x => x.Location).HasMaxLength(500); b.Property(x => x.Contact).HasMaxLength(300);
        b.Property(x => x.Instructions).HasMaxLength(4000); b.Property(x => x.EmailStatus).HasMaxLength(24); b.Property(x => x.EmailError).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.StartsAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.SentAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.EmailLeaseUntilUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.HasOne<VolunteerApplication>().WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);
    }
}
