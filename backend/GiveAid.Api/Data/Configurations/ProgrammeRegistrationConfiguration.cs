using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class ProgrammeRegistrationConfiguration : IEntityTypeConfiguration<ProgrammeRegistration>
{
    public void Configure(EntityTypeBuilder<ProgrammeRegistration> builder)
    {
        builder.ToTable("ProgrammeRegistrations", "dbo", table =>
        {
            table.HasCheckConstraint("CK_ProgrammeRegistrations_Status", "([Status] IN (1, 2, 3, 4))");
            table.HasCheckConstraint("CK_ProgrammeRegistrations_ReviewPair", "((\n                [ReviewedByUserId] IS NULL AND [ReviewedAtUtc] IS NULL\n            ) OR (\n                [ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL\n            ))");
            table.HasCheckConstraint("CK_ProgrammeRegistrations_DecisionReview", "([Status] NOT IN (2, 3) OR ([ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL))");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProgrammeRegistrations").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.ProgrammeId).HasColumnType("int").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").HasColumnOrder(2).IsRequired();
        builder.Property(x => x.Message).HasColumnType("nvarchar(500)").HasColumnOrder(3).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnType("tinyint").HasColumnOrder(4).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_ProgrammeRegistrations_Status").ValueGeneratedNever();
        builder.Property(x => x.ReviewedByUserId).HasColumnType("int").HasColumnOrder(5).IsRequired(false);
        builder.Property(x => x.ReviewedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(6).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RegisteredAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(7).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_ProgrammeRegistrations_RegisteredAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(9).IsRequired().IsRowVersion();

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ProgrammeRegistrations_UserId");

        builder.HasOne(x => x.ReviewedByUser).WithMany().HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ProgrammeRegistrations_ReviewedByUserId");

        builder.HasOne(x => x.Programme).WithMany().HasForeignKey(x => x.ProgrammeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ProgrammeRegistrations_ProgrammeId");

        builder.HasIndex(x => new { x.ProgrammeId, x.UserId }, "UX_ProgrammeRegistrations_ProgrammeId_UserId").IsUnique();

        builder.HasIndex(x => new { x.UserId, x.RegisteredAtUtc, x.Id }, "IX_ProgrammeRegistrations_UserId_RegisteredAtUtc").IsDescending(false, true, true);
    }
}
