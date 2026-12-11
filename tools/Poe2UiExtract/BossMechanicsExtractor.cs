using System.Text.RegularExpressions;
using Index = LibBundle3.Index;

/// <summary>
///     `boss-mechanics` command: what the mod tells of a boss fight, from the game's files (docs/research/boss-mechanics.md).
///     Every monster with the boss life bar (MonsterVarieties.BossHealthBar) and, from its script (.ot) and the scripts it
///     extends: the state values that hide it, its phase, enrage and hide-and-seek states, the monsters it brings (adds, or its next form
///     when they have a boss bar too) and the voice lines that announce a mechanic, in every language the game ships; then
///     the buffs that make a monster unhurtable or enraged, and those whose description tells the player to stop or keep moving;
///     then the census's classes (<see cref="BossCensus"/>, docs/research/boss-mechanics.md §15) and their buffs' own words.
/// </summary>
internal static class BossMechanicsExtractor
{
    /// <summary>The game's name for an invisible monster that only carries a skill (Balbala's fog, Ketzuli's black hole): no add.</summary>
    private const string HelperName = "Daemon";

    private const string ScriptExtension = ".ot";
    private const string HiddenStat = "is_hidden_monster";
    private const string UnhurtableStat = "base_cannot_be_damaged";
    private const string InanimateScript = "Metadata/Utility/InanimateObject";

    private static readonly Regex StopMoving = new(@"\b(stop moving|stand still|remain still|stay still|do not move|don't move)\b", RegexOptions.IgnoreCase);
    private static readonly Regex KeepMoving = new(@"\b(keep moving|moving breaks|moving .{0,40}\bbreak|(move|run)\b.{0,40}\bto break\b)", RegexOptions.IgnoreCase);

    private static readonly string[] Header =
    {
        "# What the mod tells of boss fights, from the game's files (tools/Poe2UiExtract boss-mechanics), regenerated after patches.",
        "# boss|monster|name   hide|monster|state=value (stops drawing it)   phase|monster|state (its value is the fight's phase)",
        "# enrage|monster|state   seek|monster|state (it hides until the player comes near)   add|monster|monster it brings",
        "# form|monster|boss it turns into   wall|monster|add that is a wall standing in the way   buff|id|invulnerable or enrage",
        "# part|monster|add bearing the boss's own name that strikes (a piece of the boss: its blows are warned as the boss's)",
        "# move|buff id|stop or keep (the player's rule)   line|language|text|monster|skill or -|line id (a voice line announcing a mechanic)",
        "# The census's classes (docs/research/boss-mechanics.md §15): daemon|monster|helper monster|its skills, comma-separated (an invisible helper's area attack)",
        "# arena|monster|state|burn, dark, flood, lava, collapse, shrink, sandstorm, maze, retreat, platform or change   empowered|monster|buff (its text says others empower it)",
        "# consume|monster|add it consumes   shelter|monster|buff on the player that shelters   refuge|monster|monster or object|state non-zero while it shelters",
        "# cover|monster|object to hide behind   clone|monster|clone path|state marking the true one   use|monster|object to use   target|monster|object or add to break",
        "# activate|monster|object|state=value (it is lit to be used now: the player is led to it)",
        "# clonepath|monster|object marking the way its clones walk (with Start and End)   areas|monster|its area skills, comma-separated (a fight with clones)",
        "# progress|monster|state[|maximum]   element|monster|state=value|element (fire, cold, lightning, chaos, physical), or element|monster|state|- when no handler names it",
        "# stack|buff|monster (its count on the player)   grab|monster|skill that holds the player   grabbed|monster|buff on the held player   zone|monster|buff of an area",
        "# unavoidable|monster|skill (cannot be dodged, evaded or blocked)   text|language|buff|name|description (the census's buffs' own words)",
        "# child|skill|skill it sets off[|ms from its clip's start] (GeometryTrigger: the area its hits cover, for a skill that draws none of its own; or the",
        "#   skill an event of its clip fires: its effect art shares the clip's, the ms when a named event of the clip names it)",
        "# flood|monster|arena object|clip ms|behind:half width;… (its tongue)|x:y;… (its front each second)|object@x:y;… (anchors), offsets in the room's frame (world units)",
    };

