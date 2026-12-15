namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    /// <summary>
    ///     The exits and waypoints each character has been told about, kept across sessions in a text file of
    ///     "character, tab, place key" lines, appended as places are found: the camp's waypoint was "new" again after
    ///     every host restart (2026-10-24).
    /// </summary>
    public sealed class KnownPlaces
    {
        private const char Separator = '\t';

        /// <summary>Before the key of a place that is one instance's.</summary>
        private const char PassingMark = '~';

        /// <summary>
        ///     Places of one instance kept in the file, the newest: an instance the game closed is never entered again, and the
        ///     scanner remembers 40 (<see cref="AreaMemory"/>), each with some 25 exits, checkpoints and marks at most.
        /// </summary>
        public const int PassingKept = 1000;

        private readonly string path;
        private readonly Dictionary<string, HashSet<string>> byCharacter = new(StringComparer.Ordinal);

        public KnownPlaces(string path, int passingKept = PassingKept)
        {
            this.path = path;
            try
            {
                var lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
                var tooMany = lines.Count(IsPassing) - passingKept;
                var kept = new List<string>(lines.Length);
                foreach (var line in lines)
                {
                    var split = line.IndexOf(Separator);
                    if (split <= 0 || (IsPassing(line) && tooMany-- > 0))
                    {
                        continue; // the oldest are first: the file is only ever added to
                    }

                    kept.Add(line);
                    this.Of(line[..split]).Add(line[(split + 1)..]);
                }

                if (kept.Count < lines.Length)
                {
                    File.WriteAllLines(path, kept);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Unreadable: places are new again this session.
            }
        }

        /// <summary>A place's position is rounded to this many world units in its key (two checkpoints share a name).</summary>
        private const float KeyWorld = 500f;

        /// <summary>
        ///     A place's key: by the area alone where its places are the same in every visit (no <paramref name="scope"/>), else
        ///     with the instance. The area's name alone took another instance's place at the same spot for told: on a second
        ///     battle at the Bandit Caravan neither checkpoint was told, and a map made anew has checkpoints on spots told in
        ///     its earlier maps (the Mawdun Quarry, sixteen such spots kept after three visits; the owner, 2026-12-15).
        /// </summary>
        public static string Key(string area, string scope, ScanEntry entry) =>
            $"{area}|{(scope.Length > 0 ? scope + "|" : string.Empty)}{entry.Kind}|{entry.Name}|{MathF.Round(entry.WorldX / KeyWorld)}|{MathF.Round(entry.WorldY / KeyWorld)}";

        private static bool IsPassing(string line) => line.IndexOf(Separator) is > 0 and var split && split + 1 < line.Length && line[split + 1] == PassingMark;

        /// <summary>True the first time <paramref name="character"/> meets this place; it is remembered from then on.</summary>
        /// <param name="passing">The place is one instance's, not the area's in every visit: kept only while that instance may be come back to.</param>
        public bool Add(string character, string key, bool passing = false)
        {
            key = passing ? PassingMark + key : key;
            if (!this.Of(character).Add(key))
            {
                return false;
            }

            if (character.Length > 0)
            {
                try
                {
                    File.AppendAllText(this.path, $"{character}{Separator}{key}{Environment.NewLine}");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Not written: known for this session only.
                }
            }

            return true;
        }

        private HashSet<string> Of(string character)
        {
            if (!this.byCharacter.TryGetValue(character, out var places))
            {
                this.byCharacter[character] = places = new HashSet<string>(StringComparer.Ordinal);
            }

            return places;
        }
    }
}
