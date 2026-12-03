using System.Text.RegularExpressions;
using Index = LibBundle3.Index;

/// <summary>
///     The skills each skill sets off, from the game's tables (docs/research/dodge-timing.md, "Per-skill verdicts"): a geometry
///     trigger's GeometryTrigger.Skill; an ExecuteGEAL text's TriggerSkill( … ) and DoAction( … ), reached by an execute_geal
///     skill's SkillID or a geometry skill's GeometryAttack.ExecuteGEAL; and a monster's skills whose
///     generic_skill_trigger_id matches the generic_skill_trigger_skills_with_id of another of its skills (a trigger beam).
/// </summary>
internal static class SkillLinks
{
    private const string GenericParentStat = "generic_skill_trigger_skills_with_id";
    private const string GenericChildStat = "generic_skill_trigger_id";
    private const string TriggerKindPrefix = "geometry_trigger";
    private const string GealKindPrefix = "execute_geal";
    private const string GeometryKindPrefix = "geometry_";
    private const string GeometryProjectileKindPrefix = "geometry_projectiles";

    private static readonly Regex GealCall = new(@"\b(?:TriggerSkill|DoAction)\s*\(\s*([A-Za-z_]\w*)", RegexOptions.Compiled);

    /// <summary>Skill row → the rows it sets off; empty (said) when a table or column is lost, every skill then judged alone.</summary>
    public static Dictionary<int, List<int>> Read(Index index, DatTable skills, DatTable monsters, int monsterSkills)
    {
        var links = new Dictionary<int, List<int>>();
        var triggers = DatTable.Open(index, "geometrytrigger");
        var geometry = DatTable.Open(index, "geometryattack");
        var geals = DatTable.Open(index, "executegeal");
        if (triggers == null || geometry == null || geals == null || ProjectileSpeeds.Columns(index) is not var (t, c))
        {
            Say.Out.WriteLine("GeometryTrigger, GeometryAttack, ExecuteGEAL or the skill stat sets not found: the skills a skill sets off are left out.");
            return links;
        }

        var kinds = new Dictionary<int, string>();
        for (var row = 0; row < skills.RowCount; row++)
        {
            if (DatAnchors.IdOf(t.ActiveSkills, skills.Key(row, c.SkillActive)) is { } kind)
            {
                kinds[row] = kind;
            }
        }

        var geometryIds = BossCensusColumns.IdRows(geometry);
        var shapes = kinds.Where(pair => TelegraphShapes.KindOf(pair.Value) != null).ToDictionary(pair => pair.Key, pair => TelegraphShapes.KindOf(pair.Value)!);
        var search = new DatColumnSearch();
        var chain = new BossCensusColumns();
        if (TelegraphExtractor.FindSkillIdColumn(skills, shapes, geometryIds) is not { } skillId)
        {
            Say.Out.WriteLine("GrantedEffects' SkillID column was not found: the skills a skill sets off are left out.");
            return links;
        }

        BossCensusColumns.FindChain(search, chain, skills, geometry, triggers, geals, skillId);
        if (!search.Report("hit times' skill links"))
        {
            return links;
        }

        var skillRows = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var row = 0; row < skills.RowCount; row++)
        {
            skillRows.TryAdd(skills.String(row, 0), row);
        }

        var gealRows = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var row = 0; row < geals.RowCount; row++)
        {
            gealRows.TryAdd(geals.String(row, 0), row);
        }

        var triggerIds = BossCensusColumns.IdRows(triggers);
        foreach (var (row, kind) in kinds)
        {
            var id = skills.Int32(row, skillId);
            if (kind.StartsWith(TriggerKindPrefix, StringComparison.Ordinal) && triggerIds.TryGetValue(id, out var trigger))
            {
                Add(links, row, triggers.Key(trigger, chain.TriggerSkill), skills.RowCount);
            }

            var geal = kind.StartsWith(GealKindPrefix, StringComparison.Ordinal) && gealRows.TryGetValue(id.ToString(System.Globalization.CultureInfo.InvariantCulture), out var byId) ? byId
                : kind.StartsWith(GeometryKindPrefix, StringComparison.Ordinal) && !kind.StartsWith(GeometryProjectileKindPrefix, StringComparison.Ordinal) &&
                  !kind.StartsWith(TriggerKindPrefix, StringComparison.Ordinal) && geometryIds.TryGetValue(id, out var shape) ? geometry.Key(shape, chain.GeometryGeal)
                : -1;
            if (geal >= 0 && geal < geals.RowCount)
            {
                var text = string.Join(" ", new[] { chain.GealCommand, chain.GealMoreCommand, chain.GealScript }.Select(column => geals.StringOrNull((int)geal, column)));
                foreach (Match match in GealCall.Matches(text))
                {
                    if (skillRows.TryGetValue(match.Groups[1].Value, out var called))
                    {
                        Add(links, row, called, skills.RowCount);
                    }
                }
            }
        }

        AddGeneric(links, skills, monsters, monsterSkills, t, c);
        Say.Out.WriteLine($"Skills that set off others: {links.Count}, {links.Values.Sum(list => list.Count)} links.");
        return links;
    }

    /// <summary>A trigger beam's generic_skill_trigger_skills_with_id sets off its monster's skills of the same generic_skill_trigger_id.</summary>
    private static void AddGeneric(Dictionary<int, List<int>> links, DatTable skills, DatTable monsters, int monsterSkills, ProjectileColumns.Tables t, ProjectileColumns c)
    {
        var (parentStat, childStat) = (ProjectileSpeeds.Find(t.Stats, GenericParentStat), ProjectileSpeeds.Find(t.Stats, GenericChildStat));
        if (parentStat < 0 || childStat < 0)
        {
            Say.Out.WriteLine($"Stats {GenericParentStat} or {GenericChildStat} not found: the skills trigger beams set off are left out.");
            return;
        }

        int? Constant(int skill, long stat)
        {
            var set = skills.Key(skill, c.SkillStatSet);
            if (set < 0 || set >= t.StatSets.RowCount)
            {
                return null;
            }

            var at = t.StatSets.KeyList((int)set, c.ConstantStats).ToList().IndexOf(stat);
            var values = t.StatSets.Int32List((int)set, c.ConstantValues);
            return at >= 0 && at < values.Count ? values[at] : null;
        }

        for (var monster = 0; monster < monsters.RowCount; monster++)
        {
            var granted = monsters.KeyList(monster, monsterSkills).Where(key => key >= 0 && key < skills.RowCount).Select(key => (int)key).Distinct().ToList();
            foreach (var parent in granted)
            {
                if (Constant(parent, parentStat) is not { } group)
                {
                    continue;
                }

                foreach (var child in granted.Where(child => child != parent && Constant(child, childStat) == group))
                {
                    Add(links, parent, child, skills.RowCount);
                }
            }
        }
    }

    private static void Add(Dictionary<int, List<int>> links, int parent, long child, int rows)
    {
        if (child < 0 || child >= rows || child == parent)
        {
            return;
        }

        if (!links.TryGetValue(parent, out var list))
        {
            links[parent] = list = new List<int>();
        }

        if (!list.Contains((int)child))
        {
            list.Add((int)child);
        }
    }
}
