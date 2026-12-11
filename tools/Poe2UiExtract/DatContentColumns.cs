using Index = LibBundle3.Index;

/// <summary>
///     Flag and key columns of the `dat-columns` command, each found by what it holds rather than beside a name, so a
///     column added between them is followed too (docs/compatibility.md). Measured offsets are 0.5.5e's (2026-10-25).
/// </summary>
internal static class DatContentColumns
{
    /// <summary>A flag column is recognised by the rows whose Id carries its word: at least this many of them.</summary>
    private const int MinMarkedRows = 10;

    /// <summary>The campaign has few towns: one an act.</summary>
    private const int MinTowns = 3;

    /// <summary>...and at least this share of the rows the flag is set on (0.5.5e: notable 37%, keystone 40%; others ≤ 1%).</summary>
    private const double MinMarkedShare = 0.25;

    /// <summary>A key column into a table referenced row by row (levels of an effect) reaches nearly all of its rows.</summary>
    private const double MostTargetRows = 0.9;

    /// <summary>A flag that only starts an ascendancy: set on rows whose Id says "start", and on hardly any other (0.5.5f: 36 of 36).</summary>
    private const double MinStartFlagShare = 0.9;

    /// <summary>The ActiveSkills key: target Ids found inside the effect's Id (0.5.5e: 1160 rows, the next column 41).</summary>
    private const int MinNamedKeys = 100;

    /// <summary>The areas a link list holds: some rows have links (0.5.5f: 112 of 448 areas, 252 links).</summary>
    private const int MinLinkedAreas = 50;

    /// <summary>...and most links run both ways, A listing B and B listing A (0.5.5f: 247 of 252, 98%; the other row-index list of WorldAreas, +0x2A0: none).</summary>
    private const double MinSymmetricLinks = 0.8;

    /// <summary>The pins the world map marks for a quest step: filled on many states (0.5.5f: +0x45 on 645 of 1491 rows, 656 keys, 115 pins).</summary>
    private const int MinPinnedStates = 200;

    /// <summary>...and on at least this many times the rows of the next key list into MapPins (0.5.5f: +0x71, another list into the same pins, 285 rows: 2.3 times fewer).</summary>
    private const double PinnedStatesOverNext = 2.0;

    /// <summary>A class's Id is the player's metadata path, which the plugin compares with the player entity's.</summary>
    private const string CharacterFolder = "Metadata/Characters/";

    /// <summary>The columns <see cref="Find"/> yields, so one whose table is gone or renamed is missed rather than silently absent.</summary>
    internal static readonly string[] Names =
    {
        "PassiveSkills.GraphId", "PassiveSkills.Characters", "PassiveSkills.IsKeystone", "PassiveSkills.IsNotable", "PassiveSkills.IsIconOnly",
        "PassiveSkills.IsJewelSocket", "Characters.Id", "GrantedEffects.Id", "WorldAreas.Id", "WorldAreas.IsTown", "WorldAreas.AreaLevel",
        "MapPins.WorldArea", "MapPins.Name", "MapPins.Description", "MapPins.Content", "GrantedEffectsPerLevel.GrantedEffect",
        "GrantedEffects.ActiveSkill", "GrantedEffectStatSetsPerLevel.AdditionalStats", "GrantedEffectStatSetsPerLevel.AdditionalStatsValues",
        "WorldAreas.Connections", "QuestStates.MapPinsKeys",
    };

    /// <summary>
    ///     Columns <see cref="Find"/> yields that a step may do without: the file is written and the step runs when they are not
    ///     found (the mastery flag: a tree with no such rows has none; the world map's quest marks, whose plugin reads check each
    ///     key and say nothing when one does not read, so a patch that blurs the two pin lists costs those marks only).
    /// </summary>
    internal static readonly string[] Optional = { "PassiveSkills.IsIconOnly", "WorldAreas.Connections", "QuestStates.MapPinsKeys" };

