using System.Text.RegularExpressions;

namespace GiveAid.Api.Tests;

internal sealed record ReferenceColumn(
    string Table, string Name, string SqlType, bool Nullable, bool Identity,
    string? Collation, string? DefaultName, string? DefaultSql);
internal sealed record ReferenceForeignKey(string Table, string Name, string Column, string PrincipalTable);
internal sealed record ReferenceIndex(
    string Table, string Name, bool Unique, string[] Columns, bool[] Descending, string[] Includes, string? Filter);

internal sealed class SchemaReference
{
    public Dictionary<string, List<ReferenceColumn>> Tables { get; } = [];
    public Dictionary<string, string> Checks { get; } = [];
    public List<ReferenceForeignKey> ForeignKeys { get; } = [];
    public List<ReferenceIndex> Indexes { get; } = [];

    public static SchemaReference Load()
    {
        var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Reference", "GiveAidDB_SQLServer.sql"));
        var reference = new SchemaReference();
        foreach (Match table in Regex.Matches(sql,
            @"^\s*CREATE TABLE \[dbo\]\.\[(?<name>\w+)\]\s*\(\s*(?<body>.*?)^\s*\);",
            RegexOptions.Multiline | RegexOptions.Singleline))
        {
            var tableName = table.Groups["name"].Value;
            var body = table.Groups["body"].Value;
            var columns = new List<ReferenceColumn>();
            foreach (Match column in Regex.Matches(body,
                @"^\s*\[(?<name>\w+)\]\s+(?<type>(?:nvarchar|varchar|datetime2|decimal|char)\([^\r\n)]+\)|int|bigint|tinyint|bit|rowversion)(?<tail>[^\r\n]*)",
                RegexOptions.Multiline))
            {
                var tail = column.Groups["tail"].Value.Trim().TrimEnd(',');
                var collation = Regex.Match(tail, @"COLLATE (?<name>\w+)");
                var defaultValue = Regex.Match(tail, @"CONSTRAINT \[(?<name>DF_\w+)\] DEFAULT (?<sql>.+)$");
                columns.Add(new ReferenceColumn(tableName, column.Groups["name"].Value, column.Groups["type"].Value,
                    !tail.Contains("NOT NULL"), tail.Contains("IDENTITY("),
                    collation.Success ? collation.Groups["name"].Value : null,
                    defaultValue.Success ? defaultValue.Groups["name"].Value : null,
                    defaultValue.Success ? defaultValue.Groups["sql"].Value : null));
            }
            reference.Tables.Add(tableName, columns);
            foreach (Match check in Regex.Matches(body,
                @"CONSTRAINT \[(?<name>CK_\w+)\] CHECK (?<sql>.*?)(?=,\s*CONSTRAINT|\z)",
                RegexOptions.Singleline))
                reference.Checks.Add(check.Groups["name"].Value, check.Groups["sql"].Value.Trim().TrimEnd(','));
            foreach (Match fk in Regex.Matches(body,
                @"CONSTRAINT \[(?<name>FK_\w+)\] FOREIGN KEY \(\[(?<column>\w+)\]\)\s+REFERENCES \[dbo\]\.\[(?<table>\w+)\] \(\[Id\]\)"))
                reference.ForeignKeys.Add(new ReferenceForeignKey(
                    tableName, fk.Groups["name"].Value, fk.Groups["column"].Value, fk.Groups["table"].Value));
        }
        foreach (Match index in Regex.Matches(sql,
            @"CREATE (?<unique>UNIQUE )?NONCLUSTERED INDEX \[(?<name>\w+)\]\s+ON \[dbo\]\.\[(?<table>\w+)\] \((?<columns>[^)]+)\)(?<tail>[^;]*);",
            RegexOptions.Singleline))
        {
            var keys = Regex.Matches(index.Groups["columns"].Value, @"\[(?<name>\w+)\] (?<direction>ASC|DESC)");
            var includes = Regex.Match(index.Groups["tail"].Value, @"INCLUDE \((?<columns>[^)]+)\)");
            var filter = Regex.Match(index.Groups["tail"].Value, @"WHERE (?<filter>.+)", RegexOptions.Singleline);
            reference.Indexes.Add(new ReferenceIndex(index.Groups["table"].Value, index.Groups["name"].Value,
                index.Groups["unique"].Success,
                keys.Select(x => x.Groups["name"].Value).ToArray(),
                keys.Select(x => x.Groups["direction"].Value == "DESC").ToArray(),
                Regex.Matches(includes.Groups["columns"].Value, @"\[(?<name>\w+)\]")
                    .Select(x => x.Groups["name"].Value).ToArray(),
                filter.Success ? filter.Groups["filter"].Value.Trim() : null));
        }
        return reference;
    }

    public static string Normalize(string? sql) => Regex.Replace(sql ?? "", @"\s+", "");
    public static string NormalizeFilter(string? sql) => Regex.Replace(sql ?? "", @"[\s\[\]()]", "").ToUpperInvariant();
}
