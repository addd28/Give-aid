using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Users_Role", "([Role] IN (1, 2))");
            table.HasCheckConstraint("CK_Users_FullName", "(LEN(LTRIM(RTRIM([FullName]))) > 0)");
            table.HasCheckConstraint("CK_Users_Email", "(LEN(LTRIM(RTRIM([Email]))) > 0 AND LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0)");
            table.HasCheckConstraint("CK_Users_PasswordHash", "(LEN(LTRIM(RTRIM([PasswordHash]))) > 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_Users").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.FullName).HasColumnType("nvarchar(150)").HasColumnOrder(1).IsRequired().IsUnicode().HasMaxLength(150);
        builder.Property(x => x.Email).HasColumnType("nvarchar(254)").HasColumnOrder(2).IsRequired().IsUnicode().HasMaxLength(254);
        builder.Property(x => x.NormalizedEmail).HasColumnType("nvarchar(254)").HasColumnOrder(3).IsRequired().IsUnicode().HasMaxLength(254);
        builder.Property(x => x.PasswordHash).HasColumnType("varchar(512)").HasColumnOrder(4).IsRequired().IsUnicode(false).HasMaxLength(512);
        builder.Property(x => x.Phone).HasColumnType("varchar(25)").HasColumnOrder(5).IsRequired(false).IsUnicode(false).HasMaxLength(25);
        builder.Property(x => x.Occupation).HasColumnType("nvarchar(100)").HasColumnOrder(6).IsRequired(false).IsUnicode().HasMaxLength(100);
        builder.Property(x => x.OrganizationName).HasColumnType("nvarchar(150)").HasColumnOrder(7).IsRequired(false).IsUnicode().HasMaxLength(150);
        builder.Property(x => x.Role).HasColumnType("tinyint").HasColumnOrder(8).IsRequired().HasConversion<byte>().HasDefaultValueSql("(2)", "DF_Users_Role").ValueGeneratedNever();
        builder.Property(x => x.IsActive).HasColumnType("bit").HasColumnOrder(9).IsRequired().HasDefaultValueSql("(1)", "DF_Users_IsActive").ValueGeneratedNever();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(10).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Users_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(11).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.RowVersion).HasColumnType("rowversion").HasColumnOrder(12).IsRequired().IsRowVersion();

        builder.HasIndex(x => x.NormalizedEmail, "UX_Users_NormalizedEmail").IsUnique();
    }
}
