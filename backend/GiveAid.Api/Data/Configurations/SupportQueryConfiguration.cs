using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class SupportQueryConfiguration : IEntityTypeConfiguration<SupportQuery>
{
    public void Configure(EntityTypeBuilder<SupportQuery> builder)
    {
        builder.ToTable("SupportQueries", "dbo", table =>
        {
            table.HasCheckConstraint("CK_SupportQueries_Status", "([Status] IN (1, 2, 3, 4))");
            table.HasCheckConstraint("CK_SupportQueries_Subject", "(LEN(LTRIM(RTRIM([Subject]))) > 0)");
            table.HasCheckConstraint("CK_SupportQueries_Content", "(LEN(LTRIM(RTRIM([Content]))) > 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_SupportQueries").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.UserId).HasColumnType("int").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.Subject).HasColumnType("nvarchar(200)").HasColumnOrder(2).IsRequired().IsUnicode().HasMaxLength(200);
        builder.Property(x => x.Content).HasColumnType("nvarchar(4000)").HasColumnOrder(3).IsRequired().IsUnicode().HasMaxLength(4000);
        builder.Property(x => x.Status).HasColumnType("tinyint").HasColumnOrder(4).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_SupportQueries_Status").ValueGeneratedNever();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(5).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_SupportQueries_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(6).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(7).IsRequired().IsRowVersion();

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_SupportQueries_UserId");

        builder.HasIndex(x => new { x.UserId, x.CreatedAtUtc, x.Id }, "IX_SupportQueries_UserId_CreatedAtUtc").IsDescending(false, true, true);

        builder.HasIndex(x => new { x.Status, x.CreatedAtUtc, x.Id }, "IX_SupportQueries_Status_CreatedAtUtc").IsDescending(false, true, true);
    }
}
