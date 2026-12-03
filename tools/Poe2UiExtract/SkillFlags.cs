using Index = LibBundle3.Index;

/// <summary>
///     Monster skills the player cannot block, and so cannot parry (KeywordPopups "Block": boss skills shown with a red glow
///     and an audio cue during their wind-up), or cannot parry: flag stats in the skill's main stat set, implicit or constant
///     with a value other than 0 (docs/research/parry-and-stun-bar.md).
/// </summary>
internal static class SkillFlags
{
    public const string NoBlock = "noblock";
    public const string NoParry = "noparry";
    private const string Skipped = "unblockable skills";

    private static readonly Dictionary<string, string> FlagOfStat = new(StringComparer.Ordinal)
    {
        ["base_cannot_be_blocked"] = NoBlock,
        ["skill_cannot_be_blocked"] = NoBlock,
        ["base_skill_cannot_be_avoided_by_dodge_roll_or_evaded_or_blocked"] = NoBlock,
        ["base_skill_cannot_be_avoided_by_dodge_roll_or_blocked"] = NoBlock,
        ["base_cannot_be_parried"] = NoParry,
        ["base_skill_cannot_be_parried"] = NoParry,
    };

    /// <summary>Skill row → its flags; empty when a table moved.</summary>
    public static Dictionary<int, SortedSet<string>> Read(Index index, DatTable skills)
    {
        var flags = new Dictionary<int, SortedSet<string>>();
        if (ProjectileSpeeds.Columns(index) is not var (t, c))
        {
            return flags;
        }

        var flagOfRow = FlagOfStat.Select(pair => (Row: ProjectileSpeeds.Find(t.Stats, pair.Key), Flag: pair.Value)).Where(pair => pair.Row >= 0).ToDictionary(pair => pair.Row, pair => pair.Flag);
        if (flagOfRow.Count == 0)
        {
            Say.Out.WriteLine($"Stats {string.Join(", ", FlagOfStat.Keys)} not found: {Skipped} left out.");
            return flags;
        }

        for (var skill = 0; skill < skills.RowCount; skill++)
        {
            var statSet = skills.Key(skill, c.SkillStatSet);
            if (statSet < 0 || statSet >= t.StatSets.RowCount)
            {
                continue;
            }

            var constants = t.StatSets.KeyList((int)statSet, c.ConstantStats);
            var values = t.StatSets.Int32List((int)statSet, c.ConstantValues);
            var set = constants.Where((key, i) => i < values.Count && values[i] != 0).Concat(t.StatSets.KeyList((int)statSet, c.ImplicitStats));
            var found = set.Where(flagOfRow.ContainsKey).Select(key => flagOfRow[key]).ToList();
            if (found.Count > 0)
            {
                flags[skill] = new SortedSet<string>(found, StringComparer.Ordinal);
            }
        }

        return flags;
    }
}
