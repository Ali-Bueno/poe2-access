namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    /// <summary>
    ///     The buffs a monster's life bar shows (marks, Decay, ailments, curses), by the game's names in each language
    ///     (catalog/bar-buffs.json, `Poe2UiExtract bar-buffs`; docs/research/patch-gaps-data.md §3). Pure apart from <see cref="Load"/>.
    /// </summary>
    public sealed class BarBuffs
    {
        private readonly Dictionary<string, Dictionary<string, string>> names;

        private BarBuffs(Dictionary<string, Dictionary<string, string>> names) => this.names = names;

        /// <summary>The catalog the plugin loaded; empty until then, so no buff is named.</summary>
        public static BarBuffs Shared { get; private set; } = new(new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal));

        /// <summary>Reads the catalog; a missing or unreadable one is logged and leaves the bar's buffs unsaid.</summary>
        public static void Load(PluginLog log, string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    log.Warn($"Bar buff catalog: {path} not found; a target's buffs are not said");
                    return;
                }

                Shared = FromJson(File.ReadAllText(path));
                log.Info($"Bar buff catalog: {Shared.names.Values.FirstOrDefault()?.Count ?? 0} buffs from the game files");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                log.Warn($"Bar buff catalog unreadable ({error.Message}); a target's buffs are not said");
            }
        }

        /// <summary>The catalog in <paramref name="json"/>: its "names", { language: { buff Id: name } }.</summary>
        public static BarBuffs FromJson(string json)
        {
            var document = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json) ?? new Dictionary<string, JsonElement>();
            var names = document.TryGetValue("names", out var listed)
                ? listed.Deserialize<Dictionary<string, Dictionary<string, string>>>() ?? new Dictionary<string, Dictionary<string, string>>()
                : new Dictionary<string, Dictionary<string, string>>();
            return new BarBuffs(names);
        }

        /// <summary>The bar's buffs among a monster's buff Ids, named in a language (English when it lacks one), each name once in the order met.</summary>
        public IReadOnlyList<string> Names(IEnumerable<string> buffIds, string language)
        {
            var local = this.names.GetValueOrDefault(language);
            var english = this.names.GetValueOrDefault("en");
            var said = new List<string>();
            foreach (var id in buffIds)
            {
                if ((local?.GetValueOrDefault(id) ?? english?.GetValueOrDefault(id)) is { Length: > 0 } name && !said.Contains(name, StringComparer.CurrentCultureIgnoreCase))
                {
                    said.Add(name);
                }
            }

            return said;
        }
    }
}
