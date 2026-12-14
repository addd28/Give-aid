using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class SiteSettingConfiguration : IEntityTypeConfiguration<SiteSetting>
{
    public void Configure(EntityTypeBuilder<SiteSetting> builder)
    {
        builder.ToTable("SiteSettings", "dbo", table =>
        {
            table.HasCheckConstraint("CK_SiteSettings_Singleton", "([Id] = 1)");
            table.HasCheckConstraint("CK_SiteSettings_SiteName", "(LEN(LTRIM(RTRIM([SiteName]))) > 0)");
            table.HasCheckConstraint("CK_SiteSettings_ContactEmail", "(LEN(LTRIM(RTRIM([ContactEmail]))) > 0)");
            table.HasCheckConstraint("CK_SiteSettings_Currency", "([DefaultCurrency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");
        });
        builder.HasKey(x => x.Id).HasName("PK_SiteSettings").IsClustered();

        builder.Property(x => x.Id).HasColumnType("tinyint").HasColumnOrder(0).IsRequired().HasDefaultValueSql("(1)", "DF_SiteSettings_Id").ValueGeneratedNever();
        builder.Property(x => x.SiteName).HasColumnType("nvarchar(150)").HasColumnOrder(1).IsRequired().IsUnicode().HasMaxLength(150);
        builder.Property(x => x.LogoUrl).HasColumnType("nvarchar(500)").HasColumnOrder(2).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.ContactEmail).HasColumnType("nvarchar(254)").HasColumnOrder(3).IsRequired().IsUnicode().HasMaxLength(254);
        builder.Property(x => x.Phone).HasColumnType("varchar(25)").HasColumnOrder(4).IsRequired(false).IsUnicode(false).HasMaxLength(25);
        builder.Property(x => x.Address).HasColumnType("nvarchar(300)").HasColumnOrder(5).IsRequired(false).IsUnicode().HasMaxLength(300);
        builder.Property(x => x.ContactContent).HasColumnType("nvarchar(2000)").HasColumnOrder(6).IsRequired(false).IsUnicode().HasMaxLength(2000);
        builder.Property(x => x.DefaultCurrency).HasColumnType("char(3)").HasColumnOrder(7).IsRequired().IsUnicode(false).HasMaxLength(3).IsFixedLength().HasDefaultValueSql("('VND')", "DF_SiteSettings_DefaultCurrency");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_SiteSettings_UpdatedAtUtc");
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(9).IsRequired().IsRowVersion();
    }
}
