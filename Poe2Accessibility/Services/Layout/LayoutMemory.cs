namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;

    /// <summary>
    ///     What the layout searches found moved in this build of the game, kept in a file so the next start reads right from
    ///     its first frame: some fields are only found by watching the player move (the focused control) or tick a box, and
    ///     would be silent or wrong again until then, every start, for as long as the mod is not updated. Only for the same
    ///     game and the same mod: either one's update makes it stale (docs/compatibility.md, "What the searches remember").
    /// </summary>
    public sealed class LayoutMemory
    {
        private const string KeyName = "for";

        private readonly string path;
        private string key = string.Empty;
        private string kept = string.Empty;

        /// <param name="path">The file it is kept in.</param>
        public LayoutMemory(string path) => this.path = path;

        /// <summary>The file's text for <paramref name="fields"/> found under <paramref name="key"/>.</summary>
        public static string Format(string key, IReadOnlyDictionary<string, int> fields) =>
            string.Join('\n', new[] { $"{KeyName}={key}" }.Concat(
                fields.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => string.Create(CultureInfo.InvariantCulture, $"{field.Key}={field.Value}"))));

        /// <summary>The fields of <paramref name="text"/> when it is for <paramref name="key"/>; none otherwise.</summary>
        public static Dictionary<string, int> Parse(string text, string key)
        {
            var fields = new Dictionary<string, int>(StringComparer.Ordinal);
            var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0 || lines[0] != $"{KeyName}={key}")
            {
                return fields;
            }

            foreach (var line in lines.Skip(1))
            {
                var at = line.IndexOf('=', StringComparison.Ordinal);
                if (at > 0 && int.TryParse(line[(at + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                {
                    fields[line[..at]] = value;
                }
            }

            return fields;
        }

        /// <summary>What was found for this game and mod (<paramref name="forKey"/>), which <see cref="Keep"/> adds to from now on.</summary>
        public IReadOnlyDictionary<string, int> Recall(string forKey)
        {
            this.key = forKey;
            this.kept = Format(forKey, new Dictionary<string, int>());
            var fields = File.Exists(this.path) ? Parse(File.ReadAllText(this.path), forKey) : new Dictionary<string, int>();
            if (fields.Count > 0)
            {
                this.kept = Format(forKey, fields);
            }

            return fields;
        }

        /// <summary>
        ///     Keeps what this session proved when it says something new: each field's place, null for one proved to be where
        ///     it was measured. True when the file was written.
        /// </summary>
        public bool Keep(IReadOnlyDictionary<string, int?> fields)
        {
            // A field not confirmed yet in this session stays as it was remembered.
            var all = Parse(this.kept, this.key);
            foreach (var (name, value) in fields)
            {
                if (value is { } moved)
                {
                    all[name] = moved;
                }
                else
                {
                    all.Remove(name);
                }
            }

            var text = Format(this.key, all);
            if (this.key.Length == 0 || text == this.kept)
            {
                return false;
            }

            File.WriteAllText(this.path, text);
            this.kept = text;
            return true;
        }
    }
}
