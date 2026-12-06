using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Index = LibBundle3.Index;

/// <summary>
///     The keys by which a game update shows a navigation cue GGG added to a map (docs/research/map-hints.md#patch-day): the
///     player's "…Seen" voice events (`CharacterAudioEvents` 1384-1400 are the campaign's hints, one each), files named as guides
///     under the terrain and the environment effects, area objects named like a trail, the areas' tile sets (a new act's areas), and
///     the scripts that use the few primitives that point the way or scatter objects around a place. None of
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

    // An area's own object named like a trail (Act 5's `5_8_2/Objects/CorePathVisual`, the Mawdun Mine's rails, the Traitor's
    // Passage seals, Vastiri's stuck spears; layout-rules video, 2026-12-05).
    private static readonly Regex CueObject = new(
        @"^metadata/terrain/gallows/[^/]+/[^/]+/objects/[^/]*(?:path|trail|track|footstep|stuck|spear|seal|rail)[^/]*\.(?:ot|ao)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    // An area's tile set (its folder's `.tsi`): a new act shows as new areas, each to sweep with tools/research/topology/cues.py.
    private static readonly Regex AreaSet = new(@"^metadata/terrain/gallows/(?<area>[^/]+/[^/]+)/[^/]+\.tsi$", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    // Client-scripted scatter thrown around a place at load (the Grelwood's mushrooms around the Grim Tangle).
    private static readonly Regex Scatter = new(@"SpawnObject\s*\(", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex RandomTurn = new(@"SetRandomRotation", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private const string GallowsFolder = "metadata/terrain/gallows/";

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
        keys.AddRange(files.Select(file => file.Path!).Where(path => CueObject.IsMatch(path)).Select(path => $"object:{path.ToLowerInvariant()}"));
        keys.AddRange(files.Select(file => AreaSet.Match(file.Path!)).Where(match => match.Success).Select(match => $"area:{match.Groups["area"].Value.ToLowerInvariant()}"));
        var scripts = new ConcurrentBag<string>();
        BundleFiles.ReadGrouped(
            files.Where(file => file.Path!.EndsWith(ScriptExtension, StringComparison.OrdinalIgnoreCase) &&
                                ScriptFolders.Any(folder => file.Path!.StartsWith(folder, StringComparison.OrdinalIgnoreCase))),
            (file, bytes) =>
            {
                var text = GameFormats.Decode(bytes, file.Path);
                if (GuideScript.IsMatch(text) ||
                    (file.Path!.StartsWith(GallowsFolder, StringComparison.OrdinalIgnoreCase) && Scatter.IsMatch(text) && RandomTurn.IsMatch(text)))
                {
                    scripts.Add($"script:{file.Path!.ToLowerInvariant()}");
                }
            });
        keys.AddRange(scripts);
        return keys.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }
}
