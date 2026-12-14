using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;
public sealed class ArticleImageConfiguration : IEntityTypeConfiguration<ArticleImage>
{
    public void Configure(EntityTypeBuilder<ArticleImage> b)
    {
        b.ToTable("ArticleImages"); b.HasKey(x=>x.Id);
        b.Property(x=>x.ImageUrl).HasMaxLength(100).IsUnicode(false);
        b.Property(x=>x.CreatedAtUtc).HasColumnType("datetime2(3)").HasConversion(UtcDateTimeConverter.Instance);
        b.HasIndex(x=>x.ImageUrl).IsUnique(); b.HasIndex(x=>x.ProgrammeId);
        b.HasOne(x=>x.Programme).WithMany().HasForeignKey(x=>x.ProgrammeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.UploadedByUserId).OnDelete(DeleteBehavior.NoAction);
    }
}
