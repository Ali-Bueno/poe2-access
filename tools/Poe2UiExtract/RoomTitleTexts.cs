using Poe2Accessibility.Services;

/// <summary>
///     The place banners of the room files for the `rooms` command: the keys' texts per language (which object shows which key: <see cref="RoomTitles"/>) (docs/research/rooms.md, "Title cards as room names").
/// </summary>
internal static class RoomTitleTexts
{
    private const string DoNotTranslate = "DNT-";

    /// <summary>The keys' texts as { language: { key: text } }, a key a language lacks left out (the plugin falls back to English).</summary>
    public static SortedDictionary<string, SortedDictionary<string, string>> Read(LibBundle3.Index index, ISet<string> wanted)
    {
        var result = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);
        var english = DatTable.Open(index, ClientStringColumns.Table);
        if (english == null || wanted.Count == 0)
        {
            return result;
        }

        var search = new DatColumnSearch();
        var columns = ClientStringColumns.Find(english, search);
        var englishSecond = DatTable.Open(index, ClientStringColumns.SecondTable);
        var secondSearch = new DatColumnSearch();
        var second = englishSecond == null ? null : ClientStringColumns.FindSecond(englishSecond, secondSearch);
        if (!search.Report("rooms titles") || columns is not { } found)
        {
            return result;
        }

        if (englishSecond != null && !secondSearch.Report("rooms titles clientstrings2"))
        {
            second = null;
        }

        foreach (var (code, folder) in AreaExtractor.Languages)
        {
            var table = folder == null ? english : DatTable.OpenTranslated(index, ClientStringColumns.Table, folder);
            if (table == null || !ClientStringColumns.SameShape(english, table))
            {
                Say.Out.WriteLine($"  {code}: ClientStrings missing or of another shape: no room titles in it");
                continue;
            }

            var texts = ClientStringColumns.Read(table, found);
            var secondTable = second == null || folder == null ? englishSecond : DatTable.OpenTranslated(index, ClientStringColumns.SecondTable, folder);
            if (second is { } secondColumns && secondTable != null && ClientStringColumns.SameShape(englishSecond!, secondTable))
            {
                foreach (var (key, text) in ClientStringColumns.Read(secondTable, secondColumns))
                {
                    texts.TryAdd(key, text);
                }
            }

            var titles = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var key in wanted)
            {
                if (texts.TryGetValue(key, out var text) && !text.Contains(DoNotTranslate, StringComparison.Ordinal) && GameMarkup.Plain(text).Trim() is { Length: > 0 } plain)
                {
                    titles[key] = plain;
                }
            }

            result[code] = titles;
        }

        return result;
    }
}
