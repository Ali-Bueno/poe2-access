using Index = LibBundle3.Index;

/// <summary>
///     The part the art catalogs (`currency-art`, `cosmetic-art`) share: for each language, the name of the row an icon
///     file belongs to, { language: { art file lower-case: name } }. An icon shared by several names stays unnamed.
/// </summary>
internal static class ArtNames
{
    /// <summary>Writes the catalog; <paramref name="artOf"/> gives the icon files of a row of <paramref name="table"/> (the same in every language).</summary>
    public static int Write(Index index, string table, int nameColumn, Func<int, IEnumerable<string>> artOf, string noun, string outFile)
    {
        var english = DatTable.Open(index, table);
        if (english == null)
        {
            Say.Out.WriteLine($"  the {table} table is missing");
            return 1;
        }

        var arts = Enumerable.Range(0, english.RowCount).Select(row => artOf(row).ToList()).ToList();
        var result = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);
        foreach (var (code, folder) in AreaExtractor.Languages)
        {
            var translated = folder == null ? english : DatTable.OpenTranslated(index, table, folder);
            if (translated == null)
            {
                continue;
            }

            var byArt = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            for (var row = 0; row < translated.RowCount; row++)
            {
                if (arts[row].Count == 0 || translated.StringOrNull(row, nameColumn)?.Trim() is not { Length: > 0 } name)
                {
                    continue;
                }

                foreach (var art in arts[row])
                {
                    byArt[art] = byArt.TryGetValue(art, out var other) && other != name ? null : name;
                }
            }

            var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var (art, name) in byArt)
            {
                if (name != null)
                {
                    names[art.ToLowerInvariant()] = name;
                }
            }

            Say.Out.WriteLine($"  {code}: {names.Count} {noun} ({byArt.Count(pair => pair.Value == null)} shared by several items)");
            result[code] = names;
        }

        AreaExtractor.WriteJson(outFile, result);
        Say.Out.WriteLine($"Wrote {outFile}: {string.Join(", ", result.Keys)}");
        return 0;
    }
}
