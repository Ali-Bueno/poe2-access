using System.Text;
using System.Text.Json;
using Index = LibBundle3.Index;

/// <summary>
///     `mod-texts` and `map-mod-texts` commands: the lines the game writes a modifier with, in every language, so the mod can tell which
///     modifier a line written in one language is and say it in another (docs/research/file-catalogs.md, "Modifier texts"):
///     { "source": the file, "texts": [ { "stats": "stat ids", "texts": { language: [ the block's lines as the file holds
///     them: conditions "text" handlers ] } } ] }, a block a line. `mod-texts` reads the file items are described from,
///     <see cref="Source"/>; `map-mod-texts` the one the HUD's Map Modifiers panel uses and adds "keys": { stat id: the key
///     the game holds it under in memory } (docs/research/area-modifiers.md). Conditions and handlers are kept whole for the
///     plugin to apply. Read-only on the game.
/// </summary>
internal static class ModTextExtractor
{
    internal const string Step = "mod-texts";
    internal const string MapStep = "map-mod-texts";

    /// <summary>The descriptions of the stats an item's modifiers hold (advanced_mod_stat_descriptions only includes it).</summary>
    internal const string Source = "data/statdescriptions/stat_descriptions.csd";

    /// <summary>The descriptions of the stats of the area the player is in (the HUD's Map Modifiers panel reads it).</summary>
    internal const string MapSource = "data/statdescriptions/map_stat_descriptions.csd";

    /// <summary>The file no longer reads as this format when more than one line in this many fits nowhere in it.</summary>
    internal const int UnplacedLinesPer = 100;

    // A stat's key in memory is its Stats row plus one (GameIdExtractor.StatKeyFromRow); the two keys were measured in the exe, 2026-11-30 (docs/research/area-modifiers.md).
    private const int StatKeyFromRow = 1;
    private const string FirstStat = "level";
    private const string KnownMapStat = "map_is_corrupted";
    private const string ExceptionalStat = "map_items_drop_exceptional_chance_+%";
    private const int ExceptionalKey = 25443;
    private const string LevelOverrideStat = "map_area_level_override";
    private const int LevelOverrideKey = 11337;

    /// <summary>A file of descriptions: its step, where it is, a block whose texts are known (read from the 0.5.x files, 2026-11-10 and 2026-11-30) and whether its stats' keys are written.</summary>
    internal sealed record TextFile(string Step, string Source, string KnownStat, string KnownEnglish, string KnownSpanish, bool Keyed);

    internal static readonly TextFile Items = new(Step, Source, "base_fire_damage_resistance_%", "Fire Resistance", "fuego", false);
    internal static readonly TextFile Map = new(MapStep, MapSource, KnownMapStat, "Area is corrupted", "corrupta", true);

    private const string KnownSpanishLanguage = "Spanish";

    private static readonly JsonSerializerOptions Json = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>On an index already opened with its paths parsed (the batch command).</summary>
    public static int Run(Index index, string outFile) => Run(index, outFile, Items);

    /// <summary>On an index already opened with its paths parsed (the batch command): the area's descriptions with their keys.</summary>
    public static int RunMap(Index index, string outFile) => Run(index, outFile, Map);

    private static int Run(Index index, string outFile, TextFile kind)
    {
        var (step, source) = (kind.Step, kind.Source);
        if (ReadWithIncludes(index, source, new HashSet<string>(StringComparer.OrdinalIgnoreCase)) is not { } merged)
        {
            Say.Out.WriteLine($"No {source}: {step} left out.");
            return 1;
        }

        // The map file writes its own blocks only; the included ones are mod-texts.json's, and only their keys are kept.
        var parsed = kind.Keyed ? Own(index, source) : merged;
        Say.Out.WriteLine($"  {source}: {parsed.Descriptions.Count} descriptions in {parsed.Lines} lines, {parsed.Unplaced} lines fit nowhere, includes: {(parsed.Includes.Count == 0 ? "none" : string.Join(", ", parsed.Includes))}");
        if (Problem(parsed, kind) is { } problem)
        {
            Say.Out.WriteLine($"  {problem}, {step} keeps its previous catalog");
            return 1;
        }

        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var text = new StringBuilder();
        text.Append("{\n\"source\": ").Append(JsonSerializer.Serialize(source, Json)).Append(",\n\"texts\": [\n");
        var written = 0;
        foreach (var description in parsed.Descriptions)
        {
            var texts = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var (language, lines) in description.Texts)
            {
                if (LanguageCode(language) is not { } code)
                {
                    unknown.Add(language);
                    continue;
                }

                texts[code] = lines;
                counts[code] = counts.GetValueOrDefault(code) + 1;
            }

            if (texts.Count == 0)
            {
                continue;
            }

            text.Append(written++ == 0 ? string.Empty : ",\n").Append(JsonSerializer.Serialize(new { stats = string.Join(' ', description.Stats), texts }, Json));
        }

        text.Append("\n]");
        if (kind.Keyed)
        {
            if (Keys(index, merged, step) is not { } keys)
            {
                return 1;
            }

            text.Append(",\n\"keys\": ").Append(JsonSerializer.Serialize(keys, Json));
            Say.Out.WriteLine($"  {keys.Count} stat keys");
        }

