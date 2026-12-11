namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text.RegularExpressions;

    /// <summary>
    ///     The game's own subtitles of its videos, from 1.0: "Art\Videos\&lt;video&gt;_ES.srt" beside each
    ///     (docs/research/cinematic-subtitles.md). A sentence the file breaks over several cues is one line of speech.
    /// </summary>
    public static class CinematicSubtitles
    {
        /// <summary>Cues closer than this with no full stop between them are one sentence; Thai, with no stops, still breaks at its pauses.</summary>
        private const double SameSentenceSeconds = 0.35;

        private static readonly Regex Times = new(@"^(\d+):(\d+):(\d+)[,.](\d+)\s*-->\s*(\d+):(\d+):(\d+)[,.](\d+)", RegexOptions.Compiled);
        private static readonly Regex Markup = new(@"<[^>]*>|\{[^}]*\}", RegexOptions.Compiled);
        private static readonly Regex SentenceEnd = new(@"[.!?…。！？][""'»”）)]*$", RegexOptions.Compiled);

        /// <summary>A video's lines in the mod's language, or null when the game ships none for it.</summary>
        public static IReadOnlyList<(double Seconds, string Text)>? For(string? gameFolder, string video, string language)
        {
            if (string.IsNullOrEmpty(gameFolder) || FileSuffix(language) is not { } suffix)
            {
                return null;
            }

            var file = Path.Join(gameFolder, "Art", "Videos", $"{video}_{suffix}.srt");
            try
            {
                return File.Exists(file) && Parse(File.ReadAllText(file)) is { Count: > 0 } lines ? lines : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>How the game names a language's subtitles; null for English, whose voice says them.</summary>
        public static string? FileSuffix(string language) => language switch
        {
            "en" => null,
            "pt" => "PTBR",
            "zh-TW" => "ZHTW",
            _ => language.ToUpperInvariant(),
        };

        /// <summary>The sentences of an .srt text, each with the second it starts at.</summary>
        public static List<(double Seconds, string Text)> Parse(string srt)
        {
            var lines = new List<(double Seconds, string Text)>();
            var lastEnd = double.NegativeInfinity;
            foreach (var block in Regex.Split(srt.TrimStart('\uFEFF').Replace("\r", string.Empty), @"\n\s*\n"))
            {
                var rows = new List<string>(block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                var timed = rows.FindIndex(row => Times.IsMatch(row));
                if (timed < 0)
                {
                    continue;
                }

                var parts = Times.Match(rows[timed]).Groups;
                var (start, end) = (Seconds(parts, 1), Seconds(parts, 5));
                var text = Markup.Replace(string.Join(" ", rows.GetRange(timed + 1, rows.Count - timed - 1)), string.Empty).Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                if (lines.Count > 0 && start - lastEnd <= SameSentenceSeconds && !SentenceEnd.IsMatch(lines[^1].Text))
                {
                    lines[^1] = (lines[^1].Seconds, $"{lines[^1].Text} {text}");
                }
                else
                {
                    lines.Add((start, text));
                }

                lastEnd = end;
            }

            return lines;
        }

        private static double Seconds(GroupCollection parts, int first)
        {
            double Part(int at) => double.Parse(parts[first + at].Value, CultureInfo.InvariantCulture);
            return (Part(0) * 3600) + (Part(1) * 60) + Part(2) + double.Parse($"0.{parts[first + 3].Value}", CultureInfo.InvariantCulture);
        }
    }
}
