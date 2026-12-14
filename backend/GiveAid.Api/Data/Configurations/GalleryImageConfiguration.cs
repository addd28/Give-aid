using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class GalleryImageConfiguration : IEntityTypeConfiguration<GalleryImage>
{
    public void Configure(EntityTypeBuilder<GalleryImage> builder)
    {
        builder.ToTable("GalleryImages", "dbo", table =>
        {
            table.HasCheckConstraint("CK_GalleryImages_Owner", "((\n                [ProgrammeId] IS NOT NULL AND [ProgrammeUpdateId] IS NULL\n            ) OR (\n                [ProgrammeId] IS NULL AND [ProgrammeUpdateId] IS NOT NULL\n            ))");
            table.HasCheckConstraint("CK_GalleryImages_ImageUrl", "(LEN(LTRIM(RTRIM([ImageUrl]))) > 0)");
            table.HasCheckConstraint("CK_GalleryImages_DisplayOrder", "([DisplayOrder] >= 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_GalleryImages").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.ProgrammeId).HasColumnType("int").HasColumnOrder(1).IsRequired(false);
        builder.Property(x => x.ProgrammeUpdateId).HasColumnType("int").HasColumnOrder(2).IsRequired(false);
        builder.Property(x => x.ImageUrl).HasColumnType("nvarchar(500)").HasColumnOrder(3).IsRequired().IsUnicode().HasMaxLength(500);
        builder.Property(x => x.Caption).HasColumnType("nvarchar(300)").HasColumnOrder(4).IsRequired(false).IsUnicode().HasMaxLength(300);
        builder.Property(x => x.DisplayOrder).HasColumnType("int").HasColumnOrder(5).IsRequired().HasDefaultValueSql("(0)", "DF_GalleryImages_DisplayOrder");
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(6).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_GalleryImages_CreatedAtUtc");

        builder.HasOne(x => x.ProgrammeUpdate).WithMany().HasForeignKey(x => x.ProgrammeUpdateId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_GalleryImages_ProgrammeUpdateId");

        builder.HasOne(x => x.Programme).WithMany().HasForeignKey(x => x.ProgrammeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_GalleryImages_ProgrammeId");

        builder.HasIndex(x => new { x.ProgrammeId, x.DisplayOrder, x.Id }, "IX_GalleryImages_ProgrammeId_DisplayOrder").HasFilter("[ProgrammeId] IS NOT NULL");

        builder.HasIndex(x => new { x.ProgrammeUpdateId, x.DisplayOrder, x.Id }, "IX_GalleryImages_ProgrammeUpdateId_DisplayOrder").HasFilter("[ProgrammeUpdateId] IS NOT NULL");
    }
}
