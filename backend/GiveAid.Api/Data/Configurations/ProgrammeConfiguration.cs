using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class ProgrammeConfiguration : IEntityTypeConfiguration<Programme>
{
    public void Configure(EntityTypeBuilder<Programme> builder)
    {
        builder.Property(x=>x.Summary).HasMaxLength(1000);
        builder.Property(x=>x.BodyHtml).HasColumnType("nvarchar(max)");
        builder.Property(x=>x.BudgetPlanJson).HasColumnType("nvarchar(max)");
        builder.ToTable("Programmes", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Programmes_Title", "(LEN(LTRIM(RTRIM([Title]))) > 0)");
            table.HasCheckConstraint("CK_Programmes_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
            table.HasCheckConstraint("CK_Programmes_Status", "([Status] IN (1, 2, 3, 4, 5))");
            table.HasCheckConstraint("CK_Programmes_Dates", "([EndsAtUtc] >= [StartsAtUtc])");
            table.HasCheckConstraint("CK_Programmes_TargetAmount", "([TargetAmount] IS NULL OR [TargetAmount] > 0)");
            table.HasCheckConstraint("CK_Programmes_Currency", "([Currency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");
            table.HasCheckConstraint("CK_Programmes_DonationWindow", "((\n                [DonationOpensAtUtc] IS NULL AND [DonationClosesAtUtc] IS NULL\n            ) OR (\n                [DonationOpensAtUtc] IS NOT NULL\n                AND [DonationClosesAtUtc] IS NOT NULL\n                AND [DonationClosesAtUtc] > [DonationOpensAtUtc]\n            ))");
            table.HasCheckConstraint("CK_Programmes_FundraisingConfig", "([AcceptsDonations] = 0 OR (\n                [DonationOpensAtUtc] IS NOT NULL\n                AND [DonationClosesAtUtc] IS NOT NULL\n                AND [TargetAmount] IS NOT NULL AND [TargetAmount] > 0\n            ))");
        });
        builder.HasOne<PaymentRecipient>().WithMany().HasForeignKey(x => x.PaymentRecipientId).OnDelete(DeleteBehavior.NoAction);
        builder.HasKey(x => x.Id).HasName("PK_Programmes").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.NgoId).HasColumnType("int").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.CauseId).HasColumnType("int").HasColumnOrder(2).IsRequired();
        builder.Property(x => x.Title).HasColumnType("nvarchar(200)").HasColumnOrder(3).IsRequired().IsUnicode().HasMaxLength(200);
        builder.Property(x => x.Slug).HasColumnType("varchar(220)").HasColumnOrder(4).IsRequired().IsUnicode(false).HasMaxLength(220);
        builder.Property(x => x.Description).HasColumnType("nvarchar(max)").HasColumnOrder(5).IsRequired().IsUnicode();
        builder.Property(x => x.CoverImageUrl).HasColumnType("nvarchar(500)").HasColumnOrder(6).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.Location).HasColumnType("nvarchar(300)").HasColumnOrder(7).IsRequired(false).IsUnicode().HasMaxLength(300);
        builder.Property(x => x.StartsAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.EndsAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(9).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.Status).HasColumnType("tinyint").HasColumnOrder(10).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_Programmes_Status").ValueGeneratedNever();
        builder.Property(x => x.AcceptsDonations).HasColumnType("bit").HasColumnOrder(11).IsRequired().HasDefaultValueSql("(0)", "DF_Programmes_AcceptsDonations").ValueGeneratedNever();
        builder.Property(x => x.DonationOpensAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(12).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.DonationClosesAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(13).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.TargetAmount).HasColumnType("decimal(18,2)").HasColumnOrder(14).IsRequired(false).HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasColumnType("char(3)").HasColumnOrder(15).IsRequired().IsUnicode(false).HasMaxLength(3).IsFixedLength().HasDefaultValueSql("('VND')", "DF_Programmes_Currency");
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(16).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Programmes_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(17).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(18).IsRequired().IsRowVersion();

        builder.HasOne(x => x.Ngo).WithMany().HasForeignKey(x => x.NgoId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Programmes_NgoId");

        builder.HasOne(x => x.Cause).WithMany().HasForeignKey(x => x.CauseId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Programmes_CauseId");

        builder.HasIndex(x => x.Slug, "UX_Programmes_Slug").IsUnique();

        builder.HasIndex(x => new { x.Status, x.StartsAtUtc, x.Id }, "IX_Programmes_Status_StartsAtUtc");

        builder.HasIndex(x => new { x.NgoId, x.Status, x.StartsAtUtc, x.Id }, "IX_Programmes_NgoId_Status");

        builder.HasIndex(x => new { x.CauseId, x.Status, x.StartsAtUtc, x.Id }, "IX_Programmes_CauseId_Status");
    }
}
