using System.Text;
using System.Text.RegularExpressions;

/// <summary>
///     `world-titles` command: the names objects show only in a WorldDescription, { language: { .ot path without its extension:
///     title } }. The game gives such an object no render name: the real Relic Altar, the Trial's Death Crystals. A .ot's
///     title_text is a ClientStrings key (<see cref="ClientStringColumns"/>). Also "objective:" + path: the tracker line without
///     which an object means nothing, the QuestStates text column that holds it (+0x59, row 655 for the crystals; +0x2C read
///     the same text until 2026-11-10 only because the list before it is empty on that row). Read-only on the game.
/// </summary>
internal static class WorldTitleExtractor
{
    private const string ObjectExtension = ".ot";
    private const string StringsTable = ClientStringColumns.Table;
    private const string ObjectivesTable = "queststates";
    private const int ObjectiveColumn = 0x59;
    private const string ObjectivePrefix = "objective:";

    /// <summary>"[Honour|Honor]: &lt;white&gt;{{0}/{1}}": what the Trial's HUD line starts with, a key of its own in the table.</summary>
    private const string HonourKey = "SanctumResolveValue";
    private const string HonourEntry = "label:honour";

    /// <summary>The last line of an unallocated passive's tooltip.</summary>
    private const string UnallocatedKey = "PassiveNodeUnallocated";
    private const string UnallocatedEntry = "label:unallocated";
    private const string RequirementsUnmetKey = "PassiveNodeRequirementsNotMet";
    private const string RequirementsUnmetEntry = "label:requirements-unmet";

    /// <summary>"Sacred Water: {0}": the Trial's currency, up to its colon.</summary>
    private const string WaterKey = "ItemDisplaySanctumGold";
    private const string WaterEntry = "label:water";

    /// <summary>A world map pin's popup: "Monster Level: {0}" and "Town".</summary>
    private const string PinLevelKey = "WorldPanelPinPopupMonsterLevel";
    private const string PinLevelEntry = "label:pin-level";
    private const string PinTownKey = "WorldPanelPinPopupTown";
    private const string PinTownEntry = "label:pin-town";

    /// <summary>The world map's legend: the word for each picture ("legend:WorldMapContentBoss", "Boss Encounter").</summary>
    private const string LegendPrefix = "legend:";

    private static readonly Regex TitleKey = new("title_text\\s*=\\s*\"([^\"]+)\"", RegexOptions.Compiled);

    /// <summary>What the box says under its title, a ClientStrings key too: what the object is for.</summary>
    private static readonly Regex BodyKey = new("body_text\\s*=\\s*\"([^\"]+)\"", RegexOptions.Compiled);
    private const string BodyPrefix = "body:";

    /// <summary>
    ///     What a script names its minimap mark, a ClientStrings key set over the icon's own label: a Conquerors treasury's
    ///     "Treasure Hutch" on an icon labelled "Treasury Vault". The component keeps only the text's number.
    /// </summary>
    private static readonly Regex MarkKey = new(@"SetMinimapIconText\(\s*(\w+)\s*\)", RegexOptions.Compiled);
    private const string MarkPrefix = "mark:";

    /// <summary>The developers' mark on a text never shown to players.</summary>
    private const string DoNotTranslate = "DNT-";

    /// <summary>A minimap icon's label by its Id: a name of the game's that no object carries.</summary>
    private const string IconPrefix = "icon:";

    /// <summary>A colour around a title: "&lt;white&gt;{Torre petrolífera}".</summary>
    private static readonly Regex Colour = new(@"^<\w+>\{(.*)\}$", RegexOptions.Compiled);

    /// <summary>A size around a legend's word (the Thai table's "&lt;size:32&gt;{…}").</summary>
    private static readonly Regex Sized = new(@"^<[^>]+>\{(.*)\}$", RegexOptions.Compiled);

    /// <summary>A linked word, "[Honour|Honor]" or "[Honour]", shown as its last half, up to the colon of the line.</summary>
    private static readonly Regex LinkedLabel = new(@"^\[(?:[^|\]]*\|)?([^\]]*)\]", RegexOptions.Compiled);

    /// <summary>Death Crystals stand in rooms of other kinds too, still targetable: only this objective makes them real.</summary>
    private static readonly (string Path, string Objective)[] Objectives =
    {
        ("metadata/monsters/marakethsanctumtrial/hazards/hourglasslethal", "Disable the Crystals before time runs out"),
    };

    /// <summary>
    ///     Titles no script names, the game's code drawing the object's box. The medallion of the Valley of the Titans (where the
    ///     clans' relics are set; "Objeto sin nombre, Medallion UI" in the user's logs of 2026-11-11) has one string of its own,
    ///     taken for its name: INFERRED from the key, no file ties the two (docs/research/sweep-2026-11-12.md).
    /// </summary>
    private static readonly (string Path, string Key)[] UnscriptedTitles =
    {
        ("metadata/terrain/gallows/act2/2_6/objects/medallionui", "MedallionWorldObjectDescription"),
    };

