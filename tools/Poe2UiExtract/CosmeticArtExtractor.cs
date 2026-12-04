using Index = LibBundle3.Index;

/// <summary>
///     `cosmetic-art` command: the cosmetic (microtransaction) an icon shows, { language: { art file lower-case: name } },
///     for the Cosmetics panel's slots and pickers ("Art/2DItems/Pets/GhostDog.dds" is the Ghost Dog Pet). MtxTypes holds
///     the cosmetic (Id +0x0, Name found by translation); MtxTypeGameSpecific leads back to it by a key column (+0x0) and
///     holds the icon file (+0x14, dat-kinds 0.5.5e). An icon shared by several cosmetics stays unnamed. Read-only on the game.
/// </summary>
internal static class CosmeticArtExtractor
{
    private const int KeyOffset = 0x0;
    private const int ArtOffset = 0x14;
    private const string ArtPrefix = "Art/";

    public static int Run(Index index, string outFile)
    {
        var types = DatTable.Open(index, "mtxtypes");
        var specific = DatTable.Open(index, "mtxtypegamespecific");
        if (types == null || specific == null)
        {
            Say.Out.WriteLine("  the MtxTypes or MtxTypeGameSpecific table is missing");
            return 1;
        }

        var search = new DatColumnSearch();
        var keyColumn = search.Key(specific, "MtxTypeGameSpecific.MtxType", KeyOffset, types);
        var artColumn = search.Text(specific, "MtxTypeGameSpecific.Art", ArtOffset, text => text.StartsWith(ArtPrefix, StringComparison.OrdinalIgnoreCase), after: keyColumn);
        if (!search.Report("cosmetic-art"))
        {
            return 1;
        }

        if (DatColumnExtractor.NameColumn(index, NameAnchor.Cosmetics) is not { } nameColumn)
        {
            return 1;
        }

        var byType = new Dictionary<int, HashSet<string>>();
        for (var row = 0; row < specific.RowCount; row++)
        {
            var type = specific.Key(row, keyColumn);
            if (type < 0 || type >= types.RowCount || specific.StringOrNull(row, artColumn) is not { } art || !art.StartsWith(ArtPrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!byType.TryGetValue((int)type, out var set))
            {
                byType[(int)type] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            set.Add(art);
        }

        return ArtNames.Write(index, "mtxtypes", nameColumn, row => byType.TryGetValue(row, out var set) ? set : Enumerable.Empty<string>(), "cosmetic icons", outFile);
    }
}
