namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using Newtonsoft.Json;

    /// <summary>
    ///     JSON settings file that a blind user edits by hand while GameHelper runs. The host calls
    ///     SaveSettings periodically, so we only write when our in-memory copy actually changed, and we
    ///     reload when the file on disk is newer than what we last loaded or wrote. A file that fails to
    ///     parse never replaces the running settings and is never overwritten with defaults: it is copied aside
    ///     (settings.txt.unreadable) and left as it is until the player changes a setting. A single value that no longer
    ///     reads (a name a newer version dropped, a number where a word was) keeps its default and costs no other
    ///     setting. Writes go through a temporary file, so a mod stopped mid-write (an update, a crash) leaves the old file
    ///     whole.
    /// </summary>
    public sealed class SettingsStore<T>
        where T : class, new()
    {
        /// <summary>How often the file's timestamp is checked (a stat call, not a read).</summary>
        private const int ReloadCheckIntervalMs = 1000;

        private readonly string path;
        private readonly PluginLog log;
        private readonly Stopwatch sinceLastCheck = Stopwatch.StartNew();

        /// <summary>Canonical serialization of the settings currently in force; a save that matches it is skipped.</summary>
        private string lastCanonicalText = string.Empty;
        private DateTime lastWriteTimeUtc = DateTime.MinValue;

        public SettingsStore(string path, PluginLog log)
        {
            this.path = path;
            this.log = log;
        }

        public enum ReloadOutcome
        {
            Unchanged,
            Reloaded,
            Failed,
        }

        /// <summary>Loads the file, or returns <paramref name="fallback"/> when it is missing or unreadable.</summary>
        public T Load(T fallback)
        {
            if (!File.Exists(this.path))
            {
                return fallback;
            }

            try
            {
                var writeTime = File.GetLastWriteTimeUtc(this.path);
                var loaded = Parse(File.ReadAllText(this.path), out var skipped);
                if (loaded == null)
                {
                    throw new JsonException("file is empty or not a JSON object");
                }

                foreach (var each in skipped)
                {
                    this.log.Info($"Settings: '{each}' did not read, its default kept ({this.path})");
                }

                this.lastWriteTimeUtc = writeTime;
                this.lastCanonicalText = Canonical(loaded);
                return loaded;
            }
            catch (Exception ex)
            {
                this.log.Error($"Settings unreadable, keeping current values ({this.path})", ex);
                this.KeepAside();
                if (this.lastCanonicalText.Length == 0)
                {
                    // Not written over until a setting really changes: the player's file stays for them to mend.
                    this.lastCanonicalText = Canonical(fallback);
                }

                return fallback;
            }
        }

        /// <summary>
        ///     Reads the settings, each value on its own: one that does not read keeps its default and is named in
        ///     <paramref name="skipped"/>. Null when the text is not a JSON object at all.
        /// </summary>
        public static T? Parse(string text, out IReadOnlyList<string> skipped)
        {
            var misses = new List<string>();
            skipped = misses;
            var options = new JsonSerializerSettings
            {
                Error = (_, args) =>
                {
                    // The object itself must read; only a member's value may be skipped, never broken JSON.
                    if (args.ErrorContext.Member is not null && args.ErrorContext.Path.Length > 0)
                    {
                        misses.Add(args.ErrorContext.Path);
                        args.ErrorContext.Handled = true;
                    }
                },
            };
            return JsonConvert.DeserializeObject<T>(text, options);
        }

        /// <summary>A copy of an unreadable file beside it, once per file, so a value the player set is never lost.</summary>
        private void KeepAside()
        {
            try
            {
                var aside = this.path + ".unreadable";
                File.Copy(this.path, aside, overwrite: true);
                this.log.Info($"Settings: the unreadable file was copied to {aside}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                this.log.Error("Settings: the unreadable file could not be copied aside", ex);
            }
        }

        public void Save(T settings)
        {
            try
            {
                var text = Canonical(settings);
                if (text == this.lastCanonicalText)
                {
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(this.path) ?? string.Empty);
                var temporary = this.path + ".tmp";
                File.WriteAllText(temporary, text);
                File.Move(temporary, this.path, overwrite: true);
                this.lastCanonicalText = text;
                this.lastWriteTimeUtc = File.GetLastWriteTimeUtc(this.path);
            }
            catch (Exception ex)
            {
                this.log.Error($"Settings could not be saved ({this.path})", ex);
            }
        }

        /// <summary>Reloads when the file changed on disk since the last load/save; a broken file yields Failed and keeps <paramref name="current"/>.</summary>
        public ReloadOutcome ReloadIfChanged(T current, out T settings)
        {
            settings = current;
            if (this.sinceLastCheck.ElapsedMilliseconds < ReloadCheckIntervalMs)
            {
                return ReloadOutcome.Unchanged;
            }

            this.sinceLastCheck.Restart();
            DateTime writeTime;
            try
            {
                if (!File.Exists(this.path))
                {
                    return ReloadOutcome.Unchanged;
                }

                writeTime = File.GetLastWriteTimeUtc(this.path);
            }
            catch (IOException)
            {
                return ReloadOutcome.Unchanged;
            }

            if (writeTime <= this.lastWriteTimeUtc)
            {
                return ReloadOutcome.Unchanged;
            }

            var before = this.lastWriteTimeUtc;
            settings = this.Load(current);
            if (this.lastWriteTimeUtc == before)
            {
                // Load failed: remember this version so a broken file is reported once, not every second.
                this.lastWriteTimeUtc = writeTime;
                return ReloadOutcome.Failed;
            }

            this.log.Info("Settings file changed on disk, reloaded");
            return ReloadOutcome.Reloaded;
        }

        private static string Canonical(T settings) => JsonConvert.SerializeObject(settings, Formatting.Indented);
    }
}
