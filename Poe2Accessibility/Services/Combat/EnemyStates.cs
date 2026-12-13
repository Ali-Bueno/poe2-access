namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>States an enemy can be put in that skills pay off on (see EnemyStateWatch).</summary>
    public enum EnemyState
    {
        /// <summary>Heavy stun buildup past <see cref="PrimedThreshold"/>: the next big hit (Boneshatter) stuns.</summary>
        PrimedForStun,
        HeavyStunned,
        Frozen,
        Electrocuted,
        Pinned,
        ArmourBroken,
        Dazed,
        Parried,

        /// <summary>The damaging and hindering ailments (<see cref="EnemyStates.IsAilment"/>): a switch of their own, as hits apply them all the time.</summary>
        Bleeding,
        Poisoned,
        Ignited,
        Chilled,
        Shocked,
    }

    /// <summary>
    ///     An enemy's states from its buffs and animation (pure). Buff ids are the game's BuffDefinitions ids (read
    ///     2026-10-26), which GameHelper suffixes with "_" and a hex skill id when the buff has one ("shocked_79").
    /// </summary>
    public static class EnemyStates
    {
        private static readonly Dictionary<string, EnemyState> Buffs = new(StringComparer.Ordinal)
        {
            ["frozen"] = EnemyState.Frozen,
            ["electrocute_display_buff"] = EnemyState.Electrocuted,
            ["pinned"] = EnemyState.Pinned,
            ["broken_armour_debuff"] = EnemyState.ArmourBroken,
            ["dazed"] = EnemyState.Dazed,
            ["parried"] = EnemyState.Parried,

            // Ailments (BuffDefinitions, read 2026-12-13 from 1.0's build 27351993): "bleeding" and its stronger form while
            // the enemy moves; "poison" and the Necrotic Poison that stacks; the elemental ones by their state's name.
            // "bleeding_stack" is the player's own ("You are Bleeding"), so it is not matched.
            ["bleeding"] = EnemyState.Bleeding,
            ["bleeding_moving"] = EnemyState.Bleeding,
            ["poison"] = EnemyState.Poisoned,
            ["stacking_poison"] = EnemyState.Poisoned,
            ["ignited"] = EnemyState.Ignited,
            ["chilled"] = EnemyState.Chilled,
            ["shocked"] = EnemyState.Shocked,
        };

        /// <summary>The Animation ids that show a state (GameHelper's Animation names); the stun deaths are deaths.</summary>
        private static readonly Dictionary<string, EnemyState> Animations = new(StringComparer.Ordinal)
        {
            ["HeavyStun"] = EnemyState.HeavyStunned,
            ["HeavyStunBack"] = EnemyState.HeavyStunned,
            ["HeavyStunForward"] = EnemyState.HeavyStunned,
            ["HeavyStunForesight"] = EnemyState.HeavyStunned,
            ["ElectrocuteForward"] = EnemyState.Electrocuted,
            ["ElectrocuteBackward"] = EnemyState.Electrocuted,
            ["ElectrocuteLeft"] = EnemyState.Electrocuted,
            ["ElectrocuteRight"] = EnemyState.Electrocuted,
        };

        /// <summary>The BuffDefinitions ids matched, for the data step's check that a patch kept them (<see cref="GameNames"/>).</summary>
        public static IEnumerable<string> BuffIdsMatched => Buffs.Keys;

        /// <summary>The Animation ids matched, for the same check.</summary>
        public static IEnumerable<string> AnimationsMatched => Animations.Keys;

        public static EnemyState? FromBuffId(string id)
        {
            return Buffs.TryGetValue(id, out var state) || Buffs.TryGetValue(BuffIds.Base(id), out state) ? state : null;
        }

        /// <summary>Whether a state is one of the ailments (bleed, poison, ignite, chill, shock), under their own switch.</summary>
        public static bool IsAilment(EnemyState state) =>
            state is EnemyState.Bleeding or EnemyState.Poisoned or EnemyState.Ignited or EnemyState.Chilled or EnemyState.Shocked;

        /// <summary>The state an animation shows.</summary>
        public static EnemyState? FromAnimation(string name) => Animations.TryGetValue(name, out var state) ? state : null;
    }

    /// <summary>
    ///     Which enemies have just entered a state (pure). A state that drops out for a moment (a torn read, a heavy stun
    ///     turning into its recovery animation) is still the same state until it has been gone <see cref="EndMs"/>.
    /// </summary>
    public sealed class EnemyStateNews
    {
        public const int EndMs = 400;

        private readonly Dictionary<uint, Dictionary<EnemyState, long>> known = new();
        private readonly HashSet<uint> seen = new();

        /// <summary>Starts a poll: enemies not updated before <see cref="EndPoll"/> are forgotten.</summary>
        public void BeginPoll() => this.seen.Clear();

        /// <summary>The states this enemy has now that it did not have before.</summary>
        public List<EnemyState> Update(uint id, IEnumerable<EnemyState> states, long now)
        {
            this.seen.Add(id);
            if (!this.known.TryGetValue(id, out var lastSeen))
            {
                lastSeen = new Dictionary<EnemyState, long>();
                this.known[id] = lastSeen;
            }

            var entered = new List<EnemyState>();
            foreach (var state in states)
            {
                if ((!lastSeen.TryGetValue(state, out var at) || now - at >= EndMs) && !entered.Contains(state))
                {
                    entered.Add(state);
                }

                lastSeen[state] = now;
            }

            return entered;
        }

        public void EndPoll()
        {
            foreach (var id in this.known.Keys.Where(id => !this.seen.Contains(id)).ToList())
            {
                this.known.Remove(id);
            }
        }

        public void Clear() => this.known.Clear();
    }
}
