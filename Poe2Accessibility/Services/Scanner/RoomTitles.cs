namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;

    /// <summary>
    ///     The game's place banners ("title cards": "Campamento devastado", "Santuario de Hotak") as room names. A title object
    ///     (<c>…/Objects/…Title</c>) is server-only, never an entity: only the room file placing it carries the name. The extractor
    ///     gives such a room the label <c>title:&lt;ClientStrings key&gt;</c> and writes the texts per language in rooms.json
    ///     (<c>titles</c>); the plugin speaks the text in the game's language (docs/research/rooms.md, "Title cards as room names").
    ///     Also built into the extractor's `rooms` command.
    /// </summary>
    public static class RoomTitles
    {
        /// <summary>Prefix of a title room's label.</summary>
        public const string Prefix = "title:";

        /// <summary>The key a .ot script shows: <c>ShowTitleCard( TitleCardUnasHome, TitleCardUnasHomeSubtitle );</c>, the key quoted or not.</summary>
        private static readonly Regex ShowTitleCard = new(@"ShowTitleCard\(\s*""?(\w+)""?", RegexOptions.Compiled);

        /// <summary>The classes of title objects: terrain objects whose name ends in Title (server-only, never a live entity).</summary>
        private static readonly Regex TitleClass = new(@"^Metadata/Terrain/.+/Objects/[^/]*Title(?:@\d+)?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>The trigger's reach, in grid cells: <c>radius = 50</c>.</summary>
        private static readonly Regex TriggerRadius = new(@"\bradius\s*=\s*(\d+(?:\.\d+)?)", RegexOptions.Compiled);

        private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> texts = new Dictionary<string, IReadOnlyDictionary<string, string>>();

        /// <summary>The ClientStrings key an object script shows as a title card, or null when it shows none.</summary>
        public static string? KeyOfScript(string script) => ShowTitleCard.Match(script) is { Success: true } match ? match.Groups[1].Value : null;

        /// <summary>Whether an object class is a title marker.</summary>
        public static bool IsTitleClass(string objectClass) => TitleClass.IsMatch(objectClass);

        /// <summary>Title objects' lower-case class paths ("metadata/terrain/…/objects/unahometitle") and the key each shows, from their .ot files.</summary>
        public static Dictionary<string, string> Keys(IEnumerable<(string Path, string Script)> objects)
        {
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (path, script) in objects)
            {
                if (path.EndsWith(".ot", StringComparison.OrdinalIgnoreCase) && KeyOfScript(script) is { } key)
                {
                    keys[path[..^3].ToLowerInvariant()] = key;
                }
            }

            return keys;
        }

        /// <summary>The radius in grid cells of the trigger of an object script, or null when it has none.</summary>
        public static int? RadiusOfScript(string script) =>
            TriggerRadius.Match(script) is { Success: true } match ? (int)Math.Round(double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)) : null;

        /// <summary>Title objects' lower-case class paths and the radius of their trigger, as <see cref="Keys"/>.</summary>
        public static Dictionary<string, int> Radii(IEnumerable<(string Path, string Script)> objects)
        {
            var radii = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var (path, script) in objects)
            {
                if (path.EndsWith(".ot", StringComparison.OrdinalIgnoreCase) && KeyOfScript(script) != null && RadiusOfScript(script) is { } radius)
                {
                    radii[path[..^3].ToLowerInvariant()] = radius;
                }
            }

            return radii;
        }

        /// <summary>The label a room file's object classes give it: the first title object it places (the level suffix dropped); null when it places none.</summary>
        public static string? LabelOf(IEnumerable<string> objectClasses, IReadOnlyDictionary<string, string> keys)
        {
            foreach (var objectClass in objectClasses)
            {
                var at = objectClass.LastIndexOf('@');
                if (keys.TryGetValue((at > 0 ? objectClass[..at] : objectClass).ToLowerInvariant(), out var key))
                {
                    return Label(key);
                }
            }

            return null;
        }

        public static string Label(string key) => Prefix + key;

        public static bool IsTitle(string label) => label.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>The texts the loaded catalog holds, by language then key.</summary>
        public static void Use(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> byLanguage) => texts = byLanguage;

        /// <summary>The spoken name of a title room's label in a language, English when that language lacks it; null for any other label or an unknown key.</summary>
        public static string? Name(string label, string language) => Name(texts, label, language);

        public static string? Name(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> byLanguage, string label, string language)
        {
            if (!IsTitle(label))
            {
                return null;
            }

            var key = label[Prefix.Length..];
            foreach (var code in new[] { language, "en" })
            {
                if (byLanguage.TryGetValue(code, out var table) && table.TryGetValue(key, out var text) && text.Length > 0)
                {
                    return text;
                }
            }

            return null;
        }
    }
}
