using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiveAid.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CampaignSandboxTests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCampaignSandboxTest",
                schema: "dbo",
                table: "Donations",
                type: "bit",
                nullable: false,
                defaultValue: false)
                .Annotation("Relational:DefaultConstraintName", "DF_Donations_IsCampaignSandboxTest");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_CampaignSandboxTest",
                schema: "dbo",
                table: "Donations",
                sql: "([IsCampaignSandboxTest] = 0 OR ([ProgrammeId] IS NOT NULL AND [Currency] = 'USD' AND [RecipientConfigurationKey] IS NOT NULL AND [RecipientMerchantId] IS NOT NULL))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_CampaignSandboxTest",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "IsCampaignSandboxTest",
                schema: "dbo",
                table: "Donations")
                .Annotation("Relational:DefaultConstraintName", "DF_Donations_IsCampaignSandboxTest");
        }
    }
}
