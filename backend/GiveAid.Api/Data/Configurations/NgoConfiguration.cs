using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class NgoConfiguration : IEntityTypeConfiguration<Ngo>
{
    public void Configure(EntityTypeBuilder<Ngo> builder)
    {
        builder.ToTable("Ngos", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Ngos_Name", "(LEN(LTRIM(RTRIM([Name]))) > 0)");
            table.HasCheckConstraint("CK_Ngos_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_Ngos").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.Name).HasColumnType("nvarchar(150)").HasColumnOrder(1).IsRequired().IsUnicode().HasMaxLength(150);
        builder.Property(x => x.Slug).HasColumnType("varchar(160)").HasColumnOrder(2).IsRequired().IsUnicode(false).HasMaxLength(160);
        builder.Property(x => x.Description).HasColumnType("nvarchar(max)").HasColumnOrder(3).IsRequired(false).IsUnicode();
        builder.Property(x => x.LogoUrl).HasColumnType("nvarchar(500)").HasColumnOrder(4).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.Email).HasColumnType("nvarchar(254)").HasColumnOrder(5).IsRequired(false).IsUnicode().HasMaxLength(254);
        builder.Property(x => x.Phone).HasColumnType("varchar(25)").HasColumnOrder(6).IsRequired(false).IsUnicode(false).HasMaxLength(25);
        builder.Property(x => x.Address).HasColumnType("nvarchar(300)").HasColumnOrder(7).IsRequired(false).IsUnicode().HasMaxLength(300);
        builder.Property(x => x.WebsiteUrl).HasColumnType("nvarchar(500)").HasColumnOrder(8).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.IsActive).HasColumnType("bit").HasColumnOrder(9).IsRequired().HasDefaultValueSql("(1)", "DF_Ngos_IsActive").ValueGeneratedNever();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(10).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Ngos_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(11).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);

        builder.HasIndex(x => x.Slug, "UX_Ngos_Slug").IsUnique();
    }
}
