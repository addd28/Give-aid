using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiveAid.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompleteProjectWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Interview_EmailStatus",
                schema: "dbo",
                table: "InterviewSchedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FundEntries_KindAmount",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.AddColumn<bool>(
                name: "ProjectScopedAdmin",
                schema: "dbo",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "CollectOnBehalf",
                schema: "dbo",
                table: "Programmes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                schema: "dbo",
                table: "InterviewSchedules",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCancelled",
                schema: "dbo",
                table: "InterviewSchedules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CorrectionReason",
                schema: "dbo",
                table: "FundEntries",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                schema: "dbo",
                table: "FundEntries",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAtUtc",
                schema: "dbo",
                table: "FundEntries",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PublishedByUserId",
                schema: "dbo",
                table: "FundEntries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReconciledAtUtc",
                schema: "dbo",
                table: "FundEntries",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReconciledByUserId",
                schema: "dbo",
                table: "FundEntries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewStage",
                schema: "dbo",
                table: "FundEntries",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EditorialPostId",
                schema: "dbo",
                table: "ArticleImages",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApplicationReviewEvents",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationReviewEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationReviewEvents_VolunteerApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "dbo",
                        principalTable: "VolunteerApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EditorialPosts",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    OpeningId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    DraftJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PublishedJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PublishedTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HasUnpublishedChanges = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EditorialPosts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EditorialPosts_Programmes_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EditorialPosts_VolunteerOpportunities_OpeningId",
                        column: x => x.OpeningId,
                        principalSchema: "dbo",
                        principalTable: "VolunteerOpportunities",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FundEntryRevisions",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FundEntryId = table.Column<int>(type: "int", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PreviousJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FundEntryRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FundEntryRevisions_FundEntries_FundEntryId",
                        column: x => x.FundEntryId,
                        principalSchema: "dbo",
                        principalTable: "FundEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GmailConnections",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Mailbox = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    ProtectedRefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConnectedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PendingStateHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    PendingStateExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GmailConnections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InterviewNotifications",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    LeaseUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterviewNotifications_VolunteerApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "dbo",
                        principalTable: "VolunteerApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PaymentAdjustments",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentTransactionId = table.Column<long>(type: "bigint", nullable: false),
                    ProviderReference = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAdjustments", x => x.Id);
                    table.CheckConstraint("CK_PaymentAdjustment_Amount", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_PaymentAdjustments_PaymentTransactions_PaymentTransactionId",
                        column: x => x.PaymentTransactionId,
                        principalSchema: "dbo",
                        principalTable: "PaymentTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectAdminGrants",
                schema: "dbo",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ProgrammeId = table.Column<int>(type: "int", nullable: false),
                    Permissions = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectAdminGrants", x => new { x.UserId, x.ProgrammeId });
                    table.ForeignKey(
                        name: "FK_ProjectAdminGrants_Programmes_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectAdminGrants_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Interview_EmailStatus",
                schema: "dbo",
                table: "InterviewSchedules",
                sql: "[EmailStatus] IN ('Pending','Sending','Sent','Failed','NeedsReview')");

            migrationBuilder.Sql("""
                UPDATE [dbo].[InterviewSchedules]
                SET [EmailStatus] = 'NeedsReview'
                WHERE [EmailStatus] = 'Sending';

                INSERT INTO [dbo].[InterviewNotifications] ([ApplicationId], [Revision], [Kind], [Status])
                SELECT [ApplicationId], [Revision],
                    CASE WHEN [Revision] > 1 THEN 'Reschedule' ELSE 'Invitation' END,
                    [EmailStatus]
                FROM [dbo].[InterviewSchedules]
                WHERE [EmailStatus] IN ('Pending', 'Failed', 'NeedsReview');
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_FundEntries_KindAmount",
                schema: "dbo",
                table: "FundEntries",
                sql: "([Kind] IN ('Expense','Transfer') AND [Amount]>0) OR ([Kind]='CampaignUpdate' AND [Amount]=0)");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationReviewEvents_ApplicationId",
                schema: "dbo",
                table: "ApplicationReviewEvents",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_EditorialPosts_OpeningId",
                schema: "dbo",
                table: "EditorialPosts",
                column: "OpeningId",
                unique: true,
                filter: "[OpeningId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EditorialPosts_ProgrammeId_PublishedAtUtc",
                schema: "dbo",
                table: "EditorialPosts",
                columns: new[] { "ProgrammeId", "PublishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FundEntryRevisions_FundEntryId",
                schema: "dbo",
                table: "FundEntryRevisions",
                column: "FundEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewNotifications_ApplicationId_Revision_Kind",
                schema: "dbo",
                table: "InterviewNotifications",
                columns: new[] { "ApplicationId", "Revision", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InterviewNotifications_Status_Id",
                schema: "dbo",
                table: "InterviewNotifications",
                columns: new[] { "Status", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAdjustments_PaymentTransactionId",
                schema: "dbo",
                table: "PaymentAdjustments",
                column: "PaymentTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAdjustments_ProviderReference",
                schema: "dbo",
                table: "PaymentAdjustments",
                column: "ProviderReference",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ArticleImages_EditorialPosts_EditorialPostId",
                schema: "dbo",
                table: "ArticleImages",
                column: "EditorialPostId",
                principalSchema: "dbo",
                principalTable: "EditorialPosts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ArticleImages_EditorialPosts_EditorialPostId",
                schema: "dbo",
                table: "ArticleImages");

            migrationBuilder.DropTable(
                name: "ApplicationReviewEvents",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EditorialPosts",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "FundEntryRevisions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "GmailConnections",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "InterviewNotifications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PaymentAdjustments",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ProjectAdminGrants",
                schema: "dbo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Interview_EmailStatus",
                schema: "dbo",
                table: "InterviewSchedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FundEntries_KindAmount",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "ProjectScopedAdmin",
                schema: "dbo",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CollectOnBehalf",
                schema: "dbo",
                table: "Programmes");

            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                schema: "dbo",
                table: "InterviewSchedules");

            migrationBuilder.DropColumn(
                name: "IsCancelled",
                schema: "dbo",
                table: "InterviewSchedules");

            migrationBuilder.DropColumn(
                name: "CorrectionReason",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "Outcome",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "PublishedByUserId",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "ReconciledAtUtc",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "ReconciledByUserId",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "ReviewStage",
                schema: "dbo",
                table: "FundEntries");

            migrationBuilder.DropColumn(
                name: "EditorialPostId",
                schema: "dbo",
                table: "ArticleImages");

            migrationBuilder.Sql("UPDATE [dbo].[InterviewSchedules] SET [EmailStatus] = 'Failed' WHERE [EmailStatus] = 'NeedsReview';");
            migrationBuilder.AddCheckConstraint(
                name: "CK_Interview_EmailStatus",
                schema: "dbo",
                table: "InterviewSchedules",
                sql: "[EmailStatus] IN ('Pending','Sending','Sent','Failed')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FundEntries_KindAmount",
                schema: "dbo",
                table: "FundEntries",
                sql: "([Kind]='Expense' AND [Amount]>0) OR ([Kind]='CampaignUpdate' AND [Amount]=0)");
        }
    }
}
