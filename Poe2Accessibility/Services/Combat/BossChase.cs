namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     A boss that runs off to the next ground of its arena mid-fight, for the player to chase. The Crowbell
    ///     (Metadata/Monsters/CrowBell/CrowBell.ot) fights on three grounds in a row: as each is won it sets
    ///     <c>first/second/third_arena_complete</c>, the ground breaks away and it runs on along a path (<c>FollowPath</c>), in sight
    ///     and heard (its run loop), with the character's comment. Its script keeps it in the player's wake group the whole fight
    ///     (<c>AddToPlayerWakeGroup</c>), so the client knows where it is even far off. Pure.
    /// </summary>
    public static class BossChase
    {
        /// <summary>The Crowbell's boss forms: the campaign's, the maps' Black Crow and its enraged and standalone forms.</summary>
        public const string CrowbellPrefix = "Metadata/Monsters/CrowBell/CrowBellBoss";

        /// <summary>The states set as each ground is won: any of them set means it has run off at least once.</summary>
        public static readonly IReadOnlyList<string> FledStates = new[] { "first_arena_complete", "second_arena_complete", "third_arena_complete" };

        /// <summary>A boss of this path runs off mid-fight.</summary>
        public static bool Runs(string path) => path.StartsWith(CrowbellPrefix, StringComparison.OrdinalIgnoreCase);

        /// <summary>It has run off at least once, by its states: the chase is on until it dies.</summary>
        public static bool HasFled(IEnumerable<(string Name, long Value)> states) =>
            states.Any(state => state.Value != 0 && FledStates.Contains(state.Name, StringComparer.OrdinalIgnoreCase));
    }
}
