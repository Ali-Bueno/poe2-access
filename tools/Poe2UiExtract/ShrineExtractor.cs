using System.Text.Json.Serialization;
using Index = LibBundle3.Index;

/// <summary>
///     `shrines` command: every row of the Shrines table as { "shrines": [ { id, lesser, buff, seconds, names, descriptions } ] }.
///     `buff` is the BuffDefinitions Id of the buff the shrine gives the player: Shrines.Player_ShrineBuffsKey (+0xD) is a row
///     of BuffTemplates, whose key at +0x8 is a BuffDefinitions row. Name and description are keys into ClientStrings
///     (+0x91 and +0x81), read in every language. Each column is found by what it holds and judged on the rows named
///     in ShrineColumns; the step fails, and writes nothing, when one is not as expected. Read-only on the game.
/// </summary>
internal static class ShrineExtractor
{
    private const string Step = "shrines";
    private const string ShrinesTable = "shrines";
    private const string TemplatesTable = "bufftemplates";
    private const string BuffsTable = "buffdefinitions";

    public sealed record Entry(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("lesser")] bool Lesser,
        [property: JsonPropertyName("buff")] string Buff,
        [property: JsonPropertyName("seconds")] int Seconds,
        [property: JsonPropertyName("names")] SortedDictionary<string, string> Names,
        [property: JsonPropertyName("descriptions")] SortedDictionary<string, string> Descriptions);

    public static int Run(Index index, string outFile)
    {
        var tables = (Shrines: DatTable.Open(index, ShrinesTable), Templates: DatTable.Open(index, TemplatesTable), Buffs: DatTable.Open(index, BuffsTable), Strings: DatTable.Open(index, ClientStringColumns.Table));
        if (tables.Shrines == null || tables.Templates == null || tables.Buffs == null || tables.Strings == null)
        {
            Say.Out.WriteLine($"Shrines, BuffTemplates, BuffDefinitions or ClientStrings not found: {Step} left out.");
            return 1;
        }

        var (shrines, templates, buffs, strings) = (tables.Shrines, tables.Templates, tables.Buffs, tables.Strings);
        var search = new DatColumnSearch();
        var stringColumns = ClientStringColumns.Find(strings, search);
        var columns = stringColumns == null ? null : ShrineColumns.Find(shrines, templates, buffs, strings, search);
        if (!search.Report(Step) || columns == null || stringColumns is not { } textColumns)
        {
            return 1;
        }

        var entries = new List<Entry>();
        for (var row = 0; row < shrines.RowCount; row++)
        {
            var template = shrines.Key(row, columns.Template);
            var buffRow = template >= 0 && template < templates.RowCount ? templates.Key((int)template, columns.TemplateBuff) : -1;
            entries.Add(new Entry(
                shrines.String(row, columns.Id),
                columns.Lesser is { } flag && shrines.Byte(row, flag) == 1,
                DatAnchors.IdOf(buffs, buffRow) ?? string.Empty,
                shrines.Int32(row, columns.Seconds),
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                new SortedDictionary<string, string>(StringComparer.Ordinal)));
        }

        foreach (var (code, folder) in AreaExtractor.Languages)
        {
            var table = folder == null ? strings : DatTable.OpenTranslated(index, ClientStringColumns.Table, folder);
            if (table == null)
            {
                Say.Out.WriteLine($"  {code}: no ClientStrings");
                continue;
            }

            if (!ClientStringColumns.SameShape(strings, table))
            {
                Say.Out.WriteLine($"  {code}: ClientStrings differs from the English table in rows or row size: its columns cannot be told, {Step} left out");
                return 1;
            }

            var texts = ClientStringColumns.Read(table, textColumns);
            for (var row = 0; row < entries.Count; row++)
            {
                Add(entries[row].Names, code, texts, DatAnchors.IdOf(strings, shrines.Key(row, columns.Name)));
                Add(entries[row].Descriptions, code, texts, DatAnchors.IdOf(strings, shrines.Key(row, columns.Description)));
            }

            Say.Out.WriteLine($"  {code}: {entries.Count(entry => entry.Names.ContainsKey(code))} names, {entries.Count(entry => entry.Descriptions.ContainsKey(code))} descriptions");
        }

        if (columns.OrdinaryRows.Any(row => !entries[row].Names.ContainsKey("en") || !entries[row].Descriptions.ContainsKey("en")))
        {
            Say.Out.WriteLine($"A known ordinary shrine lacks its English name or description: {Step} keeps its previous catalog");
            return 1;
        }

        AreaExtractor.WriteJson(outFile, new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["sourceRows"] = shrines.RowCount,
            ["shrines"] = entries,
        });
        Say.Out.WriteLine($"Wrote {outFile}: {entries.Count} shrines, {entries.Count(entry => entry.Lesser)} lesser, {entries.Count(entry => entry.Buff.Length > 0)} with a buff");
        return 0;
    }

    private static void Add(SortedDictionary<string, string> into, string language, Dictionary<string, string> texts, string? key)
    {
        if (key != null && texts.TryGetValue(key, out var text))
        {
            into[language] = text;
        }
    }
}
