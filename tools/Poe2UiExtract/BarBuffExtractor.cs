using Index = LibBundle3.Index;

/// <summary>
///     `bar-buffs` command: the buffs a monster's life bar may show, { "flags": { buff id: debuff | curse | both }, "names":
///     { language: { buff id: name } } }, from the two flags of BuffDefinitions (<see cref="BuffColumns.Debuff"/>,
///     <see cref="BuffColumns.Curse"/>; docs/research/patch-gaps-data.md, section 3) on rows that are not Invisible and
///     have a shown name. Which flag is the bar's is not known until a live look, so both are kept. Read-only on the game.
/// </summary>
internal static class BarBuffExtractor
{
    internal const string Step = "bar-buffs";
    private const string IdsOnly = "debuff", CursesOnly = "curse", Both = "both";

    public static int Run(Index index, string outFile)
    {
        if (DatTable.Open(index, "buffdefinitions") is not { } english || BuffColumns.FindBarFlags(english, Step) is not { } columns)
        {
            Say.Out.WriteLine("  BuffDefinitions missing or its columns not found");
            return 1;
        }

        var flags = new SortedDictionary<string, string>(StringComparer.Ordinal);
        for (var row = 0; row < english.RowCount; row++)
        {
            if (Flag(english, row, columns) is { } flag && english.StringOrNull(row, BuffColumns.IdOffset) is { Length: > 0 } id && ShownName(english, row, columns) != null)
            {
                flags.TryAdd(id, flag);
            }
        }

        if (flags.Count == 0)
        {
            Say.Out.WriteLine("  no buff reads as a bar buff: the flags moved");
            return 1;
        }

        Say.Out.WriteLine($"  {flags.Count} bar buffs: {string.Join(", ", flags.GroupBy(pair => pair.Value).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Key} {group.Count()}"))}");
        var names = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);
        foreach (var (code, folder) in AreaExtractor.Languages)
        {
            var table = folder == null ? english : DatTable.OpenTranslated(index, "buffdefinitions", folder);
            if (table == null)
            {
                Say.Out.WriteLine($"  {code}: no BuffDefinitions");
                continue;
            }

            var shown = new SortedDictionary<string, string>(StringComparer.Ordinal);
            for (var row = 0; row < table.RowCount; row++)
            {
                if (table.StringOrNull(row, BuffColumns.IdOffset) is { Length: > 0 } id && flags.ContainsKey(id) && ShownName(table, row, columns) is { } name)
                {
                    shown[id] = name;
                }
            }

            Say.Out.WriteLine($"  {code}: {shown.Count} names");
            names[code] = shown;
        }

        AreaExtractor.WriteJson(outFile, new { flags, names });
        Say.Out.WriteLine($"Wrote {outFile}");
        return 0;
    }

    /// <summary>The flag a visible row carries (debuff, curse or both), or null when it has neither or is Invisible.</summary>
    private static string? Flag(DatTable table, int row, BuffColumns columns)
    {
        if (table.Byte(row, columns.Invisible) != 0)
        {
            return null;
        }

        var (debuff, curse) = (table.Byte(row, columns.Debuff) == 1, table.Byte(row, columns.Curse) == 1);
        return debuff && curse ? Both : debuff ? IdsOnly : curse ? CursesOnly : null;
    }

    private static string? ShownName(DatTable table, int row, BuffColumns columns) =>
        table.StringOrNull(row, columns.Name)?.Trim() is { } name && ClassMechanics.IsShownName(name) ? name : null;
}
