using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GiveAid.Api.Data.Configurations;

public sealed class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.ToTable("Invitations", "dbo", table =>
        {
            table.HasCheckConstraint("CK_Invitations_SendStatus", "([SendStatus] IN (1, 2, 3, 4))");
            table.HasCheckConstraint("CK_Invitations_RecipientEmail", "(LEN(LTRIM(RTRIM([RecipientEmail]))) > 0)");
            table.HasCheckConstraint("CK_Invitations_AttemptCount", "([AttemptCount] >= 0)");
            table.HasCheckConstraint("CK_Invitations_SentAt", "([SendStatus] <> 3 OR [SentAtUtc] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_Invitations").IsClustered();

        builder.Property(x => x.Id).HasColumnType("int").HasColumnOrder(0).IsRequired().UseIdentityColumn();
        builder.Property(x => x.SenderUserId).HasColumnType("int").HasColumnOrder(1).IsRequired();
        builder.Property(x => x.RecipientEmail).HasColumnType("nvarchar(254)").HasColumnOrder(2).IsRequired().IsUnicode().HasMaxLength(254);
        builder.Property(x => x.ProgrammeId).HasColumnType("int").HasColumnOrder(3).IsRequired(false);
        builder.Property(x => x.Message).HasColumnType("nvarchar(1000)").HasColumnOrder(4).IsRequired(false).IsUnicode().HasMaxLength(1000);
        builder.Property(x => x.SendStatus).HasColumnType("tinyint").HasColumnOrder(5).IsRequired().HasConversion<byte>().HasDefaultValueSql("(1)", "DF_Invitations_SendStatus").ValueGeneratedNever();
        builder.Property(x => x.AttemptCount).HasColumnType("int").HasColumnOrder(6).IsRequired().HasDefaultValueSql("(0)", "DF_Invitations_AttemptCount");
        builder.Property(x => x.LastError).HasColumnType("nvarchar(500)").HasColumnOrder(7).IsRequired(false).IsUnicode().HasMaxLength(500);
        builder.Property(x => x.NextAttemptAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(8).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.SentAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(9).IsRequired(false).HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance);
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").HasColumnOrder(10).IsRequired().HasPrecision(3).HasConversion(UtcDateTimeConverter.Instance).HasDefaultValueSql("(SYSUTCDATETIME())", "DF_Invitations_CreatedAtUtc");

        builder.HasOne(x => x.SenderUser).WithMany().HasForeignKey(x => x.SenderUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Invitations_SenderUserId");

        builder.HasOne(x => x.Programme).WithMany().HasForeignKey(x => x.ProgrammeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Invitations_ProgrammeId");

        builder.HasIndex(x => new { x.SenderUserId, x.CreatedAtUtc, x.Id }, "IX_Invitations_SenderUserId_CreatedAtUtc").IsDescending(false, true, true);

        builder.HasIndex(x => new { x.SendStatus, x.NextAttemptAtUtc, x.Id }, "IX_Invitations_SendStatus_NextAttemptAtUtc");
    }
}
