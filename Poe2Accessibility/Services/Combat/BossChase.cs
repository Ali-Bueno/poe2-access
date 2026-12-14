namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     A boss that runs off to the next ground of its arena mid-fight, for the player to find again. The Crowbell
    ///     (Metadata/Monsters/CrowBell/CrowBell.ot) fights on three grounds in a row: as each is won it sets
    ///     <c>first/second/third_arena_complete</c>, the ground breaks away and it runs on along a path (<c>FollowPath</c>), in sight
    ///     and heard (its run loop), with the character's comment. Its script keeps it in the player's wake group the whole fight
    ///     (<c>AddToPlayerWakeGroup</c>), so the client knows where it is even far off. Said as hints, not a scanner goal: which
    ///     way it ran, and which way on it stopped, what a sighted player watches (the user, 2026-12-14). Pure.
    /// </summary>
    public static class BossChase
    {
        /// <summary>The Crowbell's boss forms: the campaign's, the maps' Black Crow and its enraged and standalone forms.</summary>
        public const string CrowbellPrefix = "Metadata/Monsters/CrowBell/CrowBellBoss";

        /// <summary>The states set as each ground is won.</summary>
        public static readonly IReadOnlyList<string> FledStates = new[] { "first_arena_complete", "second_arena_complete", "third_arena_complete" };

        /// <summary>A boss of this path runs off mid-fight.</summary>
        public static bool Runs(string path) => path.StartsWith(CrowbellPrefix, StringComparison.OrdinalIgnoreCase);

        /// <summary>How many grounds it has won, by its states: each one a run off.</summary>
        public static int GroundsWon(IEnumerable<(string Name, long Value)> states) =>
            states.Count(state => state.Value != 0 && FledStates.Contains(state.Name, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>What a fleeing boss did that is worth a hint.</summary>
    public enum BossChaseNews
    {
        /// <summary>It is off and running: said with the way it runs.</summary>
        RanOff,

        /// <summary>It came to rest after a run: said with the way on to it.</summary>
        Stopped,
    }

    /// <summary>One fleeing boss's runs: a ground won starts one, said once it has gone far enough to show its way, and again where it stops. Pure.</summary>
    public sealed class BossRun
    {
        /// <summary>World units in a grid cell (as AttackArea's).</summary>
        public const float WorldPerCell = 250f / 23f;

        /// <summary>World units it must have gone from where it set off before its way is clear: about 8 cells.</summary>
        public const float WayShownWorld = 8f * WorldPerCell;

        /// <summary>A run shorter than this is no run (a leap inside its ground): about 20 cells.</summary>
        public const float RunWorld = 20f * WorldPerCell;

        /// <summary>Moving less than this in <see cref="StillMs"/> is standing: about one cell.</summary>
        public const float StillWorld = WorldPerCell;

        /// <summary>How long it must stand before the run counts as over.</summary>
        public const long StillMs = 1500;

        /// <summary>Within about a screen of it once it stopped, as a sighted player would see it again: the heartbeat leads there (60 cells).</summary>
        public const float NearWorld = 60f * WorldPerCell;

        /// <summary>This close it is found: the heartbeat stops (15 cells).</summary>
        public const float FoundWorld = 15f * WorldPerCell;

        private int won = -1;
        private bool stopped;
        private bool found;
        private Vector2? setOff;
        private bool waySaid;
        private Vector2 lastMoved;
        private long lastMovedAt;

        /// <summary>The way it ran, from where it set off (world offset), when <see cref="Update"/> said <see cref="BossChaseNews.RanOff"/>.</summary>
        public Vector2 Way { get; private set; }

        /// <summary>A reading of the boss: the grounds it has won and where it stands now.</summary>
        public BossChaseNews? Update(int groundsWon, Vector2 at, long now)
        {
            if (this.won < 0)
            {
                // First seen: a run already over (back after a death) is nothing new.
                this.won = groundsWon;
                return null;
            }

            if (groundsWon > this.won)
            {
                this.won = groundsWon;
                this.setOff = at;
                this.waySaid = false;
                this.lastMoved = at;
                this.lastMovedAt = now;
                this.stopped = false;
                this.found = false;
                return null;
            }

            if (this.setOff is not { } start)
            {
                return null;
            }

            if (Vector2.Distance(at, this.lastMoved) >= StillWorld)
            {
                this.lastMoved = at;
                this.lastMovedAt = now;
            }

            var gone = Vector2.Distance(at, start);
            if (!this.waySaid && gone >= WayShownWorld)
            {
                this.waySaid = true;
                this.Way = at - start;
                return BossChaseNews.RanOff;
            }

            if (this.waySaid && gone >= RunWorld && now - this.lastMovedAt >= StillMs)
            {
                this.setOff = null;
                this.stopped = true;
                return BossChaseNews.Stopped;
            }

            return null;
        }

        /// <summary>
        ///     Whether the heartbeat leads to it now, the player <paramref name="gapWorld"/> from it: once it stopped after a run,
        ///     from within <see cref="NearWorld"/> until the player has come within <see cref="FoundWorld"/>; quiet again until its next run.
        /// </summary>
        public bool Leads(float gapWorld)
        {
            if (!this.stopped || this.found)
            {
                return false;
            }

            if (gapWorld <= FoundWorld)
            {
                this.found = true;
                return false;
            }

            return gapWorld <= NearWorld;
        }
    }
}
