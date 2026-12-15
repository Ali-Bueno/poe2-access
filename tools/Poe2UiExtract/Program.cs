using System;
using System.IO;
using System.Linq;
using Index = LibBundle3.Index;

/// <summary>The extractor's commands, callable in process (the mod's executable runs them for the game data).</summary>
public static class Extractor
{
    /// <summary>The suffix of a batch output still being written; it is renamed when complete.</summary>
    public const string BatchPartSuffix = ".part";

    /// <summary>How a batch result line starts: "batch places done in 15.2 s".</summary>
    public const string BatchLinePrefix = "batch ";

    /// <summary>How a line starts that says a step did all it could but left a piece out (or kept the previous entry of it): the step still succeeds, and the piece is logged and listed, never spoken.</summary>
    public const string PartialPrefix = "PARTIAL ";

    /// <summary>Where a batch result line carries what a step left out: "batch spectres done in 0.2 s; partial: ...".</summary>
    public const string PartialMark = "; partial: ";

    /// <summary>How the line saying the bundle index failed starts (not a step's result line, which the launcher counts).</summary>
    public const string BatchIndexLinePrefix = "batch-index ";

    /// <summary>How the `sounds` line naming the cues the banks lacked starts.</summary>
    public const string SoundsMissingPrefix = SoundExtractor.MissingPrefix;

    /// <summary>How the `sounds` line naming a cue that plays a stand-in starts.</summary>
    public const string SoundsFallbackPrefix = SoundExtractor.FallbackPrefix;

    /// <summary>The exit code of a batch whose bundle index would not open.</summary>
    public const int BundleIndexExit = BundleIndexCheck.ExitCode;

    /// <summary>What the launcher lists as failed when the bundle index would not open (one entry, not one a step).</summary>
    public const string BundleIndexName = BundleIndexCheck.Name;

    /// <summary>Until disposed, the game's index stays open between the runs made (the batch, then the object sounds).</summary>
    public static IDisposable KeepIndexOpen() => SharedBundles.Keep();

    /// <summary>Lets go of the buffers bundles were unpacked into; call it when no more extraction runs in this process.</summary>
    public static void ReleaseBuffers() => BundleBuffers.Drop();

    /// <summary>Tells the batch running that nobody waits for it any more: it starts no more steps and leaves no output.</summary>
    public static void Abandon() => Batch.Abandon();

    /// <summary>Runs one command line; the exit code, 0 when it made its output.</summary>
    public static int Run(string[] args)
    {
        OodleLibrary.Register();
        if (int.TryParse(Environment.GetEnvironmentVariable("POE2_EXTRACT_PARALLEL"), out var parallel))
        {
            Batch.MaxParallel = parallel; // measuring only
        }

        try
        {
            // A batch judges each of its steps; a command run alone is judged here, a research aid not at all.
            var audit = DatColumnAudit.Start();
            var formats = GameFormats.Start();
            var code = Dispatch(args);
            return code == 0 && args.Length > 0 && !ResearchCommands.Contains(args[0]) && !(audit.Report(args[0]) & formats.Report(args[0])) ? 1 : code;
        }
        finally
        {
            if (!SharedBundles.Keeping)
            {
                GameContent.CloseAll(); // a kept index may read through the GGPK: it is closed with the index
            }

            ProjectileSpeeds.Release();
        }
    }

