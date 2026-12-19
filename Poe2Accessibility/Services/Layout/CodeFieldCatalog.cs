namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using GameReader.Utils;
    using GameReader.Utils.CodeReader;

    /// <summary>A field the game's code reads, and what follows from where it reads it.</summary>
    /// <param name="Name">The field, for the log.</param>
    /// <param name="Target"><c>Struct:Field[:bias]</c>, <c>layout:Name</c> or <c>report</c>.</param>
    /// <param name="Value">Where it was when the signatures were made.</param>
    /// <param name="Signatures">The byte sequences holding it.</param>
    /// <param name="Rule">Or the semantic rule reading it (<c>catalog/semantic-fields.txt</c>).</param>
    public sealed record CodeFieldEntry(string Name, string Target, int Value, IReadOnlyList<CodeField> Signatures, SemanticRule? Rule = null)
    {
        private const char Separator = ':';

        /// <summary>A move a remap cannot follow, only tell.</summary>
        public bool IsReport => this.Target == CodeFieldCatalog.ReportTarget;

        /// <summary>The plugin offset it sets, or null.</summary>
        public string? Layout => this.Target.StartsWith(CodeFieldCatalog.LayoutPrefix, StringComparison.Ordinal)
            ? this.Target[CodeFieldCatalog.LayoutPrefix.Length..] : null;

        /// <summary>The host struct it moves, or null.</summary>
        public string? Struct => this.IsReport || this.Layout != null ? null : this.Target.Split(Separator)[0];

        /// <summary>The struct's field: a dotted path through nested structs.</summary>
        public string Field => this.Target.Split(Separator)[1];

        /// <summary>The code reads this far past the field: a vector's second float, a key's other half.</summary>
        public int Bias => this.Target.Split(Separator) is { Length: > 2 } parts ? int.Parse(parts[2], CultureInfo.InvariantCulture) : 0;

        /// <summary>The field's own place when the signatures were made: what a reading (bias off) compares with.</summary>
        public int Measured => this.Value - this.Bias;

        /// <summary>
        ///     The field itself, whatever source reads it: a report by its name (reports share one target), a plugin offset
        ///     by name, a struct's field without the bias the code reads it at.
        /// </summary>
        public string SettleKey => this.IsReport ? $"{CodeFieldCatalog.ReportTarget}{Separator}{this.Name}"
            : this.Layout is { } layout ? CodeFieldCatalog.LayoutPrefix + layout : $"{this.Struct}{Separator}{this.Field}";
    }

    /// <summary>
    ///     <c>catalog/code-fields.txt</c>: the fields no live check can judge, each with the code that reads it. The code
    ///     is a candidate, not the truth: only what most functions agree on counts (<see cref="CodeFieldSearch.Settled"/>),
    ///     a miss keeps the constant, and a live judgment beats it (docs/research/exe-layouts.md).
    /// </summary>
    public static class CodeFieldCatalog
    {
        public const string ReportTarget = "report";
        public const string LayoutPrefix = "layout:";

        private const char Column = '\t';
        private const char Comment = '#';
        private const string HexPrefix = "0x";
        private const int FirstSignature = 4;
        private const int RuleColumn = 3;

        /// <summary>Fields have moved by a few bytes at a time; a value this far off is a hit on something else.</summary>
        private const int MaxMove = 0x400;

        /// <summary>The entries of the file; a line that does not parse is left out.</summary>
        public static IReadOnlyList<CodeFieldEntry> Parse(IEnumerable<string> lines)
        {
            var entries = new List<CodeFieldEntry>();
            foreach (var line in lines)
            {
                var columns = line.Split(Column);
                if (line.Length == 0 || line[0] == Comment || columns.Length <= FirstSignature
                    || !columns[2].StartsWith(HexPrefix, StringComparison.Ordinal)
                    || !int.TryParse(columns[2].AsSpan(HexPrefix.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)
                    || !int.TryParse(columns[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var size))
                {
                    continue;
                }

                var name = columns[0];
                var signatures = columns.Skip(FirstSignature).Select(pattern => CodeFieldSearch.Parse(name, pattern, size)).ToList();
                entries.Add(new CodeFieldEntry(name, columns[1], value, signatures));
            }

            return entries;
        }

        /// <summary>
        ///     The entries of <c>catalog/semantic-fields.txt</c>: name, target, value at the last measured build and a
        ///     <see cref="SemanticRule"/>; a line that does not parse is left out.
        /// </summary>
        public static IReadOnlyList<CodeFieldEntry> ParseSemantic(IEnumerable<string> lines)
        {
            var entries = new List<CodeFieldEntry>();
            foreach (var line in lines)
            {
                var columns = line.Split(Column);
                if (line.Length == 0 || line[0] == Comment || columns.Length != RuleColumn + 1 || ValueOf(columns[2]) is not { } value
                    || SemanticRule.Parse(columns[RuleColumn]) is not { } rule)
                {
                    continue;
                }

                entries.Add(new CodeFieldEntry(columns[0], columns[1], value, Array.Empty<CodeField>(), rule));
            }

            return entries;
        }

        /// <summary>Where the semantic rules read each entry, from the exe file; as <see cref="Read"/>, a far value is not believed.</summary>
        public static IReadOnlyList<(CodeFieldEntry Entry, int? Found)> ReadSemantic(ReadOnlyMemory<byte> file, IReadOnlyList<CodeFieldEntry> entries)
        {
            var values = SemanticFieldReader.Read(file, entries.Select(entry => entry.Rule!).ToList());
            return entries.Select((entry, index) => (entry, values[index] is { } value ? Believed(entry, value) : null)).ToList();
        }

        /// <summary>
        ///     One value per field (<see cref="CodeFieldEntry.SettleKey"/>) from both sources, the first entry naming it: a
        ///     field the sources read differently is left unsettled, and listed.
        /// </summary>
        public static (IReadOnlyList<(CodeFieldEntry Entry, int? Found)> Settled, IReadOnlyList<string> Disagree) Settle(
            IReadOnlyList<(CodeFieldEntry Entry, int? Found)> code, IReadOnlyList<(CodeFieldEntry Entry, int? Found)> semantic)
        {
            var settled = new List<(CodeFieldEntry, int?)>();
            var disagree = new List<string>();
            foreach (var target in code.Concat(semantic).GroupBy(read => read.Entry.SettleKey))
            {
                var values = target.Where(read => read.Found != null).Select(read => read.Found!.Value).Distinct().ToList();
                if (values.Count > 1)
                {
                    disagree.Add($"{target.First().Entry.Name} ({string.Join(" or ", values.Select(value => $"+0x{value:X}"))})");
                }

                settled.Add((target.First().Entry, values.Count == 1 ? values[0] : null));
            }

            return (settled, disagree);
        }

        /// <summary>The fields of a settled reading that nothing read, or that two sources read differently, by name.</summary>
        public static IReadOnlyList<string> Unsettled(IEnumerable<(CodeFieldEntry Entry, int? Found)> settled) =>
            settled.Where(read => read.Found == null).Select(read => read.Entry.Name).Distinct().ToList();

        /// <summary>
        ///     Of the fields the code did not settle, those worth a spoken warning: not a field nothing of the mod reads, nor one a
        ///     live judgment finds or reports lost by itself (the world's fields, the vitals, friend and foe, positions, the
        ///     animation, the stun record, the in-play flag): for these an unread code is a recompiled function, not a loss.
        /// </summary>
        public static IReadOnlyList<string> Heard(IEnumerable<string> unsettled) =>
            unsettled.Where(name => !Unread.Contains(name) && !JudgedLive.Contains(name) && !RefusedWhenWrong.Any(start => name.StartsWith(start, StringComparison.Ordinal))).ToList();

        // The leagues' live data and the Atlas's nodes: the session and the nodes are found again or said lost by their own
        // search (RulesetReader, AtlasNodeFields), and what is read inside a ruleset is believed only within its range (a
        // ring's size, a round of its total, a fog that agrees with the game's stat), so a wrong place reads nothing.
        // The item filter's verdict is not read at all unless the code placed every field of it, and says so by its own
        // part when the player wants it (EntityCatalog.ItemFilterPlaced).
        private static readonly string[] RefusedWhenWrong = { "Rulesets.", "Breach.", "Expedition.", "Ultimatum.", "Fog.", "Monolith.", "AtlasNode.", "WorldItem." };

        // In the catalogs for the count only (docs/compatibility.md, "Read from the game's code").
        private static readonly HashSet<string> Unread = new(StringComparer.Ordinal)
        {
            "Transitionable.CurrentState", "StatusEffect.TimeLeft", "StatusEffect.TotalTime", "Terrain.TileHeightMultiplier",
        };

        // Each has a live search or check that says the part lost on its own (docs/research/field-protection-audit.md, LIVE).
        private static readonly HashSet<string> JudgedLive = new(StringComparer.Ordinal)
        {
            "InGameState.Area", "Area.Level", "Area.LocalPlayer", "Area.Entities", "Area.Terrain",
            "Terrain.TotalTiles", "Terrain.TileDetailsPtr", "Terrain.TileDetails", "Terrain.GridWalkableData", "Terrain.BytesPerRow",
            "Entity.Id", "Entity.Components", "Entity.Details", "EntityDetails.Path", "EntityDetails.ComponentLookUp", "ComponentLookUp.NameAndIndex",
            "Life.Health.Current", "Life.Health.Total", "Life.Mana.Current", "Life.Mana.Total", "Life.ES.Current", "Life.ES.Total",
            "Render.WorldPosition", "Positioned.Reaction", "Actor.AnimationId", "Actor.ActiveSkills", "Stats.StatsChangedByItems",
            "Targetable.IsTargetable", "Actor.PoiseThreshold", "Actor.Poise", "Animated.Object",
            "ObjectMagicProperties.ImplicitMods", "ObjectMagicProperties.ExplicitMods",
            "WorldMap.HoveredPin", // found again as the cursor moves over pins (ControlGroup.HoveredPin)
        };

        /// <summary>Where an exe's code reads each entry; an entry it does not settle has no value.</summary>
        /// <exception cref="System.IO.InvalidDataException">the file is not an exe with code in it.</exception>
        public static IReadOnlyList<(CodeFieldEntry Entry, int? Found)> Read(ReadOnlyMemory<byte> file, IReadOnlyList<CodeFieldEntry> entries)
        {
            if (PeImage.Read(file) is not { } image)
            {
                throw new System.IO.InvalidDataException("not an exe with a code section");
            }

            var functions = new FunctionTable(image);
            return Read(image.Bytes(image.Code.Start, image.Code.Size), entries, at => functions.Owner(image.Code.Start + at));
        }

        /// <summary>As above, on the code alone: <paramref name="functionAt"/> names the function holding a place of it.</summary>
        public static IReadOnlyList<(CodeFieldEntry Entry, int? Found)> Read(ReadOnlySpan<byte> code, IReadOnlyList<CodeFieldEntry> entries, Func<int, long> functionAt)
        {
            var readings = CodeFieldSearch.ReadAll(code, entries.SelectMany(entry => entry.Signatures).ToList());
            var read = new List<(CodeFieldEntry, int?)>(entries.Count);
            var next = 0;
            foreach (var entry in entries)
            {
                var own = readings.Skip(next).Take(entry.Signatures.Count).Where(reading => reading != null).Select(reading => reading!.Value);
                next += entry.Signatures.Count;
                read.Add((entry, CodeFieldSearch.Settled(own, entry.Value, functionAt) is { } value ? Believed(entry, value) : null));
            }

            return read;
        }

        /// <summary>The field's offset from a value the code reads at its bias; null when too far from where it was to be it.</summary>
        private static int? Believed(CodeFieldEntry entry, long value) =>
            Math.Abs(value - entry.Value) <= MaxMove ? (int)(value - entry.Bias) : null;

        private static int? ValueOf(string column) =>
            column.StartsWith(HexPrefix, StringComparison.Ordinal) && int.TryParse(column.AsSpan(HexPrefix.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)
                ? value : null;
    }
}
