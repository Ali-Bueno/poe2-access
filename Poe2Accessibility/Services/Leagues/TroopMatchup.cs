namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>A Conquerors troop as its card shows it: name, count and the file stems of its pictures (tags, weakness, properties).</summary>
    public sealed record TroopCard(string Name, string Count, IReadOnlyCollection<string> Pictures)
    {
        /// <summary>"Lancera faridun, 15".</summary>
        public string Label => this.Count.Length > 0 ? $"{this.Name}, {this.Count}" : this.Name;

        /// <summary>The card's other lines as spoken: tags, weakness, power, description, properties.</summary>
        public IReadOnlyList<string> Lines { get; init; } = Array.Empty<string>();

        /// <summary>The whole card: "Lancera faridun, 15. Humano. Ligero. …".</summary>
        public string Said => Announcements.Sentences(new[] { this.Label }.Concat(this.Lines));
    }

    /// <summary>
    ///     What the troop held gains or loses against the enemy squads of a lane, by the game's rules for the pictures on their
    ///     cards (ConquerorsTroopProperties, KeywordPopups rows 1142-1170; docs/research/conquerors-league.md "Matchups").
    /// </summary>
    public static class TroopMatchup
    {
        /// <summary>"Effective against …" and an element on a troop vulnerable to it: 100% more damage.</summary>
        public const int MorePercent = 100;

        /// <summary>An element on a troop resistant to it: 50% less damage.</summary>
        public const int ResistedPercent = 50;

        /// <summary>"Blocks Ranged Attacks": 75% less damage taken from ranged enemies.</summary>
        public const int BlockedPercent = 75;

        private const string TagPrefix = "icontag";
        private const string EffectivePrefix = "featureiconeffectiveagainst";
        private const string EffectiveShortPrefix = "featureiconeffective";
        private const string DamagePrefix = "featureicondamage";
        private const string VulnerablePrefix = "featureiconvulnerableto";
        private const string ResistancePrefix = "iconenemyresistance";
        private const string Elemental = "elementaldamage";
        private const string BlocksRanged = "featureiconblocksrangedattacks";
        private const string Ranged = "ranged";
        private static readonly string[] Elements = { "fire", "cold", "lightning" };

        /// <summary>The advantages and the disadvantages, in the phrases of <see cref="Announcements"/>; empty when there are none.</summary>
        public static string Say(TroopCard ours, IReadOnlyList<TroopCard> enemies)
        {
            var good = new List<(Effect Effect, string Name)>();
            var bad = new List<(Effect Effect, string Name)>();
            foreach (var enemy in enemies)
            {
                foreach (var effect in Effects(ours, enemy))
                {
                    (effect.Good ? good : bad).Add((effect, enemy.Name));
                }
            }

            var parts = new List<string>();
            if (good.Count > 0)
            {
                parts.Add(Announcements.BattleAdvantage(Phrases(good)));
            }

            if (bad.Count > 0)
            {
                parts.Add(Announcements.BattleDisadvantage(Phrases(bad)));
            }

            return Announcements.Sentences(parts.ToArray());
        }

        private static string Phrases(List<(Effect Effect, string Name)> effects) => string.Join("; ", effects
            .GroupBy(item => (item.Effect.Ours, item.Effect.Percent, item.Effect.More))
            .Select(group =>
            {
                var names = Announcements.And(group.Select(item => item.Name).Distinct().ToList());
                return group.Key.Ours ? Announcements.YouDeal(group.Key.Percent, group.Key.More, names) : Announcements.YouTake(group.Key.Percent, group.Key.More, names);
            }));

        /// <summary>One rule met: who deals the damage (ours or theirs), how much more or less, and whether it favours the player.</summary>
        private readonly record struct Effect(bool Ours, int Percent, bool More)
        {
            public bool Good => this.Ours == this.More;
        }

        private static IEnumerable<Effect> Effects(TroopCard ours, TroopCard enemy)
        {
            foreach (var (attacker, target, isOurs) in new[] { (ours, enemy, true), (enemy, ours, false) })
            {
                var targetTags = Tags(target);
                if (Effective(attacker).Any(targetTags.Contains))
                {
                    yield return new Effect(isOurs, MorePercent, More: true);
                }

                foreach (var element in Damages(attacker))
                {
                    if (Weak(target, element))
                    {
                        yield return new Effect(isOurs, MorePercent, More: true);
                    }
                    else if (target.Pictures.Contains($"{ResistancePrefix}{element}strong"))
                    {
                        yield return new Effect(isOurs, ResistedPercent, More: false);
                    }
                }

                if (Tags(attacker).Contains(Ranged) && target.Pictures.Contains(BlocksRanged))
                {
                    yield return new Effect(isOurs, BlockedPercent, More: false);
                }
            }
        }

        private static HashSet<string> Tags(TroopCard troop) =>
            troop.Pictures.Where(stem => stem.StartsWith(TagPrefix, StringComparison.Ordinal)).Select(stem => stem[TagPrefix.Length..]).ToHashSet();

        /// <summary>The tags a troop is effective against ("featureiconeffectiveagainstbeasts" → "beast"; "…effectivegargantuan").</summary>
        private static IEnumerable<string> Effective(TroopCard troop) => troop.Pictures
            .Where(stem => stem.StartsWith(EffectiveShortPrefix, StringComparison.Ordinal))
            .Select(stem => stem.StartsWith(EffectivePrefix, StringComparison.Ordinal) ? stem[EffectivePrefix.Length..] : stem[EffectiveShortPrefix.Length..])
            .Select(tag => tag.EndsWith('s') ? tag[..^1] : tag);

        private static IEnumerable<string> Damages(TroopCard troop) =>
            Elements.Where(element => troop.Pictures.Contains(DamagePrefix + element));

        private static bool Weak(TroopCard troop, string element) =>
            troop.Pictures.Contains($"{ResistancePrefix}{element}weak") || troop.Pictures.Contains(VulnerablePrefix + element) ||
            troop.Pictures.Contains(VulnerablePrefix + Elemental);
    }
}
