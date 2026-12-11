using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
///     The columns of the skill tables that the projectile speeds, the skill verdicts, the unblockable flags and the cull
///     skills read, each found by what it holds near where it was measured (<see cref="DatColumnSearch"/>) and shared by
///     the four extractors so they agree. A column not found leaves <see cref="Find"/> null.
/// </summary>
internal sealed class ProjectileColumns
{
    private const string VariationStat = "monster_projectile_variation";
    private const string BannerSkill = "war_banner";
    private const string BannerType = "Banner";

    // Flag stats of a stat set's implicit list; at least one is listed by some set while the game has them.
    private static readonly string[] FlagStats =
    {
        "kill_enemy_on_hit_if_under_10%_life", "base_cannot_be_blocked", "skill_cannot_be_blocked", "base_cannot_be_parried", "base_skill_cannot_be_parried",
    };

    // Known rows of the key columns, read from the 0.5.5f files (2026-11-10, dat-keys and the extractor's own readers):
    // the player's Fireball is the fireball active skill with its own stat set; Cull the Weak's set lists the cull stat;
    // the Urchin's sling and the spooky wraith's cold bolt hand their variations (1001, 1003) to the projectile of their name.
    internal const string KnownSkill = "FireballPlayer";
    internal const string KnownActiveSkill = "fireball";
    internal const string KnownCullSet = "CullTheWeakPlayer";
    internal const string KnownCullStat = "kill_enemy_on_hit_if_under_10%_life";
    internal const string KnownAttackSkill = DatAnchors.MonsterSkill;
    internal const string KnownAttackProjectile = "Metadata/Projectiles/SlingUrchinProjectile";
    internal const string KnownSpellSkill = "SpookyWraithProjectileCold";
    internal const string KnownSpellProjectile = "Metadata/Projectiles/SpookyWraithCold";

    // What the two skills hand to those tables (0.5.5 in their stat sets, 1.0 in GrantedEffects), and a constant stat of Fireball's set.
    internal const int KnownAttackVariation = 1001, KnownSpellVariation = 1003;
    private const int FewOwnVariations = 1000; // a few skills carry a small negative number (a shapeshift -2 to -9): no row of theirs
    internal const string KnownConstantStat = "projectile_maximum_range_override";

    // Offsets measured from the community dat-schema (2026-10-25), where each search starts.
    // GrantedEffects: ActiveSkill, the number of its monster projectile row (i32; 0.5.5 had it empty and gave it as a stat), StatSet.
    internal const int SkillActiveSkillOffset = 0x4F;
    internal const int SkillVariationOffset = 0x9C;
    internal const int SkillStatSetOffset = 0xA8;

    // GrantedEffectStatSets: ImplicitStats, ConstantStats, ConstantStatsValues.
    internal const int ImplicitStatsOffset = 0x18;
    internal const int ConstantStatsOffset = 0x28;
    internal const int ConstantValuesOffset = 0x38;

    // ActiveSkills: ActiveSkillTypes (ActiveSkillType rows, +0x00 Id).
    internal const int ActiveSkillTypesOffset = 0x40;

    // MonsterProjectileSpell and MonsterProjectileAttack: Id (i32), Projectile.
    internal const int VariationIdOffset = 0x00;
    internal const int VariationProjectileOffset = 0x04;

    // Projectiles: ProjectileSpeed (i32), UseTargetLocation (bool).
    internal const int ProjectileSpeedOffset = 0x38;
    internal const int TargetLocationOffset = 0x3C;

    /// <summary>A projectile's speed in world units a second stays under this (the fastest are a few thousand).</summary>
    private const int MaxSpeed = 100_000;

    /// <summary>Of the projectiles the variation rows reach, this share has a speed in range.</summary>
    private const double SpeedShare = 0.9;

    public int SkillActive, SkillStatSet, SkillVariation;
    public int ImplicitStats, ConstantStats, ConstantValues;
    public int ActiveTypes;
    public int SpellId, SpellProjectile, AttackId, AttackProjectile;
    public int ProjectileSpeed, TargetLocation;

    /// <summary>The tables the columns are in.</summary>
    public sealed record Tables(DatTable Stats, DatTable Skills, DatTable StatSets, DatTable ActiveSkills, DatTable SkillTypes, DatTable Spells, DatTable Attacks, DatTable Projectiles)
    {
        public void Each(Action<DatTable> act) => Array.ForEach(new[] { this.Stats, this.Skills, this.StatSets, this.ActiveSkills, this.SkillTypes, this.Spells, this.Attacks, this.Projectiles }, act);
    }

