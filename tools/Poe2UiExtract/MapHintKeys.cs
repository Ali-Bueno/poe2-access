using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Index = LibBundle3.Index;

/// <summary>
///     The keys by which a game update shows a navigation cue GGG added to a map (docs/research/map-hints.md#patch-day): the
///     player's "…Seen" voice events (`CharacterAudioEvents` 1384-1400 are the campaign's hints, one each), files named as guides
///     under the terrain and the environment effects, and the scripts that use the few primitives that point the way. None of
///     them says where a cue leads, so a new key is news to read, not a row of catalog/map-hints.json.
/// </summary>
internal static class MapHintKeys
{
    public const string Table = "maphints";

    private const string EventTable = "characteraudioevents";
    private const string EventSuffix = "Seen";
    private const string ScriptExtension = ".ot";

    private static readonly string[] Folders = { "metadata/terrain/", "metadata/effects/environment/" };

    // Every script: the Act 3 survivors who name the next area's side are monsters (`TreasureHunters/TreasureHunter_01/GwendolynAlbright.ot`).
    private static readonly string[] ScriptFolders = { "metadata/" };

    private static readonly string[] FileExtensions = { ".ot", ".ao", ".arm", ".tmd", ".et" };

    // 0.5.5f: 35 files, every one a cue or its effect (the seals, the roots, the signposts, the line effects, Vastiri's
    // pointer rooms) but the Expedition's chest markers.
    private static readonly Regex GuideName = new(@"wayfind|breadcrumb|signpost|pointer|_direction|/direction\.", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    // 0.5.5f: the minimap reveals (checkpoints, Act 3's camps, Act 4's warrens), the seals' compass, the effigies' flames,
    // the Act 3 survivors' compass words, a global the server finds a guide by.
    private static readonly Regex GuideScript = new(
        @"RevealMinimapInRadius|UpdatePlayerPointer|Attraction_Point|cardinaldirection|point_direction|globals\.\w*(?:wayfinder|pointer|guide)\w*\s*=\s*this",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>The keys, sorted; null when the voice events' table cannot be read.</summary>
    public static IReadOnlyList<string>? Read(Index index)
    {
        var table = DatTable.Open(index, EventTable);
        if (table == null || !DatColumnSearch.IsText(table, 0, _ => true))
        {
            return null;
        }

        var keys = new List<string>();
        for (var row = 0; row < table.RowCount; row++)
        {
            if (table.String(row, 0) is { Length: > 0 } id && id.EndsWith(EventSuffix, StringComparison.Ordinal))
            {
                keys.Add($"event:{id}");
            }
        }

        var files = index.Files.Values.Where(file => file.Path != null).ToList();
        keys.AddRange(files
            .Select(file => file.Path!)
            .Where(path => Folders.Any(folder => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase)) &&
                           FileExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) && GuideName.IsMatch(path))
            .Select(path => $"file:{path.ToLowerInvariant()}"));
        var scripts = new ConcurrentBag<string>();
        BundleFiles.ReadGrouped(
            files.Where(file => file.Path!.EndsWith(ScriptExtension, StringComparison.OrdinalIgnoreCase) &&
                                ScriptFolders.Any(folder => file.Path!.StartsWith(folder, StringComparison.OrdinalIgnoreCase))),
            (file, bytes) =>
            {
                if (GuideScript.IsMatch(GameFormats.Decode(bytes, file.Path)))
                {
                    scripts.Add($"script:{file.Path!.ToLowerInvariant()}");
                }
            });
        keys.AddRange(scripts);
        return keys.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }
}
