using System;
using System.Collections.Generic;
using System.Linq;
using Poe2Accessibility.Services;

/// <summary>What the tables say of one skill alone: its Id, its ActiveSkills kind, its verdict and whether that is only the trigger guess.</summary>
internal readonly record struct SkillFacts(string Id, string Kind, SkillThreats.Verdict Own, bool GuessedTrigger);

/// <summary>
///     Each skill's threat and flags together with those of every skill it sets off (<see cref="SkillLinks"/>), recursively:
///     harm anywhere below makes the skill harmful, an unblockable child makes it unblockable, a carrier with no data of its
///     own (a trigger, a beam) is what it sets off. A skill the tables leave mute is calm when its Id's words say so.
///     Written as the "skill|" lines of hit-times.txt (docs/research/dodge-timing.md, "Per-skill verdicts").
/// </summary>
internal sealed class SkillVerdicts
{
    /// <summary>Whole words of a skill Id that name a harmless purpose (EASSummonScarabs, SSMMillerZombieHoardSpawn), lower case.</summary>
    internal static readonly HashSet<string> CalmWords = new(StringComparer.Ordinal)
    {
        "summon", "spawn", "revive", "raise", "resurrect", "buff", "teleport", "heal", "emerge", "submerge", "stance", "hide", "disappear", "enrage",
    };

    /// <summary>Kinds that are a hit's shape, may leave a harmful thing (a mine, a spike) or land a blow the AI times (an attack shell, a dash): their words do not make them calm.</summary>
    private static readonly string[] WordlessKindPrefixes = { "spawn_object", "geometry_attack", "geometry_spell", "empty_action_attack", "dash_", "detach_dash" };

    private readonly Func<int, SkillFacts> facts;
    private readonly IReadOnlyDictionary<int, SortedSet<string>> flags;
    private readonly IReadOnlyDictionary<int, List<int>> links;
    private readonly Dictionary<int, (SkillThreats.Verdict Verdict, SortedSet<string> Flags)> resolved = new();

    /// <param name="facts">A skill row's own facts; <paramref name="flags"/> its own flag tokens; <paramref name="links"/> the rows it sets off.</param>
    public SkillVerdicts(Func<int, SkillFacts> facts, IReadOnlyDictionary<int, SortedSet<string>> flags, IReadOnlyDictionary<int, List<int>> links) =>
        (this.facts, this.flags, this.links) = (facts, flags, links);

    public SkillThreats.Verdict Of(int skill) => this.Resolve(skill, new HashSet<int>()).Verdict;

    public SortedSet<string> FlagsOf(int skill) => this.Resolve(skill, new HashSet<int>()).Flags;

    /// <summary>
    ///     Whether a skill Id holds a word of <see cref="CalmWords"/> and no word the animation names' lists call a blow
    ///     (<see cref="DodgeThreats"/>: BalbalaHideAndSeekSlam, EASBlackstriderRunemarkedTeleportStrike stay unknown).
    /// </summary>
    public static bool SaysCalm(string id) =>
        BossEventChildren.WordsOf(id).Overlaps(CalmWords) && BossEventChildren.CamelWords(id).All(word => DodgeThreats.Of(1, _ => word) == DodgeThreat.None);

    /// <summary>The "skill|Id=-;tokens" lines of the skills and everything they set off, a skill with neither kind nor flag left out.</summary>
    public SortedSet<string> Lines(IEnumerable<int> skills)
    {
        var lines = new SortedSet<string>(StringComparer.Ordinal);
        var counts = new Dictionary<SkillThreats.Verdict, int>();
        var seen = new HashSet<int>();
        var queue = new Queue<int>(skills.Where(seen.Add));
        while (queue.Count > 0)
        {
            var skill = queue.Dequeue();
            foreach (var child in this.links.GetValueOrDefault(skill) ?? new List<int>())
            {
                if (seen.Add(child))
                {
                    queue.Enqueue(child);
                }
            }

            var (verdict, skillFlags) = this.Resolve(skill, new HashSet<int>());
            counts[verdict] = counts.GetValueOrDefault(verdict) + 1;
            var tokens = new[] { SkillThreats.Token(verdict) }.OfType<string>().Concat(skillFlags).ToList();
            if (tokens.Count > 0)
            {
                lines.Add($"skill|{this.facts(skill).Id}=-;{string.Join(',', tokens)}");
            }
        }

        Say.Out.WriteLine($"Monster skills and those they set off: {seen.Count}; " +
                          string.Join(", ", counts.OrderBy(pair => pair.Key).Select(pair => $"{SkillThreats.Name(pair.Key)} {pair.Value}")) + ".");
        return lines;
    }

    private (SkillThreats.Verdict Verdict, SortedSet<string> Flags) Resolve(int skill, HashSet<int> path)
    {
        if (this.resolved.TryGetValue(skill, out var known))
        {
            return known;
        }

        var facts = this.facts(skill);
        var own = facts.Own;
        var ownFlags = new SortedSet<string>(this.flags.GetValueOrDefault(skill) ?? new SortedSet<string>(), StringComparer.Ordinal);
        if (!path.Add(skill))
        {
            return (own, ownFlags); // a cycle: the skill's own data only
        }

        var children = (this.links.GetValueOrDefault(skill) ?? new List<int>()).Select(child => this.Resolve(child, path)).ToList();
        path.Remove(skill);
        foreach (var child in children)
        {
            ownFlags.UnionWith(child.Flags);
        }

        // A trigger whose skills say nothing keeps the guess that it sets off hits (the Hags' ice spike field spawns objects).
        var below = SkillThreats.Combine(children.Select(child => child.Verdict));
        var guess = facts.GuessedTrigger && below == SkillThreats.Verdict.Mute;
        var carrier = children.Count > 0 && (own == SkillThreats.Verdict.Mute || facts.GuessedTrigger);
        var verdict = guess ? own : carrier ? below : SkillThreats.Combine(children.Select(child => child.Verdict).Append(own));
        if ((guess || verdict == SkillThreats.Verdict.Mute) && !WordlessKindPrefixes.Any(prefix => facts.Kind.StartsWith(prefix, StringComparison.Ordinal)) && SaysCalm(facts.Id))
        {
            verdict = SkillThreats.Verdict.Calm;
        }

        var result = (verdict, ownFlags);
        this.resolved[skill] = result;
        return result;
    }
}