    public static int Run(Index index, string outFile)
    {
        if (DatTable.Open(index, "monstervarieties") is not { } monsters || DatTable.Open(index, "buffdefinitions") is not { } buffs ||
            DatTable.Open(index, "stats") is not { } stats || DatTable.Open(index, "npctextaudio") is not { } lines ||
            DatTable.Open(index, "grantedeffects") is not { } skills || DatTable.Open(index, "activeskills") is not { } kinds)
        {
            Say.Out.WriteLine("MonsterVarieties, BuffDefinitions, Stats, NPCTextAudio, GrantedEffects or ActiveSkills not found: boss mechanics left out.");
            return 1;
        }

        var c = BossColumns.Find(monsters, buffs, stats, lines, skills, kinds);
        var buffColumns = BuffColumns.FindWithDescription(buffs, "boss-mechanics");
        if (c == null || buffColumns == null)
        {
            return 1;
        }

        var files = index.Files.Values.Where(file => file.Path != null && file.Path.EndsWith(ScriptExtension, StringComparison.OrdinalIgnoreCase))
            .GroupBy(file => file.Path!.ToLowerInvariant()).ToDictionary(group => group.Key, group => group.First());
        var texts = new Dictionary<string, string?>(StringComparer.Ordinal);
        string? TextOf(string path)
        {
            var key = (path.EndsWith(ScriptExtension, StringComparison.OrdinalIgnoreCase) ? path : path + ScriptExtension).ToLowerInvariant();
            if (!texts.TryGetValue(key, out var text))
            {
                text = files.TryGetValue(key, out var file) ? file.ReadText() : null;
                texts[key] = text;
            }

            return text;
        }

        var scripts = new Dictionary<string, BossScripts.Script?>(StringComparer.OrdinalIgnoreCase);
        BossScripts.Script? ScriptOf(string path)
        {
            if (!scripts.TryGetValue(path, out var script))
            {
                script = TextOf(path) is { } text ? BossScripts.Parse(text) : null;
                scripts[path] = script;
            }

            return script;
        }

        var skillKinds = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var row = 0; row < skills.RowCount; row++)
        {
            if (skills.Key(row, c.SkillKind) is >= 0 and var kind && kind < kinds.RowCount && kinds.StringOrNull((int)kind, 0) is { } name)
            {
                skillKinds.TryAdd(skills.String(row, 0), name);
            }
        }

        string? KindOf(string handler) => BossScripts.SkillOf(handler) is { } skill ? skillKinds.GetValueOrDefault(skill) : null;

