using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GiveAid.Api.Tests;

public sealed class DataModelTests
{
    [Fact]
    public void Model_PreservesOriginalReferenceColumnsAndIndexes_WithDocumentedExtensions()
    {
        using var context = new GiveAidDbContext(new DbContextOptionsBuilder<GiveAidDbContext>()
            .UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True").Options);
        var model = context.GetService<IDesignTimeModel>().Model;
        var reference = SchemaReference.Load();
        var entities = model.GetEntityTypes().ToDictionary(x => x.GetTableName()!);

        Assert.Equal(16, reference.Tables.Count);
        Assert.Equal(184, reference.Tables.Values.Sum(x => x.Count));
        Assert.Equal(19, reference.ForeignKeys.Count);
        Assert.Equal(70, reference.Checks.Count);
        Assert.Equal(30, reference.Indexes.Count);
        Assert.Equal(30, entities.Count);
        Assert.Equal(reference.Tables.Keys.Order(), entities.Keys.Where(reference.Tables.ContainsKey).Order());
        Assert.Equal("Latin1_General_100_CI_AS_SC", model.GetCollation());
        foreach (var (table, columns) in reference.Tables)
        {
            var entity = entities[table];
            Assert.Equal("dbo", entity.GetSchema());
            var added = table switch { "Donations" => 5, "Programmes" => 4, "PaymentTransactions" => 2, "Users" or "Partners" => 1, _ => 0 };
            Assert.Equal(columns.Count + added, entity.GetProperties().Count());
            foreach (var column in columns)
            {
                var property = entity.FindProperty(column.Name);
                Assert.NotNull(property);
                Assert.Equal(column.SqlType, SchemaReference.Normalize(property.GetColumnType()));
                Assert.Equal(column.Nullable, property.IsNullable);
                Assert.Equal(column.Collation, property.GetCollation());
                Assert.Equal(column.DefaultName, property.FindAnnotation("Relational:DefaultConstraintName")?.Value);
                Assert.Equal(SchemaReference.Normalize(column.DefaultSql),
                    SchemaReference.Normalize(property.GetDefaultValueSql()));
                Assert.Equal(column.Identity, property.GetValueGenerationStrategy() == SqlServerValueGenerationStrategy.IdentityColumn);
                if (column.SqlType == "rowversion")
                {
                    Assert.True(property.IsConcurrencyToken);
                    Assert.Equal(ValueGenerated.OnAddOrUpdate, property.ValueGenerated);
                }
                if (column.SqlType.StartsWith("datetime2"))
                    Assert.IsType<UtcDateTimeConverter>(property.GetValueConverter());
            }
        }
        var checks = entities.Values.SelectMany(x => x.GetCheckConstraints()).ToDictionary(x => x.Name!);
        Assert.Equal(78, checks.Count);
        Assert.Contains("CK_Donations_CampaignSandboxTest", checks.Keys);
        foreach (var name in reference.Checks.Keys) Assert.Contains(name, checks.Keys);
        foreach (var (name, sql) in reference.Checks)
            if (name is not ("CK_Donations_Target" or "CK_Donations_Currency" or "CK_Programmes_Currency" or "CK_PaymentTransactions_Currency" or "CK_SiteSettings_Currency"))
                Assert.Equal(SchemaReference.Normalize(sql), SchemaReference.Normalize(checks[name].Sql));
        Assert.Contains("[IsGiveAidSupport]=1",checks["CK_Donations_Target"].Sql);
        foreach(var name in new[]{"CK_Donations_Currency","CK_Programmes_Currency","CK_PaymentTransactions_Currency"}) Assert.Contains("('VND','USD')",checks[name].Sql);
        var foreignKeys = entities.Values.SelectMany(x => x.GetForeignKeys()).ToDictionary(x => x.GetConstraintName()!);
        Assert.Equal(43, foreignKeys.Count);
        foreach (var fk in reference.ForeignKeys)
        {
            var actual = foreignKeys[fk.Name];
            Assert.Equal(fk.Table, actual.DeclaringEntityType.GetTableName());
            Assert.Equal(fk.PrincipalTable, actual.PrincipalEntityType.GetTableName());
            Assert.Equal(fk.Column, Assert.Single(actual.Properties).Name);
            Assert.Equal(DeleteBehavior.NoAction, actual.DeleteBehavior);
        }
        var indexes = entities.Values.SelectMany(x => x.GetIndexes()).ToDictionary(x => x.GetDatabaseName()!);
        Assert.Equal(46, indexes.Count);
        foreach (var index in reference.Indexes)
        {
            var actual = indexes[index.Name];
            Assert.Equal(index.Unique, actual.IsUnique);
            Assert.Equal(index.Columns, actual.Properties.Select(x => x.Name));
            Assert.Equal(index.Descending, actual.IsDescending ?? Enumerable.Repeat(false, index.Columns.Length));
            Assert.Equal(index.Includes, actual.GetIncludeProperties() ?? []);
            Assert.Equal(SchemaReference.Normalize(index.Filter), SchemaReference.Normalize(actual.GetFilter()));
        }
        Assert.Empty(entities["Partners"].GetForeignKeys());
        Assert.Single(foreignKeys.Values, x => x.PrincipalEntityType.GetTableName() == "Partners" && x.DeclaringEntityType.GetTableName() == "CampaignPartners");
        Assert.DoesNotContain(entities.Keys,x=>x=="NgoPartners");
    }

    [Fact]
    public void UtcConverter_RejectsAmbiguousTime_AndMarksDatabaseValuesAsUtc()
    {
        Assert.Throws<ArgumentException>(() => UtcDateTimeConverter.Instance.ConvertToProvider(new DateTime(2026, 1, 1)));
        var utc = Assert.IsType<DateTime>(UtcDateTimeConverter.Instance.ConvertFromProvider(new DateTime(2026, 1, 1)));
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    [Fact]
    public void UserSerialization_DoesNotExposePasswordHash()
    {
        var json = JsonSerializer.Serialize(new User { PasswordHash = "must-not-appear" });
        Assert.DoesNotContain("PasswordHash", json);
        Assert.DoesNotContain("must-not-appear", json);
    }
}
