using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class QueryReplyConfiguration : IEntityTypeConfiguration<QueryReply>
{
    public void Configure(EntityTypeBuilder<QueryReply> builder)
    {
        builder.ToTable("QueryReplies", "dbo", table =>
        {
            table.HasCheckConstraint("CK_QueryReplies_Content", "(LEN(LTRIM(RTRIM([Content]))) > 0)");
        });
        builder.HasKey(x => x.Id).HasName("PK_QueryReplies").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.QueryId).HasColumnType("int").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.SenderUserId).HasColumnType("int").HasColumnOrder(2).IsRequired();
        builder.Property(x => x.Content).HasColumnType("nvarchar(4000)").HasColumnOrder(3).IsRequired().IsUnicode().HasMaxLength(4000);
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(4).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_QueryReplies_CreatedAtUtc");

        builder.HasOne(x => x.Query).WithMany().HasForeignKey(x => x.QueryId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_QueryReplies_QueryId");

        builder.HasOne(x => x.SenderUser).WithMany().HasForeignKey(x => x.SenderUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_QueryReplies_SenderUserId");

        builder.HasIndex(x => new { x.QueryId, x.CreatedAtUtc, x.Id }, "IX_QueryReplies_QueryId_CreatedAtUtc");
    }
}
