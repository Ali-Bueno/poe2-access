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

        private static Dictionary<string, Dictionary<string, string>> names = new(StringComparer.Ordinal);

        /// <summary>Reads catalog/cosmetic-art.json ({ language: { art file, lower case: cosmetic name } }); without it nothing is named.</summary>
        public static void Load(PluginLog log, string file)
        {
            try
            {
                names = File.Exists(file)
                    ? JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(file)) ?? new()
                    : new();
                log.Info($"Cosmetic icons: {names.GetValueOrDefault("en")?.Count ?? 0} named from {file}");
            }
            catch (Exception ex) when (ex is IOException or JsonException)
            {
                log.Warn($"Cosmetic icons: cannot read {file}: {ex.Message}");
            }
        }

        /// <summary>For tests: the table as the catalog holds it.</summary>
        public static void Set(Dictionary<string, Dictionary<string, string>> table) => names = table;

        /// <summary>Name of the cosmetic an icon's art key shows; null for other images and art the game's tables do not name.</summary>
        public static string? FromTextureKey(string key)
        {
            var end = key.IndexOf(KeyDetailsMark);
            var art = (end < 0 ? key : key[..end]).ToLowerInvariant();
            return Localization.Pick(names, Localization.Language, art);
        }
    }
}
