namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    /// <summary>
    ///     What holding the interact button does on an NPC, by its metadata path and language (catalog/npc-holds.json,
    ///     `Poe2UiExtract npc-holds`; docs/research/conquerors-league.md). Pure apart from <see cref="Load"/>.
    /// </summary>
    public sealed class NpcHolds
    {
        private const string Fallback = "en";
        private readonly Dictionary<string, Dictionary<string, string>> options;

        private NpcHolds(Dictionary<string, Dictionary<string, string>> options) => this.options = options;

        /// <summary>The catalog the plugin loaded; empty until then, so no hold is said.</summary>
        public static NpcHolds Shared { get; private set; } = new(new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal));

        /// <summary>Reads the catalog; a missing or unreadable one is logged and leaves the held options unsaid.</summary>
        public static void Load(PluginLog log, string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    log.Warn($"NPC hold catalog: {path} not found; the held options of NPCs are not said");
                    return;
                }

                Shared = FromJson(File.ReadAllText(path));
                log.Info($"NPC hold catalog: {Shared.options.GetValueOrDefault(Fallback)?.Count ?? 0} NPCs from the game files");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                log.Warn($"NPC hold catalog unreadable ({error.Message}); the held options of NPCs are not said");
            }
        }

        /// <summary>The catalog in <paramref name="json"/>: { language: { NPC path: label } }.</summary>
        public static NpcHolds FromJson(string json) =>
            new(JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json) ?? new Dictionary<string, Dictionary<string, string>>());

        /// <summary>The label of what holding the button does on the NPC of this entity path, in a language (English without one); empty for none.</summary>
        public string Option(string entityPath, string language)
        {
            var at = entityPath.IndexOf('@');
            var key = (at < 0 ? entityPath : entityPath[..at]).ToLowerInvariant();
            return (this.options.GetValueOrDefault(language)?.GetValueOrDefault(key) ?? this.options.GetValueOrDefault(Fallback)?.GetValueOrDefault(key)) ?? string.Empty;
        }
    }

    /// <summary>Says an NPC's held option once an area: the first time it takes the target.</summary>
    public sealed class HoldHints
    {
        private readonly HashSet<uint> said = new();

        /// <summary>True the first time this entity asks, until <see cref="Reset"/>.</summary>
        public bool First(uint entity) => this.said.Add(entity);

        /// <summary>A new area.</summary>
        public void Reset() => this.said.Clear();
    }
}
