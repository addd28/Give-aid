using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions", "dbo", table =>
        {
            table.HasCheckConstraint("CK_PaymentTransactions_Amount", "([Amount] > 0)");
            table.HasCheckConstraint("CK_PaymentTransactions_Currency", "([Currency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");
            table.HasCheckConstraint("CK_PaymentTransactions_Status", "([Status] IN (1, 2, 3, 4, 5))");
            table.HasCheckConstraint("CK_PaymentTransactions_Code", "(LEN(LTRIM(RTRIM([TransactionCode]))) > 0)");
            table.HasCheckConstraint("CK_PaymentTransactions_Provider", "(LEN(LTRIM(RTRIM([Provider]))) > 0)");
            table.HasCheckConstraint("CK_PaymentTransactions_IdempotencyKey", "(LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0)");
            table.HasCheckConstraint("CK_PaymentTransactions_ProviderReference", "([ProviderReference] IS NULL OR LEN(LTRIM(RTRIM([ProviderReference]))) > 0)");
            table.HasCheckConstraint("CK_PaymentTransactions_Completion", "((\n                [Status] IN (1, 2) AND [CompletedAtUtc] IS NULL\n            ) OR (\n                [Status] IN (3, 4, 5) AND [CompletedAtUtc] IS NOT NULL\n            ))");
            table.HasCheckConstraint("CK_PaymentTransactions_CompletionTime", "([CompletedAtUtc] IS NULL OR [CompletedAtUtc] >= [CreatedAtUtc])");
            table.HasCheckConstraint("CK_PaymentTransactions_SuccessReference", "([Status] <> 3 OR [ProviderReference] IS NOT NULL)");
            table.HasCheckConstraint("CK_PaymentTransactions_CardLast4", "([CardLast4] IS NULL OR (LEN([CardLast4]) = 4 AND [CardLast4] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'))");
        });
        builder.Property(x => x.PayPalOrderId).HasMaxLength(128);
        builder.Property(x => x.ProviderFee).HasPrecision(18,2);
        builder.HasIndex(x => x.PayPalOrderId).IsUnique().HasFilter("[PayPalOrderId] IS NOT NULL");
        builder.HasKey(x => x.Id).HasName("PK_PaymentTransactions").IsClustered();

        builder.Property(x => x.Id).HasColumnType("bigint").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.DonationId).HasColumnType("bigint").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.TransactionCode).HasColumnType("varchar(40)").HasColumnOrder(2).IsRequired().IsUnicode(false).HasMaxLength(40).UseCollation("Latin1_General_100_BIN2").HasDefaultValueSql("('TX-' + REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))", "DF_PaymentTransactions_TransactionCode");
        builder.Property(x => x.Provider).HasColumnType("varchar(32)").HasColumnOrder(3).IsRequired().IsUnicode(false).HasMaxLength(32).HasDefaultValueSql("('Mock')", "DF_PaymentTransactions_Provider");
        builder.Property(x => x.ProviderReference).HasColumnType("varchar(128)").HasColumnOrder(4).IsRequired(false).IsUnicode(false).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
        builder.Property(x => x.IdempotencyKey).HasColumnType("varchar(64)").HasColumnOrder(5).IsRequired().IsUnicode(false).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
        builder.Property(x => x.Amount).HasColumnType("decimal(18,2)").HasColumnOrder(6).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasColumnType("char(3)").HasColumnOrder(7).IsRequired().IsUnicode(false).HasMaxLength(3).IsFixedLength().HasDefaultValueSql("('VND')", "DF_PaymentTransactions_Currency");
        builder.Property(x => x.Status).HasColumnType("tinyint").HasColumnOrder(8).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_PaymentTransactions_Status").ValueGeneratedNever();
        builder.Property(x => x.CardBrand).HasColumnType("varchar(24)").HasColumnOrder(9).IsRequired(false).IsUnicode(false).HasMaxLength(24);
        builder.Property(x => x.CardLast4).HasColumnType("char(4)").HasColumnOrder(10).IsRequired(false).IsUnicode(false).HasMaxLength(4).IsFixedLength();
        builder.Property(x => x.FailureCode).HasColumnType("varchar(64)").HasColumnOrder(11).IsRequired(false).IsUnicode(false).HasMaxLength(64);
        builder.Property(x => x.FailureReason).HasColumnType("nvarchar(500)").HasColumnOrder(12).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(13).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_PaymentTransactions_CreatedAtUtc");
        builder.Property(x => x.CompletedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(14).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(15).IsRequired().IsRowVersion();

        builder.HasOne(x => x.Donation).WithMany().HasForeignKey(x => x.DonationId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_PaymentTransactions_DonationId");

        builder.HasIndex(x => x.TransactionCode, "UX_PaymentTransactions_TransactionCode").IsUnique();

        builder.HasIndex(x => new { x.DonationId, x.IdempotencyKey }, "UX_PaymentTransactions_DonationId_IdempotencyKey").IsUnique();

        builder.HasIndex(x => new { x.Provider, x.ProviderReference }, "UX_PaymentTransactions_Provider_Reference").IsUnique().HasFilter("[ProviderReference] IS NOT NULL");

        builder.HasIndex(x => x.DonationId, "UX_PaymentTransactions_OneSuccessPerDonation").IsUnique().HasFilter("[Status] = 3");

        builder.HasIndex(x => x.DonationId, "UX_PaymentTransactions_OneOpenAttemptPerDonation").IsUnique().HasFilter("[CompletedAtUtc] IS NULL");

        builder.HasIndex(x => new { x.DonationId, x.CreatedAtUtc, x.Id }, "IX_PaymentTransactions_DonationId_CreatedAtUtc").IsDescending(false, true, true);
    }
}