    public static int Run(string gameDir, string outFile)
    {
        using var lease = SharedBundles.OpenParsed(gameDir);
        var index = lease.Index;
        var keys = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, key) in UnscriptedTitles)
        {
            keys[path] = key;
        }

        var bodies = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var marks = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in index.Files.Values.Where(file => file.Path != null && file.Path.EndsWith(ObjectExtension, StringComparison.Ordinal)))
        {
            var script = GameFormats.Noted(file.Path, Encoding.Unicode.GetString(file.Read().Span));
            var title = TitleKey.Match(script);
            if (title.Success)
            {
                keys[file.Path![..^ObjectExtension.Length]] = title.Groups[1].Value;
            }

            var body = BodyKey.Match(script);
            if (body.Success)
            {
                bodies[file.Path![..^ObjectExtension.Length]] = body.Groups[1].Value;
            }

            var mark = MarkKey.Match(script);
            if (mark.Success)
            {
                marks[file.Path![..^ObjectExtension.Length]] = mark.Groups[1].Value;
            }
        }

        // Both tables' columns are told in English by rows whose text is known, and read at the same offsets in every language.
        var english = DatTable.Open(index, StringsTable);
        var englishObjectives = DatTable.Open(index, ObjectivesTable);
        if (english == null || englishObjectives == null)
        {
            Say.Out.WriteLine("ClientStrings or QuestStates not found: world-titles left out.");
            return 1;
        }

        var search = new DatColumnSearch();
        var strings = ClientStringColumns.Find(english, search);
        // The second table is extra: without it the keys it alone holds stay unnamed, as before.
        var englishSecond = DatTable.Open(index, ClientStringColumns.SecondTable);
        var secondSearch = new DatColumnSearch();
        var second = englishSecond == null ? null : ClientStringColumns.FindSecond(englishSecond, secondSearch);
        if (englishSecond != null && !secondSearch.Report("world-titles clientstrings2"))
        {
            second = null;
        }

        var objectiveColumn = search.Find(englishObjectives, "QuestStates.Objective", ObjectiveColumn, offset =>
            DatColumnSearch.IsText(englishObjectives, offset, _ => true) && Objectives.All(wanted => DatAnchors.RowWith(englishObjectives, offset, wanted.Objective) >= 0));
        // A minimap icon's label ("Dais of Reckoning"): what the radar table's own labels are often copied from.
        var iconAnchor = NameAnchor.MinimapIcons;
        var englishIcons = DatTable.Open(index, iconAnchor.Table);
        if (englishIcons == null)
        {
            Say.Out.WriteLine("MinimapIcons not found: world-titles left out.");
            return 1;
        }

        var iconLabel = search.Text(englishIcons, iconAnchor.Column, iconAnchor.Measured, known: (DatColumnSearch.RowOf(englishIcons, iconAnchor.Id), text => text == iconAnchor.Name));
        // The map legend's words are extra: without them a picture is said without its kind.
        var legendAnchor = NameAnchor.MapLegends;
        var englishLegends = DatTable.Open(index, legendAnchor.Table);
        var (legendArt, legendName) = (-1, -1);
        if (englishLegends != null)
        {
            var legendSearch = new DatColumnSearch();
            var boss = DatColumnSearch.RowOf(englishLegends, legendAnchor.Id);
            legendName = legendSearch.Text(englishLegends, legendAnchor.Column, legendAnchor.Measured, known: (boss, text => text == legendAnchor.Name));
            legendArt = legendSearch.Text(englishLegends, "WorldMapLegends.Art", 0x8, known: (boss, text => text.EndsWith("/WorldMapContentBoss", StringComparison.Ordinal)));
            if (!legendSearch.Report("world-titles legend"))
            {
                englishLegends = null;
            }
        }

        if (!search.Report("world-titles") || strings is not { } columns)
        {
            return 1;
        }

        var objectiveRows = Objectives.Select(wanted => (wanted.Path, Row: DatAnchors.RowWith(englishObjectives, objectiveColumn, wanted.Objective))).ToList();
        var result = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);
        var languages = AreaExtractor.Languages;
        foreach (var (code, folder) in languages)
        {
            var table = folder == null ? english : DatTable.OpenTranslated(index, StringsTable, folder);
            if (table == null)
            {
                Say.Out.WriteLine($"  {code}: no ClientStrings");
                continue;
            }

            if (!ClientStringColumns.SameShape(english, table))
            {
                Say.Out.WriteLine($"  {code}: ClientStrings differs from the English table in rows or row size: its columns cannot be told, world-titles left out");
                return 1;
            }

            var texts = ClientStringColumns.Read(table, columns);
            var secondTable = second == null || folder == null ? englishSecond : DatTable.OpenTranslated(index, ClientStringColumns.SecondTable, folder);
            if (second is { } secondColumns && secondTable != null && ClientStringColumns.SameShape(englishSecond!, secondTable))
            {
                foreach (var (key, text) in ClientStringColumns.Read(secondTable, secondColumns))
                {
                    texts.TryAdd(key, text); // ClientStrings wins where both hold a key
                }
            }

            var titles = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var (path, key) in keys)
            {
                // A link shows its words ("[DeliriumApexPredators|Apex Predators]"); a "[DNT-UNUSED]" title is no object in play.
                if (texts.TryGetValue(key, out var text) && !text.Contains(DoNotTranslate, StringComparison.Ordinal))
                {
                    titles[path] = GameMarkup.Plain(Colour.Replace(text, "$1"));
                }
            }

            foreach (var (path, key) in bodies)
            {
                if (texts.TryGetValue(key, out var text) && !text.Contains(DoNotTranslate, StringComparison.Ordinal) && GameMarkup.BoxBody(text) is { Length: > 0 } shown)
                {
                    titles[BodyPrefix + path] = shown;
                }
            }

            foreach (var (path, key) in marks)
            {
                if (texts.TryGetValue(key, out var text) && !text.Contains(DoNotTranslate, StringComparison.Ordinal))
                {
                    titles[MarkPrefix + path] = GameMarkup.Plain(Colour.Replace(text, "$1"));
                }
            }

            if (texts.TryGetValue(HonourKey, out var honour) && LinkedLabel.Match(honour) is { Success: true } label)
            {
                titles[HonourEntry] = label.Groups[1].Value;
            }

            if (texts.TryGetValue(WaterKey, out var water) && water.IndexOf('{') is > 0 and var hole)
            {
                titles[WaterEntry] = water[..hole].TrimEnd(' ', ':', '：');
            }

            if (texts.TryGetValue(UnallocatedKey, out var unallocated))
            {
                titles[UnallocatedEntry] = unallocated;
            }

            if (texts.TryGetValue(RequirementsUnmetKey, out var unmet))
            {
                titles[RequirementsUnmetEntry] = unmet;
            }

            // The world map's pin popup, for a pin whose popup the game does not build ("Nivel de monstruos: {0}", "Pueblo").
            if (texts.TryGetValue(PinLevelKey, out var pinLevel) && pinLevel.Contains("{0}", StringComparison.Ordinal))
            {
                titles[PinLevelEntry] = pinLevel;
            }

            if (texts.TryGetValue(PinTownKey, out var pinTown) && pinTown.Length > 0)
            {
                titles[PinTownEntry] = pinTown;
            }

            var icons = folder == null ? englishIcons : DatTable.OpenTranslated(index, iconAnchor.Table, folder);
            if (icons != null && !ClientStringColumns.SameShape(englishIcons, icons))
            {
                Say.Out.WriteLine($"  {code}: MinimapIcons differs from the English table in rows or row size: world-titles left out");
                return 1;
            }

            for (var row = 0; icons != null && row < icons.RowCount; row++)
            {
                if (icons.String(row, 0) is { Length: > 0 } id && icons.StringOrNull(row, iconLabel)?.Trim() is { Length: > 0 } shownOnMap)
                {
                    titles[IconPrefix + id] = shownOnMap;
                }
            }

            var legends = englishLegends == null || folder == null ? englishLegends : DatTable.OpenTranslated(index, legendAnchor.Table, folder);
            for (var row = 0; legends != null && ClientStringColumns.SameShape(englishLegends!, legends) && row < legends.RowCount; row++)
            {
                if (englishLegends!.StringOrNull(row, legendArt) is { } art && art[(art.LastIndexOf('/') + 1)..] is var picture &&
                    picture.StartsWith("WorldMap", StringComparison.Ordinal) && legends.StringOrNull(row, legendName)?.Trim() is { Length: > 0 } word)
                {
                    titles[LegendPrefix + picture] = Sized.Replace(word, "$1");
                }
            }

            var objectives = folder == null ? englishObjectives : DatTable.OpenTranslated(index, ObjectivesTable, folder);
            if (objectives != null && !ClientStringColumns.SameShape(englishObjectives, objectives))
            {
                Say.Out.WriteLine($"  {code}: QuestStates differs from the English table in rows or row size: world-titles left out");
                return 1;
            }

            foreach (var (path, row) in objectiveRows)
            {
                if (row >= 0 && objectives?.StringOrNull(row, objectiveColumn)?.Trim() is { Length: > 0 } text)
                {
                    titles[ObjectivePrefix + path] = text;
                }
            }

            Say.Out.WriteLine($"  {code}: {titles.Count} entries ({keys.Count} objects with a title)");
            result[code] = titles;
        }

        AreaExtractor.WriteJson(outFile, result);
        Say.Out.WriteLine($"Wrote {outFile}: {string.Join(", ", result.Keys)}");
        return 0;
    }
}
