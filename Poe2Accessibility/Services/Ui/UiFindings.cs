namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    /// <summary>
    ///     The interface faults the mod notices by itself, kept in their own file (debug/ui-findings.log) so they are fixed in
    ///     batches without anyone reporting them: a control read without a name, named by its internal id or by its
    ///     picture's file name, a menu where moving says nothing, and what the <c>audit</c> dev command finds in a whole
    ///     panel. Each fault is written once, across sessions (its signature is where it sits, not its address), with the
    ///     elements around it, which is what a fix needs (the skill popup's boxes, 2026-12-13: the captions were a picture
    ///     before the box and a text after it).
    /// </summary>
    public sealed class UiFindings
    {
        public const string FileName = "ui-findings.log";

        /// <summary>Signatures remembered; past this the file is full enough to be read and emptied first.</summary>
        public const int MaxFindings = 5000;

        private const char Separator = '\t';
        private const string Indent = "    ";

        private readonly string path;
        private readonly HashSet<string> seen = new(StringComparer.Ordinal);
        private readonly Action<string>? log;

        public UiFindings(string directory, Action<string>? log = null)
        {
            this.path = Path.Join(directory, FileName);
            this.log = log;
            try
            {
                if (File.Exists(this.path))
                {
                    foreach (var line in File.ReadLines(this.path))
                    {
                        if (SignatureOf(line) is { } signature)
                        {
                            this.seen.Add(signature);
                        }
                    }
                }
            }
            catch (IOException)
            {
                // A file being read elsewhere: faults already written may be written again.
            }
        }

        /// <summary>
        ///     Writes a fault the first time its kind and signature are seen, the elements around it below; false when known.
        ///     The surroundings are only built for a new one.
        /// </summary>
        public bool Record(string kind, string signature, string spoken, string details, Func<IReadOnlyList<string>>? surroundings = null)
        {
            if (this.seen.Count >= MaxFindings || !this.seen.Add(Key(kind, signature)))
            {
                return false;
            }

            try
            {
                var lines = new List<string> { Line(DateTime.Now, kind, signature, spoken, details) };
                foreach (var around in surroundings?.Invoke() ?? Array.Empty<string>())
                {
                    lines.Add(Indent + around);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(this.path)!);
                File.AppendAllLines(this.path, lines);
                this.log?.Invoke($"UI finding ({kind}): {spoken} {details}");
            }
            catch (IOException)
            {
                // Diagnostics never stop the mod.
            }
            catch (UnauthorizedAccessException)
            {
            }

            return true;
        }

        /// <summary>One finding's line: time, kind, signature, what was said, details; tabs and line breaks inside become spaces.</summary>
        public static string Line(DateTime at, string kind, string signature, string spoken, string details) =>
            string.Join(Separator, at.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), Clean(kind), Clean(signature), Clean(spoken), Clean(details));

        /// <summary>The kind and signature a finding's line was written under; null for the surroundings and other lines.</summary>
        public static string? SignatureOf(string line)
        {
            if (line.StartsWith(Indent, StringComparison.Ordinal))
            {
                return null;
            }

            var parts = line.Split(Separator);
            return parts.Length >= 3 ? Key(parts[1], parts[2]) : null;
        }

        private static string Key(string kind, string signature) => Clean(kind) + Separator + Clean(signature);

        private static string Clean(string text) => text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    }
}
