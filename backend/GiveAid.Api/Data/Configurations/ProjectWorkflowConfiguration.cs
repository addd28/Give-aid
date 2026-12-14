using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class ProjectWorkflowConfiguration : IEntityTypeConfiguration<ProjectAdminGrant>, IEntityTypeConfiguration<EditorialPost>,
    IEntityTypeConfiguration<PaymentAdjustment>, IEntityTypeConfiguration<FundEntryRevision>, IEntityTypeConfiguration<ApplicationReviewEvent>,
    IEntityTypeConfiguration<InterviewNotification>, IEntityTypeConfiguration<GmailConnection>, IEntityTypeConfiguration<ArticleImage>
{
    public void Configure(EntityTypeBuilder<ArticleImage> b) => b.HasOne<EditorialPost>().WithMany()
        .HasForeignKey(x => x.EditorialPostId).OnDelete(DeleteBehavior.NoAction);
    public void Configure(EntityTypeBuilder<ProjectAdminGrant> b)
    {
        b.HasKey(x => new { x.UserId, x.ProgrammeId });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Programme>().WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<EditorialPost> b)
    {
        b.HasOne<Programme>().WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<VolunteerOpportunity>().WithMany().HasForeignKey(x => x.OpeningId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => x.OpeningId).IsUnique().HasFilter("[OpeningId] IS NOT NULL");
        b.HasIndex(x => new { x.ProgrammeId, x.PublishedAtUtc });
        b.Property(x => x.Kind).HasMaxLength(24);
        b.Property(x => x.PublishedTitle).HasMaxLength(150);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.PublishedAtUtc).HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.UpdatedAtUtc).HasConversion(UtcDateTimeConverter.Instance);
    }

    public void Configure(EntityTypeBuilder<PaymentAdjustment> b)
    {
        b.ToTable(t => t.HasCheckConstraint("CK_PaymentAdjustment_Amount", "[Amount] > 0"));
        b.HasOne(x => x.PaymentTransaction).WithMany().HasForeignKey(x => x.PaymentTransactionId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.ProviderReference).IsUnique();
        b.HasIndex(x => x.PaymentTransactionId);
        b.Property(x => x.ProviderReference).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.Kind).HasMaxLength(16);
        b.Property(x => x.OccurredAtUtc).HasConversion(UtcDateTimeConverter.Instance);
    }

    public void Configure(EntityTypeBuilder<FundEntryRevision> b)
    {
        b.HasOne<FundEntry>().WithMany().HasForeignKey(x => x.FundEntryId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.FundEntryId);
        b.Property(x => x.Reason).HasMaxLength(1000);
        b.Property(x => x.CreatedAtUtc).HasConversion(UtcDateTimeConverter.Instance);
    }

    public void Configure(EntityTypeBuilder<ApplicationReviewEvent> b)
    {
        b.HasOne<VolunteerApplication>().WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.ApplicationId);
        b.Property(x => x.Status).HasMaxLength(32);
        b.Property(x => x.CreatedAtUtc).HasConversion(UtcDateTimeConverter.Instance);
    }

    public void Configure(EntityTypeBuilder<InterviewNotification> b)
    {
        b.HasOne<VolunteerApplication>().WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.ApplicationId, x.Revision, x.Kind }).IsUnique();
        b.HasIndex(x => new { x.Status, x.Id });
        b.Property(x => x.Kind).HasMaxLength(20);
        b.Property(x => x.Status).HasMaxLength(24);
        b.Property(x => x.ProviderMessageId).HasMaxLength(160);
        b.Property(x => x.LeaseUntilUtc).HasConversion(UtcDateTimeConverter.Instance);
    }

    public void Configure(EntityTypeBuilder<GmailConnection> b)
    {
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Mailbox).HasMaxLength(254);
        b.Property(x => x.PendingStateHash).HasMaxLength(64);
        b.Property(x => x.ConnectedAtUtc).HasConversion(UtcDateTimeConverter.Instance);
        b.Property(x => x.PendingStateExpiresAtUtc).HasConversion(UtcDateTimeConverter.Instance);
    }
}
