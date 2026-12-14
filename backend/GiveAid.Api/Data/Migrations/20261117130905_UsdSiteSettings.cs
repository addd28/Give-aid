using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiveAid.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class UsdSiteSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SiteSettings_Currency",
                schema: "dbo",
                table: "SiteSettings");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SiteSettings_Currency",
                schema: "dbo",
                table: "SiteSettings",
                sql: "([DefaultCurrency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SiteSettings_Currency",
                schema: "dbo",
                table: "SiteSettings");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SiteSettings_Currency",
                schema: "dbo",
                table: "SiteSettings",
                sql: "([DefaultCurrency] COLLATE Latin1_General_100_BIN2 = 'VND')");
        }
    }
}
