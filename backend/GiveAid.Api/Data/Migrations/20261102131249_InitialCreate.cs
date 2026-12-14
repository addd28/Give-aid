using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GiveAid.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "Causes",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Causes_DisplayOrder"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Causes_IsActive"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Causes_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Causes", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Causes_DisplayOrder", "([DisplayOrder] >= 0)");
                    table.CheckConstraint("CK_Causes_Name", "(LEN(LTRIM(RTRIM([Name]))) > 0)");
                    table.CheckConstraint("CK_Causes_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
                });

            migrationBuilder.CreateTable(
                name: "Ngos",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Slug = table.Column<string>(type: "varchar(160)", unicode: false, maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Phone = table.Column<string>(type: "varchar(25)", unicode: false, maxLength: 25, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    WebsiteUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ngos_IsActive"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Ngos_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ngos", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Ngos_Name", "(LEN(LTRIM(RTRIM([Name]))) > 0)");
                    table.CheckConstraint("CK_Ngos_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
                });

            migrationBuilder.CreateTable(
                name: "Partners",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WebsiteUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Partners_DisplayOrder"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Partners_IsActive"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Partners_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Partners", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Partners_DisplayOrder", "([DisplayOrder] >= 0)");
                    table.CheckConstraint("CK_Partners_Name", "(LEN(LTRIM(RTRIM([Name]))) > 0)");
                });

            migrationBuilder.CreateTable(
                name: "SiteSettings",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_SiteSettings_Id"),
                    SiteName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ContactEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Phone = table.Column<string>(type: "varchar(25)", unicode: false, maxLength: 25, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ContactContent = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DefaultCurrency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false, defaultValueSql: "('VND')")
                        .Annotation("Relational:DefaultConstraintName", "DF_SiteSettings_DefaultCurrency"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_SiteSettings_UpdatedAtUtc"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteSettings", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_SiteSettings_ContactEmail", "(LEN(LTRIM(RTRIM([ContactEmail]))) > 0)");
                    table.CheckConstraint("CK_SiteSettings_Currency", "([DefaultCurrency] COLLATE Latin1_General_100_BIN2 = 'VND')");
                    table.CheckConstraint("CK_SiteSettings_Singleton", "([Id] = 1)");
                    table.CheckConstraint("CK_SiteSettings_SiteName", "(LEN(LTRIM(RTRIM([SiteName]))) > 0)");
                });

            migrationBuilder.CreateTable(
                name: "TeamMembers",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Position = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PhotoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_TeamMembers_DisplayOrder"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_TeamMembers_IsActive"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_TeamMembers_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamMembers", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_TeamMembers_DisplayOrder", "([DisplayOrder] >= 0)");
                    table.CheckConstraint("CK_TeamMembers_FullName", "(LEN(LTRIM(RTRIM([FullName]))) > 0)");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(512)", unicode: false, maxLength: 512, nullable: false),
                    Phone = table.Column<string>(type: "varchar(25)", unicode: false, maxLength: 25, nullable: true),
                    Occupation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OrganizationName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Role = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(2)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Users_Role"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Users_IsActive"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Users_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Users_Email", "(LEN(LTRIM(RTRIM([Email]))) > 0 AND LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0)");
                    table.CheckConstraint("CK_Users_FullName", "(LEN(LTRIM(RTRIM([FullName]))) > 0)");
                    table.CheckConstraint("CK_Users_PasswordHash", "(LEN(LTRIM(RTRIM([PasswordHash]))) > 0)");
                    table.CheckConstraint("CK_Users_Role", "([Role] IN (1, 2))");
                });

            migrationBuilder.CreateTable(
                name: "Programmes",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NgoId = table.Column<int>(type: "int", nullable: false),
                    CauseId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "varchar(220)", unicode: false, maxLength: 220, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CoverImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    StartsAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Programmes_Status"),
                    AcceptsDonations = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Programmes_AcceptsDonations"),
                    DonationOpensAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    DonationClosesAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    TargetAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false, defaultValueSql: "('VND')")
                        .Annotation("Relational:DefaultConstraintName", "DF_Programmes_Currency"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Programmes_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Programmes", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Programmes_Currency", "([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')");
                    table.CheckConstraint("CK_Programmes_Dates", "([EndsAtUtc] >= [StartsAtUtc])");
                    table.CheckConstraint("CK_Programmes_DonationWindow", "((\n                [DonationOpensAtUtc] IS NULL AND [DonationClosesAtUtc] IS NULL\n            ) OR (\n                [DonationOpensAtUtc] IS NOT NULL\n                AND [DonationClosesAtUtc] IS NOT NULL\n                AND [DonationClosesAtUtc] > [DonationOpensAtUtc]\n            ))");
                    table.CheckConstraint("CK_Programmes_FundraisingConfig", "([AcceptsDonations] = 0 OR (\n                [DonationOpensAtUtc] IS NOT NULL\n                AND [DonationClosesAtUtc] IS NOT NULL\n                AND [TargetAmount] IS NOT NULL AND [TargetAmount] > 0\n            ))");
                    table.CheckConstraint("CK_Programmes_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
                    table.CheckConstraint("CK_Programmes_Status", "([Status] IN (1, 2, 3, 4, 5))");
                    table.CheckConstraint("CK_Programmes_TargetAmount", "([TargetAmount] IS NULL OR [TargetAmount] > 0)");
                    table.CheckConstraint("CK_Programmes_Title", "(LEN(LTRIM(RTRIM([Title]))) > 0)");
                    table.ForeignKey(
                        name: "FK_Programmes_CauseId",
                        column: x => x.CauseId,
                        principalSchema: "dbo",
                        principalTable: "Causes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Programmes_NgoId",
                        column: x => x.NgoId,
                        principalSchema: "dbo",
                        principalTable: "Ngos",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ContentPages",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "varchar(160)", unicode: false, maxLength: 160, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_ContentPages_IsPublished"),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_ContentPages_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentPages", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_ContentPages_PublishedAt", "([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_ContentPages_Slug", "(LEN(LTRIM(RTRIM([Slug]))) > 0)");
                    table.CheckConstraint("CK_ContentPages_Title", "(LEN(LTRIM(RTRIM([Title]))) > 0)");
                    table.ForeignKey(
                        name: "FK_ContentPages_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupportQueries",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_SupportQueries_Status"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_SupportQueries_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportQueries", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_SupportQueries_Content", "(LEN(LTRIM(RTRIM([Content]))) > 0)");
                    table.CheckConstraint("CK_SupportQueries_Status", "([Status] IN (1, 2, 3, 4))");
                    table.CheckConstraint("CK_SupportQueries_Subject", "(LEN(LTRIM(RTRIM([Subject]))) > 0)");
                    table.ForeignKey(
                        name: "FK_SupportQueries_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Donations",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonationCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false, defaultValueSql: "(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))", collation: "Latin1_General_100_BIN2")
                        .Annotation("Relational:DefaultConstraintName", "DF_Donations_DonationCode"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    GeneralCauseId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false, defaultValueSql: "('VND')")
                        .Annotation("Relational:DefaultConstraintName", "DF_Donations_Currency"),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsAnonymous = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Donations_IsAnonymous"),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Donations_Status"),
                    IdempotencyKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    RequestHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Donations_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Donations", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Donations_Amount", "([Amount] > 0)");
                    table.CheckConstraint("CK_Donations_Code", "(LEN(LTRIM(RTRIM([DonationCode]))) > 0)");
                    table.CheckConstraint("CK_Donations_Currency", "([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')");
                    table.CheckConstraint("CK_Donations_Expiry", "([ExpiresAtUtc] IS NULL OR [ExpiresAtUtc] > [CreatedAtUtc])");
                    table.CheckConstraint("CK_Donations_IdempotencyKey", "(LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0)");
                    table.CheckConstraint("CK_Donations_PaidAt", "((\n                [Status] = 2 AND [PaidAtUtc] IS NOT NULL\n            ) OR (\n                [Status] <> 2 AND [PaidAtUtc] IS NULL\n            ))");
                    table.CheckConstraint("CK_Donations_PaidTime", "([PaidAtUtc] IS NULL OR [PaidAtUtc] >= [CreatedAtUtc])");
                    table.CheckConstraint("CK_Donations_RequestHash", "(LEN([RequestHash]) = 64 AND [RequestHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9A-Fa-f]%')");
                    table.CheckConstraint("CK_Donations_Status", "([Status] IN (1, 2, 3, 4))");
                    table.CheckConstraint("CK_Donations_Target", "((\n                [ProgrammeId] IS NOT NULL AND [GeneralCauseId] IS NULL\n            ) OR (\n                [ProgrammeId] IS NULL AND [GeneralCauseId] IS NOT NULL\n            ))");
                    table.ForeignKey(
                        name: "FK_Donations_GeneralCauseId",
                        column: x => x.GeneralCauseId,
                        principalSchema: "dbo",
                        principalTable: "Causes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Donations_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Donations_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Invitations",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SenderUserId = table.Column<int>(type: "int", nullable: false),
                    RecipientEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SendStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Invitations_SendStatus"),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_Invitations_AttemptCount"),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_Invitations_CreatedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invitations", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_Invitations_AttemptCount", "([AttemptCount] >= 0)");
                    table.CheckConstraint("CK_Invitations_RecipientEmail", "(LEN(LTRIM(RTRIM([RecipientEmail]))) > 0)");
                    table.CheckConstraint("CK_Invitations_SendStatus", "([SendStatus] IN (1, 2, 3, 4))");
                    table.CheckConstraint("CK_Invitations_SentAt", "([SendStatus] <> 3 OR [SentAtUtc] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Invitations_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Invitations_SenderUserId",
                        column: x => x.SenderUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProgrammeRegistrations",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgrammeId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_ProgrammeRegistrations_Status"),
                    ReviewedByUserId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RegisteredAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_ProgrammeRegistrations_RegisteredAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgrammeRegistrations", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_ProgrammeRegistrations_DecisionReview", "([Status] NOT IN (2, 3) OR ([ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL))");
                    table.CheckConstraint("CK_ProgrammeRegistrations_ReviewPair", "((\n                [ReviewedByUserId] IS NULL AND [ReviewedAtUtc] IS NULL\n            ) OR (\n                [ReviewedByUserId] IS NOT NULL AND [ReviewedAtUtc] IS NOT NULL\n            ))");
                    table.CheckConstraint("CK_ProgrammeRegistrations_Status", "([Status] IN (1, 2, 3, 4))");
                    table.ForeignKey(
                        name: "FK_ProgrammeRegistrations_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgrammeRegistrations_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgrammeRegistrations_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProgrammeUpdates",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgrammeId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdateType = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_ProgrammeUpdates_UpdateType"),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_ProgrammeUpdates_IsPublished"),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_ProgrammeUpdates_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgrammeUpdates", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_ProgrammeUpdates_PublishedAt", "([IsPublished] = 0 OR [PublishedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_ProgrammeUpdates_Title", "(LEN(LTRIM(RTRIM([Title]))) > 0)");
                    table.CheckConstraint("CK_ProgrammeUpdates_UpdateType", "([UpdateType] IN (1, 2))");
                    table.ForeignKey(
                        name: "FK_ProgrammeUpdates_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgrammeUpdates_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "QueryReplies",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QueryId = table.Column<int>(type: "int", nullable: false),
                    SenderUserId = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_QueryReplies_CreatedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueryReplies", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_QueryReplies_Content", "(LEN(LTRIM(RTRIM([Content]))) > 0)");
                    table.ForeignKey(
                        name: "FK_QueryReplies_QueryId",
                        column: x => x.QueryId,
                        principalSchema: "dbo",
                        principalTable: "SupportQueries",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_QueryReplies_SenderUserId",
                        column: x => x.SenderUserId,
                        principalSchema: "dbo",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonationId = table.Column<long>(type: "bigint", nullable: false),
                    TransactionCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false, defaultValueSql: "('TX-' + REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))", collation: "Latin1_General_100_BIN2")
                        .Annotation("Relational:DefaultConstraintName", "DF_PaymentTransactions_TransactionCode"),
                    Provider = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false, defaultValueSql: "('Mock')")
                        .Annotation("Relational:DefaultConstraintName", "DF_PaymentTransactions_Provider"),
                    ProviderReference = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true, collation: "Latin1_General_100_BIN2"),
                    IdempotencyKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false, defaultValueSql: "('VND')")
                        .Annotation("Relational:DefaultConstraintName", "DF_PaymentTransactions_Currency"),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "(1)")
                        .Annotation("Relational:DefaultConstraintName", "DF_PaymentTransactions_Status"),
                    CardBrand = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: true),
                    CardLast4 = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: true),
                    FailureCode = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_PaymentTransactions_CreatedAtUtc"),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_PaymentTransactions_Amount", "([Amount] > 0)");
                    table.CheckConstraint("CK_PaymentTransactions_CardLast4", "([CardLast4] IS NULL OR (LEN([CardLast4]) = 4 AND [CardLast4] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'))");
                    table.CheckConstraint("CK_PaymentTransactions_Code", "(LEN(LTRIM(RTRIM([TransactionCode]))) > 0)");
                    table.CheckConstraint("CK_PaymentTransactions_Completion", "((\n                [Status] IN (1, 2) AND [CompletedAtUtc] IS NULL\n            ) OR (\n                [Status] IN (3, 4, 5) AND [CompletedAtUtc] IS NOT NULL\n            ))");
                    table.CheckConstraint("CK_PaymentTransactions_CompletionTime", "([CompletedAtUtc] IS NULL OR [CompletedAtUtc] >= [CreatedAtUtc])");
                    table.CheckConstraint("CK_PaymentTransactions_Currency", "([Currency] COLLATE Latin1_General_100_BIN2 = 'VND')");
                    table.CheckConstraint("CK_PaymentTransactions_IdempotencyKey", "(LEN(LTRIM(RTRIM([IdempotencyKey]))) > 0)");
                    table.CheckConstraint("CK_PaymentTransactions_Provider", "(LEN(LTRIM(RTRIM([Provider]))) > 0)");
                    table.CheckConstraint("CK_PaymentTransactions_ProviderReference", "([ProviderReference] IS NULL OR LEN(LTRIM(RTRIM([ProviderReference]))) > 0)");
                    table.CheckConstraint("CK_PaymentTransactions_Status", "([Status] IN (1, 2, 3, 4, 5))");
                    table.CheckConstraint("CK_PaymentTransactions_SuccessReference", "([Status] <> 3 OR [ProviderReference] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_DonationId",
                        column: x => x.DonationId,
                        principalSchema: "dbo",
                        principalTable: "Donations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GalleryImages",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgrammeId = table.Column<int>(type: "int", nullable: true),
                    ProgrammeUpdateId = table.Column<int>(type: "int", nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Caption = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValueSql: "(0)")
                        .Annotation("Relational:DefaultConstraintName", "DF_GalleryImages_DisplayOrder"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(SYSUTCDATETIME())")
                        .Annotation("Relational:DefaultConstraintName", "DF_GalleryImages_CreatedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GalleryImages", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.CheckConstraint("CK_GalleryImages_DisplayOrder", "([DisplayOrder] >= 0)");
                    table.CheckConstraint("CK_GalleryImages_ImageUrl", "(LEN(LTRIM(RTRIM([ImageUrl]))) > 0)");
                    table.CheckConstraint("CK_GalleryImages_Owner", "((\n                [ProgrammeId] IS NOT NULL AND [ProgrammeUpdateId] IS NULL\n            ) OR (\n                [ProgrammeId] IS NULL AND [ProgrammeUpdateId] IS NOT NULL\n            ))");
                    table.ForeignKey(
                        name: "FK_GalleryImages_ProgrammeId",
                        column: x => x.ProgrammeId,
                        principalSchema: "dbo",
                        principalTable: "Programmes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GalleryImages_ProgrammeUpdateId",
                        column: x => x.ProgrammeUpdateId,
                        principalSchema: "dbo",
                        principalTable: "ProgrammeUpdates",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "UX_Causes_Slug",
                schema: "dbo",
                table: "Causes",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ContentPages_Slug",
                schema: "dbo",
                table: "ContentPages",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Donations_GeneralCauseId_Status",
                schema: "dbo",
                table: "Donations",
                columns: new[] { "GeneralCauseId", "Status" },
                filter: "[GeneralCauseId] IS NOT NULL")
                .Annotation("SqlServer:Include", new[] { "Amount", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Donations_Paid_ProgrammeId_UserId",
                schema: "dbo",
                table: "Donations",
                columns: new[] { "ProgrammeId", "UserId" },
                filter: "[Status] = 2 AND [ProgrammeId] IS NOT NULL")
                .Annotation("SqlServer:Include", new[] { "Amount" });

            migrationBuilder.CreateIndex(
                name: "IX_Donations_UserId_CreatedAtUtc",
                schema: "dbo",
                table: "Donations",
                columns: new[] { "UserId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "UX_Donations_DonationCode",
                schema: "dbo",
                table: "Donations",
                column: "DonationCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Donations_UserId_IdempotencyKey",
                schema: "dbo",
                table: "Donations",
                columns: new[] { "UserId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GalleryImages_ProgrammeId_DisplayOrder",
                schema: "dbo",
                table: "GalleryImages",
                columns: new[] { "ProgrammeId", "DisplayOrder", "Id" },
                filter: "[ProgrammeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GalleryImages_ProgrammeUpdateId_DisplayOrder",
                schema: "dbo",
                table: "GalleryImages",
                columns: new[] { "ProgrammeUpdateId", "DisplayOrder", "Id" },
                filter: "[ProgrammeUpdateId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_SenderUserId_CreatedAtUtc",
                schema: "dbo",
                table: "Invitations",
                columns: new[] { "SenderUserId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_SendStatus_NextAttemptAtUtc",
                schema: "dbo",
                table: "Invitations",
                columns: new[] { "SendStatus", "NextAttemptAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_Ngos_Slug",
                schema: "dbo",
                table: "Ngos",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_DonationId_CreatedAtUtc",
                schema: "dbo",
                table: "PaymentTransactions",
                columns: new[] { "DonationId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_DonationId_IdempotencyKey",
                schema: "dbo",
                table: "PaymentTransactions",
                columns: new[] { "DonationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_OneOpenAttemptPerDonation",
                schema: "dbo",
                table: "PaymentTransactions",
                column: "DonationId",
                unique: true,
                filter: "[CompletedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_OneSuccessPerDonation",
                schema: "dbo",
                table: "PaymentTransactions",
                column: "DonationId",
                unique: true,
                filter: "[Status] = 3");

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_Provider_Reference",
                schema: "dbo",
                table: "PaymentTransactions",
                columns: new[] { "Provider", "ProviderReference" },
                unique: true,
                filter: "[ProviderReference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTransactions_TransactionCode",
                schema: "dbo",
                table: "PaymentTransactions",
                column: "TransactionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgrammeRegistrations_UserId_RegisteredAtUtc",
                schema: "dbo",
                table: "ProgrammeRegistrations",
                columns: new[] { "UserId", "RegisteredAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "UX_ProgrammeRegistrations_ProgrammeId_UserId",
                schema: "dbo",
                table: "ProgrammeRegistrations",
                columns: new[] { "ProgrammeId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Programmes_CauseId_Status",
                schema: "dbo",
                table: "Programmes",
                columns: new[] { "CauseId", "Status", "StartsAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Programmes_NgoId_Status",
                schema: "dbo",
                table: "Programmes",
                columns: new[] { "NgoId", "Status", "StartsAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Programmes_Status_StartsAtUtc",
                schema: "dbo",
                table: "Programmes",
                columns: new[] { "Status", "StartsAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_Programmes_Slug",
                schema: "dbo",
                table: "Programmes",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgrammeUpdates_ProgrammeId_Publication",
                schema: "dbo",
                table: "ProgrammeUpdates",
                columns: new[] { "ProgrammeId", "IsPublished", "PublishedAtUtc", "Id" },
                descending: new[] { false, false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_QueryReplies_QueryId_CreatedAtUtc",
                schema: "dbo",
                table: "QueryReplies",
                columns: new[] { "QueryId", "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_SupportQueries_Status_CreatedAtUtc",
                schema: "dbo",
                table: "SupportQueries",
                columns: new[] { "Status", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_SupportQueries_UserId_CreatedAtUtc",
                schema: "dbo",
                table: "SupportQueries",
                columns: new[] { "UserId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "UX_Users_NormalizedEmail",
                schema: "dbo",
                table: "Users",
                column: "NormalizedEmail",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContentPages",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "GalleryImages",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Invitations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Partners",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PaymentTransactions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ProgrammeRegistrations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "QueryReplies",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SiteSettings",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "TeamMembers",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ProgrammeUpdates",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Donations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SupportQueries",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Programmes",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Causes",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Ngos",
                schema: "dbo");
        }
    }
}
