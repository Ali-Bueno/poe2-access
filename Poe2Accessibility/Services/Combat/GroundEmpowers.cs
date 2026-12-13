namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The ground surfaces a skill of the player's can pick up (Cyclone's "empowers").</summary>
    public enum GroundEmpower
    {
        Fire,
        Cold,
        Lightning,
        Blood,
        Sand,
    }

    /// <summary>
    ///     The player's buffs that say a skill picked up a ground surface (pure). Cyclone's script
    ///     (Metadata/Skills/cyclone/cyclone.geal, 1.0's build 27351993) knows five "empowers", { Cold, Fire, Lightning, Blood,
    ///     Sand }, and its gem's text says it picks up Elemental Ground Surfaces and Blood Ground; its quality makes "Blood and
    ///     Sand enhancements" last longer. BuffDefinitions has the five as named buffs (read 2026-12-13): "imbuement_cold",
    ///     "imbuement_lightning", "imbuement_fire" (Cold, Lightning and Fire Imbuement, one beside the other) and "coated_in_blood",
    ///     "coated_in_sand" (Blood-Soaked, Sand-Ingrained). The "always_coated_in_*" ones are passives that keep the coating on
    ///     for good, nothing picked up, so they are not matched.
    /// </summary>
    public static class GroundEmpowers
    {
        private static readonly Dictionary<string, GroundEmpower> Buffs = new(StringComparer.Ordinal)
        {
            ["imbuement_fire"] = GroundEmpower.Fire,
            ["imbuement_cold"] = GroundEmpower.Cold,
            ["imbuement_lightning"] = GroundEmpower.Lightning,
            ["coated_in_blood"] = GroundEmpower.Blood,
            ["coated_in_sand"] = GroundEmpower.Sand,
        };

        /// <summary>The BuffDefinitions ids matched, for the data step's check that a patch kept them (<see cref="GameNames"/>).</summary>
        public static IEnumerable<string> IdsMatched => Buffs.Keys;

        /// <summary>The glossary key of a pickup's sound: "empower_Fire".</summary>
        public static string SoundKey(GroundEmpower empower) => $"empower_{empower}";

        /// <summary>The pickup a glossary key stands for.</summary>
        public static GroundEmpower? OfSound(string key) =>
            key.StartsWith("empower_", StringComparison.Ordinal) && Enum.TryParse<GroundEmpower>(key["empower_".Length..], out var empower) ? empower : null;

        public static GroundEmpower? FromBuffId(string id) =>
            Buffs.TryGetValue(id, out var empower) || Buffs.TryGetValue(BuffIds.Base(id), out empower) ? empower : null;
    }

    /// <summary>
    ///     Which pickups the player has just gained (pure). One held without a break is one pickup; once gone
    ///     <see cref="EndMs"/> it is new again, so a torn read of the buffs does not sound twice.
    /// </summary>
    public sealed class GroundEmpowerNews
    {
        public const int EndMs = 300;

        private readonly Dictionary<GroundEmpower, long> lastSeen = new();

        /// <summary>The pickups held now that were not held before.</summary>
        public List<GroundEmpower> Update(IEnumerable<GroundEmpower> held, long now)
        {
            var gained = new List<GroundEmpower>();
            foreach (var empower in held.Distinct())
            {
                if (!this.lastSeen.TryGetValue(empower, out var at) || now - at >= EndMs)
                {
                    gained.Add(empower);
                }

                this.lastSeen[empower] = now;
            }

            return gained;
        }

        public void Clear() => this.lastSeen.Clear();
    }
}
