namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     A place the shown world map marks with a quest's "Quest Location" (the exclamation mark over its pin), and the
    ///     nearest areas of the same map whose waypoint is active, as a sighted player sees the blue swirl beside the mark.
    /// </summary>
    /// <param name="Quests">The quests marking it, as their list names them.</param>
    /// <param name="Key">
    ///     What its pin under the cursor is known by (<see cref="QuestMarkPlaces.KeyOf{T}"/>): its WorldAreas row, or for a stop
    ///     of the caravan's desert map the stop's own MapPins row.
    /// </param>
    /// <param name="Steps">
    ///     Exits from the place to those waypoints: 0 when its own is active, <see cref="NoneNear"/> when the map shows none within
    ///     reach, <see cref="NotKnown"/> when its connections did not read or the map is a travel map, which shows no waypoints.
    /// </param>
    public sealed record QuestMark(IReadOnlyList<string> Quests, string Place, MapAreaState State, IntPtr Key, IReadOnlyList<string> Waypoints, int Steps)
    {
        public const int NoneNear = -1;

        /// <summary>The compatibility report's name for the step a quest of the map's list is on (UiSemantics.QuestMarks).</summary>
        public const string StepsPart = "quest marks";

        public const int NotKnown = -2;

        /// <summary>Whether the place is a stop of the caravan, kept by its own pin and named by its destination (<see cref="QuestMarkPlaces"/>).</summary>
        public bool Stop { get; init; }
    }

    /// <summary>
    ///     Which pins a quest's mark is on. Pure. A mark belongs to an area: the step names one of its pins and the game marks
    ///     every pin of it (Act 1's four G1_15 pins, 2026-11-27). A stop of the caravan's desert map is the exception: the
    ///     eleven stops are pins of the caravan's own area, G2_town, each under its destination's name ("Valley of the
    ///     Titans", MapPins G2_town_marker_titans), and the game marks only the stop a step names (its mark byte and a
    ///     screenshot, 1.0, 2026-12-17). Kept by area, every stop was said marked for every quest marking any stop.
    /// </summary>
    public static class QuestMarkPlaces
    {
        /// <summary>
        ///     Whether a pin is a stop of the caravan: a pin of a town's area that is not the town, as it does not carry the
        ///     town's name (the same test that keeps "Town" off a stop's popup, UiSemantics.PinParts).
        /// </summary>
        public static bool IsStop(string pinName, string areaName, bool areaIsTown) =>
            areaIsTown && pinName.Length > 0 && !string.Equals(pinName, areaName, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        ///     The mark a pin under the cursor carries: its place's, and for a pin that is no stop, also that of a marked stop
        ///     travelling to it by name. The Act 2 map draws the stops dimmed, each over its destination, and the game's mark over
        ///     the Trial's stop sits on the Trial; its cursor lands on the area, never on the stop (1.0, 2026-12-17). Names are
        ///     matched without regard to capitals, as the tables write some apart ("El acorazado" and "El Acorazado"). Null for none.
        /// </summary>
        /// <param name="key">The pin's key (<see cref="KeyOf{T}"/>).</param>
        /// <param name="names">The pin's own name and its area's.</param>
        public static QuestMark? MarkOn(IReadOnlyList<QuestMark> marks, IntPtr key, bool stop, IReadOnlyList<string> names)
        {
            var own = marks.FirstOrDefault(mark => mark.Key == key);
            var stops = stop ? new List<QuestMark>() : marks.Where(mark => mark.Stop && mark.Key != key &&
                names.Any(name => name.Length > 0 && string.Equals(name, mark.Place, StringComparison.OrdinalIgnoreCase))).ToList();
            if (stops.Count == 0)
            {
                return own;
            }

            var quests = (own?.Quests ?? Array.Empty<string>()).Concat(stops.SelectMany(each => each.Quests)).Distinct(StringComparer.Ordinal).ToList();
            return (own ?? stops[0]) with { Quests = quests };
        }

        /// <summary>What a pin's mark is kept by: its area, or a stop's own pin.</summary>
        public static T KeyOf<T>(T pin, T area, bool stop) => stop ? pin : area;

        /// <summary>
        ///     The marks of the pins the quests' steps name, one a key the map shows, in the order first named, each quest once.
        /// </summary>
        /// <param name="named">Each quest with the key of a pin its step names (<see cref="KeyOf{T}"/>), and whether it is a stop.</param>
        /// <param name="shown">Whether the map draws the place: an area's own pin, or the stop.</param>
        public static IReadOnlyList<(T Key, bool Stop, IReadOnlyList<string> Quests)> Group<T>(IEnumerable<(string Quest, T Key, bool Stop)> named, Func<T, bool> shown)
            where T : notnull
        {
            var marks = new List<(T Key, bool Stop, IReadOnlyList<string> Quests)>();
            var quests = new Dictionary<T, List<string>>();
            foreach (var (quest, key, stop) in named)
            {
                if (!shown(key))
                {
                    continue;
                }

                if (!quests.TryGetValue(key, out var those))
                {
                    quests[key] = those = new List<string>();
                    marks.Add((key, stop, those));
                }

                if (quest.Length > 0 && !those.Contains(quest))
                {
                    those.Add(quest);
                }
            }

            return marks;
        }
    }

    /// <summary>The nearest areas with an active waypoint, walking the map's connections. Pure.</summary>
    public static class QuestMarkRoutes
    {
        /// <summary>Farther than this a waypoint is no help in finding the mark (an act holds about ten areas end to end).</summary>
        public const int MaxSteps = 6;

        /// <summary>
        ///     The fewest exits from <paramref name="start"/> to an area <paramref name="isGoal"/> takes, and every such area at that
        ///     distance in the order found; (0, start) when the start is one, (<see cref="QuestMark.NoneNear"/>, none) when none is
        ///     within <see cref="MaxSteps"/>.
        /// </summary>
        public static (int Steps, IReadOnlyList<T> Goals) Nearest<T>(T start, Func<T, IEnumerable<T>> next, Func<T, bool> isGoal)
            where T : notnull
        {
            if (isGoal(start))
            {
                return (0, new[] { start });
            }

            var seen = new HashSet<T> { start };
            var level = new List<T> { start };
            for (var steps = 1; steps <= MaxSteps && level.Count > 0; steps++)
            {
                var following = new List<T>();
                foreach (var area in level)
                {
                    following.AddRange(next(area).Where(seen.Add));
                }

                var goals = following.Where(isGoal).ToList();
                if (goals.Count > 0)
                {
                    return (steps, goals);
                }

                level = following;
            }

            return (QuestMark.NoneNear, Array.Empty<T>());
        }
    }

    /// <summary>The areas an area's pin connects to, as the map shows them. Pure.</summary>
    public static class MapConnections
    {
        /// <summary>
        ///     The names of <paramref name="neighbours"/> in the table's order, each once: the area itself, a repeated row, an empty
        ///     name and a second row of one name are left out, names compared without case as the tables write some apart that way
        ///     ("El acorazado", "El Acorazado"); a row named as the area itself too. None for a list that did not read (null).
        /// </summary>
        public static IReadOnlyList<string> Names<T>(T area, IEnumerable<T>? neighbours, Func<T, string> name)
            where T : notnull
        {
            if (neighbours == null)
            {
                return Array.Empty<string>();
            }

            var rows = new HashSet<T> { area };
            var said = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { name(area) };
            return neighbours.Where(rows.Add).Select(name).Where(each => each.Length > 0 && said.Add(each)).ToList();
        }
    }
}