    /// <summary>The commands that print for a person and try columns as they go: their reads are not judged.</summary>
    private static readonly HashSet<string> ResearchCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "paths", "cat", "cat-all", "note-marks", "ot-with", "ao-sounds", "object-links", "dat-strings", "dat-row-strings", "dat-rows", "dat-kinds", "dat-keys", "bank-samples", SequenceCommand,
    };

    private const string SequenceCommand = "sequence";
    private const string SequenceSeparator = "--";

    /// <summary>Several command lines in one process with the index kept open between them, as the launcher runs them; the worst exit code.</summary>
    private static int RunSequence(string[] args)
    {
        using var kept = KeepIndexOpen();
        var worst = 0;
        var line = new List<string>();
        foreach (var word in args.Skip(1).Append(SequenceSeparator))
        {
            if (word != SequenceSeparator)
            {
                line.Add(word);
                continue;
            }

            if (line.Count > 0)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var code = Run(line.ToArray());
                Say.Out.WriteLine($"{SequenceCommand} {line[0]} exit {code} in {watch.Elapsed.TotalSeconds:0.0} s");
                worst = Math.Max(worst, code);
                line.Clear();
            }
        }

        return worst;
    }

    private static int Dispatch(string[] args)
    {
        // Args: sequence <command line> -- <command line> [...]  -- measuring aid: the launcher's runs (batch, sounds, object-sounds) in one process.
        if (args.Length > 1 && string.Equals(args[0], SequenceCommand, StringComparison.OrdinalIgnoreCase))
        {
            return RunSequence(args);
        }


        // Args: drill <gameDir> [extraBytes]  -- the regression drill: steps on tables whose rows are lengthened in memory.
        if (args.Length > 1 && string.Equals(args[0], "drill", StringComparison.OrdinalIgnoreCase))
        {
            return Drill.Run(args[1], args.Length > 2 && int.TryParse(args[2], out var extra) ? extra : 16);
        }

        // Args: catalog <uiRootDir> <outJson>  -- parse extracted .ui scripts into a JSON control catalog.
        if (args.Length > 0 && string.Equals(args[0], "catalog", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length < 3)
            {
                Say.Out.WriteLine("Usage: Poe2UiExtract.exe catalog <uiRootDir> <outJson>");
                return 1;
            }
            return CatalogGenerator.Run(args[1], args[2]);
        }

        // Args: sounds <gameDir> [outDir] [itemSoundsJson]  -- decode the audio-cue set (plus the drop samples named in the item
        // catalog, as items/<sample>.wav) from the FMOD banks into WAV files + manifest.txt.
        if (args.Length > 0 && string.Equals(args[0], "sounds", StringComparison.OrdinalIgnoreCase))
        {
            string game = args.Length > 1 ? args[1] : @"D:\games\steam\steamapps\common\Path of Exile 2";
            return SoundExtractor.Run(game, args.Length > 2 ? args[2] : @"Poe2Accessibility\sounds",
                args.Length > 3 ? args[3] : @"Poe2Accessibility\catalog\item-sounds.json");
        }

        // Args: bank-samples <gameDir> <outDir> <bank,bank...> [filter]  -- research aid: a bank's samples as WAV to audition.
        if (args.Length > 3 && string.Equals(args[0], "bank-samples", StringComparison.OrdinalIgnoreCase))
        {
            return SoundExtractor.DumpBanks(args[1], args[2], args[3].Split(','), args.Length > 4 ? args[4] : string.Empty);
        }

        // Args: paths <gameDir> <part>  -- research aid: every bundled file path containing <part> (quest reward icons' names).
        if (args.Length > 2 && string.Equals(args[0], "paths", StringComparison.OrdinalIgnoreCase))
        {
            using var pathIndex = OpenLoose(args[1]);
            foreach (var path in pathIndex.Files.Values.Select(file => file.Path).Where(path => path != null && path.Contains(args[2], StringComparison.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase))
            {
                Say.Out.WriteLine(path);
            }

            return 0;
        }

        // Args: cat <gameDir> <path> [maxChars]  -- research aid: a bundled UTF-16 text file (.ao, .aoc, .ot) printed as text.
        if (args.Length > 2 && string.Equals(args[0], "cat", StringComparison.OrdinalIgnoreCase))
        {
            using var catIndex = OpenLoose(args[1]);
            var catFile = catIndex.Files.Values.FirstOrDefault(file => string.Equals(file.Path, args[2], StringComparison.OrdinalIgnoreCase));
            if (catFile == null)
            {
                Say.Out.WriteLine($"No file {args[2]}");
                return 1;
            }

            var text = catFile.ReadText();
            Say.Out.WriteLine(args.Length > 3 ? text[..Math.Min(text.Length, int.Parse(args[3]))] : text);
            return 0;
        }

        // Args: cat-all <gameDir> <part> [extension]  -- research aid: the text of every bundled file whose path holds <part> (".ot" unless
        // another extension is given), each under a "=== path" line. One opening of the index for them all, where cat takes seconds a file.
        if (args.Length > 2 && string.Equals(args[0], "cat-all", StringComparison.OrdinalIgnoreCase))
        {
            var extension = args.Length > 3 ? args[3] : ".ot";
            using var allIndex = OpenLoose(args[1]);
            foreach (var file in allIndex.Files.Values.Where(file => file.Path != null && file.Path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                && file.Path.Contains(args[2], StringComparison.OrdinalIgnoreCase)).OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase))
            {
                Say.Out.WriteLine($"=== {file.Path}");
                Say.Out.WriteLine(file.ReadText());
            }

            return 0;
        }

        // Args: ot-with <gameDir> <text>  -- research aid: every .ot whose text holds <text>, one path a line.
        if (args.Length > 2 && string.Equals(args[0], "ot-with", StringComparison.OrdinalIgnoreCase))
        {
            using var otIndex = OpenLoose(args[1]);
            foreach (var file in otIndex.Files.Values.Where(file => file.Path != null && file.Path.EndsWith(".ot", StringComparison.Ordinal)))
            {
                if (System.Text.Encoding.Unicode.GetString(file.Read().ToArray()).Contains(args[2], StringComparison.Ordinal))
                {
                    Say.Out.WriteLine(file.Path);
                }
            }

            return 0;
        }

        // Args: ao-sounds <gameDir> <pathPart>  -- research aid: every .ao whose path contains <pathPart> with the sound
        // events it plays (path <TAB> distinct "Audio/..." filenames).
        if (args.Length > 2 && string.Equals(args[0], "ao-sounds", StringComparison.OrdinalIgnoreCase))
        {
            using var aoIndex = OpenLoose(args[1]);
            var audioName = new System.Text.RegularExpressions.Regex("""
                "filename"\s*:\s*"(Audio/[^"]+)"
                """);
            foreach (var file in aoIndex.Files.Values.Where(file => file.Path != null && file.Path.EndsWith(".ao", StringComparison.OrdinalIgnoreCase)
                && file.Path.Contains(args[2], StringComparison.OrdinalIgnoreCase)).OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase))
            {
                var aoText = System.Text.Encoding.Unicode.GetString(file.Read().ToArray());
                var names = audioName.Matches(aoText).Select(match => match.Groups[1].Value).Distinct().ToList();
                Say.Out.WriteLine($"{file.Path}	{string.Join(" | ", names)}");
            }

            return 0;
        }

        // Args: object-sounds <gameDir> <outDir>  -- the sound the game gives each object the word list does not name.
        if (args.Length > 2 && string.Equals(args[0], "object-sounds", StringComparison.OrdinalIgnoreCase))
        {
            return ObjectSoundExtractor.Run(args[1], args[2]);
        }

        // Args: object-links <gameDir>  -- research aid: every chest-like object and the sound the game gives it.
        if (args.Length > 1 && string.Equals(args[0], "object-links", StringComparison.OrdinalIgnoreCase))
        {
            using var linkIndex = OpenLoose(args[1]);
            foreach (var (path, sound) in ObjectSoundLinks.Read(linkIndex) ?? new())
            {
                Say.Out.WriteLine($"{path}	{sound}");
            }

            return 0;
        }

        // Args: dat-strings <gameDir> <table> [language] [rows]  -- research aid: every string column of a table's first rows.
        if (args.Length > 2 && string.Equals(args[0], "dat-strings", StringComparison.OrdinalIgnoreCase))
        {
            using var bundles = OpenLoose(args[1]);
            var language = args.Length > 3 && args[3] != "english" ? args[3] : null;
            var table = language == null ? DatTable.Open(bundles, args[2]) : DatTable.OpenTranslated(bundles, args[2], language);
            if (table == null)
            {
                Say.Out.WriteLine($"No table {args[2]}");
                return 1;
            }

            var rows = Math.Min(table.RowCount, args.Length > 4 ? int.Parse(args[4]) : 20);
            Say.Out.WriteLine($"{args[2]}: {table.RowCount} rows of 0x{table.RowSize:X} bytes");
            for (var offset = 0; offset + 8 <= table.RowSize; offset++)
            {
                var texts = Enumerable.Range(0, rows).Select(row => table.StringOrNull(row, offset)).ToList();
                if (texts.Count(text => text != null) >= rows * 0.8 && texts.Any(text => !string.IsNullOrEmpty(text)))
                {
                    Say.Out.WriteLine($"+0x{offset:X}: {string.Join(" | ", texts.Select(text => text ?? "?"))}");
                }
            }

            return 0;
        }

        // Args: dat-kinds <gameDir> <table> [language] [id substring | #row,row]  -- research aid: the table laid out by what its
        // bytes hold, a column a line (text, key, list, flag, runs of numbers), with the first value it has or, given an Id
        // or row numbers, the values of those rows; the judge the steps' second opinion uses.
        if (args.Length > 2 && string.Equals(args[0], "dat-kinds", StringComparison.OrdinalIgnoreCase))
        {
            using var bundles = OpenLoose(args[1]);
            var table = args.Length > 3 && args[3] != "english" ? DatTable.OpenTranslated(bundles, args[2], args[3]) : DatTable.Open(bundles, args[2]);
            if (table == null)
            {
                Say.Out.WriteLine($"No table {args[2]}");
                return 1;
            }

            Say.Out.WriteLine($"{table.Name}: {table.RowCount} rows of 0x{table.RowSize:X} bytes");
            var layout = DatColumnKinds.Layout(table).ToList();
            var rows = args.Length <= 4 ? null
                : args[4].StartsWith('#') ? args[4][1..].Split(',').Select(int.Parse).Where(row => row >= 0 && row < table.RowCount).ToList()
                : Enumerable.Range(0, table.RowCount).Where(row => (table.StringOrNull(row, 0) ?? string.Empty).Contains(args[4], StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var row in rows ?? new List<int> { -1 })
            {
                Say.Out.WriteLine(row < 0 ? "offset\tbytes\tkind\tfirst value" : $"row {row}:");
                foreach (var (offset, kind, width) in layout)
                {
                    var value = row < 0 ? DatColumnKinds.Sample(table, offset, kind, width) : DatColumnKinds.Value(table, row, offset, kind, width);
                    Say.Out.WriteLine($"+0x{offset:X}\t{width}\t{DatColumnKinds.Name(kind)}\t{value.ReplaceLineEndings(" / ")}");
                }
            }

            return 0;
        }

        // Args: dat-keys <gameDir> <table> <target table>  -- research aid: every offset of the table that reads as a 16-byte key
        // into the target on every row, with how many rows hold one and the last three of them (Id -> the target's Id).
        if (args.Length > 3 && string.Equals(args[0], "dat-keys", StringComparison.OrdinalIgnoreCase))
        {
            using var bundles = OpenLoose(args[1]);
            var (table, target) = (DatTable.Open(bundles, args[2]), DatTable.Open(bundles, args[3]));
            if (table == null || target == null)
            {
                Say.Out.WriteLine($"No table {(table == null ? args[2] : args[3])}");
                return 1;
            }

            Say.Out.WriteLine($"{table.Name}: {table.RowCount} rows of 0x{table.RowSize:X} bytes; {target.Name}: {target.RowCount} rows");
            for (var offset = 0; offset < table.RowSize; offset++)
            {
                if (!DatColumnSearch.IsKey(table, offset, target.RowCount, wide: true))
                {
                    continue;
                }

                var held = Enumerable.Range(0, table.RowCount).Where(row => table.Key(row, offset) >= 0).ToList();
                var samples = held.TakeLast(3).Select(row => $"{table.StringOrNull(row, 0)} -> {DatAnchors.IdOf(target, table.Key(row, offset))}");
                Say.Out.WriteLine($"+0x{offset:X}\t{held.Count} rows\t{string.Join(" | ", samples)}");
            }

            return 0;
        }

        // Args: dat-row-strings <gameDir> <table> <id substring> [language]  -- research aid: every text column of the rows whose id
        // matches, one "+offset: text" line each.
        if (args.Length > 3 && string.Equals(args[0], "dat-row-strings", StringComparison.OrdinalIgnoreCase))
        {
            using var bundles = OpenLoose(args[1]);
            var english = DatTable.Open(bundles, args[2]);
            var table = args.Length > 4 && args[4] != "english" ? DatTable.OpenTranslated(bundles, args[2], args[4]) : english;
            if (english == null || table == null)
            {
                Say.Out.WriteLine($"No table {args[2]}");
                return 1;
            }

            for (var row = 0; row < english.RowCount; row++)
            {
                var id = english.StringOrNull(row, 0) ?? string.Empty;
                if (id.Contains(args[3], StringComparison.OrdinalIgnoreCase))
                {
                    Say.Out.WriteLine($"{row} {id}:");
                    for (var offset = 8; offset + 8 <= table.RowSize; offset += 4)
                    {
                        if (table.StringOrNull(row, offset) is { Length: > 1 } text && text.Any(char.IsLetter))
                        {
                            Say.Out.WriteLine($"  +0x{offset:X}: {text.Replace("\n", " / ")}");
                        }
                    }
                }
            }

            return 0;
        }

        // Args: dat-rows <gameDir> <table> <id substring>  -- research aid: the raw bytes (as int32s) of the rows whose id matches.
        if (args.Length > 3 && string.Equals(args[0], "dat-rows", StringComparison.OrdinalIgnoreCase))
        {
            using var bundles = OpenLoose(args[1]);
            var table = DatTable.Open(bundles, args[2]);
            if (table == null)
            {
                Say.Out.WriteLine($"No table {args[2]}");
                return 1;
            }

            for (var row = 0; row < table.RowCount; row++)
            {
                var id = table.StringOrNull(row, 0) ?? string.Empty;
                if (id.Contains(args[3], StringComparison.OrdinalIgnoreCase))
                {
                    var words = Enumerable.Range(0, (table.RowSize - 8) / 2).Select(at => 8 + (at * 2)).Where(at => at + 4 <= table.RowSize)
                        .Select(at => $"+{at:X}={table.Int32(row, at)}");
                    Say.Out.WriteLine($"{row} {id}: {string.Join(' ', words)}");
                }
            }

            return 0;
        }

        // Args: item-sounds <gameDir> [outFile] [explain]  -- base item id -> drop sample (ItemDrops.bank) from the dat tables as JSON;
        // with explain, the sound events of every base whose id holds that text ("Staves/") and what each gave.
        if (args.Length > 0 && string.Equals(args[0], "item-sounds", StringComparison.OrdinalIgnoreCase))
        {
            string game = args.Length > 1 ? args[1] : @"D:\games\steam\steamapps\common\Path of Exile 2";
            return OnIndex(game, index => ItemSoundExtractor.Run(game, index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\item-sounds.json",
                args.Length > 3 ? args[3] : null));
        }

        // Args: hit-times <gameDir> [outFile] [auditFile]  -- when each monster attack lands and what kind of threat it is, from the
        // animation data and the skill tables, for dodge warnings; the audit lists where the kind disagrees with the name.
        if (args.Length > 1 && string.Equals(args[0], "hit-times", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => HitTimeExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\hit-times.txt", args.Length > 3 ? args[3] : null));
        }

        // Args: hazards <gameDir> [outFile]  -- buffs from standing in harmful ground, for the hazard alarm.
        if (args.Length > 1 && string.Equals(args[0], "hazards", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => HazardExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\hazards.txt"));
        }

        // Args: attack-reach <gameDir> [outFile]  -- how far each monster animation clip's blow reaches and lands, from the .ao files.
        if (args.Length > 1 && string.Equals(args[0], "attack-reach", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => AttackReachExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\attack-reach.txt"));
        }

        // Args: action-types <gameDir> [outFile]  -- the Id of every ActionTypes row.
        if (args.Length > 1 && string.Equals(args[0], "action-types", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ActionTypeExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\action-types.txt"));
        }

        // Args: telegraphs <gameDir> [outDir]  -- what the game draws before a monster skill lands: telegraph-skills, -effects and -monsters.txt.
        if (args.Length > 1 && string.Equals(args[0], "telegraphs", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => TelegraphExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog"));
        }

        // Args: game-ids <gameDir> [outFile]  -- the game's numbers for animations and stats, in place of GameHelper's old enums.
        if (args.Length > 1 && string.Equals(args[0], "game-ids", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => GameIdExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\game-ids.txt"));
        }

        // Args: game-stats <gameDir> [outFile]  -- the host's GameStats enum from every Stats row, after a patch that moved them.
        if (args.Length > 1 && string.Equals(args[0], "game-stats", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => GameIdExtractor.WriteStatEnum(index, args.Length > 2 ? args[2] : StatEnumSource.DefaultPath));
        }

        // Args: game-keys <gameDir> [outFile]  -- the Ids of the tables a player meets, to tell what a patch added.
        if (args.Length > 1 && string.Equals(args[0], "game-keys", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => GameKeyExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\game-keys.txt"));
        }

        // Args: game-names <gameDir> [outFile]  -- the names the plugin's rules match, each looked up in the game's files.
        if (args.Length > 1 && string.Equals(args[0], "game-names", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => GameNameExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\game-names.txt"));
        }

        // Args: cull-skills <gameDir> [outFile]  -- granted effects that deal Culling Strike, for the mod's culling cue.
        if (args.Length > 1 && string.Equals(args[0], "cull-skills", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => CullSkillExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\cull-skills.txt"));
        }

        // Args: class-mechanics <gameDir> [outFile]  -- resources, limits, buff names and skill types for the class mechanics (docs/research/class-mechanics.md).
        if (args.Length > 1 && string.Equals(args[0], "class-mechanics", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ClassMechanicExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\class-mechanics.json"));
        }

        // Args: places <gameDir> [outFile]  -- named map pieces and props for the place announcements (docs/research/places.md).
        if (args.Length > 1 && string.Equals(args[0], "places", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => PlaceExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\places.json"));
        }

        // Args: rooms <gameDir> [outFile]  -- the named rooms of the room files as tile-class patterns (docs/research/rooms.md).
        if (args.Length > 1 && string.Equals(args[0], "rooms", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => RoomExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\rooms.json"));
        }

        // Args: gems <gameDir> [outFile]  -- skill and support gems, their names, tags and skills (docs/research/file-catalogs.md).
        if (args.Length > 1 && string.Equals(args[0], "gems", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => GemExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\gems.json"));
        }

        // Args: passive-tree <gameDir> [outFile]  -- the passive tree's nodes, links, class starts and names from the graph file and PassiveSkills.
        if (args.Length > 1 && string.Equals(args[0], "passive-tree", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => PassiveTreeExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\passive-tree.json"));
        }

        // Args: item-bases <gameDir> [outFile]  -- every base a character wears or wields: class, level, defences and names (docs/research/file-catalogs.md).
        if (args.Length > 1 && string.Equals(args[0], "item-bases", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ItemBaseExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\item-bases.json"));
        }

        // Args: mod-texts <gameDir> [outFile]  -- the lines the game writes a modifier with, per language, from the stat description file.
        if (args.Length > 1 && string.Equals(args[0], "mod-texts", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ModTextExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\mod-texts.json"));
        }

        // Args: map-mod-texts <gameDir> [outFile]  -- the lines of the area's modifiers (the HUD's Map Modifiers panel) and each stat's key in memory.
        if (args.Length > 1 && string.Equals(args[0], ModTextExtractor.MapStep, StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ModTextExtractor.RunMap(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\map-mod-texts.json"));
        }

        // Args: mod-stats <gameDir> [outFile]  -- each modifier's stats and what they roll, in the order its values follow (docs/research/item-mods.md).
        if (args.Length > 1 && string.Equals(args[0], ModStatColumns.Step, StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ModStatExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\mod-stats.json"));
        }

        // Args: experience <gameDir> [outFile]  -- the total experience each character level starts at.
        if (args.Length > 1 && string.Equals(args[0], "experience", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ExperienceExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\experience.json"));
        }

        // Args: inline-icons <gameDir> [outFile]  -- the markup images a text shows as pictures (<<village_gold>>), token TAB art.
        if (args.Length > 1 && string.Equals(args[0], "inline-icons", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => InlineIconExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\inline-icons.txt"));
        }

        // Args: item-names <gameDir> [outFile]  -- currency and quest item names per language, for inline item art in legends and radar-table labels.
        if (args.Length > 1 && string.Equals(args[0], "item-names", StringComparison.OrdinalIgnoreCase))
        {
            return ItemNameExtractor.Run(args[1], args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\item-names.json");
        }

        // Args: buff-names <gameDir> <outFile>  -- the display names of buffs per language, { lang: { buff id: name } }.
        if (args.Length > 2 && string.Equals(args[0], "buff-names", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => BuffNameExtractor.Run(index, args[2]));
        }

        // Args: bar-buffs <gameDir> [outFile]  -- the buffs a monster's life bar may show, by flag, and their names per language.
        if (args.Length > 1 && string.Equals(args[0], BarBuffExtractor.Step, StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => BarBuffExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\bar-buffs.json"));
        }

        // Args: npc-holds <gameDir> [outFile]  -- what holding the interact button does on an NPC, { lang: { NPC path: option label } }.
        if (args.Length > 1 && string.Equals(args[0], NpcHoldExtractor.Step, StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => NpcHoldExtractor.Run(index, args.Length > 2 ? args[2] : @"Poe2Accessibility\catalog\npc-holds.json"));
        }

        // Args: currency-art <gameDir> <outFile>  -- the item each currency icon shows, { lang: { art file: name } }.
        if (args.Length > 2 && string.Equals(args[0], "currency-art", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => CurrencyArtExtractor.Run(index, args[2]));
        }

        // Args: cosmetic-art <gameDir> <outFile>  -- the cosmetic each Cosmetics-panel icon shows, { lang: { art file: name } }.
        if (args.Length > 2 && string.Equals(args[0], "cosmetic-art", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => CosmeticArtExtractor.Run(index, args[2]));
        }

        // Args: endgame <gameDir> <outFile>  -- map objectives, contents, endgame areas and the Atlas's graphs (docs/research/endgame.md).
        if (args.Length > 2 && string.Equals(args[0], "endgame", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => EndgameExtractor.Run(index, args[2]));
        }

        // Args: quest-goals <gameDir> <outFile>  -- the areas each quest tracker line ends on entering, per language, and the areas' connections.
        if (args.Length > 2 && string.Equals(args[0], "quest-goals", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => QuestGoalExtractor.Run(index, args[2]));
        }

        // Args: shrines <gameDir> <outFile>  -- every Shrines row: Id, lesser or not, the buff it gives the player, its seconds, names and descriptions per language.
        if (args.Length > 2 && string.Equals(args[0], "shrines", StringComparison.OrdinalIgnoreCase))
        {
            return OnIndex(args[1], index => ShrineExtractor.Run(index, args[2]));
        }

        // Args: place-marks <gameDir> <outFile>  -- the campaign places the game marks itself, by area folder.
        if (args.Length > 2 && string.Equals(args[0], "place-marks", StringComparison.OrdinalIgnoreCase))
        {
            using var markIndex = OpenLoose(args[1]);
            return PlaceMarkExtractor.Run(markIndex, args[2]);
        }

        // Args: note-marks <gameDir> <catalogDir>  -- research aid: how far each radar-table place stands from the game's own marks in its room.
        if (args.Length > 2 && string.Equals(args[0], "note-marks", StringComparison.OrdinalIgnoreCase))
        {
            using var surveyIndex = OpenLoose(args[1]);
            return NoteMarkSurvey.Run(surveyIndex, args[2]);
        }

        // Args: world-titles <gameDir> <outFile>  -- the names objects show only in a WorldDescription, as { lang: { .ot path: title } }.
        if (args.Length > 2 && string.Equals(args[0], "world-titles", StringComparison.OrdinalIgnoreCase))
        {
            return WorldTitleExtractor.Run(args[1], args[2]);
        }

        // Args: areas <gameDir> <outFile>  -- localized world-area names from WorldAreas.datc64 as { lang: { id: name } }.
        if (args.Length > 0 && string.Equals(args[0], "areas", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length < 3)
            {
                Say.Out.WriteLine("Usage: Poe2UiExtract.exe areas <gameDir> <outFile>");
                return 1;
            }
            return OnIndex(args[1], index => AreaExtractor.Run(index, args[2]));
        }

        // Args: monster-names <gameDir> <radarTableFile[;more]> <outFile>  -- the radar table's boss names per language from MonsterVarieties.
        if (args.Length > 0 && string.Equals(args[0], "monster-names", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length < 4)
            {
                Say.Out.WriteLine("Usage: Poe2UiExtract.exe monster-names <gameDir> <radarTableFile[;more]> <outFile>");
                return 1;
            }
            return MonsterNameExtractor.Run(args[1], args[2], args[3]);
        }

        // Args: dat-columns <gameDir> <outFile>  -- the dat columns the plugin reads names from, found again in this install.
        if (args.Length > 0 && string.Equals(args[0], "dat-columns", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length < 3)
            {
                Say.Out.WriteLine("Usage: Poe2UiExtract.exe dat-columns <gameDir> <outFile>");
                return 1;
            }
            return OnIndex(args[1], index => DatColumnExtractor.Run(index, args[2]));
        }

        // Args: batch <gameDir> <command> <outFile> [...]  -- item-sounds, areas, dat-columns, experience, hit-times, hazards, attack-reach, action-types, telegraph-skills, telegraph-effects, cull-skills, places and
        // ui-catalog on one opened index (the launcher after a game patch); each output complete or absent.
        if (args.Length > 3 && string.Equals(args[0], "batch", StringComparison.OrdinalIgnoreCase))
        {
            return Batch.Run(args[1], args[2..]);
        }

        // Args: [0] = path to _.index.bin, [1] = output dir
        string indexPath = args.Length > 0 ? args[0] : @"D:\games\steam\steamapps\common\Path of Exile 2\Bundles2\_.index.bin";
        string outDir = args.Length > 1 ? args[1] : @"out";

        Say.Out.WriteLine($"Opening index (read-only intent): {indexPath}");

        // Open with parsePaths:false so a handful of unparsable paths (known PoE2 quirk,
        // see LibGGPK3 issue #25) don't abort the whole run; we call ParsePaths ourselves
        // and just report the failure count.
        using var index = SharedBundles.Open(indexPath);
        int failed = index.ParsePaths();
        Say.Out.WriteLine($"ParsePaths failed count: {failed}");
        var code = UiScripts.Extract(index, outDir);
        Say.Out.WriteLine("Done.");
        return code;
    }

    /// <summary>Runs a command on the install's index, opened with its paths parsed.</summary>
    private static int OnIndex(string gameDir, Func<Index, int> run)
    {
        using var lease = SharedBundles.OpenParsed(gameDir);
        return run(lease.Index);
    }

    /// <summary>The loose Bundles2 index with its paths parsed, for the research commands.</summary>
    internal static Index OpenLoose(string gameDir)
    {
        var index = SharedBundles.Open(Path.Combine(gameDir, "Bundles2", "_.index.bin"));
        index.ParsePaths();
        return index;
    }
}

internal static class Program
{
    private static int Main(string[] args) => Extractor.Run(args);
}
