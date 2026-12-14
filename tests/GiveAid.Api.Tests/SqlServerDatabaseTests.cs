using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GiveAid.Api.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute(
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1) : base(sourceFilePath, sourceLineNumber)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GIVEAID_SQLSERVER_TEST_CONNECTION")))
            Skip = "Cần GIVEAID_SQLSERVER_TEST_CONNECTION trỏ đến DB SQL Server riêng, tên GiveAidDB_Tests_*. Không thay bằng InMemory/SQLite.";
    }
}

public sealed class SqlServerTheoryAttribute : TheoryAttribute
{
    public SqlServerTheoryAttribute(
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1) : base(sourceFilePath, sourceLineNumber)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GIVEAID_SQLSERVER_TEST_CONNECTION")))
            Skip = "Cần GIVEAID_SQLSERVER_TEST_CONNECTION trỏ đến DB SQL Server riêng, tên GiveAidDB_Tests_*.";
    }
}

[CollectionDefinition("SqlServerDatabase", DisableParallelization = true)]
public sealed class SqlServerDatabaseCollection;

[Collection("SqlServerDatabase")]
public sealed class SqlServerDatabaseTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string TestConnectionString
    {
        get
        {
            var connection = new SqlConnectionStringBuilder(
                Environment.GetEnvironmentVariable("GIVEAID_SQLSERVER_TEST_CONNECTION")
                ?? throw new InvalidOperationException("Thiếu kết nối SQL Server test."));
            if (!connection.InitialCatalog.StartsWith("GiveAidDB_Tests_", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ chạy integration tests trên DB riêng có tên GiveAidDB_Tests_*.");
            return connection.ConnectionString;
        }
    }

    private static GiveAidDbContext CreateContext(SqlConnection? connection = null) =>
        new(connection is null
            ? new DbContextOptionsBuilder<GiveAidDbContext>().UseSqlServer(TestConnectionString).Options
            : new DbContextOptionsBuilder<GiveAidDbContext>().UseSqlServer(connection).Options);

    [SqlServerFact]
    public async Task EngineSchema_MatchesAllReferenceColumnsForeignKeysChecksAndIndexes()
    {
        await using var context = CreateContext();
        var reference = SchemaReference.Load();
        var columns = await context.Database.SqlQueryRaw<EngineColumn>("""
            SELECT t.name AS TableName, c.name AS ColumnName,
                CASE
                    WHEN ty.name IN ('nvarchar','nchar') THEN ty.name+'('+CASE WHEN c.max_length=-1 THEN 'max' ELSE CONVERT(varchar(8),c.max_length/2) END+')'
                    WHEN ty.name IN ('varchar','char','varbinary','binary') THEN ty.name+'('+CASE WHEN c.max_length=-1 THEN 'max' ELSE CONVERT(varchar(8),c.max_length) END+')'
                    WHEN ty.name IN ('decimal','numeric') THEN ty.name+'('+CONVERT(varchar(8),c.precision)+','+CONVERT(varchar(8),c.scale)+')'
                    WHEN ty.name='datetime2' THEN 'datetime2('+CONVERT(varchar(8),c.scale)+')'
                    WHEN ty.name='timestamp' THEN 'rowversion'
                    ELSE ty.name END AS SqlType,
                c.is_nullable AS Nullable, c.is_identity AS [Identity], c.collation_name AS Collation,
                dc.name AS DefaultName
            FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
            JOIN sys.types ty ON ty.user_type_id=c.user_type_id
            LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id
            WHERE t.is_ms_shipped=0 AND t.name<>'__EFMigrationsHistory'
            """).ToListAsync(Token);
        Assert.Equal(30, columns.Select(x => x.TableName).Distinct().Count());
        Assert.Equal(331, columns.Count);
        var actualColumns = columns.ToDictionary(x => (x.TableName, x.ColumnName));
        var campaignSandboxTest = actualColumns[("Donations", "IsCampaignSandboxTest")];
        Assert.Equal("bit", campaignSandboxTest.SqlType);
        Assert.False(campaignSandboxTest.Nullable);
        Assert.Equal("DF_Donations_IsCampaignSandboxTest", campaignSandboxTest.DefaultName);
        foreach (var expected in reference.Tables.Values.SelectMany(x => x))
        {
            var actual = actualColumns[(expected.Table, expected.Name)];
            Assert.Equal(expected.SqlType, actual.SqlType);
            Assert.Equal(expected.Nullable, actual.Nullable);
            Assert.Equal(expected.Identity, actual.Identity);
            Assert.Equal(expected.DefaultName, actual.DefaultName);
            var expectedCollation = expected.Collation
                ?? (expected.SqlType.Contains("char") ? "Latin1_General_100_CI_AS_SC" : null);
            Assert.Equal(expectedCollation, actual.Collation);
        }
        var collation = await context.Database.SqlQueryRaw<string>(
            "SELECT CONVERT(nvarchar(128),DATABASEPROPERTYEX(DB_NAME(),'Collation')) AS [Value]").SingleAsync(Token);
        Assert.Equal("Latin1_General_100_CI_AS_SC", collation);

        var checks = await context.Database.SqlQueryRaw<EngineConstraint>("""
            SELECT name AS Name, is_disabled AS Disabled, is_not_trusted AS Untrusted
            FROM sys.check_constraints
            """).ToListAsync(Token);
        Assert.Equal(78,checks.Count); foreach(var name in reference.Checks.Keys) Assert.Contains(checks,x=>x.Name==name);
        Assert.Contains(checks, x => x.Name == "CK_Donations_CampaignSandboxTest");
        Assert.All(checks, x => { Assert.False(x.Disabled); Assert.False(x.Untrusted); });
        var fks = await context.Database.SqlQueryRaw<EngineForeignKey>("""
            SELECT fk.name AS Name, t.name AS TableName, c.name AS ColumnName, pt.name AS PrincipalTable,
                CONVERT(int,fk.delete_referential_action) AS DeleteAction,
                CONVERT(int,fk.update_referential_action) AS UpdateAction,
                fk.is_disabled AS Disabled, fk.is_not_trusted AS Untrusted
            FROM sys.foreign_keys fk JOIN sys.foreign_key_columns fkc ON fk.object_id=fkc.constraint_object_id
            JOIN sys.tables t ON t.object_id=fk.parent_object_id
            JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=fkc.parent_column_id
            JOIN sys.tables pt ON pt.object_id=fk.referenced_object_id
            """).ToListAsync(Token);
        Assert.Equal(43,fks.Count);
        foreach (var expected in reference.ForeignKeys)
        {
            var actual = Assert.Single(fks, x => x.Name == expected.Name);
            Assert.Equal(expected.Table, actual.TableName);
            Assert.Equal(expected.Column, actual.ColumnName);
            Assert.Equal(expected.PrincipalTable, actual.PrincipalTable);
            Assert.Equal(0, actual.DeleteAction);
            Assert.Equal(0, actual.UpdateAction);
            Assert.False(actual.Disabled);
            Assert.False(actual.Untrusted);
        }
        var indexParts = await context.Database.SqlQueryRaw<EngineIndexPart>("""
            SELECT t.name AS TableName, i.name AS Name, i.is_unique AS [Unique], i.filter_definition AS Filter,
                c.name AS ColumnName, CONVERT(int,ic.key_ordinal) AS KeyOrdinal,
                ic.is_included_column AS Included, ic.is_descending_key AS Descending
            FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id
            JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
            JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
            WHERE i.type=2 AND t.name<>'__EFMigrationsHistory'
            """).ToListAsync(Token);
        var actualIndexes = indexParts.GroupBy(x => (x.TableName, x.Name)).ToDictionary(x => x.Key, x => x.ToList());
        Assert.Equal(46, actualIndexes.Count);
        foreach (var expected in reference.Indexes)
        {
            var parts = actualIndexes[(expected.Table, expected.Name)];
            Assert.Equal(expected.Unique, parts[0].Unique);
            Assert.Equal(SchemaReference.NormalizeFilter(expected.Filter), SchemaReference.NormalizeFilter(parts[0].Filter));
            var keys = parts.Where(x => !x.Included).OrderBy(x => x.KeyOrdinal).ToList();
            Assert.Equal(expected.Columns, keys.Select(x => x.ColumnName));
            Assert.Equal(expected.Descending, keys.Select(x => x.Descending));
            Assert.Equal(expected.Includes.Order(), parts.Where(x => x.Included).Select(x => x.ColumnName).Order());
        }
        Assert.DoesNotContain(fks, x => x.TableName == "Partners");
        Assert.Single(fks, x => x.PrincipalTable == "Partners" && x.TableName == "CampaignPartners");
        Assert.Empty(await context.Database.GetPendingMigrationsAsync(Token));
    }

    [SqlServerFact]
    public async Task ReferenceSeed_IsRepeatable_AndPreservesEditedContent()
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var usersBefore = await context.Users.CountAsync(Token);
        var donationsBefore = await context.Donations.CountAsync(Token);
        var paymentsBefore = await context.PaymentTransactions.CountAsync(Token);
        await ReferenceDataSeeder.SeedAsync(context, Token);
        var page = await context.ContentPages.SingleAsync(x => x.Slug == "about-us", Token);
        page.Title = "Nội dung đã được biên tập";
        await context.SaveChangesAsync(Token);
        await ReferenceDataSeeder.SeedAsync(context, Token);
        Assert.Equal("Nội dung đã được biên tập", (await context.ContentPages.SingleAsync(x => x.Slug == "about-us", Token)).Title);
        Assert.Equal(9, await context.Causes.CountAsync(Token));
        Assert.Equal(2, await context.Ngos.CountAsync(Token));
        Assert.Equal(2, await context.Programmes.CountAsync(Token));
        Assert.Equal(10, await context.ContentPages.CountAsync(Token));
        Assert.Equal(1, await context.SiteSettings.CountAsync(Token));
        Assert.Equal(usersBefore, await context.Users.CountAsync(Token));
        Assert.Equal(donationsBefore, await context.Donations.CountAsync(Token));
        Assert.Equal(paymentsBefore, await context.PaymentTransactions.CountAsync(Token));
        // Disposal rolls back the edited title. No shared development data is touched.
    }

    [SqlServerTheory]
    [InlineData("INSERT dbo.Donations(DonorName,DonorEmail,UserId,Amount,IdempotencyKey,RequestHash) VALUES(N'SQL snapshot','snapshot@example.invalid',@user,100,@key,@hash)", "CK_Donations_Target")]
    [InlineData("INSERT dbo.Donations(DonorName,DonorEmail,UserId,ProgrammeId,GeneralCauseId,Amount,IdempotencyKey,RequestHash) VALUES(N'SQL snapshot','snapshot@example.invalid',@user,@programme,@cause,100,@key,@hash)", "CK_Donations_Target")]
    [InlineData("INSERT dbo.Donations(DonorName,DonorEmail,UserId,GeneralCauseId,Amount,IdempotencyKey,RequestHash) VALUES(N'SQL snapshot','snapshot@example.invalid',@user,@cause,0,@key,@hash)", "CK_Donations_Amount")]
    [InlineData("INSERT dbo.Donations(DonorName,DonorEmail,UserId,GeneralCauseId,Amount,IdempotencyKey,RequestHash) VALUES(N'SQL snapshot','snapshot@example.invalid',@user,@cause,-1,@key,@hash)", "CK_Donations_Amount")]
    [InlineData("INSERT dbo.Donations(DonorName,DonorEmail,UserId,GeneralCauseId,Amount,Currency,IdempotencyKey,RequestHash) VALUES(N'SQL snapshot','snapshot@example.invalid',@user,@cause,100,'EUR',@key,@hash)", "CK_Donations_Currency")]
    [InlineData("UPDATE dbo.Donations SET Status=0 WHERE Id=@donation", "CK_Donations_Status")]
    [InlineData("UPDATE dbo.Users SET Role=0 WHERE Id=@user", "CK_Users_Role")]
    [InlineData("UPDATE dbo.Programmes SET Status=0 WHERE Id=@programme", "CK_Programmes_Status")]
    [InlineData("UPDATE dbo.Programmes SET EndsAtUtc=DATEADD(DAY,-1,StartsAtUtc) WHERE Id=@programme", "CK_Programmes_Dates")]
    [InlineData("INSERT dbo.ProgrammeRegistrations(ProgrammeId,UserId,Status) VALUES(@programme,@user,0)", "CK_ProgrammeRegistrations_Status")]
    [InlineData("INSERT dbo.GalleryImages(ImageUrl) VALUES(N'/test.png')", "CK_GalleryImages_Owner")]
    [InlineData("INSERT dbo.GalleryImages(ProgrammeId,ProgrammeUpdateId,ImageUrl) VALUES(@programme,@update,N'/test.png')", "CK_GalleryImages_Owner")]
    [InlineData("INSERT dbo.PaymentTransactions(DonationId,Amount,IdempotencyKey) VALUES(@donation,0,@key)", "CK_PaymentTransactions_Amount")]
    [InlineData("INSERT dbo.PaymentTransactions(DonationId,Amount,IdempotencyKey,Status) VALUES(@donation,100,@key,6)", "CK_")]
    [InlineData("INSERT dbo.PaymentTransactions(DonationId,Amount,IdempotencyKey,Status) VALUES(@donation,100,@key,4)", "CK_PaymentTransactions_Completion")]
    public async Task SqlServer_RejectsInvalidBusinessConstraints(string sql, string constraint)
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var rows = await CreateRowsAsync(context);
        var exception = await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlRawAsync(
            sql,
            [
                new SqlParameter("@user", rows.User.Id), new SqlParameter("@programme", rows.Programme.Id),
                new SqlParameter("@cause", rows.Cause.Id), new SqlParameter("@donation", rows.Donation.Id),
                new SqlParameter("@update", rows.Update.Id), new SqlParameter("@key", Guid.NewGuid().ToString("N")),
                new SqlParameter("@hash", rows.Donation.RequestHash)
            ], Token));
        Assert.Equal(547, exception.Number);
        Assert.Contains(constraint, exception.Message);
    }

    [SqlServerFact]
    public async Task Registration_IsUniquePerProgrammeAndUser()
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var rows = await CreateRowsAsync(context);
        context.ProgrammeRegistrations.Add(new ProgrammeRegistration { ProgrammeId = rows.Programme.Id, UserId = rows.User.Id });
        await context.SaveChangesAsync(Token);
        context.ProgrammeRegistrations.Add(new ProgrammeRegistration { ProgrammeId = rows.Programme.Id, UserId = rows.User.Id });
        await ExpectUniqueFailure(context, "UX_ProgrammeRegistrations_ProgrammeId_UserId");
    }

    [SqlServerTheory]
    [InlineData("open", "UX_PaymentTransactions_OneOpenAttemptPerDonation")]
    [InlineData("success", "UX_PaymentTransactions_OneSuccessPerDonation")]
    [InlineData("provider", "UX_PaymentTransactions_Provider_Reference")]
    [InlineData("idempotency", "UX_PaymentTransactions_DonationId_IdempotencyKey")]
    public async Task Payment_EnforcesFilteredAndIdempotencyUniqueness(string scenario, string index)
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var rows = await CreateRowsAsync(context);
        var now = DateTime.UtcNow;
        var status = scenario == "open" ? PaymentStatus.Created
            : scenario == "success" ? PaymentStatus.Succeeded : PaymentStatus.Failed;
        var first = NewPayment(rows.Donation, status, now);
        context.PaymentTransactions.Add(first);
        await context.SaveChangesAsync(Token);
        var second = NewPayment(rows.Donation, status, now);
        if (scenario == "provider") second.ProviderReference = first.ProviderReference;
        if (scenario == "idempotency") second.IdempotencyKey = first.IdempotencyKey;
        context.PaymentTransactions.Add(second);
        await ExpectUniqueFailure(context, index);
    }

    [SqlServerFact]
    public async Task Donation_IdempotencyIsScopedToUser_AndUsesBinaryCollation()
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var rows = await CreateRowsAsync(context);
        rows.Donation.IdempotencyKey = "CaseSensitiveKey";
        await context.SaveChangesAsync(Token);
        context.Donations.Add(NewDonation(rows.User.Id, rows.Cause.Id, "casesensitivekey"));
        await context.SaveChangesAsync(Token);
        context.Donations.Add(NewDonation(rows.User.Id, rows.Cause.Id, "CaseSensitiveKey"));
        await ExpectUniqueFailure(context, "UX_Donations_UserId_IdempotencyKey");
    }

    [SqlServerFact]
    public async Task FailedPayments_CanRetry_AndProviderReferenceIsScopedToProvider()
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var rows = await CreateRowsAsync(context);
        var first = NewPayment(rows.Donation, PaymentStatus.Failed, DateTime.UtcNow);
        var second = NewPayment(rows.Donation, PaymentStatus.Failed, DateTime.UtcNow);
        second.Provider = "OtherMock";
        second.ProviderReference = first.ProviderReference;
        context.PaymentTransactions.AddRange(first, second);
        await context.SaveChangesAsync(Token);
        Assert.Equal(2, await context.PaymentTransactions.CountAsync(x => x.DonationId == rows.Donation.Id, Token));
        Assert.Equal(100_000.25m, (await context.Donations.AsNoTracking().SingleAsync(x => x.Id == rows.Donation.Id, Token)).Amount);
    }

    [SqlServerFact]
    public async Task RowVersion_RejectsStaleWriter_AndDatetimeIsReadAsUtc()
    {
        await using var connection = new SqlConnection(TestConnectionString);
        await connection.OpenAsync(Token);
        await using var first = CreateContext(connection);
        await using var transaction = await first.Database.BeginTransactionAsync(Token);
        await using var second = CreateContext(connection);
        await second.Database.UseTransactionAsync(transaction.GetDbTransaction(), Token);
        var current = await first.Programmes.OrderBy(x => x.Id).FirstAsync(Token);
        var stale = await second.Programmes.SingleAsync(x => x.Id == current.Id, Token);
        Assert.Equal(DateTimeKind.Utc, current.StartsAtUtc.Kind);
        var version = current.RowVersion.ToArray();
        current.Title = "Bản cập nhật kiểm thử thứ nhất";
        await first.SaveChangesAsync(Token);
        Assert.False(version.SequenceEqual(current.RowVersion));
        stale.Title = "Bản cập nhật đã cũ";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync(Token));
    }

    [SqlServerFact]
    public async Task ExplicitFalse_IsPreservedForColumnsWhoseDatabaseDefaultIsTrue()
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token);
        var partner = new Partner { Name = "Đối tác test", IsActive = false };
        context.Partners.Add(partner);
        await context.SaveChangesAsync(Token);
        Assert.False((await context.Partners.AsNoTracking().SingleAsync(x => x.Id == partner.Id, Token)).IsActive);
    }

    private static async Task ExpectUniqueFailure(GiveAidDbContext context, string index)
    {
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Contains(sql.Number, new[] { 2601, 2627 });
        Assert.Contains(index, sql.Message);
    }

    private static Donation NewDonation(int userId, int causeId, string? key = null) => new()
    {
        UserId = userId, DonorName = "SQL integration test", DonorEmail = "snapshot@example.invalid", GeneralCauseId = causeId, Amount = 100_000.25m,
        IdempotencyKey = key ?? Guid.NewGuid().ToString("N"),
        RequestHash = Convert.ToHexString(SHA256.HashData(Guid.NewGuid().ToByteArray()))
    };

    private static PaymentTransaction NewPayment(Donation donation, PaymentStatus status, DateTime now) => new()
    {
        DonationId = donation.Id, Amount = donation.Amount, Currency = donation.Currency,
        IdempotencyKey = Guid.NewGuid().ToString("N"), ProviderReference = Guid.NewGuid().ToString("N"),
        Status = status, CreatedAtUtc = now,
        CompletedAtUtc = status is PaymentStatus.Created or PaymentStatus.Processing ? null : now.AddSeconds(1)
    };

    private static async Task<TestRows> CreateRowsAsync(GiveAidDbContext context)
    {
        var email = $"{Guid.NewGuid():N}@example.invalid";
        var user = new User { FullName = "SQL integration test", Email = email, NormalizedEmail = email.ToUpperInvariant() };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        context.Users.Add(user);
        var programme = await context.Programmes.OrderBy(x => x.Id).FirstAsync(Token);
        var cause = await context.Causes.OrderBy(x => x.Id).FirstAsync(Token);
        await context.SaveChangesAsync(Token);
        var donation = NewDonation(user.Id, cause.Id);
        var update = new ProgrammeUpdate
        {
            ProgrammeId = programme.Id, CreatedByUserId = user.Id, Title = "SQL test update", Content = "Test content"
        };
        context.AddRange(donation, update);
        await context.SaveChangesAsync(Token);
        return new TestRows(user, programme, cause, donation, update);
    }

    private sealed record TestRows(User User, Programme Programme, Cause Cause, Donation Donation, ProgrammeUpdate Update);
}

internal sealed record EngineColumn(
    string TableName, string ColumnName, string SqlType, bool Nullable, bool Identity, string? Collation, string? DefaultName);
internal sealed record EngineConstraint(string Name, bool Disabled, bool Untrusted);
internal sealed record EngineForeignKey(
    string Name, string TableName, string ColumnName, string PrincipalTable,
    int DeleteAction, int UpdateAction, bool Disabled, bool Untrusted);
internal sealed record EngineIndexPart(
    string TableName, string Name, bool Unique, string? Filter, string ColumnName, int KeyOrdinal, bool Included, bool Descending);
