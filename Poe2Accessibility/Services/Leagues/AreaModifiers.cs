namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    /// <summary>
    ///     The lines of the HUD's "Map Modifiers" panel, written from the area's stats with the game's map stat descriptions
    ///     (catalog/map-mod-texts.json, `Poe2UiExtract map-mod-texts`; docs/research/area-modifiers.md). Pure apart from <see cref="Load"/>.
    /// </summary>
    public sealed class AreaModifiers
    {
        private const string KeysProperty = "keys";

        private readonly ModTextCatalog texts;
        private readonly Dictionary<int, string> idByKey;

        private AreaModifiers(ModTextCatalog texts, Dictionary<int, string> idByKey) => (this.texts, this.idByKey) = (texts, idByKey);

        /// <summary>
        ///     A modifier that covers the area with harmful ground, by its stat's name ("map_base_ground_fire_damage_to_deal_per_10_seconds",
        ///     "map_ground_ice_base_magnitude", "map_monsters_drop_ground_fire_on_death_base_radius"); consecrated ground heals.
        /// </summary>
        public static bool IsHarmfulGround(string statId) =>
            statId.StartsWith("map_", StringComparison.Ordinal) && statId.Contains("ground", StringComparison.Ordinal) &&
            !statId.Contains("consecrat", StringComparison.Ordinal);

        /// <summary>The catalog the plugin loaded; empty until then, so no line is written.</summary>
        public static AreaModifiers Shared { get; private set; } = FromJson("{}");

        /// <summary>Gets how many stats the catalog names.</summary>
        public int KeyCount => this.idByKey.Count;

        /// <summary>Reads the catalog; a missing or unreadable one is logged and leaves the area's modifiers unsaid.</summary>
        public static void Load(PluginLog log, string path)
        {
            Localization.Reloadable(path, () => Load(log, path));
            try
            {
                if (!File.Exists(path))
                {
                    log.Warn($"Map modifier catalog: {path} not found; the area's modifiers are not said");
                    return;
                }

                Shared = FromJson(Localization.ReadKept(path));
                log.Info($"Map modifier catalog: {Shared.texts.Count} descriptions, {Shared.KeyCount} stats from the game files");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                log.Warn($"Map modifier catalog unreadable ({error.Message}); the area's modifiers are not said");
            }
        }

        /// <summary>The catalog in <paramref name="json"/>: map-mod-texts.json's blocks and its "keys" (stat Id to key).</summary>
        public static AreaModifiers FromJson(string json)
        {
            var keys = new Dictionary<int, string>();
            using (var document = JsonDocument.Parse(json))
            {
                if (document.RootElement.TryGetProperty(KeysProperty, out var listed) && listed.ValueKind == JsonValueKind.Object)
                {
                    foreach (var stat in listed.EnumerateObject())
                    {
                        if (stat.Value.TryGetInt32(out var key))
                        {
                            keys[key] = stat.Name;
                        }
                    }
                }
            }

            return new AreaModifiers(ModTextCatalog.FromJson(json), keys);
        }

        /// <summary>A stat's Id by its key, or null for one the map descriptions do not hold.</summary>
        public string? StatId(int key) => this.idByKey.TryGetValue(key, out var id) ? id : null;

        /// <summary>
        ///     The panel's lines for the stats it lists, in its order, in a language: each listed stat's block once, written with
        ///     the area's values of all its stats as the panel takes them. The map file's own blocks come first, then the item
        ///     descriptions it includes (<paramref name="included"/>); a stat worth nothing, one without a description and an
        ///     uncertain line give none.
        /// </summary>
        public IReadOnlyList<string> Lines(IReadOnlyList<int> shown, IReadOnlyDictionary<int, int> all, string language, ModTextCatalog included)
        {
            var values = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var (key, value) in all)
            {
                if (this.StatId(key) is { } id)
                {
                    values[id] = value;
                }
            }

            var lines = new List<string>();
            var dangers = new List<string>();
            var written = new HashSet<(ModTextCatalog, int)>();
            foreach (var key in shown)
            {
                if (all.GetValueOrDefault(key) == 0 || this.StatId(key) is not { } id)
                {
                    continue;
                }

                var texts = this.texts.BlocksOf(id).Count > 0 ? this.texts : included;
                var blocks = texts.BlocksOf(id);
                var block = blocks.Count switch
                {
                    0 => -1,
                    1 => blocks[0],
                    _ => texts.AlikeBlock(blocks, stat => values.GetValueOrDefault(stat), language),
                };
                if (block < 0 || !written.Add((texts, block)))
                {
                    continue;
                }

                var (text, certain) = texts.Show(block, texts.StatsOf(block).Select(stat => values.GetValueOrDefault(stat)).ToArray(), language);
                if (certain && text.Length > 0)
                {
                    var split = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (IsHarmfulGround(id))
                    {
                        dangers.AddRange(split.Select(Announcements.DangerousModifier));
                    }
                    else
                    {
                        lines.AddRange(split);
                    }
                }
            }

            return dangers.Concat(lines).ToList();
        }
    }
}
