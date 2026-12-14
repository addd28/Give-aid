using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiveAid.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuestDonations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Donations_UserId_IdempotencyKey",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                schema: "dbo",
                table: "Donations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "DonorEmail",
                schema: "dbo",
                table: "Donations",
                type: "nvarchar(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DonorName",
                schema: "dbo",
                table: "Donations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            // Preserve every existing donation and take the donor snapshot before
            // making the new columns required. No fake account or migration baseline.
            migrationBuilder.Sql("""
                UPDATE d SET DonorName=u.FullName, DonorEmail=u.Email
                FROM dbo.Donations d INNER JOIN dbo.Users u ON u.Id=d.UserId;
                IF EXISTS (SELECT 1 FROM dbo.Donations WHERE DonorName IS NULL OR DonorEmail IS NULL
                    OR LEN(LTRIM(RTRIM(DonorName)))=0 OR LEN(LTRIM(RTRIM(DonorEmail)))=0)
                    THROW 51000,'Donor backfill could not be completed. Migration rolled back.',1;
                """);
            migrationBuilder.AlterColumn<string>(name: "DonorName", schema: "dbo", table: "Donations",
                type: "nvarchar(150)", maxLength: 150, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(150)", oldMaxLength: 150, oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "DonorEmail", schema: "dbo", table: "Donations",
                type: "nvarchar(254)", maxLength: 254, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(254)", oldMaxLength: 254, oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GuestAccessExpiresAtUtc",
                schema: "dbo",
                table: "Donations",
                type: "datetime2(3)",
                precision: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestAccessTokenHash",
                schema: "dbo",
                table: "Donations",
                type: "char(64)",
                unicode: false,
                fixedLength: true,
                maxLength: 64,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<string>(
                name: "GuestCheckoutHash",
                schema: "dbo",
                table: "Donations",
                type: "char(64)",
                unicode: false,
                fixedLength: true,
                maxLength: 64,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReceiptEmailLeaseUntilUtc",
                schema: "dbo",
                table: "Donations",
                type: "datetime2(3)",
                precision: 3,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReceiptEmailSentAtUtc",
                schema: "dbo",
                table: "Donations",
                type: "datetime2(3)",
                precision: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptEmailStatus",
                schema: "dbo",
                table: "Donations",
                type: "varchar(16)",
                unicode: false,
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_Donations_GuestCheckout_IdempotencyKey",
                schema: "dbo",
                table: "Donations",
                columns: new[] { "GuestCheckoutHash", "IdempotencyKey" },
                unique: true,
                filter: "[GuestCheckoutHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Donations_UserId_IdempotencyKey",
                schema: "dbo",
                table: "Donations",
                columns: new[] { "UserId", "IdempotencyKey" },
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_DonorSnapshot",
                schema: "dbo",
                table: "Donations",
                sql: "(LEN(LTRIM(RTRIM([DonorName]))) > 0 AND LEN(LTRIM(RTRIM([DonorEmail]))) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_GuestAccess",
                schema: "dbo",
                table: "Donations",
                sql: "(([UserId] IS NOT NULL AND [GuestCheckoutHash] IS NULL AND [GuestAccessTokenHash] IS NULL AND [GuestAccessExpiresAtUtc] IS NULL) OR ([UserId] IS NULL AND [GuestCheckoutHash] IS NOT NULL AND [GuestAccessTokenHash] IS NOT NULL AND [GuestAccessExpiresAtUtc] IS NOT NULL AND [GuestAccessExpiresAtUtc] > [CreatedAtUtc]))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_GuestHashes",
                schema: "dbo",
                table: "Donations",
                sql: "(([GuestCheckoutHash] IS NULL OR (LEN([GuestCheckoutHash]) = 64 AND [GuestCheckoutHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-F]%')) AND ([GuestAccessTokenHash] IS NULL OR (LEN([GuestAccessTokenHash]) = 64 AND [GuestAccessTokenHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-F]%')))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_ReceiptEmail",
                schema: "dbo",
                table: "Donations",
                sql: "([ReceiptEmailStatus] IS NULL OR [ReceiptEmailStatus] IN ('Pending','Sending','Sent','Failed'))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Guest donor snapshots cannot be removed automatically. Review a backup/forward migration instead.");
        }
    }
}
