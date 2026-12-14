using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers", "dbo", table =>
        {
            table.HasCheckConstraint("CK_TeamMembers_FullName", "(LEN(LTRIM(RTRIM([FullName]))) > 0)");
            table.HasCheckConstraint("CK_TeamMembers_DisplayOrder", "([DisplayOrder] >= 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_TeamMembers").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.FullName).HasColumnType("nvarchar(150)").HasColumnOrder(1).IsRequired().IsUnicode().HasMaxLength(150);
        builder.Property(x => x.Position).HasColumnType("nvarchar(100)").HasColumnOrder(2).IsRequired().IsUnicode().HasMaxLength(100);
        builder.Property(x => x.Bio).HasColumnType("nvarchar(2000)").HasColumnOrder(3).IsRequired(false).IsUnicode().HasMaxLength(2000);
        builder.Property(x => x.PhotoUrl).HasColumnType("nvarchar(500)").HasColumnOrder(4).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.DisplayOrder).HasColumnType("int").HasColumnOrder(5).IsRequired().HasDefaultValueSql("(0)", "DF_TeamMembers_DisplayOrder");
        builder.Property(x => x.IsActive).HasColumnType("bit").HasColumnOrder(6).IsRequired().HasDefaultValueSql("(1)", "DF_TeamMembers_IsActive").ValueGeneratedNever();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(7).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_TeamMembers_CreatedAtUtc");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
    }
}
