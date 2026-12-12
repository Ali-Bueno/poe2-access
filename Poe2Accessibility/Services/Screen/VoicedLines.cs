namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    /// <summary>
    ///     The English texts the game voices (<c>voiced-lines.txt</c>, tools/Poe2UiExtract voiced-lines): an NPC's or the
    ///     character's line in the chat ("Sekhema Asala: No mercy!") that the player hears is not read again in English,
    ///     like a dialogue's lines (<see cref="DialogueLines"/>); a line a player typed is not in it. Pure apart from
    ///     <see cref="Load"/>.
    /// </summary>
    public sealed class VoicedLines
    {
        public const string FileName = "voiced-lines.txt";

        private const char Comment = '#';

        private readonly HashSet<string> texts = new(StringComparer.Ordinal);

        public int Count => this.texts.Count;

        /// <summary>The catalog's lines; none when the file is missing (every chat line is read, as before it).</summary>
        public static VoicedLines Load(string catalogDirectory)
        {
            var lines = new VoicedLines();
            try
            {
                var path = Path.Join(catalogDirectory, FileName);
                if (File.Exists(path))
                {
                    lines.Add(File.ReadLines(path));
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // No catalog: the chat's voiced lines are read.
            }

            return lines;
        }

        public void Add(IEnumerable<string> catalogLines)
        {
            foreach (var line in catalogLines)
            {
                if (line.Length > 0 && line[0] != Comment && Normal(line) is { Length: > 0 } text)
                {
                    this.texts.Add(text);
                }
            }
        }

        /// <summary>A line said aloud nearby (<see cref="ChatDiff.IsLocalSpeech"/>) whose words, after the speaker, the game voices.</summary>
        public bool InChat(string chatLine)
        {
            if (this.texts.Count == 0 || !ChatDiff.IsLocalSpeech(chatLine))
            {
                return false;
            }

            var words = chatLine[(chatLine.IndexOf(':') + 1)..];
            return this.texts.Contains(Normal(words));
        }

        /// <summary>The text with its runs of white space made one space and trimmed, as the catalog and the chat both show it.</summary>
        private static string Normal(string text)
        {
            var normal = new StringBuilder(text.Length);
            foreach (var c in text)
            {
                if (!char.IsWhiteSpace(c))
                {
                    normal.Append(c);
                }
                else if (normal.Length > 0 && normal[^1] != ' ')
                {
                    normal.Append(' ');
                }
            }

            return normal.ToString().TrimEnd();
        }
    }
}
