namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    ///     The game's exits that are the way to a boss, by their file's name: Mektul's crane (Act3/3_9/Objects/
    ///     BossLiftTransitionDown), Ogham Manor's lift (Act1/1_15/Objects/BossElevatorTransitionUp), Act2/2_2/Objects/
    ///     BossTransition (`cat-all`, 2026-12-27). The arena is ground no walk reaches, so the guide to its room goes by them.
    ///     The game takes them out of play and back (Mektul's twice in ten minutes): one seen usable stays known until the
    ///     area is left, as unavailable while it is off (docs/research/route-walking.md). Pure.
    /// </summary>
    public sealed class BossLifts
    {
        private const string BossWord = "Boss", TransitionWord = "Transition";

        private readonly Dictionary<uint, ScanEntry> known = new();

        /// <summary>Those seen usable in this area; <see cref="ScanEntry.Dimmed"/> while switched off.</summary>
        public IReadOnlyCollection<ScanEntry> Known => this.known.Values;

        /// <summary>Whether an exit's file says it leads to a boss: the file's own name, not its folder's.</summary>
        public static bool IsWay(string path)
        {
            var file = path.AsSpan(path.LastIndexOf('/') + 1);
            return file.Contains(BossWord, StringComparison.Ordinal) && file.Contains(TransitionWord, StringComparison.Ordinal);
        }

        /// <summary>
        ///     The entry's name, an exit switched off with "unavailable" after it. The entry keeps its name: a name of its own
        ///     would be a new exit, announced at every switch.
        /// </summary>
        public static string SpokenName(ScanEntry entry) =>
            entry is { Dimmed: true, Kind: QuestMatcher.ExitKind } ? Announcements.Unavailable(entry.Name) : entry.Name;

        public void Usable(ScanEntry entry) => this.known[entry.Id] = entry;

        /// <summary>The game holds it out of play; one never seen usable (its lever not pulled yet) stays unknown.</summary>
        public void SwitchedOff(uint id)
        {
            if (this.known.TryGetValue(id, out var entry) && !entry.Dimmed)
            {
                this.known[id] = entry with { Dimmed = true };
            }
        }

        public void Clear() => this.known.Clear();
    }
}
