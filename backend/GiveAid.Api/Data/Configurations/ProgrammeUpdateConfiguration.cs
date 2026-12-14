using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class ProgrammeUpdateConfiguration : IEntityTypeConfiguration<ProgrammeUpdate>
{
    public void Configure(EntityTypeBuilder<ProgrammeUpdate> builder)
    {
        builder.ToTable("ProgrammeUpdates", "dbo", table =>
        {
            table.HasCheckConstraint("CK_ProgrammeUpdates_Title", "(LEN(LTRIM(RTRIM([Title]))) > 0)");
            table.HasCheckConstraint("CK_ProgrammeUpdates_UpdateType", "([UpdateType] IN (1, 2))");
            table.HasCheckConstraint("CK_ProgrammeUpdates_PublishedAt", "([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProgrammeUpdates").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.ProgrammeId).HasColumnType("int").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.Title).HasColumnType("nvarchar(200)").HasColumnOrder(2).IsRequired().IsUnicode().HasMaxLength(200);
        builder.Property(x => x.Content).HasColumnType("nvarchar(max)").HasColumnOrder(3).IsRequired().IsUnicode();
        builder.Property(x => x.UpdateType).HasColumnType("tinyint").HasColumnOrder(4).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_ProgrammeUpdates_UpdateType").ValueGeneratedNever();
        builder.Property(x => x.IsPublished).HasColumnType("bit").HasColumnOrder(5).IsRequired().HasDefaultValueSql("(0)", "DF_ProgrammeUpdates_IsPublished").ValueGeneratedNever();
        builder.Property(x => x.PublishedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(6).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.CreatedByUserId).HasColumnType("int").HasColumnOrder(7).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_ProgrammeUpdates_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(9).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(10).IsRequired().IsRowVersion();

        builder.HasOne(x => x.Programme).WithMany().HasForeignKey(x => x.ProgrammeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ProgrammeUpdates_ProgrammeId");

        builder.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ProgrammeUpdates_CreatedByUserId");

        builder.HasIndex(x => new { x.ProgrammeId, x.IsPublished, x.PublishedAtUtc, x.Id }, "IX_ProgrammeUpdates_ProgrammeId_Publication").IsDescending(false, false, true, true);
    }
}