    public static ProjectileColumns? Find(Tables t)
    {
        var search = new DatColumnSearch();
        var c = new ProjectileColumns();
        var variation = StatRow(t.Stats, VariationStat);
        var flags = FlagStats.Select(id => StatRow(t.Stats, id)).Where(row => row >= 0).ToHashSet();

        c.FindSkillKeys(search, t.Skills, t.ActiveSkills, t.StatSets);

        // A known stat set listing a known stat: absent (-1) when either is gone, and the log says so.
        int SetListing(string set, long stat) => stat < 0 ? -1 : DatColumnSearch.RowOf(t.StatSets, set);
        bool Lists(int set, int offset, long stat) => set < 0 || t.StatSets.KeyList(set, offset).Contains(stat);
        const string ImplicitName = "GrantedEffectStatSets.ImplicitStats", ConstantName = "GrantedEffectStatSets.ConstantStats";
        var cullStat = StatRow(t.Stats, KnownCullStat);
        var cull = SetListing(KnownCullSet, cullStat);
        var constantStat = StatRow(t.Stats, KnownConstantStat);
        var constant = SetListing(KnownSkill, constantStat);
        c.ImplicitStats = search.Checking(ImplicitName, cull).Find(t.StatSets, ImplicitName, ImplicitStatsOffset, offset =>
            DatColumnSearch.IsKeyList(t.StatSets, offset, t.Stats.RowCount) && (flags.Count == 0 || ListsAny(t.StatSets, offset, flags)) && Lists(cull, offset, cullStat));
        c.ConstantStats = search.Checking(ConstantName, constant).Find(t.StatSets, ConstantName, ConstantStatsOffset, offset =>
            DatColumnSearch.IsKeyList(t.StatSets, offset, t.Stats.RowCount) && Lists(constant, offset, constantStat), c.ImplicitStats);
        c.ConstantValues = search.Find(t.StatSets, "GrantedEffectStatSets.ConstantStatsValues", ConstantValuesOffset, offset =>
            ValuesMatchStats(t.StatSets, offset, c.ConstantStats), c.ConstantStats);

        var banner = DatColumnSearch.RowOf(t.ActiveSkills, BannerSkill);
        c.ActiveTypes = search.KeyList(t.ActiveSkills, "ActiveSkills.ActiveSkillTypes", ActiveSkillTypesOffset, t.SkillTypes,
            known: (banner, list => list.Any(type => IdOf(t.SkillTypes, type) == BannerType)));

        // The variation numbers the skills hand to the monster projectile tables: an Id column holds some of them.
        var knownAttack = DatColumnSearch.RowOf(t.Skills, KnownAttackSkill);
        var knownSpell = DatColumnSearch.RowOf(t.Skills, KnownSpellSkill);
        const string VariationName = "GrantedEffects.MonsterProjectileVariation";
        c.SkillVariation = search.Checking(VariationName, knownAttack).Checking(VariationName, knownSpell).Find(t.Skills, VariationName, SkillVariationOffset, offset =>
            offset + sizeof(int) <= t.Skills.RowSize && Holds(t.Skills, offset, knownAttack, KnownAttackVariation) && Holds(t.Skills, offset, knownSpell, KnownSpellVariation) &&
            Enumerable.Range(0, t.Skills.RowCount).All(row => t.Skills.Int32(row, offset) > -FewOwnVariations));
        var variations = c.ConstantStats < 0 || c.ConstantValues < 0 || variation < 0 ? new HashSet<int>() : VariationValues(t.StatSets, c.ConstantStats, c.ConstantValues, variation);
        for (var row = 0; c.SkillVariation >= 0 && row < t.Skills.RowCount; row++)
        {
            variations.Add(t.Skills.Int32(row, c.SkillVariation));
        }

        c.SpellId = IdColumn(search, t.Spells, "MonsterProjectileSpell.Id", variations);
        var spell = VariationRow(t.Spells, c.SpellId, knownSpell < 0 ? null : KnownSpellVariation);
        c.SpellProjectile = search.Key(t.Spells, "MonsterProjectileSpell.Projectile", VariationProjectileOffset, t.Projectiles, c.SpellId,
            (spell, key => IdOf(t.Projectiles, key) == KnownSpellProjectile));
        c.AttackId = IdColumn(search, t.Attacks, "MonsterProjectileAttack.Id", variations);
        var attack = VariationRow(t.Attacks, c.AttackId, knownAttack < 0 ? null : KnownAttackVariation);
        c.AttackProjectile = search.Key(t.Attacks, "MonsterProjectileAttack.Projectile", VariationProjectileOffset, t.Projectiles, c.AttackId,
            (attack, key => IdOf(t.Projectiles, key) == KnownAttackProjectile));

        var reached = ReachedProjectiles(t, c);
        c.ProjectileSpeed = search.Find(t.Projectiles, "Projectiles.ProjectileSpeed", ProjectileSpeedOffset, offset =>
            offset + sizeof(int) <= t.Projectiles.RowSize && (reached.Count == 0 ||
                reached.Count(row => t.Projectiles.Int32(row, offset) is > 0 and <= MaxSpeed) >= reached.Count * SpeedShare));
        c.TargetLocation = search.Byte(t.Projectiles, "Projectiles.UseTargetLocation", TargetLocationOffset, value => value is 0 or 1, c.ProjectileSpeed);
        return search.Report("skill tables") ? c : null;
    }

