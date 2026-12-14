using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class CauseConfiguration : IEntityTypeConfiguration<Cause>
{
    public void Configure(EntityTypeBuilder<Cause> builder)
    {
        builder.ToTable("Causes", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Causes_Name", "(LEN(LTRIM(RTRIM([Name]))) > 0)");
            table.HasCheckConstraint("CK_Causes_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
            table.HasCheckConstraint("CK_Causes_DisplayOrder", "([DisplayOrder] >= 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_Causes").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.Name).HasColumnType("nvarchar(100)").HasColumnOrder(1).IsRequired().IsUnicode().HasMaxLength(100);
        builder.Property(x => x.Slug).HasColumnType("varchar(120)").HasColumnOrder(2).IsRequired().IsUnicode(false).HasMaxLength(120);
        builder.Property(x => x.Description).HasColumnType("nvarchar(1000)").HasColumnOrder(3).IsRequired(false).IsUnicode().HasMaxLength(1000);
        builder.Property(x => x.ImageUrl).HasColumnType("nvarchar(500)").HasColumnOrder(4).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.DisplayOrder).HasColumnType("int").HasColumnOrder(5).IsRequired().HasDefaultValueSql("(0)", "DF_Causes_DisplayOrder");
        builder.Property(x => x.IsActive).HasColumnType("bit").HasColumnOrder(6).IsRequired().HasDefaultValueSql("(1)", "DF_Causes_IsActive").ValueGeneratedNever();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(7).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Causes_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);

        builder.HasIndex(x => x.Slug, "UX_Causes_Slug").IsUnique();
    }
}
