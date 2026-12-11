namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>How the kinds the mod names by id stand against the game's tables.</summary>
    public enum KindsVerdict
    {
        /// <summary>Every kind has an id.</summary>
        AllFound,

        /// <summary>A few have none while the table reads well: content the game took out, logged and not said.</summary>
        Removed,

        /// <summary>Many have none, or the table does not read: a rename wave or a misread, said aloud.</summary>
        Lost,
    }

    /// <summary>Tells a buff the game removed from a table that stopped reading, and guesses what a lost id was renamed to. Pure.</summary>
    public static class NamedKinds
    {
        /// <summary>At most this share of the named kinds may be missing for the table to count as read well (a rename wave takes many at once).</summary>
        public const double MostlyFound = 0.25;

        /// <summary>A table under this share of its previous size is not the table that was read before.</summary>
        public const double SameTable = 0.5;

        /// <param name="checkedKinds">How many kinds were looked up.</param>
        /// <param name="lostKinds">How many of them no id of the table reads as.</param>
        /// <param name="tableSize">Ids the table holds now.</param>
        /// <param name="previousSize">Ids it held at the last extraction; 0 when there is none.</param>
        public static KindsVerdict Judge(int checkedKinds, int lostKinds, int tableSize, int previousSize)
        {
            if (lostKinds == 0)
            {
                return KindsVerdict.AllFound;
            }

            var plausible = tableSize > 0 && (previousSize == 0 || tableSize >= previousSize * SameTable);
            return plausible && lostKinds <= checkedKinds * MostlyFound ? KindsVerdict.Removed : KindsVerdict.Lost;
        }

        /// <summary>The ids of <paramref name="newIds"/> that read like <paramref name="kind"/> (words in common or a few letters apart), the closest first.</summary>
        public static IReadOnlyList<string> RenameCandidates(string kind, IEnumerable<string> newIds, int most = 3)
        {
            var wanted = Words(kind);
            var joined = string.Concat(wanted);
            return newIds
                .Select(id => (Id: id, Words: Words(id)))
                .Select(item => (item.Id, Shared: wanted.Count(word => item.Words.Any(other => SameWord(word, other))), Distance: Distance(joined, string.Concat(item.Words))))
                .Where(item => item.Shared > 0 || item.Distance <= Math.Max(2, joined.Length / 4))
                .OrderByDescending(item => item.Shared).ThenBy(item => item.Distance).ThenBy(item => item.Id, StringComparer.Ordinal)
                .Take(most)
                .Select(item => item.Id)
                .ToList();
        }

        private static bool SameWord(string a, string b) => a == b || (Math.Min(a.Length, b.Length) >= 5 && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal)));

        /// <summary>The lower-case words of a CamelCase kind or a snake_case id.</summary>
        internal static IReadOnlyList<string> Words(string text)
        {
            var words = new List<string>();
            var word = new System.Text.StringBuilder();
            foreach (var character in text)
            {
                if (!char.IsLetterOrDigit(character))
                {
                    Flush();
                }
                else
                {
                    if (word.Length > 0 && ((char.IsUpper(character) && !char.IsUpper(word[^1])) || char.IsDigit(character) != char.IsDigit(word[^1])))
                    {
                        Flush();
                    }

                    word.Append(char.ToLowerInvariant(character));
                }
            }

            Flush();
            return words;

            void Flush()
            {
                if (word.Length > 0)
                {
                    words.Add(word.ToString());
                    word.Clear();
                }
            }
        }

        private static int Distance(string a, string b)
        {
            var previous = Enumerable.Range(0, b.Length + 1).ToArray();
            for (var i = 1; i <= a.Length; i++)
            {
                var current = new int[b.Length + 1];
                current[0] = i;
                for (var j = 1; j <= b.Length; j++)
                {
                    current[j] = Math.Min(Math.Min(current[j - 1], previous[j]) + 1, previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                }

                previous = current;
            }

            return previous[b.Length];
        }
    }
}