    /// <summary>What the passive tree's catalog writes beyond <see cref="Names"/>; each is left out of it when not found.</summary>
    internal const string AscendancyColumn = "PassiveSkills.Ascendancy";
    internal const string AscendancyStartColumn = "PassiveSkills.IsAscendancyStart";
    internal const string VariantTypeColumn = "PassiveSkills.VariantType";

    /// <summary>The stat that tells a skill's additional stats apart from the table's other lists of Stats keys: Rapid Shot's.</summary>
    private const string HeatStat = "maximum_number_of_crossbow_heat_stacks";

    /// <summary>Its value on a level row is 25 + the gem's level (30 at level 5, as the gem's text says); the table has 40 levels a skill.</summary>
    private const int HeatBase = 25;
    private const int MaxGemLevel = 40;

    /// <summary>
    ///     PassiveSkills' key into Ascendancy (the nodes of an ascendancy), the flag of an ascendancy's start and the key into
    ///     PassiveSkillVariantTypes (a node that offers a choice), each found by content; 0.5.5f offsets of the file's rows.
    /// </summary>
    public static IEnumerable<(string Column, int? Offset, int Measured)> FindPassiveExtras(Index index)
    {
        if (DatTable.Open(index, "passiveskills") is not { } passives)
        {
            yield break;
        }

        yield return (AscendancyColumn, DatTable.Open(index, "ascendancy") is { } ascendancies ? FullestKey(passives, ascendancies.RowCount) : null, 0x66);
        yield return (AscendancyStartColumn, FlagOfIds(passives, "start", MinMarkedRows, MinStartFlagShare), 0x76);
        yield return (VariantTypeColumn, DatTable.Open(index, "passiveskillvarianttypes") is { } types ? FullestKey(passives, types.RowCount) : null, 0x1B3);
    }

