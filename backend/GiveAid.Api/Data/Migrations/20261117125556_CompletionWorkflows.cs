using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiveAid.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompletionWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Programmes_Currency",
                schema: "dbo",
                table: "Programmes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentTransactions_Currency",
                schema: "dbo",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_Currency",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_Target",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.AddColumn<int>(
                name: "PaymentRecipientId",
                schema: "dbo",
                table: "Programmes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PayPalOrderId",
                schema: "dbo",
                table: "PaymentTransactions",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProviderFee",
                schema: "dbo",
                table: "PaymentTransactions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsGiveAidSupport",
                schema: "dbo",
                table: "Donations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RecipientConfigurationKey",
                schema: "dbo",
                table: "Donations",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientMerchantId",
                schema: "dbo",
                table: "Donations",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientName",
                schema: "dbo",
                table: "Donations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CampaignPartners",
                schema: "dbo",
                columns: table => new
                {
                    ProgrammeId = table.Column<int>(type: "int", nullable: false),
                    PartnerId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    LogoUseApproved = table.Column<bool>(type: "bit", nullable: false),
                    Evidence = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignPartners", x => new { x.ProgrammeId, x.PartnerId });
                    table.ForeignKey(
                        name: "FK_CampaignPartners_Partners_PartnerId",
                        column: x => x.PartnerId,
                        principalSchema: "dbo",
                        principalTable: "Partners",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CampaignPartners_Programmes_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FundEntries",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    ReportedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsReconciled = table.Column<bool>(type: "bit", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    DocumentKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    PublicDocumentKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DocumentPublicApproved = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FundEntries", x => x.Id);
                    table.CheckConstraint("CK_FundEntries_Currency", "[Currency] IN ('USD','VND')");
                    table.CheckConstraint("CK_FundEntries_KindAmount", "([Kind]='Expense' AND [Amount]>0) OR ([Kind]='CampaignUpdate' AND [Amount]=0)");
                    table.CheckConstraint("CK_FundEntries_Public", "[IsPublished]=0 OR [IsReconciled]=1");
                    table.ForeignKey(
                        name: "FK_FundEntries_Programmes_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FundEntries_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PaymentRecipients",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ConfigurationKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    MerchantId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NgoId = table.Column<int>(type: "int", nullable: true),
                    IsGiveAid = table.Column<bool>(type: "bit", nullable: false),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentRecipients_Ngos_NgoId",
                        column: x => x.NgoId,
                        principalSchema: "dbo",
                        principalTable: "Ngos",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "VolunteerOpportunities",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    Requirements = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TimeCommitment = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DeadlineUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VolunteerOpportunities", x => x.Id);
                    table.CheckConstraint("CK_VolunteerOpportunity_Status", "[Status] IN ('Draft','Published','Closed')");
                    table.ForeignKey(
                        name: "FK_VolunteerOpportunities_Programmes_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VolunteerOpportunities_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "VolunteerApplications",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OpportunityId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    Motivation = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CvKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    InternalNotes = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ReviewedByUserId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VolunteerApplications", x => x.Id);
                    table.CheckConstraint("CK_VolunteerApplication_Status", "[Status] IN ('Submitted','Screened','InterviewScheduled','Accepted','Rejected')");
                    table.ForeignKey(
                        name: "FK_VolunteerApplications_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VolunteerApplications_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VolunteerApplications_VolunteerOpportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "dbo",
                        principalTable: "VolunteerOpportunities",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InterviewSchedules",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    StartsAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Contact = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    EmailStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    EmailLeaseUntilUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    EmailError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewSchedules", x => x.Id);
                    table.CheckConstraint("CK_Interview_EmailStatus", "[EmailStatus] IN ('Pending','Sending','Sent','Failed')");
                    table.ForeignKey(
                        name: "FK_InterviewSchedules_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InterviewSchedules_VolunteerApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "dbo",
                        principalTable: "VolunteerApplications",
                        principalColumn: "Id");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Programmes_Currency",
                schema: "dbo",
                table: "Programmes",
                sql: "([Currency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PayPalOrderId",
                schema: "dbo",
                table: "PaymentTransactions",
                column: "PayPalOrderId",
                unique: true,
                filter: "[PayPalOrderId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentTransactions_Currency",
                schema: "dbo",
                table: "PaymentTransactions",
                sql: "([Currency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_Currency",
                schema: "dbo",
                table: "Donations",
                sql: "([Currency] COLLATE Latin1_General_100_BIN2 IN ('VND','USD'))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_Target",
                schema: "dbo",
                table: "Donations",
                sql: "([IsGiveAidSupport]=1 AND [ProgrammeId] IS NULL AND [GeneralCauseId] IS NULL) OR ([IsGiveAidSupport]=0 AND (([ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL) OR ([ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL)))");

            migrationBuilder.CreateIndex(
                name: "IX_FundEntries_ProgrammeId_OccurredAtUtc",
                schema: "dbo",
                table: "FundEntries",
                columns: new[] { "ProgrammeId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewSchedules_ApplicationId",
                schema: "dbo",
                table: "InterviewSchedules",
                column: "ApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRecipients_ConfigurationKey",
                schema: "dbo",
                table: "PaymentRecipients",
                column: "ConfigurationKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRecipients_IsGiveAid",
                schema: "dbo",
                table: "PaymentRecipients",
                column: "IsGiveAid",
                unique: true,
                filter: "[IsGiveAid] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_VolunteerApplications_OpportunityId_UserId",
                schema: "dbo",
                table: "VolunteerApplications",
                columns: new[] { "OpportunityId", "UserId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Programmes_PaymentRecipients_PaymentRecipientId",
                schema: "dbo",
                table: "Programmes",
                column: "PaymentRecipientId",
                principalSchema: "dbo",
                principalTable: "PaymentRecipients",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Programmes_PaymentRecipients_PaymentRecipientId",
                schema: "dbo",
                table: "Programmes");

            migrationBuilder.DropTable(
                name: "CampaignPartners",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "FundEntries",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "InterviewSchedules",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PaymentRecipients",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "VolunteerApplications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "VolunteerOpportunities",
                schema: "dbo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Programmes_Currency",
                schema: "dbo",
                table: "Programmes");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_PayPalOrderId",
                schema: "dbo",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentTransactions_Currency",
                schema: "dbo",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_Currency",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_Target",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "PaymentRecipientId",
                schema: "dbo",
                table: "Programmes");

            migrationBuilder.DropColumn(
                name: "PayPalOrderId",
                schema: "dbo",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "ProviderFee",
                schema: "dbo",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "IsGiveAidSupport",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "RecipientConfigurationKey",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "RecipientMerchantId",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "RecipientName",
                schema: "dbo",
                table: "Donations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Programmes_Currency",
                schema: "dbo",
                table: "Programmes",
                sql: "([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentTransactions_Currency",
                schema: "dbo",
                table: "PaymentTransactions",
                sql: "([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_Currency",
                schema: "dbo",
                table: "Donations",
                sql: "([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_Target",
                schema: "dbo",
                table: "Donations",
                sql: "((\n                [ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL\n            ) OR (\n                [ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL\n            ))");
        }
    }
}
