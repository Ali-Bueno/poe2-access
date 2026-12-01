namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    /// <summary>A character's tutorial choices beside its step.</summary>
    [Flags]
    public enum TutorialFlags
    {
        None = 0,

        /// <summary>Answered "not now": asked again the next time the character enters the game.</summary>
        Later = 1,

        /// <summary>Turned off for this character from the mod's menu.</summary>
        Off = 2,

        /// <summary>The dodge drill's step is over.</summary>
        Drill = 4,
    }

    /// <summary>
    ///     One character's tutorial: the step reached, its flags, and the level and experience it had then, which tell a character
    ///     deleted and made again under the same name (the server keeps no creation time to key it by) from the one recorded.
    /// </summary>
    public readonly record struct TutorialEntry(TutorialStep Step, TutorialFlags Flags, int Level, long Experience)
    {
        /// <summary>The character now has at least the level and experience recorded: the same one, not a new one of that name.</summary>
        public bool SameCharacter(int level, long experience) => level > this.Level || (level == this.Level && experience >= this.Experience);
    }

    /// <summary>
    ///     config/tutorial.txt, a line a character: "name, tab, step, tab, level, tab, experience, tab, flags" (the
    ///     <see cref="PassiveResume"/> pattern); a file that cannot be written keeps the entries for this session.
    /// </summary>
    public sealed class TutorialRecord
    {
        private const char Separator = '\t';

        private readonly string? path;
        private readonly Dictionary<string, TutorialEntry> entries = new(StringComparer.Ordinal);

        /// <param name="path">The file; null keeps the entries in memory only.</param>
        public TutorialRecord(string? path)
        {
            this.path = path;
            try
            {
                foreach (var line in path != null && File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>())
                {
                    if (Parse(line) is var (name, entry))
                    {
                        this.entries[name] = entry;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Unreadable: every character starts without a record.
            }
        }

        public TutorialEntry? Get(string character) => this.entries.TryGetValue(character, out var entry) ? entry : null;

        public void Set(string character, TutorialEntry entry)
        {
            if (character.Length == 0 || (this.entries.TryGetValue(character, out var was) && was == entry))
            {
                return;
            }

            this.entries[character] = entry;
            this.Write();
        }

        public void Remove(string character)
        {
            if (this.entries.Remove(character))
            {
                this.Write();
            }
        }

        public static (string Name, TutorialEntry Entry)? Parse(string line)
        {
            var parts = line.Split(Separator);
            if (parts.Length < 4 || parts[0].Length == 0 || !int.TryParse(parts[1], out var step) || !Enum.IsDefined((TutorialStep)step) ||
                !int.TryParse(parts[2], out var level) || !long.TryParse(parts[3], out var experience))
            {
                return null;
            }

            var flags = TutorialFlags.None;
            foreach (var word in parts.Length > 4 ? parts[4].Split(',', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>())
            {
                flags |= Enum.TryParse<TutorialFlags>(word, true, out var flag) ? flag : TutorialFlags.None;
            }

            return (parts[0], new TutorialEntry((TutorialStep)step, flags, level, experience));
        }

        public static string Format(string name, TutorialEntry entry)
        {
            var flags = string.Join(",", Enum.GetValues<TutorialFlags>().Where(flag => flag != TutorialFlags.None && entry.Flags.HasFlag(flag)).Select(flag => flag.ToString().ToLowerInvariant()));
            return string.Join(Separator, name, (int)entry.Step, entry.Level, entry.Experience, flags);
        }

        private void Write()
        {
            if (this.path == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(this.path)!);
                File.WriteAllLines(this.path, this.entries.Select(entry => Format(entry.Key, entry.Value)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Kept in memory for this session.
            }
        }
    }
}
