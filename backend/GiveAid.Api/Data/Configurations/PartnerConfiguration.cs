using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class PartnerConfiguration : IEntityTypeConfiguration<Partner>
{
    public void Configure(EntityTypeBuilder<Partner> builder)
    {
        builder.ToTable("Partners", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Partners_Name", "(LEN(LTRIM(RTRIM([Name]))) > 0)");
            table.HasCheckConstraint("CK_Partners_DisplayOrder", "([DisplayOrder] >= 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_Partners").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.Name).HasColumnType("nvarchar(150)").HasColumnOrder(1).IsRequired().IsUnicode().HasMaxLength(150);
        builder.Property(x => x.LogoUrl).HasColumnType("nvarchar(500)").HasColumnOrder(2).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.WebsiteUrl).HasColumnType("nvarchar(500)").HasColumnOrder(3).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.ContactEmail).HasMaxLength(254);
        builder.Property(x => x.Description).HasColumnType("nvarchar(1000)").HasColumnOrder(4).IsRequired(false).IsUnicode().HasMaxLength(1000);
        builder.Property(x => x.DisplayOrder).HasColumnType("int").HasColumnOrder(5).IsRequired().HasDefaultValueSql("(0)", "DF_Partners_DisplayOrder");
        builder.Property(x => x.IsActive).HasColumnType("bit").HasColumnOrder(6).IsRequired().HasDefaultValueSql("(1)", "DF_Partners_IsActive").ValueGeneratedNever();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(7).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Partners_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
    }
}
