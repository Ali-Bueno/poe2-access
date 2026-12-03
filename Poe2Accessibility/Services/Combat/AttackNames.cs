namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;

    /// <summary>
    ///     The names said for the attacks the game marks unblockable (catalog/attack-names.json: language → skill id → name).
    ///     The game names none of its monsters' attacks (ActiveSkills gives only "Basic Attack", "Table Charge" or nothing), so
    ///     these are written for the mod from each skill's id, animation and effects (docs/research/dodge-timing.md, "Attack
    ///     names"); the files' list of unblockable skills says which still lack one on patch day. Looked up by the acting skill
    ///     the attack reader gives (AttackSnapshot.SkillId).
    /// </summary>
    public sealed class AttackNames
    {
        public const string File = "attack-names.json";

        private const string Fallback = "en";

        private readonly Dictionary<string, Dictionary<string, string>> byLanguage = new(StringComparer.Ordinal);

        /// <summary>How many skills have an English name.</summary>
        public int Count => this.byLanguage.TryGetValue(Fallback, out var names) ? names.Count : 0;

        /// <summary>The table in <paramref name="path"/>; empty when it is missing or broken (the reason in <paramref name="problem"/>).</summary>
        public static AttackNames Load(string path, out string? problem)
        {
            problem = null;
            try
            {
                return Parse(System.IO.File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                problem = exception.Message;
                return new AttackNames();
            }
        }

        /// <summary>The table a JSON text gives: { "es": { "TCSwollenMillerCharge": "Embestida", … }, … }.</summary>
        public static AttackNames Parse(string json)
        {
            var names = new AttackNames();
            var read = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json) ?? new();
            foreach (var (language, table) in read)
            {
                names.byLanguage[language] = new Dictionary<string, string>(table, StringComparer.Ordinal);
            }

            return names;
        }

        /// <summary>The skill's name in <paramref name="language"/>, else in English; null for a skill without one.</summary>
        public string? Of(string skillId, string language) =>
            this.byLanguage.TryGetValue(language, out var names) && names.TryGetValue(skillId, out var name) && name.Length > 0 ? name
            : this.byLanguage.TryGetValue(Fallback, out var english) && english.TryGetValue(skillId, out var fallback) && fallback.Length > 0 ? fallback
            : null;
    }
}