    public static IEnumerable<(string Column, int? Offset, int Measured)> Find(Index index)
    {
        if (DatTable.Open(index, "passiveskills") is { } passives)
        {
            yield return ("PassiveSkills.GraphId", Nearest(passives, 0x30, offset => PassiveColumnRules.IsUniqueUInt16(passives, offset)), 0x30);
            if (DatTable.Open(index, "characters") is { } characters)
            {
                yield return ("PassiveSkills.Characters", Nearest(passives, 0x3A, offset => PassiveColumnRules.IsKeyListInto(passives, offset, characters.RowCount)), 0x3A);
            }

            yield return ("PassiveSkills.IsKeystone", FlagOfIds(passives, "keystone"), 0x4A);
            yield return ("PassiveSkills.IsNotable", FlagOfIds(passives, "notable"), 0x4B);
            yield return ("PassiveSkills.IsIconOnly", FlagOfIds(passives, "mastery"), 0x54);
            yield return ("PassiveSkills.IsJewelSocket", FlagOfIds(passives, "jewel"), 0x65);
        }

        // The Ids the plugin reads (a class's metadata path, a skill's effect Id, an area's Id): by format at +0, checked here.
        if (DatTable.Open(index, "characters") is { } classes)
        {
            yield return ("Characters.Id", Nearest(classes, 0x0, offset => DatColumnSearch.IsIdColumn(classes, offset, id => id.StartsWith(CharacterFolder, StringComparison.Ordinal))), 0x0);
        }

        if (DatTable.Open(index, "grantedeffects") is { } granted)
        {
            yield return ("GrantedEffects.Id", Nearest(granted, 0x0, offset => DatColumnSearch.IsIdColumn(granted, offset)), 0x0);
        }

        if (DatTable.Open(index, "worldareas") is { } areas)
        {
            yield return ("WorldAreas.Id", Nearest(areas, 0x0, offset => DatColumnSearch.IsIdColumn(areas, offset)), 0x0);
            yield return ("WorldAreas.IsTown", FlagOfIds(areas, "town", MinTowns), 0x14);
            yield return ("WorldAreas.AreaLevel", Nearest(areas, 0x26, offset => IsAreaLevel(areas, offset)), 0x26);

            // A world map pin: its area, and the name and words its popup shows (MapPins, 2026-11-07).
            if (DatTable.Open(index, "mappins") is { } pins)
            {
                var area = Nearest(pins, 0x8, offset => pins.IsKeyColumn(offset, areas.RowCount));
                yield return ("MapPins.WorldArea", area, 0x8);
                var name = area is { } key ? Nearest(pins, 0x28, offset => IsAreaName(pins, offset, key, areas)) : null;
                yield return ("MapPins.Name", name, 0x28);
                yield return ("MapPins.Description", name is { } named ? Nearest(pins, 0x30, offset => offset > named && IsPinText(pins, offset)) : null, 0x30);
                yield return ("MapPins.Content", Nearest(pins, 0x7C, offset => IsContentIcon(pins, offset)), 0x7C);
            }

            // The areas next to an area (row indexes of WorldAreas itself), and the pins a quest state shows (QuestStates, 2026-11-27).
            yield return ("WorldAreas.Connections", Nearest(areas, 0x16, offset => IsLinkList(areas, offset)), 0x16);
            if (DatTable.Open(index, "queststates") is { } states && DatTable.Open(index, "mappins") is { } stepPins)
            {
                yield return ("QuestStates.MapPinsKeys", FullestPinList(states, stepPins.RowCount, 0x45), 0x45);
            }
        }

        var effects = DatTable.Open(index, "grantedeffects");
        if (effects != null && DatTable.Open(index, "grantedeffectsperlevel") is { } levels)
        {
            yield return ("GrantedEffectsPerLevel.GrantedEffect", FullestKey(levels, effects.RowCount), 0x0);
        }

        if (effects != null && DatTable.Open(index, "activeskills") is { } skills)
        {
            yield return ("GrantedEffects.ActiveSkill", NamedKey(effects, skills), 0x4F);
        }

        // A skill's own stats at its gem's level (the plugin's SkillStatSets): keys into Stats and their values, two lists
        // that pair on every row. The table has other lists of Stats keys, so the keys are the list that names the Heat.
        if (DatTable.Open(index, "grantedeffectstatsetsperlevel") is { } levelSets && DatTable.Open(index, "stats") is { } stats)
        {
            var heat = DatColumnSearch.RowOf(stats, HeatStat);
            var keys = heat < 0 ? null : Nearest(levelSets, 0x81, offset => DatColumnSearch.IsKeyList(levelSets, offset, stats.RowCount) && HeatValues(levelSets, offset, null, heat));
            yield return ("GrantedEffectStatSetsPerLevel.AdditionalStats", keys, 0x81);
            yield return ("GrantedEffectStatSetsPerLevel.AdditionalStatsValues",
                keys is { } listed ? Nearest(levelSets, 0x2C, offset => offset != listed && HeatValues(levelSets, listed, offset, heat)) : null, 0x2C);
        }
    }

    /// <summary>
    ///     Whether some rows' key list at <paramref name="keys"/> names the Heat stat and, with <paramref name="values"/>, whether
    ///     that column is the keys' values: an int list as long as the keys on every row (the list after it is as long as two
    ///     key lists together), with Rapid Shot's Heat in the Heat's place on some rows. Other skills give the stat other values.
    /// </summary>
    private static bool HeatValues(DatTable levelSets, int keys, int? values, long heat)
    {
        var (named, rapidShot) = (0, 0);
        for (var row = 0; row < levelSets.RowCount; row++)
        {
            var listed = levelSets.KeyList(row, keys);
            var at = -1;
            for (var i = 0; i < listed.Count && at < 0; i++)
            {
                at = listed[i] == heat ? i : -1;
            }

            named += at >= 0 ? 1 : 0;
            if (values is not { } offset)
            {
                continue;
            }

            var read = levelSets.Int32List(row, offset);
            if (read.Count != listed.Count)
            {
                return false;
            }

            rapidShot += at >= 0 && read[at] is > HeatBase and <= HeatBase + MaxGemLevel ? 1 : 0;
        }

        return named > 0 && (values == null || rapidShot >= MaxGemLevel);
    }

