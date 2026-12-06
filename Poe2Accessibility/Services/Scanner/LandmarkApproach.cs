namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     What is said when the player comes up to a minimap landmark (the icons the minimap labels: "Cayo de la marea", "Foso de
    ///     tiburones"): the name the first time, "…, ya estuviste aquí" on coming back to it, as a room does
    ///     (<see cref="RoomTracker"/>); nothing for a place the game's own banner already named there (a title room,
    ///     <see cref="RoomMatcher.TitleCovers"/>). <see cref="ProximityNarrator"/> decides when the player is near; this keeps the
    ///     once and the again. Pure; docs/research/minimap.md, "Landmarks said on approach".
    /// </summary>
    public sealed class LandmarkApproach
    {
        private readonly HashSet<uint> said = new();

        /// <summary>Whether a scanner entry is a labelled minimap landmark.</summary>
        public static bool Is(ScanEntry entry) => entry.Category == ScanCategory.PointsOfInterest && entry.Kind == MinimapMarks.LandmarkKind;

        /// <summary>A new area: every landmark is new again.</summary>
        public void Reset() => this.said.Clear();

        /// <summary>The line for a landmark just come up to, or null when a banner named the place.</summary>
        public string? Line(ScanEntry landmark, bool namedByBanner)
        {
            if (namedByBanner)
            {
                return null;
            }

            var again = !this.said.Add(landmark.Id);
            return Announcements.Fork(landmark.Name, again, Array.Empty<(ForkWay State, IReadOnlyList<string> Sides)>());
        }
    }
}
