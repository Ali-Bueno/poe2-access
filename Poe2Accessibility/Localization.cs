namespace Poe2Accessibility
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;

    /// <summary>The language of the mod's own spoken phrases; it follows the game's text language.</summary>
    public static class Localization
    {
        private const string ConfigFolder = "My Games\\Path of Exile 2";

        /// <summary>
        ///     The Taiwanese client's config (Hotcool, formerly Garena): the exe's config path getter puts "garena_tw_" before
        ///     the file name on that distribution (docs/research/game-distributions.md).
        /// </summary>
        public const string TaiwanConfigFile = "garena_tw_poe2_production_Config.ini";

        /// <summary>The config file each distribution of the game writes: Steam, standalone and Kakao; Taiwan; the Xbox PC app.</summary>
        public static readonly string[] ConfigFiles = { "poe2_production_Config.ini", TaiwanConfigFile, "poe2_production_XPA_Config.ini" };

        /// <summary>The game's text languages, as its config and the area and item catalogs name them.</summary>
        public static readonly string[] Languages = { "en", "es", "pt", "fr", "de", "ru", "th", "ja", "ko", "zh-TW" };

        private static readonly byte[] Utf8Bom = { 0xEF, 0xBB, 0xBF };

        private static readonly object ReloadLock = new();

        private static readonly Dictionary<string, Action> Reloads = new(StringComparer.Ordinal);

        private static string[] kept = { "en" };

        private static Dictionary<string, string> phrases = new(StringComparer.Ordinal);

        public static string Language { get; private set; } = "en";

        /// <summary>The languages the catalogs keep: the mod's, English (every lookup falls back to it) and the game's own.</summary>
        public static IReadOnlyList<string> Kept => kept;

        /// <summary>Where catalog/lang/&lt;language&gt;.json tables live (English and Spanish are in the code).</summary>
        public static string? PhraseDirectory { get; set; }

        /// <summary>Picks the language from a language-code override, else the game's config; never throws.</summary>
        public static string Detect(string? overrideSetting, Action<string>? log = null)
        {
            try
            {
                if (Normalize(overrideSetting) is { } wanted)
                {
                    Use(wanted, KnownGameLanguage(), log);
                    log?.Invoke($"Language '{Language}' (setting)");
                    return Language;
                }

                var config = ConfigPath();
                var fromGame = ReadGameLanguage(config);
                Use(Normalize(fromGame) ?? "en", Normalize(fromGame), log);
                log?.Invoke($"Language '{Language}' (game language '{fromGame ?? "unknown"}', {Path.GetFileName(config)})");
            }
            catch (Exception ex)
            {
                Use("en", null, log);
                log?.Invoke($"Language detection failed, using 'en': {ex.Message}");
            }

            return Language;
        }

        /// <summary>The supported language a code names ("ES", "pt-BR", "zh_tw"), or null.</summary>
        public static string? Normalize(string? code)
        {
            var wanted = code?.Trim().Replace('_', '-');
            if (string.IsNullOrEmpty(wanted))
            {
                return null;
            }

            var exact = Languages.FirstOrDefault(language => language.Equals(wanted, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
            {
                return exact;
            }

            var dash = wanted.IndexOf('-');
            var stem = dash > 0 ? wanted[..dash] : wanted;
            return stem.Equals("zh", StringComparison.OrdinalIgnoreCase)
                ? "zh-TW"
                : Languages.FirstOrDefault(language => language.Equals(stem, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The current language's translation of an English phrase (a composite format for interpolated ones).</summary>
        public static string? Translate(string english) => phrases.TryGetValue(english, out var translated) ? translated : null;

        /// <summary>A key's text in a { language: { key: text } } catalog, in the language, else in English; null when neither has it.</summary>
        public static string? Pick(Dictionary<string, Dictionary<string, string>> catalog, string language, string key) =>
            (catalog.TryGetValue(language, out var own) && own.TryGetValue(key, out var text)) ||
            (catalog.TryGetValue("en", out var english) && english.TryGetValue(key, out text))
                ? text
                : null;

        /// <summary>
        ///     A catalog's JSON text with only the current language's and English's tables kept (<see cref="LanguageFilter"/>),
        ///     so the others never take memory; the catalog is read again by <see cref="Reloadable"/> when the language changes.
        /// </summary>
        public static string ReadKept(string file) => Encoding.UTF8.GetString(ReadKeptBytes(file));

        /// <summary><see cref="ReadKept"/> as UTF-8 bytes, without a byte order mark.</summary>
        public static byte[] ReadKeptBytes(string file)
        {
            var bytes = File.ReadAllBytes(file);
            return LanguageFilter.Keep(bytes.AsSpan(bytes.AsSpan().StartsWith(Utf8Bom) ? Utf8Bom.Length : 0), kept);
        }

        /// <summary>
        ///     Registers how a catalog read with <see cref="ReadKept"/> loads again, under its file; it runs when the language
        ///     changes, and a catalog that loads again under the same file takes the place of the earlier one.
        /// </summary>
        public static void Reloadable(string file, Action reload)
        {
            lock (ReloadLock)
            {
                Reloads[file] = reload;
            }
        }

        /// <summary>For tests: a language with the given phrase table.</summary>
        public static void Set(string language, Dictionary<string, string> table)
        {
            Language = language;
            kept = language == "en" ? new[] { "en" } : new[] { language, "en" };
            phrases = table;
        }

        /// <summary>The value of "language=" under [LANGUAGE] in the given ini text, lower case; null when absent.</summary>
        public static string? ParseGameLanguage(string iniText)
        {
            var inSection = false;
            foreach (var raw in iniText.Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith('['))
                {
                    inSection = line.Equals("[LANGUAGE]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }

                var eq = line.IndexOf('=');
                if (inSection && eq > 0 && line[..eq].Trim().Equals("language", StringComparison.OrdinalIgnoreCase))
                {
                    return line[(eq + 1)..].Trim().ToLowerInvariant();
                }
            }

            return null;
        }

        private static string? KnownGameLanguage()
        {
            try
            {
                return Normalize(GameLanguage());
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }
        }

        private static void Use(string language, string? gameLanguage, Action<string>? log)
        {
            var keep = new[] { language, "en", gameLanguage }.OfType<string>().Distinct().ToArray();
            var changed = !keep.SequenceEqual(kept) || language != Language;
            Language = language;
            kept = keep;
            phrases = language is "en" or "es" ? new(StringComparer.Ordinal) : LoadPhrases(language, log);
            if (changed)
            {
                ReloadCatalogs(log);
            }
        }

        private static void ReloadCatalogs(Action<string>? log)
        {
            Action[] reloads;
            lock (ReloadLock)
            {
                reloads = Reloads.Values.ToArray();
            }

            foreach (var reload in reloads)
            {
                try
                {
                    reload();
                }
                catch (Exception ex)
                {
                    log?.Invoke($"A catalog could not be read again for '{Language}': {ex.Message}");
                }
            }
        }

        private static Dictionary<string, string> LoadPhrases(string language, Action<string>? log)
        {
            var file = PhraseDirectory == null ? null : Path.Join(PhraseDirectory, $"{language}.json");
            if (file == null || !File.Exists(file))
            {
                log?.Invoke($"Phrases for '{language}' not found ({file ?? "no directory"}); English is spoken");
                return new(StringComparer.Ordinal);
            }

            try
            {
                var table = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file)) ?? new();
                log?.Invoke($"Phrases for '{language}': {table.Count}");
                return new(table, StringComparer.Ordinal);
            }
            catch (Exception ex) when (ex is IOException or JsonException)
            {
                log?.Invoke($"Phrases for '{language}' unreadable, English is spoken: {ex.Message}");
                return new(StringComparer.Ordinal);
            }
        }

        /// <summary>The language written in the game's config file, lower case; null when the file or the entry is missing.</summary>
        public static string? GameLanguage()
        {
            try
            {
                return ReadGameLanguage(ConfigPath());
            }
            catch (IOException)
            {
                return null;
            }
        }

        private static string? ReadGameLanguage(string path) =>
            GameLanguageOf(Path.GetFileName(path), File.Exists(path) ? File.ReadAllText(path) : null);

        /// <summary>
        ///     The language a config file names, lower case; the Taiwanese client's own default, Traditional Chinese, when
        ///     its file names none; null for the others (the game then shows English).
        /// </summary>
        public static string? GameLanguageOf(string fileName, string? iniText) =>
            (iniText is null ? null : ParseGameLanguage(iniText))
            ?? (fileName.Equals(TaiwanConfigFile, StringComparison.OrdinalIgnoreCase) ? "zh-tw" : null);

        /// <summary>
        ///     The game's own config file (Documents\My Games\Path of Exile 2\&lt;one of <see cref="ConfigFiles"/>&gt;): the
        ///     one written last, the client played last when a PC has more than one; the Steam one when there is none.
        /// </summary>
        public static string ConfigPath()
        {
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(documents))
            {
                documents = Path.Join(Environment.GetEnvironmentVariable("USERPROFILE") ?? string.Empty, "Documents");
            }

            var folder = Path.Join(documents, ConfigFolder);
            return Path.Join(folder, PickConfig(ConfigFiles.Select(name =>
            {
                var path = Path.Join(folder, name);
                return (name, File.Exists(path) ? File.GetLastWriteTimeUtc(path) : (DateTime?)null);
            })));
        }

        /// <summary>The name of the config written last among those that exist; the first name when none exists.</summary>
        public static string PickConfig(IEnumerable<(string Name, DateTime? Written)> files)
        {
            var all = files.ToList();
            return all.Where(file => file.Written.HasValue).OrderByDescending(file => file.Written).Select(file => file.Name).FirstOrDefault()
                ?? all[0].Name;
        }
    }
}
