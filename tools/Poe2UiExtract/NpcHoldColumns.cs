using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
///     The NpcTalk columns that say what holding the interact button does on an NPC (docs/research/conquerors-league.md, "Held
///     interact"): the option rows whose quick-action key is the table's first row (QuickButtonX), each found by what it holds
///     (<see cref="DatColumnSearch"/>) and judged on the Varek row. Translated tables share the English table's offsets.
/// </summary>
internal sealed class NpcHoldColumns
{
    internal const string Table = "npctalk", ActionsTable = "npctalkconsolequickactions", NpcTable = "npcs";

    // Measured offsets (2026-12-11, 0.5.x): the NPC, the option's label and the quick-action key; where each search starts.
    internal const int NpcOffset = 0x0, LabelOffset = 0x14, QuickOffset = 0x11C;

    /// <summary>The quick action a held interact takes (row 0 of the actions table), by its Id.</summary>
    internal const string HeldAction = "QuickButtonX";

    /// <summary>An NPC whose held interact opens a screen of its own, with the English label of that option.</summary>
    private const string KnownNpc = "Metadata/NPC/League/Conquerors/VarekTown", KnownLabel = "Mission Map";

    public int Npc, Label, Quick;

    /// <summary>The columns, or null (said) when the held action is not row 0 of its table or a column was not found.</summary>
    public static NpcHoldColumns? Find(DatTable talk, DatTable npcs, DatTable actions, string step)
    {
        var search = new DatColumnSearch();
        if (actions.RowCount == 0 || actions.StringOrNull(0, 0) != HeldAction)
        {
            search.Fail($"{ActionsTable} row 0 is not {HeldAction}");
        }

        var npc = search.Key(talk, "NpcTalk.Npc", NpcOffset, npcs);
        var known = npc < 0 ? new List<int>() : RowsOf(talk, npc, DatColumnSearch.RowOf(npcs, KnownNpc));
        if (known.Count == 0)
        {
            search.Fail($"{Table} has no row of {KnownNpc}");
        }

        var columns = new NpcHoldColumns
        {
            Npc = npc,
            Label = search.Find(talk, "NpcTalk.Label", LabelOffset, offset => DatColumnSearch.IsText(talk, offset, _ => true) && known.Any(row => talk.StringOrNull(row, offset) == KnownLabel)),
            Quick = search.Find(talk, "NpcTalk.QuickAction", QuickOffset, offset => DatColumnSearch.IsKey(talk, offset, actions.RowCount, wide: true) && known.Any(row => talk.Key(row, offset) == 0)),
        };
        return search.Report(step) ? columns : null;
    }

    /// <summary>The rows (NPC row, talk row) whose option a held interact takes, in table order.</summary>
    public List<(int Npc, int Row)> Held(DatTable talk)
    {
        var held = new List<(int, int)>();
        for (var row = 0; row < talk.RowCount; row++)
        {
            if (talk.Key(row, this.Quick) == 0 && talk.Key(row, this.Npc) is >= 0 and var npc)
            {
                held.Add(((int)npc, row));
            }
        }

        return held;
    }

    /// <summary>Each NPC's held options as pairs of the NPC's Id and a label (one language), the same label once, joined in row order.</summary>
    public static SortedDictionary<string, string> Options(IEnumerable<(string Npc, string Label)> held)
    {
        var byNpc = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var (npc, label) in held)
        {
            if (npc.Length > 0 && label.Length > 0)
            {
                var labels = byNpc.TryGetValue(npc.ToLowerInvariant(), out var found) ? found : byNpc[npc.ToLowerInvariant()] = new List<string>();
                if (!labels.Contains(label))
                {
                    labels.Add(label);
                }
            }
        }

        return new SortedDictionary<string, string>(byNpc.ToDictionary(pair => pair.Key, pair => string.Join(Joiner, pair.Value)), StringComparer.Ordinal);
    }

    /// <summary>Between two options of one NPC (Balbala buys and identifies).</summary>
    internal const string Joiner = ", ";

    private static List<int> RowsOf(DatTable talk, int npcColumn, int npcRow) =>
        npcRow < 0 ? new List<int>() : Enumerable.Range(0, talk.RowCount).Where(row => talk.Key(row, npcColumn) == npcRow).ToList();
}