    /// <summary>A list of other rows of the table, filled on many rows, whose links mostly run both ways.</summary>
    private static bool IsLinkList(DatTable table, int offset)
    {
        if (offset + 16 > table.RowSize)
        {
            return false;
        }

        using var probe = DatTable.Probe();
        var lists = new List<IReadOnlyList<long>>();
        for (var row = 0; row < table.RowCount; row++)
        {
            var items = table.RowList(row, offset);
            if (items.Any(item => item < 0 || item >= table.RowCount || item == row))
            {
                return false;
            }

            lists.Add(items);
        }

        var links = lists.Sum(items => items.Count);
        var both = lists.Select((items, row) => items.Count(item => lists[(int)item].Contains(row))).Sum();
        return lists.Count(items => items.Count > 0) >= MinLinkedAreas && both >= links * MinSymmetricLinks;
    }

    /// <summary>
    ///     The key list into MapPins filled on the most rows, when those are many and well over the next such list's (the
    ///     states' tracker pins; the table has a second list into the same pins that few rows fill).
    /// </summary>
    private static int? FullestPinList(DatTable states, int pinRows, int measured)
    {
        using var probe = DatTable.Probe();
        var ranked = Enumerable.Range(0, Math.Max(0, states.RowSize - 16 + 1))
            .Where(offset => DatColumnSearch.IsKeyList(states, offset, pinRows))
            .Select(offset => (Offset: offset, Filled: Enumerable.Range(0, states.RowCount).Count(row => states.KeyList(row, offset).Count > 0)))
            .OrderByDescending(column => column.Filled)
            .ToList();
        if (ranked.Count == 0 || ranked[0].Filled < MinPinnedStates || (ranked.Count > 1 && ranked[0].Offset != measured && ranked[0].Filled < PinnedStatesOverNext * ranked[1].Filled))
        {
            return null;
        }

        // The fullest by far, and no other list of pins nearer where it was measured: the second list (0.5.5f: +0x71) passes
        // every check the plugin makes of a key, so a patch that made it the fuller would have the map's marks said of the
        // wrong places with nothing to tell. Then neither is taken, and the plugin judges its own offset by the row's size.
        var nearest = ranked.MinBy(column => Math.Abs(column.Offset - measured));
        return nearest.Offset == ranked[0].Offset ? ranked[0].Offset : null;
    }

    /// <summary>The fitting offset nearest to where the column was measured.</summary>
    internal static int? Nearest(DatTable table, int measured, Func<int, bool> fits)
    {
        using var probe = DatTable.Probe();
        return Enumerable.Range(0, table.RowSize).OrderBy(offset => Math.Abs(offset - measured)).Where(fits).Select(offset => (int?)offset).FirstOrDefault();
    }

    /// <summary>An area's level: every row 0 to 100, most of them above 1, many values (0.5.5e: +0x26, the Riverbank 1, the Trial's hub 22).</summary>
    private static bool IsAreaLevel(DatTable areas, int offset)
    {
        var values = Enumerable.Range(0, areas.RowCount).Select(row => areas.Int32(row, offset)).ToList();
        return values.All(value => value is >= 0 and <= 100) && values.Count(value => value > 1) * 2 > values.Count && values.Distinct().Count() >= 20;
    }

    /// <summary>The pin's name: for the pin named like its area ("G2_13"), the area's own name, on most of them.</summary>
    private static bool IsAreaName(DatTable pins, int offset, int areaKey, DatTable areas)
    {
        var (own, same) = (0, 0);
        for (var row = 0; row < pins.RowCount; row++)
        {
            if (pins.Key(row, areaKey) is var key and >= 0 && key < areas.RowCount && areas.String((int)key, 0) == pins.String(row, 0))
            {
                own++;
                same += pins.StringOrNull(row, offset) is { Length: > 0 } text && text == areas.String((int)key, 0x8) ? 1 : 0;
            }
        }

        return own >= MinMarkedRows && same * 2 > own;
    }

