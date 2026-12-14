using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class ContentPageConfiguration : IEntityTypeConfiguration<ContentPage>
{
    public void Configure(EntityTypeBuilder<ContentPage> builder)
    {
        builder.ToTable("ContentPages", "dbo", table =>
        {
            table.HasCheckConstraint("CK_ContentPages_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
            table.HasCheckConstraint("CK_ContentPages_Title", "(LEN(LTRIM(RTRIM([Title]))) > 0)");
            table.HasCheckConstraint("CK_ContentPages_PublishedAt", "([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_ContentPages").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.Slug).HasColumnType("varchar(160)").HasColumnOrder(1).IsRequired().IsUnicode(false).HasMaxLength(160);
        builder.Property(x => x.Title).HasColumnType("nvarchar(200)").HasColumnOrder(2).IsRequired().IsUnicode().HasMaxLength(200);
        builder.Property(x => x.Body).HasColumnType("nvarchar(max)").HasColumnOrder(3).IsRequired().IsUnicode();
        builder.Property(x => x.IsPublished).HasColumnType("bit").HasColumnOrder(4).IsRequired().HasDefaultValueSql("(0)", "DF_ContentPages_IsPublished").ValueGeneratedNever();
        builder.Property(x => x.PublishedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(5).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.UpdatedByUserId).HasColumnType("int").HasColumnOrder(6).IsRequired(false);
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(7).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_ContentPages_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(9).IsRequired().IsRowVersion();

        builder.HasOne(x => x.UpdatedByUser).WithMany().HasForeignKey(x => x.UpdatedByUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ContentPages_UpdatedByUserId");

        builder.HasIndex(x => x.Slug, "UX_ContentPages_Slug").IsUnique();
    }
}
