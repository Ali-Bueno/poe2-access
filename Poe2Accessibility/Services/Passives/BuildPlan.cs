namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;

    /// <summary>One passive of a build plan: its PassiveSkills id, place in the file, weapon set and the author's note.</summary>
    public sealed record BuildPassive(string Id, int Order, int WeaponSet, string Note);

    /// <summary>A plan's nodes on the shown tree, each with its zero-based step, and how many of the plan's nodes that tree does not show.</summary>
    public sealed record BuildSteps(IReadOnlyDictionary<string, int> Steps, int NotShown)
    {
        public int Count => this.Steps.Count;

        /// <summary>Gets the ids of the plan's nodes the tree does not show, in the file's order (for the log).</summary>
        public IReadOnlyList<string> NotShownIds { get; init; } = Array.Empty<string>();

        /// <summary>Gets how many of <see cref="NotShown"/> are ascendancy passives: those the tree draws only once the ascendancy is chosen.</summary>
        public int Ascendancy => this.NotShownIds.Count(BuildPlan.IsAscendancyNode);
    }

    /// <summary>
    ///     The points left to spend on the passive tree, by the count that pays for a node: the class's tree's, the
    ///     ascendancy's, and one per weapon set, whose nodes a build names with "weapon_set" (the tree's labels, 0.5.5g).
    /// </summary>
    public sealed record TreePoints(int Skill, int Ascendancy, IReadOnlyList<int> WeaponSets)
    {
        public const int SkillPool = 0;
        public const int AscendancyPool = -1;

        /// <summary>Set-specific allocations in the same order as the window's remaining capacities.</summary>
        public IReadOnlyList<int> WeaponSetSpent { get; init; } = Array.Empty<int>();

        private int PaidPairs => this.WeaponSetSpent.DefaultIfEmpty().Max();

        /// <summary>The other set already paid for this many choices (docs/research/passive-tree.md).</summary>
        public int CatchUp(int set) => Math.Max(0, this.PaidPairs - this.WeaponSetSpent.ElementAtOrDefault(set - 1));

        public bool HasPoints => this.Skill > 0 || this.Ascendancy > 0 || Enumerable.Range(1, this.WeaponSets.Count).Any(set => this.Of(set) > 0);

        /// <summary>The count that pays for a node: the ascendancy's for its nodes, a weapon set's (1, 2…) where the build names one, else the tree's.</summary>
        public static int PoolOf(bool ascendancyNode, int weaponSet) => ascendancyNode ? AscendancyPool : Math.Max(SkillPool, weaponSet);

        /// <summary>
        ///     The cost the tree shows for its unconfirmed changes, "4.273 > 3.826", as its two amounts: the gold now and the
        ///     gold left once they are applied; null for any other text.
        /// </summary>
        public static (string From, string To)? SplitCost(string cost) =>
            cost.Split('>') is { Length: 2 } parts && parts[0].Trim() is { Length: > 0 } from && parts[1].Trim() is { Length: > 0 } to && from.Any(char.IsDigit) && to.Any(char.IsDigit)
                ? (from, to)
                : null;

        /// <summary>A count as it is kept here: a weapon set whose label did not read is paid from the tree's own points, as the game allows.</summary>
        public int Pool(int pool) => pool > this.WeaponSets.Count ? SkillPool : pool;

        /// <summary>The points left in a count.</summary>
        public int Of(int pool) => this.Pool(pool) switch
        {
            AscendancyPool => this.Ascendancy,
            SkillPool => this.Skill,
            var set => Math.Min(this.WeaponSets[set - 1], this.Skill + this.CatchUp(set)),
        };
    }

    /// <summary>One gem of a build plan: its BaseItemTypes id and the character levels it is used at.</summary>
    public sealed record BuildGem(string Id, int FromLevel, int ToLevel)
    {
        /// <summary>The id's last part ("SkillGemTwister"): gem paths lie under Gem/ or Gems/.</summary>
        public string Key => BuildGems.KeyOf(this.Id);
    }

    /// <summary>One skill of a build plan with the supports the author sockets in it, in the file's order.</summary>
    public sealed record BuildSkill(BuildGem Gem, IReadOnlyList<BuildGem> Supports);

    /// <summary>
    ///     A Build Planner file (`*.build`, JSON, GGG developer docs "Build Planner" v1): the passives in the author's order
    ///     with their notes, which the game draws beside the node outside the UI tree (2026-10-31), and the skill gems with
    ///     their supports. Pure.
    /// </summary>
    public sealed record BuildPlan(string Name, IReadOnlyList<BuildPassive> Passives)
    {
        /// <summary>The file's last level when a gem gives no interval.</summary>
        private const int LastLevel = 100;

        /// <summary>The plan's nodes, each once: a file names a node again for a weapon set and for its attribute.</summary>
        private readonly HashSet<string> nodeIds = Passives.Select(passive => passive.Id).ToHashSet(StringComparer.Ordinal);

        /// <summary>Gets the build's skills ("skills": id, level_interval, support_skills), empty when the file has none.</summary>
        public IReadOnlyList<BuildSkill> Skills { get; init; } = Array.Empty<BuildSkill>();

        /// <summary>Gets the build's gear ("inventory_slots": one entry per piece and level interval), empty when the file has none.</summary>
        public IReadOnlyList<BuildGearEntry> Gear { get; init; } = Array.Empty<BuildGearEntry>();

        /// <summary>Gets the guide the file comes from ("link"), empty when it names none: a guide's stages share it.</summary>
        public string Link { get; init; } = string.Empty;

        /// <summary>Gets the ascendancy the file is for ("ascendancy", "Monk1"), empty when it names none.</summary>
        public string Ascendancy { get; init; } = string.Empty;

        /// <summary>The file's ascendancy passives not in <paramref name="taken"/>; an ascendancy's start is given, not taken.</summary>
        public int AscendancyLeft(IReadOnlySet<string> taken) =>
            this.nodeIds.Count(id => IsAscendancyNode(id) && !IsAscendancyStart(id) && !IsChoice(id) && !taken.Contains(id));

        /// <summary>
        ///     The plan with its ascendancy passives in the order its guide takes them: by the first of the guide's stages (files of
        ///     the same "link" and ascendancy, this one too) that names each, the stage naming fewest ascendancy passives first, then
        ///     in the file's order; the class's tree's passives keep their places. A stage's file lists its ascendancy passives in no
        ///     taking order: kehgan's "Campaign End" names the third trial's pair first, while "23+ Unarmed" takes Small4 and
        ///     Notable3 and "Act 3-6" adds Small3 and Notable8, so with one of these refunded the guide sent the point elsewhere
        ///     (2026-11-27). Itself when it names no guide or the order is the same.
        /// </summary>
        public BuildPlan InStageOrder(IEnumerable<BuildPlan> stages)
        {
            if (this.Link.Length == 0)
            {
                return this;
            }

            var guide = stages.Append(this).Where(stage => string.Equals(stage.Link, this.Link, StringComparison.OrdinalIgnoreCase) &&
                                                         string.Equals(stage.Ascendancy, this.Ascendancy, StringComparison.OrdinalIgnoreCase)).ToList();
            int Rank(string id) => guide.Where(stage => stage.nodeIds.Contains(id)).Select(stage => stage.AscendancyLeft(new HashSet<string>())).DefaultIfEmpty(int.MaxValue).Min();
            var slots = Enumerable.Range(0, this.Passives.Count).Where(index => IsAscendancyNode(this.Passives[index].Id) && !IsAscendancyStart(this.Passives[index].Id)).ToList();
            var ordered = slots.Select(index => this.Passives[index]).OrderBy(passive => Rank(passive.Id)).ToList(); // stable: the file's order within a stage
            if (ordered.Select(passive => passive.Id).SequenceEqual(slots.Select(index => this.Passives[index].Id)))
            {
                return this;
            }

            var passives = this.Passives.ToList();
            for (var at = 0; at < slots.Count; at++)
            {
                passives[slots[at]] = ordered[at] with { Order = this.Passives[slots[at]].Order };
            }

            return this with { Passives = passives };
        }

        /// <summary>
        ///     Whether that many marked nodes can be a build: the tree's mark is one byte with no second sign, and moved by a
        ///     patch any byte that often reads 1 would mark the tree; no build takes a quarter of it (docs/research/passive-tree.md).
        /// </summary>
        public static bool MarksPlausible(int marked, int nodes) => marked * 4 <= nodes;

        /// <summary>
        ///     The plan's steps over the nodes the tree shows: each node once, in the file's order. A file names a node again
        ///     for a weapon set and for its attribute, and lists the nodes of a tree not drawn yet (an ascendancy), so it has
        ///     more entries than the tree marks (docs/research/passive-tree.md#the-builds-two-counts). An ascendancy's start
        ///     is no step: ascending gives it, no point is spent on it.
        /// </summary>
        /// <param name="shown">The PassiveSkills ids of the nodes the tree marks as the build's.</param>
        public BuildSteps StepsOver(IReadOnlySet<string> shown)
        {
            var steps = new Dictionary<string, int>(StringComparer.Ordinal);
            var notShown = new HashSet<string>(StringComparer.Ordinal);
            foreach (var passive in this.Passives)
            {
                if (IsAscendancyStart(passive.Id) || IsChoice(passive.Id))
                {
                    continue;
                }

                if (!shown.Contains(passive.Id))
                {
                    notShown.Add(passive.Id);
                }
                else if (!steps.ContainsKey(passive.Id))
                {
                    steps[passive.Id] = steps.Count;
                }
            }

            return new BuildSteps(steps, notShown.Count) { NotShownIds = this.Passives.Select(passive => passive.Id).Where(notShown.Contains).Distinct().ToList() };
        }

        /// <summary>
        ///     How the plan fits the nodes the tree marks: its nodes among them and its nodes besides, each counted once
        ///     (docs/research/passive-tree.md#which-file-the-marks-are).
        /// </summary>
        public (int Shared, int Others) Fit(IReadOnlyCollection<string> markedIds)
        {
            var shared = this.nodeIds.Count(markedIds.Contains);
            return (shared, this.nodeIds.Count - shared);
        }

        /// <summary>
        ///     Whether the node is an ascendancy's, as the game's files say (<see cref="PassiveTreeCatalog.IsAscendancy"/>); yarkey's
        ///     four nodes "not on this tree" were the four of his file's ascendancy, "Mercenary3" (2026-11-10).
        /// </summary>
        public static bool IsAscendancyNode(string id) => PassiveTreeCatalog.Shared.IsAscendancy(id);

        /// <summary>
        ///     Whether the node is an ascendancy's own start: the node ascending gives, which the tree's allocated list does not
        ///     hold and a build's file lists first (live 2026-11-14).
        /// </summary>
        public static bool IsAscendancyStart(string id) => PassiveTreeCatalog.Shared.IsAscendancyStart(id);

        /// <summary>Whether the id is a choice made on another node (<see cref="PassiveTreeCatalog.ChoiceById"/>): no node to take, and not one the tree lacks.</summary>
        public static bool IsChoice(string id) => PassiveTreeCatalog.Shared.ChoiceById(id) != null;

        /// <summary>The choice the build makes on a node that offers one: the Id of what the node becomes; null when the build names none.</summary>
        public string? ChoiceOn(string nodeId, PassiveTreeCatalog tree) =>
            tree.ById(nodeId)?.Offers is { } offers && !tree.IsAttributeNode(nodeId)
                ? this.Passives.Select(passive => passive.Id).FirstOrDefault(id => tree.ChoiceById(id)?.Type == offers)
                : null;

        /// <summary>
        ///     How many of the plan's passives the tree no longer has: its ids <paramref name="inTree"/> does not know, each
        ///     counted once, and how many it names. Those <paramref name="leftOut"/> do not count (an ascendancy a newer tree
        ///     adds says nothing of the build), nor does anything when the tree's own data is the older (the caller's say).
        /// </summary>
        public (int Gone, int Of) Gone(Func<string, bool> inTree, Func<string, bool> leftOut) =>
            (this.nodeIds.Count(id => !inTree(id) && !leftOut(id)), this.nodeIds.Count);

        /// <summary>The weapon set the build takes a node with (1 or 2: its points are that set's), 0 for the tree's own points.</summary>
        public int WeaponSetOf(string id) => this.Passives.Where(passive => passive.Id == id).Select(passive => passive.WeaponSet).FirstOrDefault(set => set > 0);

        /// <summary>
        ///     Where a node the build has yet to take stands by the points left. While its own count (the class's tree's, the
        ///     ascendancy's or its weapon set's, <see cref="TreePoints.PoolOf"/>) has points: the ascendancy's nodes first (0),
        ///     then the class's tree's (1), then the weapon sets' (2). A file lists the weapon sets' nodes before its ascendancy
        ///     passives, so the guide sent a Duelist with two ascendancy points to a weapon set's node five points away and
        ///     never to the ascendancy ("Act 3 - 1.0 Sand Master Duelist", 2026-12-14); the trials' points are the ones a
        ///     player spends first. A node whose count has none waits: behind all of those while another count has points (4),
        ///     and with none anywhere the class's tree's next (3) before the others (4), the next point being a level's. All 0
        ///     while the counts are unread: the file's order alone.
        /// </summary>
        public static int PointsOrder(int pool, TreePoints? points)
        {
            if (points == null)
            {
                return 0;
            }

            var own = points.Pool(pool);
            if (points.Of(pool) > 0)
            {
                return own == TreePoints.AscendancyPool ? 0 : own == TreePoints.SkillPool ? 1 : 2;
            }

            return !points.HasPoints && own == TreePoints.SkillPool ? 3 : 4;
        }

        /// <summary>
        ///     The nodes to take now of those the build has yet to take, given in its order with those there are points for
        ///     first (<see cref="PointsOrder"/>): as many of each count as it has points left; with no point for any of them
        ///     the next one alone, and all of them while the counts are unread.
        /// </summary>
        public static IReadOnlyList<T> TakeNow<T>(IEnumerable<(T Node, int Pool)> pending, TreePoints? points)
        {
            if (points == null)
            {
                return pending.Select(entry => entry.Node).ToList();
            }

            if (!points.HasPoints)
            {
                return pending.Take(1).Select(entry => entry.Node).ToList();
            }

            var skill = points.Skill;
            var ascendancy = points.Ascendancy;
            var left = points.WeaponSets.ToArray();
            var spent = Enumerable.Range(0, left.Length).Select(i => points.WeaponSetSpent.ElementAtOrDefault(i)).ToArray();
            var paid = spent.DefaultIfEmpty().Max();
            var now = new List<T>();
            var all = pending.ToList();
            foreach (var (node, asked) in all)
            {
                var pool = points.Pool(asked);
                if (pool == TreePoints.AscendancyPool)
                {
                    if (ascendancy <= 0) continue;
                    ascendancy--;
                }
                else if (pool == TreePoints.SkillPool)
                {
                    if (skill <= 0) continue;
                    skill--;
                }
                else
                {
                    // Only extending the leading set costs a skill point. Its partner may still catch up later.
                    var index = pool - 1;
                    if (left[index] <= 0 || (spent[index] == paid && skill <= 0)) continue;
                    left[index]--;
                    if (++spent[index] > paid)
                    {
                        paid++;
                        skill--;
                    }
                }

                now.Add(node);
            }

            // Points that pay for none of them (a weapon set's, with its nodes taken): the next one alone, as with no points.
            return now.Count > 0 ? now : all.Take(1).Select(entry => entry.Node).ToList();
        }

        /// <summary>Null when the text is no build file.</summary>
        public static BuildPlan? Parse(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                return Parse(document.RootElement);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        ///     A build of the website as the game keeps it (<see cref="BuildPlanFolder.Online"/>): its "build" holds a "hash" and
        ///     a "content" (the exe's own error texts, 1.0; none seen yet), which is taken as the file's text or object, or is
        ///     the file itself. Null when it holds no build file.
        /// </summary>
        public static BuildPlan? ParseOnline(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                var root = document.RootElement;
                var build = Member(root, "build");
                var content = build is { } inside ? Member(inside, "content") : Member(root, "content");
                return (content is { ValueKind: JsonValueKind.String } text ? Parse(text.GetString() ?? string.Empty) : content is { } held ? Parse(held) : null)
                    ?? (build is { } file ? Parse(file) : null) ?? Parse(root);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static JsonElement? Member(JsonElement from, string name) =>
            from.ValueKind == JsonValueKind.Object && from.TryGetProperty(name, out var value) ? value : null;

        private static BuildPlan? Parse(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("passives", out var passives) || passives.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var list = new List<BuildPassive>();
            foreach (var entry in passives.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.String)
                {
                    list.Add(new BuildPassive(entry.GetString() ?? string.Empty, list.Count, 0, string.Empty));
                }
                else if (entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
                {
                    var set = entry.TryGetProperty("weapon_set", out var weaponSet) && Whole(weaponSet, out var number) ? number : 0;
                    var note = entry.TryGetProperty("additional_text", out var text) && text.ValueKind == JsonValueKind.String ? text.GetString() ?? string.Empty : string.Empty;
                    list.Add(new BuildPassive(id.GetString() ?? string.Empty, list.Count, set, note));
                }
            }

            var name = root.TryGetProperty("name", out var named) && named.ValueKind == JsonValueKind.String ? named.GetString() ?? string.Empty : string.Empty;
            string Text(string property) => root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
            return new BuildPlan(name, list.Where(passive => passive.Id.Length > 0).ToList())
            {
                Skills = ParseSkills(root), Gear = BuildGear.Parse(root), Link = Text("link"), Ascendancy = Text("ascendancy"),
            };
        }

        /// <summary>
        ///     The build the game has active for a character: the file path of its "active_builds" entry in the game's
        ///     config ("active_builds=[{"character":"yarkey","path":"file:C:/…/x.build"}]", 0.5.5f), the name of the
        ///     game's own copy for one followed on the website ("online:" and its id, kept as "id.json", by the exe); null when it has none.
        /// </summary>
        public static string? ActivePath(string config, string character)
        {
            const string Key = "active_builds=";
            const string FileScheme = "file:";
            const string OnlineScheme = "online:";
            var line = config.Split('\n').Select(text => text.Trim()).FirstOrDefault(text => text.StartsWith(Key, StringComparison.Ordinal));
            if (line == null)
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(line[Key.Length..]);
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                foreach (var entry in document.RootElement.EnumerateArray())
                {
                    if (entry.ValueKind != JsonValueKind.Object || Text(entry, "character") != character || Text(entry, "path") is not { } path)
                    {
                        continue;
                    }

                    if (path.StartsWith(FileScheme, StringComparison.OrdinalIgnoreCase))
                    {
                        return path[FileScheme.Length..];
                    }

                    if (path.StartsWith(OnlineScheme, StringComparison.OrdinalIgnoreCase))
                    {
                        return path[OnlineScheme.Length..] + BuildPlanFolder.OnlineExtension;
                    }
                }
            }
            catch (JsonException)
            {
                // A config being written or of another shape: no active build known.
            }

            return null;
        }

        /// <summary>A whole number of the file; false for any other value: a null or a text where a number belongs stops no file.</summary>
        public static bool Whole(JsonElement value, out int number)
        {
            number = 0;
            return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out number);
        }

        private static string? Text(JsonElement entry, string name) =>
            entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        private static IReadOnlyList<BuildSkill> ParseSkills(JsonElement root)
        {
            var skills = new List<BuildSkill>();
            if (!root.TryGetProperty("skills", out var entries) || entries.ValueKind != JsonValueKind.Array)
            {
                return skills;
            }

            foreach (var entry in entries.EnumerateArray())
            {
                if (ParseGem(entry) is not { } gem)
                {
                    continue;
                }

                var supports = entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty("support_skills", out var listed) && listed.ValueKind == JsonValueKind.Array
                    ? listed.EnumerateArray().Select(ParseGem).Where(support => support != null).Select(support => support!).ToList()
                    : new List<BuildGem>();
                skills.Add(new BuildSkill(gem, supports));
            }

            return skills;
        }

        private static BuildGem? ParseGem(JsonElement entry)
        {
            var id = entry.ValueKind == JsonValueKind.String ? entry.GetString() : entry.ValueKind == JsonValueKind.Object ? Text(entry, "id") : null;
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            var (from, to) = LevelsOf(entry);
            return new BuildGem(id, from, to);
        }

        /// <summary>An entry's "level_interval": its first and last level, or the first alone (GGG's docs allow a bare number); every level when it has none.</summary>
        public static (int From, int To) LevelsOf(JsonElement entry)
        {
            if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("level_interval", out var interval))
            {
                return (1, LastLevel);
            }

            if (Whole(interval, out var only) || (interval.ValueKind == JsonValueKind.Array && interval.GetArrayLength() == 1 && Whole(interval[0], out only)))
            {
                return (only, LastLevel);
            }

            return interval.ValueKind == JsonValueKind.Array && interval.GetArrayLength() == 2 && Whole(interval[0], out var first) && Whole(interval[1], out var last)
                ? (first, last)
                : (1, LastLevel);
        }
    }

    /// <summary>A build note as it is read: markup out, and the attribute an attribute node's note shows only by colour named.</summary>
    public static class BuildNotes
    {
        /// <summary>A tag with the text it wraps ("&lt;red&gt;{…}"); the text may hold a place the game fills ("{0}"), whose braces are no tag's.</summary>
        private static readonly Regex Wrapped = new(@"<[^<>{}]*>\{((?:[^{}]|\{\d+\})*)\}", RegexOptions.Compiled);

        /// <summary>A tag alone, and a brace left without its pair that is no part of a "{0}".</summary>
        private static readonly Regex Stray = new(@"<[^<>{}]*>\{?|\{(?!\d+\})|(?<!\{\d+)\}", RegexOptions.Compiled);

        /// <summary>Whether the node offers the choice of an attribute, as the game's files say (<see cref="PassiveTreeCatalog.IsAttributeNode"/>).</summary>
        public static bool IsAttributeNode(string id) => PassiveTreeCatalog.Shared.IsAttributeNode(id);

        /// <summary>An id spelt as an attribute node's ("strength17", "intelligence21_", "attributes65"): the rule when the files name no node that offers a choice.</summary>
        public static bool NamedLikeAttributeNode(string id) => Regex.IsMatch(id, @"^(strength|dexterity|intelligence|attributes)\d+_*$");

        /// <summary>"&lt;m&gt;{&lt;red&gt;{Strength +5 is recommended}}" → "Strength +5 is recommended".</summary>
        public static string Plain(string markup)
        {
            // Innermost first: "<m>{<red>{x}}" loses <red>{…}, then <m>{…}.
            string unwrapped;
            while ((unwrapped = Wrapped.Replace(markup, "$1")) != markup)
            {
                markup = unwrapped;
            }

            return Regex.Replace(Stray.Replace(markup, string.Empty), @"\s+", " ").Trim();
        }

        /// <summary>
        ///     The attribute an attribute node's note points to by colour alone (the game draws strength red, dexterity green,
        ///     intelligence blue): null when the note names one or has none of those colours.
        /// </summary>
        public static Attribute? ColourOnly(string markup, IEnumerable<string> attributeWords)
        {
            var plain = Plain(markup);
            if (attributeWords.Any(word => plain.Contains(word, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            return ColourOf(markup);
        }

        /// <summary>
        ///     The attribute an attribute node's note recommends: the one it names, in any of the words given for each,
        ///     else the one its colour shows; null when it names several or shows none.
        /// </summary>
        public static Attribute? Recommended(string markup, Func<Attribute, IEnumerable<string>> words)
        {
            var plain = Plain(markup);
            var named = Enum.GetValues<Attribute>().Where(attribute => words(attribute).Any(word => plain.Contains(word, StringComparison.OrdinalIgnoreCase))).ToList();
            return named.Count == 1 ? named[0] : named.Count > 1 ? null : ColourOf(markup);
        }

        private static Attribute? ColourOf(string markup)
        {
            var colour = Regex.Match(markup, @"<(red|green|blue|str|dex|int|strength|dexterity|intelligence)>\{", RegexOptions.IgnoreCase);
            return !colour.Success ? null : colour.Groups[1].Value.ToLowerInvariant() switch
            {
                "red" or "str" or "strength" => Attribute.Strength,
                "green" or "dex" or "dexterity" => Attribute.Dexterity,
                _ => Attribute.Intelligence,
            };
        }

        public enum Attribute
        {
            Strength,
            Dexterity,
            Intelligence,
        }
    }
}