        text.Append("\n}\n");
        if (unknown.Count > 0)
        {
            Say.Out.WriteLine($"  languages the mod has no code for, left out: {string.Join(", ", unknown)}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile))!);
        File.WriteAllText(outFile, text.ToString());
        Say.Out.WriteLine($"Wrote {outFile}: {written} descriptions; {string.Join(", ", counts.Select(pair => $"{pair.Key} {pair.Value}"))}");
        return written > 0 ? 0 : 1;
    }

    private static StatDescriptionFile.Parsed Own(Index index, string path) => StatDescriptionFile.Parse(BundleFiles.Find(index, path)!.ReadText());

    /// <summary>The file's blocks with those of the files it includes (the map file holds 48 of its own); null when it is not in the index.</summary>
    private static StatDescriptionFile.Parsed? ReadWithIncludes(Index index, string path, HashSet<string> seen)
    {
        if (!seen.Add(path) || BundleFiles.Find(index, path) is not { } file)
        {
            return seen.Count == 1 ? null : new StatDescriptionFile.Parsed([], [], [], 0, 0);
        }

        var parsed = StatDescriptionFile.Parse(file.ReadText());
        foreach (var include in parsed.Includes.ToList())
        {
            if (ReadWithIncludes(index, include, seen) is { } included)
            {
                parsed = new StatDescriptionFile.Parsed([.. parsed.Descriptions, .. included.Descriptions], parsed.Includes, [.. parsed.Hidden, .. included.Hidden], parsed.Lines + included.Lines, parsed.Unplaced + included.Unplaced);
            }
        }

        return parsed;
    }

    /// <summary>Each stat of the blocks by its key in memory (Stats row + 1), or null (said) when the Stats table or the measured keys disagree.</summary>
    private static SortedDictionary<string, int>? Keys(Index index, StatDescriptionFile.Parsed parsed, string step)
    {
        if (DatTable.Open(index, "stats") is not { } stats || stats.String(0, 0) != FirstStat)
        {
            Say.Out.WriteLine($"  Stats is missing or does not start as it did: {step} keeps its previous catalog");
            return null;
        }

        var rows = new Dictionary<string, int>(stats.RowCount, StringComparer.Ordinal);
        for (var row = 0; row < stats.RowCount; row++)
        {
            rows.TryAdd(stats.String(row, 0), row);
        }

        var keys = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var missing = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var stat in parsed.Descriptions.SelectMany(description => description.Stats))
        {
            if (rows.TryGetValue(stat, out var row))
            {
                keys[stat] = row + StatKeyFromRow;
            }
            else
            {
                missing.Add(stat);
            }
        }

        if (missing.Count > 0)
        {
            Say.Out.WriteLine($"  stats of the file with no row in Stats, left out: {string.Join(", ", missing)}");
        }

        foreach (var (stat, key) in new[] { (ExceptionalStat, ExceptionalKey), (LevelOverrideStat, LevelOverrideKey) })
        {
            // Neither stat has a description of its own, so they are read from the table, not from the blocks.
            if (!rows.TryGetValue(stat, out var row) || row + StatKeyFromRow != key)
            {
                Say.Out.WriteLine($"  {stat} reads key {(rows.TryGetValue(stat, out var got) ? got + StatKeyFromRow : "none")}, the exe's code says {key}: Stats moved, {step} keeps its previous catalog");
                return null;
            }
        }

        return keys;
    }

    /// <summary>Why the parsed item file must not become a catalog, or null.</summary>
    internal static string? Problem(StatDescriptionFile.Parsed parsed) => Problem(parsed, Items);

    /// <summary>Why the parsed file must not become a catalog, or null: no block, too many lines outside the format, or the known block reading otherwise.</summary>
    private static string? Problem(StatDescriptionFile.Parsed parsed, TextFile kind)
    {
        if (parsed.Descriptions.Count == 0)
        {
            return "no description block was read: the format changed";
        }

        if (parsed.Unplaced * UnplacedLinesPer > parsed.Lines)
        {
            return $"{parsed.Unplaced} of {parsed.Lines} lines fit nowhere in the format: it changed";
        }

        var known = parsed.Descriptions.FirstOrDefault(description => description.Stats.Count == 1 && description.Stats[0] == kind.KnownStat);
        if (known == null)
        {
            Say.Out.WriteLine($"  the known block {kind.KnownStat} is not in the file, so its texts were judged by the format alone");
            return null;
        }

        bool Holds(string language, string words) => known.Texts.TryGetValue(language, out var lines) && lines.Any(line => line.Contains(words, StringComparison.Ordinal));
        return Holds(StatDescriptionFile.English, kind.KnownEnglish) && Holds(KnownSpanishLanguage, kind.KnownSpanish)
            ? null
            : $"the block {kind.KnownStat} no longer reads '{kind.KnownEnglish}' in English and '{kind.KnownSpanish}' in {KnownSpanishLanguage}";
    }

    /// <summary>The mod's code of a language as the file names it; null for one the mod has none for.</summary>
    internal static string? LanguageCode(string language) =>
        language == StatDescriptionFile.English ? "en" : AreaExtractor.LanguageCodes.TryGetValue(language, out var code) ? code : null;
}
