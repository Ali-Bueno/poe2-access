namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;

    /// <summary>Names the cosmetic (pet, skin, effect, portal) an icon shows: the Cosmetics panel's slots and pickers are art only.</summary>
    public static class CosmeticIcons
    {
        private const char KeyDetailsMark = '|';

        private static readonly object Gate = new();

        private static (PluginLog Log, string File)? source;

        private static Dictionary<string, Dictionary<string, string>>? names;

        private static Dictionary<string, string>? packPhrases;

        /// <summary>
        ///     Notes catalog/cosmetic-art.json ({ language: { art file, lower case: cosmetic name } }), read when the Cosmetics
        ///     panel first asks (again after the language changes, as only its languages are kept); without it nothing is named.
        /// </summary>
        public static void Load(PluginLog log, string file)
        {
            lock (Gate)
            {
                (source, names, packPhrases) = ((log, file), null, null);
            }

            Localization.Reloadable(file, () =>
            {
                lock (Gate)
                {
                    (names, packPhrases) = (null, null);
                }
            });
        }

        private static Dictionary<string, Dictionary<string, string>> Names
        {
            get
            {
                lock (Gate)
                {
                    return names ??= Read();
                }
            }
        }

        private static Dictionary<string, Dictionary<string, string>> Read()
        {
            if (source is not var (log, file))
            {
                return new(StringComparer.Ordinal);
            }

            try
            {
                var read = File.Exists(file)
                    ? JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(Localization.ReadKept(file)) ?? new()
                    : new();
                log.Info($"Cosmetic icons: {read.GetValueOrDefault("en")?.Count ?? 0} named from {file}");
                return read;
            }
            catch (Exception ex) when (ex is IOException or JsonException)
            {
                log.Warn($"Cosmetic icons: cannot read {file}: {ex.Message}");
                return new(StringComparer.Ordinal);
            }
        }

        /// <summary>For tests: the table as the catalog holds it.</summary>
        public static void Set(Dictionary<string, Dictionary<string, string>> table)
        {
            lock (Gate)
            {
                (source, names, packPhrases) = (null, table, null);
            }
        }

        /// <summary>
        ///     The English cosmetic names' word runs (<see cref="PackImageName.Phrases"/>), made once: the packs keep their English
        ///     names in every language ("Caja misteriosa de Curse of the Allflame").
        /// </summary>
        public static IReadOnlyDictionary<string, string> PackPhrases
        {
            get
            {
                var table = Names;
                lock (Gate)
                {
                    return packPhrases ??= PackImageName.Phrases(table.GetValueOrDefault("en")?.Values ?? (IEnumerable<string>)Array.Empty<string>());
                }
            }
        }

        /// <summary>Name of the cosmetic an icon's art key shows; null for other images and art the game's tables do not name.</summary>
        public static string? FromTextureKey(string key)
        {
            var end = key.IndexOf(KeyDetailsMark);
            var art = (end < 0 ? key : key[..end]).ToLowerInvariant();
            return Localization.Pick(Names, Localization.Language, art);
        }
    }
}
