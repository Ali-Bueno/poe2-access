namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     New chat lines between two readings of the message list. The list is a sliding window (old lines drop
    ///     off the top, new ones are appended) and the game rebuilds its line elements, so only the text sequence
    ///     is trusted: the lines after the longest overlap of the old tail with the new head are new. Anything that
    ///     does not line up (history expanded, list rebuilt) is a fresh baseline, never a burst of old lines.
    /// </summary>
    public static class ChatDiff
    {
        private static readonly char[] PlayerChannels = { '#', '$' };

        /// <summary>Every channel's sign: global, trade, party ('%'), guild ('&amp;') and whispers ('@', "@De Ana:hola").</summary>
        private static readonly char[] ChannelSigns = { '#', '$', '%', '&', '@' };

        /// <summary>Global ('#') and trade ('$') lines: other players' chatter, marked by the channel's sign.</summary>
        public static bool IsPlayerChannel(string line) => line.Length > 0 && Array.IndexOf(PlayerChannels, line[0]) >= 0;

        /// <summary>A line said aloud nearby, an NPC's shout or local chat: a speaker before a colon and no channel sign.</summary>
        public static bool IsLocalSpeech(string line) => line.Length > 0 && Array.IndexOf(ChannelSigns, line[0]) < 0 && line.IndexOf(':') > 0;

        /// <summary>A line from the game itself, with no channel and no speaker ("Intercambio aceptado.").</summary>
        public static bool IsNotice(string line) => line.Length > 0 && Array.IndexOf(ChannelSigns, line[0]) < 0 && !line.Contains(':');

        /// <summary>
        ///     A line one of these characters wrote, in any channel: its speaker before the colon is the name, after a
        ///     guild tag ("#<TAG> yarkey:hola") if any. A whisper's "Para Dahnte" names the one it went to, not the writer.
        /// </summary>
        public static bool IsFrom(string line, IEnumerable<string> names)
        {
            line = line.Length > 1 && Array.IndexOf(ChannelSigns, line[0]) >= 0 ? line[1..] : line;
            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                return false;
            }

            var speaker = line[..colon].Trim();
            foreach (var name in names)
            {
                if (name.Length > 0 && (speaker == name || speaker.EndsWith("> " + name, StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     A speaker's line with nothing after the colon ("yarkey:", as the character was hit, 2026-12-11): nothing to say
        ///     yet; left out until its words fill it, so it is said then.
        /// </summary>
        public static bool IsEmptySpeech(string line)
        {
            line = line.Length > 1 && Array.IndexOf(ChannelSigns, line[0]) >= 0 ? line[1..] : line;
            var colon = line.IndexOf(':');
            return colon > 0 && line[(colon + 1)..].Trim().Length == 0;
        }

        /// <summary>
        ///     A chat line as spoken: without a channel sign, the speaker's colon followed by a space ("Renly:Esto es lo
        ///     que tengo.", 2026-10-24; a whisper "@Para Dahnte:miralo" is "Para Dahnte: miralo", 2026-10-27).
        /// </summary>
        public static string Spoken(string line)
        {
            line = line.Length > 1 && Array.IndexOf(ChannelSigns, line[0]) >= 0 ? line[1..] : line;
            var colon = line.IndexOf(':');
            return colon > 0 && colon + 1 < line.Length && !char.IsWhiteSpace(line[colon + 1]) && !char.IsDigit(line[colon + 1])
                ? $"{line[..(colon + 1)]} {line[(colon + 1)..]}"
                : line;
        }

        /// <summary>
        ///     The lines added since the last reading of a list already watched; none when more than <paramref name="fresh"/>
        ///     lines outnumber those that lined up: the last reading caught the game rebuilding its line elements (none, or
        ///     only the newest, which may match the oldest), and what comes back is the history, said once already.
        /// </summary>
        public static IReadOnlyList<string> News(IReadOnlyList<string> before, IReadOnlyList<string> after, int fresh)
        {
            var added = Appended(before, after);
            return added.Count > fresh && added.Count > after.Count - added.Count ? Array.Empty<string>() : added;
        }

        /// <summary>
        ///     The list that began to hold lines since the last search, when the one watched never changed: on a new character
        ///     the chat is empty when first searched and another list of the chat panel was taken for it (start read
        ///     2026-11-30: the Witch's own "No me uniré a los muertos hoy." unsaid). Null when none or more than one did.
        /// </summary>
        public static T? NewlyFilled<T>(IReadOnlyDictionary<T, int> before, IReadOnlyDictionary<T, int> after, T watched, int fresh)
            where T : struct
        {
            var filled = after.Where(list => !list.Key.Equals(watched) && list.Value is > 0 && list.Value <= fresh && before.GetValueOrDefault(list.Key) == 0)
                .Select(list => list.Key).ToList();
            return filled.Count == 1 ? filled[0] : null;
        }

        /// <summary>
        ///     The game's notice that a local character reached a level ("tutoBrujapfcw (Bruja) es ahora nivel 2"): a name of
        ///     <paramref name="names"/>, its class in brackets, the level at the end, no speaker's colon. The mod says the level
        ///     itself (stage C, 2026-12-01: both were heard).
        /// </summary>
        public static bool IsLevelNotice(string line, IEnumerable<string> names, int level) =>
            level > 0 && !line.Contains(':') && line.EndsWith($" {level}", StringComparison.Ordinal) &&
            names.Any(name => name.Length > 0 && line.StartsWith($"{name} (", StringComparison.Ordinal));

        public static IReadOnlyList<string> Appended(IReadOnlyList<string> before, IReadOnlyList<string> after)
        {
            if (before.Count == 0)
            {
                return after;
            }

            for (var dropped = 0; dropped < before.Count; dropped++)
            {
                var overlap = before.Count - dropped;
                if (overlap > after.Count || !SameRun(before, dropped, after, overlap))
                {
                    continue;
                }

                var added = new List<string>();
                for (var i = overlap; i < after.Count; i++)
                {
                    added.Add(after[i]);
                }

                return added;
            }

            return Array.Empty<string>();
        }

        private static bool SameRun(IReadOnlyList<string> before, int start, IReadOnlyList<string> after, int length)
        {
            for (var i = 0; i < length; i++)
            {
                if (!string.Equals(before[start + i], after[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
