using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class DonationConfiguration : IEntityTypeConfiguration<Donation>
{
    public void Configure(EntityTypeBuilder<Donation> builder)
    {
        builder.ToTable("Donations", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Donations_Target", "([IsGiveAidSupport]=1 AND [ProgrammeId] IS NULL AND [GeneralCauseId] IS NULL) OR ([IsGiveAidSupport]=0 AND (([ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL) OR ([ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL)))");
            table.HasCheckConstraint("CK_Donations_CampaignSandboxTest",
                "([IsCampaignSandboxTest] = 0 OR ([ProgrammeId] IS NOT NULL AND [Currency] = 'USD' AND [RecipientConfigurationKey] IS NOT NULL AND [RecipientMerchantId] IS NOT NULL))");
            table.HasCheckConstraint("CK_Donations_Amount", "([Amount] > 0)");
            table.HasCheckConstraint("CK_Donations_Currency", "([Currency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");
            table.HasCheckConstraint("CK_Donations_Status", "([Status] IN (1, 2, 3, 4))");
            table.HasCheckConstraint("CK_Donations_Code", "(LEN(LTRIM(RTRIM([DonationCode]))) > 0)");
            table.HasCheckConstraint("CK_Donations_IdempotencyKey", "(LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0)");
            table.HasCheckConstraint("CK_Donations_RequestHash", "(LEN([RequestHash]) = 64 AND [RequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%')");
            table.HasCheckConstraint("CK_Donations_PaidAt", "((\n                [Status] = 2 AND [PaidAtUtc] IS NOT NULL\n            ) OR (\n                [Status] <> 2 AND [PaidAtUtc] IS NULL\n            ))");
            table.HasCheckConstraint("CK_Donations_PaidTime", "([PaidAtUtc] IS NULL OR [PaidAtUtc] >= [CreatedAtUtc])");
            table.HasCheckConstraint("CK_Donations_Expiry", "([ExpiresAtUtc] IS NULL OR [ExpiresAtUtc] > [CreatedAtUtc])");
            table.HasCheckConstraint("CK_Donations_DonorSnapshot", "(LEN(LTRIM(RTRIM([DonorName]))) > 0 AND LEN(LTRIM(RTRIM([DonorEmail]))) > 0)");
            table.HasCheckConstraint("CK_Donations_GuestAccess", "(([UserId] IS NOT NULL AND [GuestCheckoutHash] IS NULL AND [GuestAccessTokenHash] IS NULL AND [GuestAccessExpiresAtUtc] IS NULL) OR ([UserId] IS NULL AND [GuestCheckoutHash] IS NOT NULL AND [GuestAccessTokenHash] IS NOT NULL AND [GuestAccessExpiresAtUtc] IS NOT NULL AND [GuestAccessExpiresAtUtc] > [CreatedAtUtc]))");
            table.HasCheckConstraint("CK_Donations_GuestHashes", "(([GuestCheckoutHash] IS NULL OR (LEN([GuestCheckoutHash]) = 64 AND [GuestCheckoutHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-F]%')) AND ([GuestAccessTokenHash] IS NULL OR (LEN([GuestAccessTokenHash]) = 64 AND [GuestAccessTokenHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-F]%')))");
            table.HasCheckConstraint("CK_Donations_ReceiptEmail", "([ReceiptEmailStatus] IS NULL OR [ReceiptEmailStatus] IN ('Pending','Sending','Sent','Failed'))");
        });
        builder.Property(x => x.RecipientName).HasMaxLength(150);
        builder.Property(x => x.RecipientConfigurationKey).HasMaxLength(64);
        builder.Property(x => x.RecipientMerchantId).HasMaxLength(128);
        builder.Property(x => x.IsCampaignSandboxTest).HasDefaultValue(false, "DF_Donations_IsCampaignSandboxTest");
        builder.HasKey(x => x.Id).HasName("PK_Donations").IsClustered();

        builder.Property(x => x.Id).HasColumnType("bigint").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.DonationCode).HasColumnType("varchar(32)").HasColumnOrder(1).IsRequired().IsUnicode(false).HasMaxLength(32).UseCollation("Latin1_General_100_BIN2").HasDefaultValueSql("(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))", "DF_Donations_DonationCode");
        builder.Property(x => x.UserId).HasColumnType("int").HasColumnOrder(2).IsRequired(false);
        builder.Property(x => x.DonorName).HasColumnType("nvarchar(150)").HasMaxLength(150).IsRequired();
        builder.Property(x => x.DonorEmail).HasColumnType("nvarchar(254)").HasMaxLength(254).IsRequired();
        builder.Property(x => x.GuestCheckoutHash).HasColumnType("char(64)").IsUnicode(false).HasMaxLength(64).IsFixedLength().UseCollation("Latin1_General_100_BIN2");
        builder.Property(x => x.GuestAccessTokenHash).HasColumnType("char(64)").IsUnicode(false).HasMaxLength(64).IsFixedLength().UseCollation("Latin1_General_100_BIN2");
        builder.Property(x => x.GuestAccessExpiresAtUtc).HasColumnType("datetime2(3)").HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.ReceiptEmailStatus).HasColumnType("varchar(16)").IsUnicode(false).HasMaxLength(16);
        builder.Property(x => x.ReceiptEmailSentAtUtc).HasColumnType("datetime2(3)").HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.ReceiptEmailLeaseUntilUtc).HasColumnType("datetime2(3)").HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.ProgrammeId).HasColumnType("int").HasColumnOrder(3).IsRequired(false);
        builder.Property(x => x.GeneralCauseId).HasColumnType("int").HasColumnOrder(4).IsRequired(false);
        builder.Property(x => x.Amount).HasColumnType("decimal(18,2)").HasColumnOrder(5).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasColumnType("char(3)").HasColumnOrder(6).IsRequired().IsUnicode(false).HasMaxLength(3).IsFixedLength().HasDefaultValueSql("('VND')", "DF_Donations_Currency");
        builder.Property(x => x.Message).HasColumnType("nvarchar(500)").HasColumnOrder(7).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.IsAnonymous).HasColumnType("bit").HasColumnOrder(8).IsRequired().HasDefaultValueSql("(0)", "DF_Donations_IsAnonymous").ValueGeneratedNever();
        builder.Property(x => x.Status).HasColumnType("tinyint").HasColumnOrder(9).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_Donations_Status").ValueGeneratedNever();
        builder.Property(x => x.IdempotencyKey).HasColumnType("varchar(64)").HasColumnOrder(10).IsRequired().IsUnicode(false).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
        builder.Property(x => x.RequestHash).HasColumnType("char(64)").HasColumnOrder(11).IsRequired().IsUnicode(false).HasMaxLength(64).IsFixedLength().UseCollation("Latin1_General_100_BIN2");
        builder.Property(x => x.ExpiresAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(12).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.PaidAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(13).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(14).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Donations_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(15).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(16).IsRequired().IsRowVersion();

        builder.HasOne(x => x.GeneralCause).WithMany().HasForeignKey(x => x.GeneralCauseId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Donations_GeneralCauseId");

        builder.HasOne(x => x.Programme).WithMany().HasForeignKey(x => x.ProgrammeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Donations_ProgrammeId");

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Donations_UserId");

        builder.HasIndex(x => x.DonationCode, "UX_Donations_DonationCode").IsUnique();

        builder.HasIndex(x => new { x.UserId, x.IdempotencyKey }, "UX_Donations_UserId_IdempotencyKey").IsUnique().HasFilter("[UserId] IS NOT NULL");
        builder.HasIndex(x => new { x.GuestCheckoutHash, x.IdempotencyKey }, "UX_Donations_GuestCheckout_IdempotencyKey").IsUnique().HasFilter("[GuestCheckoutHash] IS NOT NULL");

        builder.HasIndex(x => new { x.UserId, x.CreatedAtUtc, x.Id }, "IX_Donations_UserId_CreatedAtUtc").IsDescending(false, true, true);

        builder.HasIndex(x => new { x.ProgrammeId, x.UserId }, "IX_Donations_Paid_ProgrammeId_UserId").IncludeProperties("Amount").HasFilter("[Status] = 2 AND [ProgrammeId] IS NOT NULL");

        builder.HasIndex(x => new { x.GeneralCauseId, x.Status }, "IX_Donations_GeneralCauseId_Status").IncludeProperties("Amount", "UserId").HasFilter("[GeneralCauseId] IS NOT NULL");
    }
}