        var monsterRows = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var row = 0; row < monsters.RowCount; row++)
        {
            monsterRows.TryAdd(monsters.String(row, 0), row);
        }

        var output = new List<string>(Header);
        var played = new List<(string Boss, string Handler, string Line)>();
        var bosses = 0;
        for (var row = 0; row < monsters.RowCount; row++)
        {
            if (monsters.Byte(row, c.BossBar) != 1)
            {
                continue;
            }

            bosses++;
            var id = monsters.String(row, 0);
            output.Add($"boss|{id}|{BossScripts.Clean(monsters.StringOrNull(row, c.Name) ?? string.Empty)}");
            var chain = Chain(monsters.StringOrNull(row, c.Script) ?? string.Empty, ScriptOf);
            output.AddRange(chain.SelectMany(script => script.Hides).Distinct().Select(hide => $"hide|{id}|{hide.State}={hide.Value}"));
            output.AddRange(chain.SelectMany(script => script.PhaseStates).Distinct().Select(state => $"phase|{id}|{state}"));
            output.AddRange(chain.SelectMany(script => script.EnrageStates).Distinct().Select(state => $"enrage|{id}|{state}"));
            output.AddRange(chain.SelectMany(script => script.SeekStates).Distinct().Select(state => $"seek|{id}|{state}"));
            foreach (var monster in chain.SelectMany(script => script.Monsters).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (monsterRows.TryGetValue(monster, out var other) && other != row && monsters.StringOrNull(other, c.Name) is { Length: > 0 } name && name != HelperName)
                {
                    output.Add($"{(monsters.Byte(other, c.BossBar) == 1 ? "form" : "add")}|{id}|{monsters.String(other, 0)}");
                    if (monsters.Byte(other, c.BossBar) != 1 && name == monsters.StringOrNull(row, c.Name) && monsters.KeyList(other, c.MonsterSkills).Count > 0)
                    {
                        output.Add($"part|{id}|{monsters.String(other, 0)}"); // bears the boss's name and strikes: its blows are the boss's
                    }
                    if (monsters.Byte(other, c.BossBar) != 1 && monsters.KeyList(other, c.MonsterSkills).Count == 0 && IsWall(Chain(monsters.StringOrNull(other, c.Script) ?? string.Empty, ScriptOf)))
                    {
                        output.Add($"wall|{id}|{monsters.String(other, 0)}");
                    }
                }
            }

            played.AddRange(chain.SelectMany(script => script.Lines).Where(line => BossScripts.AnnouncesMechanic(line.Handler, line.Line, KindOf(line.Handler))).Select(line => (id, line.Handler, line.Line)));
        }

        // Without the census's classes the catalog would be written a third short with nothing to tell (1.0, 2026-12-11:
        // a column of the skills not found took 1,300 lines away): the previous one is kept instead.
        var census = BossCensus.Build(index, monsters, skills, kinds, stats, buffs, c, buffColumns, TextOf, files);
        if (census == null)
        {
            Say.Out.WriteLine("The census's classes could not be made: boss-mechanics keeps its previous catalog");
            return 1;
        }

        var written = output.ToHashSet(StringComparer.Ordinal);
        output.AddRange((census?.Lines ?? Array.Empty<string>()).Where(written.Add));
        var bossRows = Enumerable.Range(0, monsters.RowCount).Where(row => monsters.Byte(row, c.BossBar) == 1).ToList();
        output.AddRange(BossEventChildLines.Of(index, monsters, skills, bossRows, census?.Lines ?? Array.Empty<string>()).Where(written.Add));
        var (buffLines, rules) = Buffs(buffs, stats, c, buffColumns);
        output.AddRange(buffLines);
        var voiced = Lines(index, lines, c, played);
        output.AddRange(voiced);
        var buffTexts = census is { } found ? BossBuffTexts.Lines(index, buffs, buffColumns, found.Buffs) : new List<string>();
        output.AddRange(buffTexts);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile))!);
        File.WriteAllLines(outFile, output);
        Say.Out.WriteLine($"Wrote {outFile}: {bosses} bosses, {buffLines.Count - rules} boss buffs, {rules} movement rules, {voiced.Count} mechanic lines, " +
                          $"{census?.Lines.Count ?? 0} census lines ({BossCensus.Tally(census?.Lines)}), {buffTexts.Count} buff texts.");
        return 0;
    }

    /// <summary>A monster that only stands in the way: its scripts extend the inanimate object and block the ground, and it has no skill (the Bone Wall of Kabala's cage; an effigy or a bell that pulses is no wall).</summary>
    private static bool IsWall(List<BossScripts.Script> chain) =>
        chain.Any(script => script.Blocks) && chain.Any(script => script.Extends.Contains(InanimateScript, StringComparer.OrdinalIgnoreCase));

    /// <summary>A boss's script and every script it extends, nearest first.</summary>
    private static List<BossScripts.Script> Chain(string path, Func<string, BossScripts.Script?> scriptOf)
    {
        var chain = new List<BossScripts.Script>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>();
        queue.Enqueue(path);
        while (queue.Count > 0)
        {
            var next = queue.Dequeue();
            if (next.Length == 0 || !seen.Add(next) || scriptOf(next) is not { } script)
            {
                continue;
            }

            chain.Add(script);
            foreach (var parent in script.Extends)
            {
                queue.Enqueue(parent);
            }
        }

        return chain;
    }

    /// <summary>The buffs that make their bearer unhurtable (and not merely hidden) or enraged, and the player's movement rules.</summary>
    private static (List<string> Lines, int Rules) Buffs(DatTable buffs, DatTable stats, BossColumns c, BuffColumns buffColumns)
    {
        var lines = new List<string>();
        var rules = 0;
        for (var row = 0; row < buffs.RowCount; row++)
        {
            var id = buffs.String(row, 0);
            var statIds = buffs.KeyList(row, c.BuffStats).Where(key => key >= 0 && key < stats.RowCount).Select(key => stats.StringOrNull((int)key, 0)).ToList();
            if (statIds.Contains(UnhurtableStat) && !statIds.Contains(HiddenStat))
            {
                lines.Add($"buff|{id}|invulnerable");
            }

            if (BossScripts.WordsOf(id).Any(word => word is "enrage" or "enraged"))
            {
                lines.Add($"buff|{id}|enrage");
            }

            var description = buffs.StringOrNull(row, buffColumns.Description) ?? string.Empty;
            var rule = StopMoving.IsMatch(description) ? "stop" : KeepMoving.IsMatch(description) ? "keep" : null;
            if (rule != null)
            {
                lines.Add($"move|{id}|{rule}");
                rules++;
            }
        }

        return (lines, rules);
    }

    /// <summary>Each mechanic line's text in English and in every translation the game ships, once per language and text.</summary>
    private static List<string> Lines(Index index, DatTable english, BossColumns c, List<(string Boss, string Handler, string Line)> played)
    {
        var byStem = english.RowCount == 0 ? new Dictionary<string, List<int>>() : Enumerable.Range(0, english.RowCount)
            .GroupBy(row => BossScripts.Stem(english.String(row, 0)), StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

        var languages = AreaExtractor.Languages;
        var output = new List<string>();
        var said = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (code, folder) in languages)
        {
            var table = folder == null ? english : DatTable.OpenTranslated(index, "npctextaudio", folder);
            if (table == null || table.RowCount != english.RowCount)
            {
                continue; // a translation out of step with the English rows would pair the wrong lines
            }

            foreach (var (boss, handler, line) in played)
            {
                foreach (var row in byStem.GetValueOrDefault(BossScripts.Stem(line)) ?? new List<int>())
                {
                    if (!BossScripts.IsVariant(line, english.String(row, 0)) || BossScripts.Clean(table.StringOrNull(row, c.LineText) ?? string.Empty) is not { Length: > 0 } text ||
                        !said.Add($"{code}|{text}"))
                    {
                        continue;
                    }

                    output.Add($"line|{code}|{text}|{boss}|{BossScripts.SkillOf(handler) ?? "-"}|{english.String(row, 0)}");
                }
            }
        }

        return output;
    }
}