    /// <summary>The content icon of a pin that is something within its area: "WorldMapContentBoss" and the like on many rows.</summary>
    private static bool IsContentIcon(DatTable pins, int offset) =>
        Enumerable.Range(0, pins.RowCount).All(row => pins.StringOrNull(row, offset) != null) &&
        Enumerable.Range(0, pins.RowCount).Count(row => pins.String(row, offset).StartsWith("WorldMapContent", StringComparison.Ordinal)) >= MinMarkedRows;

    /// <summary>A text column: a readable string on every row, a sentence on many.</summary>
    private static bool IsPinText(DatTable pins, int offset) =>
        Enumerable.Range(0, pins.RowCount).All(row => pins.StringOrNull(row, offset) != null) &&
        Enumerable.Range(0, pins.RowCount).Count(row => pins.String(row, offset).Contains(' ', StringComparison.Ordinal)) >= MinMarkedRows;

    /// <summary>The flag column set on the most rows whose Id carries <paramref name="word"/>, those being a fair share of its rows.</summary>
    private static int? FlagOfIds(DatTable table, string word, int minRows = MinMarkedRows, double minShare = MinMarkedShare)
    {
        var marked = Enumerable.Range(0, table.RowCount).Where(row => table.String(row, 0).Contains(word, StringComparison.OrdinalIgnoreCase)).ToList();
        using var probe = DatTable.Probe();
        return Enumerable.Range(0, table.RowSize)
            .Where(table.IsFlagColumn)
            .Select(offset => (Offset: offset, Marked: marked.Count(row => table.Bool(row, offset)), Set: Enumerable.Range(0, table.RowCount).Count(row => table.Bool(row, offset))))
            .Where(column => column.Marked >= minRows && column.Marked >= column.Set * minShare)
            .OrderByDescending(column => column.Marked)
            .Select(column => (int?)column.Offset)
            .FirstOrDefault();
    }

    /// <summary>The key column that reaches the most rows of its target, nearly all of them.</summary>
    private static int? FullestKey(DatTable table, int targetRows)
    {
        using var probe = DatTable.Probe();
        return Enumerable.Range(0, table.RowSize)
            .Where(offset => table.IsKeyColumn(offset, targetRows))
            .Select(offset => (Offset: offset, Reached: Enumerable.Range(0, table.RowCount).Select(row => table.Key(row, offset)).Where(key => key >= 0).Distinct().Count()))
            .Where(column => column.Reached >= targetRows * MostTargetRows)
            .OrderByDescending(column => column.Reached)
            .Select(column => (int?)column.Offset)
            .FirstOrDefault();
    }

    /// <summary>The key column into <paramref name="targets"/> whose rows' Ids (underscores dropped) most often appear in the row's own Id.</summary>
    private static int? NamedKey(DatTable table, DatTable targets)
    {
        static string Plain(string id) => id.Replace("_", string.Empty).ToLowerInvariant();
        var targetIds = Enumerable.Range(0, targets.RowCount).Select(row => Plain(targets.String(row, 0))).ToArray();
        var ids = Enumerable.Range(0, table.RowCount).Select(row => Plain(table.String(row, 0))).ToArray();
        using var probe = DatTable.Probe();
        var ranked = Enumerable.Range(0, table.RowSize)
            .Where(offset => table.IsKeyColumn(offset, targets.RowCount))
            .Select(offset => (Offset: offset, Named: Enumerable.Range(0, table.RowCount).Count(row => table.Key(row, offset) is var key and >= 0 && targetIds[key].Length > 0 && ids[row].Contains(targetIds[key]))))
            .OrderByDescending(column => column.Named)
            .ToList();
        return ranked.Count > 0 && ranked[0].Named >= MinNamedKeys && (ranked.Count == 1 || ranked[0].Named >= 2 * ranked[1].Named) ? ranked[0].Offset : null;
    }
}
