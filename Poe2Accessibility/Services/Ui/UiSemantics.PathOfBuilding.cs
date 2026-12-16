namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameReader.RemoteEnums;
    using GameReader.RemoteObjects.Components;

    /// <summary>What the focused element is, for a Path of Building what-if: an item, or a passive node.</summary>
    /// <param name="Item">The item entity; zero for a node.</param>
    /// <param name="Node">The node's graph id; 0 for an item.</param>
    /// <param name="Allocated">Whether the node is taken (a what-if refunds it).</param>
    /// <param name="Path">For a node not taken: the nodes to take with it, nearest the tree first, the node last; empty without a way.</param>
    public sealed record PoBTarget(IntPtr Item, string Name, int Node, bool Allocated, IReadOnlyList<int> Path);

    /// <summary>Path of Building: the character as the game shows it, and the item or node the focus is on (Services/PathOfBuilding).</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The attribute nodes' choices by the chosen variant's graph id (docs/research/passive-tree.md, attribute choices).</summary>
        private static readonly Dictionary<int, char> AttributeChoice = new() { [26297] = 's', [14927] = 'd', [57022] = 'i' };

        /// <summary>The gems' levels by granted effect Id (<see cref="PlayerSkills.Levels"/>), given by the core.</summary>
        public Func<IReadOnlyDictionary<string, int>>? SkillLevels { get; set; }

        /// <summary>The quality of each skill gem in the skill slots, by its gem key (the highest of two alike).</summary>
        private Dictionary<string, int> GemQualities()
        {
            var qualities = new Dictionary<string, int>(StringComparer.Ordinal);
            try
            {
                foreach (var (name, address) in this.inventory.Locals?.Of(Seats.Input)?.ToArray() ?? Array.Empty<KeyValuePair<InventoryName, IntPtr>>())
                {
                    if (!this.skillInventories.Contains(name))
                    {
                        continue;
                    }

                    foreach (var item in ServerInventory.Items(this.reader, address))
                    {
                        var id = this.inventory.ItemBaseId(item.Entity);
                        var quality = this.inventory.QualityOf(item.Entity);
                        if (BuildGems.IsGemId(id) && quality > qualities.GetValueOrDefault(BuildGems.KeyOf(id)))
                        {
                            qualities[BuildGems.KeyOf(id)] = quality; // by the gem key the skills are listed by ("SkillGemPerforate")
                        }
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // The host rebuilt its inventory list meanwhile: what was read stands.
            }

            return qualities;
        }

        /// <summary>The worn flasks and charms by Path of Building's slot ("Flask 1", "Charm 2"), each with its name in the mod's language.</summary>
        public IReadOnlyList<(string Slot, string Name)> PoBFlasksWorn()
        {
            var worn = new List<(string Slot, string Name)>();
            try
            {
                if (this.inventory.Locals?.Of(Seats.Input) is { } inventories && inventories.TryGetValue(InventoryName.Flask1, out var flasks))
                {
                    foreach (var item in ServerInventory.Items(this.reader, flasks))
                    {
                        if (PoBItems.SlotOf(nameof(InventoryName.Flask1), item.X, this.ItemClassOf(item.Entity)) is { } slot)
                        {
                            worn.Add((slot, this.inventory.DescribeItem(item.Entity) ?? slot));
                        }
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // The host rebuilt its inventory list meanwhile.
            }

            return worn.OrderBy(pair => pair.Slot, StringComparer.Ordinal).ToList();
        }

        /// <summary>What the last <see cref="PoBCharacterNow"/> found of the passives, for the log.</summary>
        public string PoBNote { get; private set; } = string.Empty;

        /// <summary>Gets a value indicating whether the passive tree was read this session: the character's passives are known.</summary>
        public bool PassivesKnown => this.passiveGraph != null;

        /// <summary>
        ///     The asking character for Path of Building: class, level, passives (once the tree was opened this session: its state
        ///     stays where it was read), worn items and skill gems; null without a character, a class or passives.
        /// </summary>
        /// <param name="leftOut">The skill gems (ids) left out of all skills' damage.</param>
        public PoBCharacter? PoBCharacterNow(int penalty, int areaLevel, PoBEnemy enemy, int mainSkill, IReadOnlySet<string> leftOut)
        {
            var className = AskingClass();
            if (className.Length == 0 || !Seats.Asking.TryGetComponent<Player>(out var player) || player.Level <= 0 || this.passiveGraph is not { } graph)
            {
                return null;
            }

            var nodes = this.AllocatedIn(graph);
            var sets = new Dictionary<int, int>(this.TreeFields.WeaponSets(graph.State));
            var choices = this.ChoicesIn(graph);
            var attributes = choices.Where(pair => nodes.Contains(pair.Key) && AttributeChoice.ContainsKey(pair.Value)).ToDictionary(pair => pair.Key, pair => AttributeChoice[pair.Value]);
            var items = this.PoBItemsWorn();
            var skills = this.PoBSkills().Select(skill => leftOut.Contains(skill.Skill.Id) ? skill with { Counted = false } : skill).ToList();
            this.PoBNote = $"Path of Building: {nodes.Count} passives, {choices.Count} choices, " +
                           $"{attributes.Count} attributes chosen, {items.Keys.Count(slot => slot.StartsWith(PoBCharacter.JewelSlotPrefix, StringComparison.Ordinal))} jewels in the tree, " +
                           $"gem qualities {string.Join(" ", skills.Select(skill => skill.Skill.Quality))}";
            return new PoBCharacter(className, player.Level, nodes, sets, attributes, items, skills,
                mainSkill > 0 && mainSkill <= skills.Count ? mainSkill : PoBCharacter.BiggestSkill(skills), penalty, areaLevel, enemy);
        }

        /// <summary>The skill gems' English names in the order <see cref="PoBCharacterNow"/> lists them (for the skill choice).</summary>
        public IReadOnlyList<string> PoBSkillNames() => this.PoBSkillIds().Select(PoBSkillName).ToList();

        /// <summary>The skill gems' ids in the order <see cref="PoBCharacterNow"/> lists them.</summary>
        public IReadOnlyList<string> PoBSkillIds() => this.PoBSkills().Select(skill => skill.Skill.Id).ToList();

        /// <summary>A skill gem's name in the mod's language, by its id.</summary>
        public static string PoBSkillName(string id) =>
            GemIndex.Shared.ByBaseItem(id)?.Name(Localization.Language) is { Length: > 0 } name ? name : BuildGems.KeyOf(id);

        /// <summary>The asking character's name, which the skills left out are remembered by; empty without one.</summary>
        public static string PoBCharacterName() => AskingCharacter();

        /// <summary>The item or passive node at the focused element; null for anything else.</summary>
        public PoBTarget? PoBTargetAt(IntPtr address)
        {
            if (this.inventory.TryReadGrid(address, out var column, out var row, out var hovered))
            {
                var entity = this.inventory.ItemEntity(hovered != IntPtr.Zero ? hovered : this.inventory.ItemAt(address, column, row));
                return entity != IntPtr.Zero && this.ItemClassOf(entity) is { Length: > 0 } && PoBItems.SlotsFor(this.ItemClassOf(entity)).Count > 0
                    ? new PoBTarget(entity, this.inventory.DescribeItem(entity) ?? string.Empty, 0, false, Array.Empty<int>())
                    : null;
            }

            if (this.passiveGraph is not { } graph || this.NodeRecord(address) is not { } record || !graph.Nodes.TryGetValue(record, out var node))
            {
                return null;
            }

            var allocated = this.AllocatedIn(graph);
            var taken = allocated.Contains(node.GraphId);
            return new PoBTarget(IntPtr.Zero, PassiveTreeCatalog.Shared.Name(node.Id, Localization.Language) ?? node.Id, node.GraphId, taken,
                taken ? Array.Empty<int>() : this.WayTo(graph, record, allocated));
        }

        /// <summary>The item's text for Path of Building and its class; null when its base is not in the catalog.</summary>
        public (string Text, string ItemClass)? PoBItemText(IntPtr entity)
        {
            var id = this.inventory.ItemBaseId(entity);
            if (ItemBaseCatalog.Shared.ById(id) is not { } item)
            {
                return null;
            }

            IReadOnlyList<string> Lines(ItemModLists? mods) => mods == null ? Array.Empty<string>()
                : ItemModLines.Render(mods, "en", ModStatCatalog.Shared, ModTextCatalog.Shared).Where(line => line.Certain && line.Text.Length > 0).Select(line => line.Text).ToList();
            var all = this.inventory.ItemMods(entity);
            var implicits = all == null ? Array.Empty<string>() : Lines(all with { Explicit = Array.Empty<ItemMod>(), Enchant = Array.Empty<ItemMod>(), Other = Array.Empty<ItemMod>() });
            var explicits = all == null ? Array.Empty<string>() : Lines(all with { Implicit = Array.Empty<ItemMod>() });
            var sockets = this.inventory.SocketedItems(entity)
                .Select(socketed => socketed == IntPtr.Zero ? null : ItemBaseCatalog.Shared.ById(this.inventory.ItemBaseId(socketed))?.Names.GetValueOrDefault("en"))
                .ToList();
            var text = PoBItems.Text(PoBItems.RarityWord(this.inventory.RarityOf(entity)), string.Empty, item.Name("en"), this.inventory.QualityOf(entity), implicits, explicits, false, sockets);
            return (text, item.ItemClass);
        }

        private string ItemClassOf(IntPtr entity) => ItemBaseCatalog.Shared.ById(this.inventory.ItemBaseId(entity))?.ItemClass ?? string.Empty;

        /// <summary>The asking character's worn items by Path of Building's slot.</summary>
        private Dictionary<string, string> PoBItemsWorn()
        {
            var items = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                foreach (var (name, address) in this.inventory.Locals?.Of(Seats.Input)?.ToArray() ?? Array.Empty<KeyValuePair<InventoryName, IntPtr>>())
                {
                    if (name == InventoryName.PassiveJewels1)
                    {
                        // A jewel lies at its socket's PassiveJewelSlots row; Path of Building has it by the socket node.
                        foreach (var jewel in ServerInventory.Items(this.reader, address))
                        {
                            if (PassiveTreeCatalog.Shared.JewelSocketAt(jewel.X) is { } socket && this.PoBItemText(jewel.Entity) is { } text)
                            {
                                items[PoBCharacter.JewelSlotPrefix + socket.ToString(System.Globalization.CultureInfo.InvariantCulture)] = text.Text;
                            }
                        }

                        continue;
                    }

                    if (!IsEquipment(name))
                    {
                        continue;
                    }

                    foreach (var item in ServerInventory.Items(this.reader, address))
                    {
                        if (this.PoBItemText(item.Entity) is { } text && PoBItems.SlotOf(name.ToString(), item.X, text.ItemClass) is { } slot)
                        {
                            items[slot] = text.Text;
                        }
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // The host rebuilt its inventory list meanwhile: what was read stands.
            }

            return items;
        }

        /// <summary>The skill gems socketed in the skill slots with their supports, each at the level the game gives its skill.</summary>
        private List<PoBSkill> PoBSkills()
        {
            var levels = this.SkillLevels?.Invoke() ?? new Dictionary<string, int>();
            var qualities = this.GemQualities();
            PoBGem Gem(string key)
            {
                var gem = GemIndex.Shared.ByBaseItem(key);
                var level = gem == null ? 1 : gem.SkillIds.Select(skill => levels.GetValueOrDefault(skill)).DefaultIfEmpty(1).Max();
                return new PoBGem(gem?.Id ?? key, Math.Max(1, level), qualities.GetValueOrDefault(key));
            }

            return this.Holdings().Skills
                // The game fills a skill slot it cannot use with "SkillGemUnusable" (2026-12-16, six of them): no skill to Path of Building.
                .Where(skill => !this.gemlessSkills.Contains(skill.Key) && GemIndex.Shared.ByBaseItem(skill.Key) != null &&
                                !skill.Key.EndsWith("SkillGemUnusable", StringComparison.Ordinal))
                .Select(skill => new PoBSkill(Gem(skill.Key), skill.Supports.Select(support => Gem(support) with { Level = 1 }).ToList()))
                .ToList();
        }

        /// <summary>The nodes to take to reach <paramref name="target"/> from the taken ones along the tree's links, nearest first, the target last.</summary>
        private List<int> WayTo(PassiveGraph graph, IntPtr target, HashSet<int> allocated)
        {
            int? Id(IntPtr record) => graph.Nodes.TryGetValue(record, out var node) ? node.GraphId : null;
            var from = new Dictionary<IntPtr, IntPtr> { [target] = IntPtr.Zero };
            var queue = new Queue<IntPtr>();
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var next in graph.Links.GetValueOrDefault(at) ?? new List<IntPtr>())
                {
                    if (from.ContainsKey(next))
                    {
                        continue;
                    }

                    from[next] = at;
                    if (Id(next) is { } id && allocated.Contains(id))
                    {
                        // Walked back from the target: the way out from the tree is this chain read forward.
                        var way = new List<int>();
                        for (var step = at; step != IntPtr.Zero; step = from[step])
                        {
                            if (Id(step) is { } stepId)
                            {
                                way.Add(stepId);
                            }
                        }

                        return way;
                    }

                    queue.Enqueue(next);
                }
            }

            return new List<int>();
        }
    }
}