    /// <summary>A skill's active skill and stat set, both checked on the player's Fireball.</summary>
    internal void FindSkillKeys(DatColumnSearch search, DatTable skills, DatTable activeSkills, DatTable statSets)
    {
        var skill = DatColumnSearch.RowOf(skills, KnownSkill);
        this.SkillActive = search.Key(skills, "GrantedEffects.ActiveSkill", SkillActiveSkillOffset, activeSkills, known: (skill, key => IdOf(activeSkills, key) == KnownActiveSkill));
        this.SkillStatSet = search.Key(skills, "GrantedEffects.StatSet", SkillStatSetOffset, statSets, this.SkillActive, (skill, key => IdOf(statSets, key) == KnownSkill));
    }

    private static long StatRow(DatTable stats, string id) => DatColumnSearch.RowOf(stats, id);

    private static string IdOf(DatTable table, long row) =>
        row >= 0 && row < table.RowCount ? table.StringOrNull((int)row, 0) ?? string.Empty : string.Empty;

    private static bool ListsAny(DatTable table, int offset, HashSet<long> stats) =>
        Enumerable.Range(0, table.RowCount).Any(row => table.KeyList(row, offset).Any(stats.Contains));

    /// <summary>The values list has an item for each constant stat of every set that lists any.</summary>
    private static bool ValuesMatchStats(DatTable statSets, int offset, int constants)
    {
        var filled = 0;
        for (var row = 0; row < statSets.RowCount; row++)
        {
            var count = statSets.KeyList(row, constants).Count;
            if (statSets.Int32List(row, offset).Count != count)
            {
                return false;
            }

            filled += count > 0 ? 1 : 0;
        }

        return filled > 0;
    }

    private static HashSet<int> VariationValues(DatTable statSets, int constants, int values, long variation)
    {
        var found = new HashSet<int>();
        for (var row = 0; row < statSets.RowCount; row++)
        {
            var at = statSets.KeyList(row, constants).ToList().IndexOf(variation);
            var list = statSets.Int32List(row, values);
            if (at >= 0 && at < list.Count)
            {
                found.Add(list[at]);
            }
        }

        return found;
    }

    /// <summary>The number of the monster projectile row a skill throws: its own column's, else its stat set's (a few sets of 1.0 still list it); null for a skill that throws none.</summary>
    internal int? VariationOf(Tables t, int skill, long variation)
    {
        if (t.Skills.Int32(skill, this.SkillVariation) is > 0 and var own)
        {
            return own;
        }

        var set = t.Skills.Key(skill, this.SkillStatSet);
        if (variation < 0 || set < 0 || set >= t.StatSets.RowCount)
        {
            return null;
        }

        var at = t.StatSets.KeyList((int)set, this.ConstantStats).ToList().IndexOf(variation);
        var values = t.StatSets.Int32List((int)set, this.ConstantValues);
        return at >= 0 && at < values.Count ? values[at] : null;
    }

    /// <summary>Whether a row holds a value there; true for a row the table lacks.</summary>
    private static bool Holds(DatTable table, int offset, int row, int value) => row < 0 || table.Int32(row, offset) == value;

    /// <summary>The row of a monster projectile table whose Id is <paramref name="value"/>, or -1.</summary>
    private static int VariationRow(DatTable table, int idColumn, int? value)
    {
        if (idColumn < 0 || value is not { } id)
        {
            return -1;
        }

        using var probe = DatTable.Probe();
        return Enumerable.Range(0, table.RowCount).FirstOrDefault(row => table.Int32(row, idColumn) == id, -1);
    }

    /// <summary>The Id column of a monster projectile table: non-negative and holding some of the variation numbers the skills use.</summary>
    private static int IdColumn(DatColumnSearch search, DatTable table, string name, HashSet<int> variations) =>
        search.Find(table, name, VariationIdOffset, offset => offset + sizeof(int) <= table.RowSize &&
            Enumerable.Range(0, table.RowCount).All(row => table.Int32(row, offset) >= 0) &&
            (variations.Count == 0 || Enumerable.Range(0, table.RowCount).Any(row => variations.Contains(table.Int32(row, offset)))));

    private static HashSet<int> ReachedProjectiles(Tables t, ProjectileColumns c)
    {
        var reached = new HashSet<int>();
        foreach (var (table, column) in new[] { (t.Spells, c.SpellProjectile), (t.Attacks, c.AttackProjectile) })
        {
            for (var row = 0; column >= 0 && row < table.RowCount; row++)
            {
                var key = table.Key(row, column);
                if (key >= 0 && key < t.Projectiles.RowCount)
                {
                    reached.Add((int)key);
                }
            }
        }

        return reached;
    }
}
