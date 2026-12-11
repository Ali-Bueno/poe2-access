using Index = LibBundle3.Index;

/// <summary>
///     `npc-holds` command: what holding the interact button does on an NPC, { language: { NPC metadata path, lower case:
///     the option's label } }, from the NpcTalk rows whose quick action is the held one (<see cref="NpcHoldColumns"/>;
///     docs/research/conquerors-league.md). An NPC with two such options lists both. Read-only on the game.
/// </summary>
internal static class NpcHoldExtractor
{
    internal const string Step = "npc-holds";

    public static int Run(Index index, string outFile)
    {
        if (DatTable.Open(index, NpcHoldColumns.Table) is not { } english || DatTable.Open(index, NpcHoldColumns.NpcTable) is not { } npcs ||
            DatTable.Open(index, NpcHoldColumns.ActionsTable) is not { } actions)
        {
            Say.Out.WriteLine("  NpcTalk, NPCs or NpcTalkConsoleQuickActions missing");
            return 1;
        }

        if (NpcHoldColumns.Find(english, npcs, actions, Step) is not { } columns)
        {
            return 1;
        }

        var held = columns.Held(english);
        var result = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);
        foreach (var (code, folder) in AreaExtractor.Languages)
        {
            var table = folder == null ? english : DatTable.OpenTranslated(index, NpcHoldColumns.Table, folder);
            if (table == null || !ClientStringColumns.SameShape(english, table))
            {
                Say.Out.WriteLine($"  {code}: NpcTalk missing or not the English table's shape");
                continue;
            }

            var options = NpcHoldColumns.Options(held.Select(pair => (npcs.String(pair.Npc, 0), table.StringOrNull(pair.Row, columns.Label)?.Trim() ?? string.Empty)));
            Say.Out.WriteLine($"  {code}: {options.Count} NPCs");
            result[code] = options;
        }

        if (!result.TryGetValue("en", out var shown) || shown.Count == 0)
        {
            Say.Out.WriteLine("  no NPC reads as one with a held option: the columns moved");
            return 1;
        }

        AreaExtractor.WriteJson(outFile, result);
        Say.Out.WriteLine($"Wrote {outFile}");
        return 0;
    }
}
