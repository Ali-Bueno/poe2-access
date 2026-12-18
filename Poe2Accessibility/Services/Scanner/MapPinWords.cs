namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The words a world map pin's popup can show: its description and, on 26 pins of Acts 1 to 3, the one that takes its place once the
    ///     area's story has moved on ("With Asinia's second death, the cycle of vengeance is finally ended", 1.0). The mod knew the
    ///     first alone: the second, just read from the popup, passed for a popup not heard, and the old words cut it off (2026-12-12).
    /// </summary>
    /// <param name="Words">The description as the table has it, line breaks and all; so are the changed words, empty for most pins.</param>
    public sealed record MapPinWords(string Name, string Words, string Changed)
    {
        private const int MarkerChars = 40;

        /// <summary>Whether the pin's popup was heard: the start of either description, or the name of a pin without one.</summary>
        public bool Heard(Func<string, bool> said) => this.Markers().Any(said);

        /// <summary>Whether the pin has anything a popup would say.</summary>
        public bool Any => this.Markers().Any();

        /// <summary>The description the popup shows now: the changed one only when it is seen there, as the table does not say which holds.</summary>
        public string Shown(Func<string, bool> popupShows) => Plain(this.Changed) is { Length: > 0 } changed && popupShows(changed) ? changed : Plain(this.Words);

        private IEnumerable<string> Markers()
        {
            var starts = new[] { this.Words, this.Changed }.Select(text => Plain(text.Split('\n')[0])).Where(text => text.Length > 0).ToList();
            return (starts.Count > 0 ? starts : new[] { Plain(this.Name) }.Where(text => text.Length > 0).ToList())
                .Select(text => text.Length > MarkerChars ? text[..MarkerChars] : text);
        }

        private static string Plain(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Limit the canvas search to four times a second without reusing a previous mission.</summary>
    public sealed class MissionPopupPoll
    {
        private const int IntervalMs = 250;
        private DateTime next;

        public bool Due(DateTime now)
        {
            if (now < this.next)
            {
                return false;
            }

            this.next = now.AddMilliseconds(IntervalMs);
            return true;
        }
    }

    /// <summary>
    ///     A world map pin known by its popup. With the cursor on a Conquerors mission the canvas keeps no hovered pin (Fortified
    ///     Gate, 1.0, 2026-12-17), and its popup's title is the mission pin's own name. Pure.
    /// </summary>
    public static class MapPinPopups
    {
        /// <summary>The pin whose name is the shown popup's title; null with no popup, or when no pin or more than one has that name.</summary>
        /// <param name="pins">The pins to look among, each with its name.</param>
        /// <param name="title">The popup text that is one of their names, null for none.</param>
        public static T? ByTitle<T>(IReadOnlyList<(T Row, string Name)> pins, string? title)
            where T : struct
        {
            if (string.IsNullOrEmpty(title))
            {
                return null;
            }

            var named = pins.Where(pin => pin.Name == title).Select(pin => pin.Row).Distinct().ToList();
            return named.Count == 1 ? named[0] : null;
        }
    }
}
