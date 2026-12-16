namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    /// <summary>
    ///     Worn items for Path of Building: an item as the text it reads (what the game copies with Ctrl+C: rarity, name, base,
    ///     quality, implicit and other modifier lines, in English whatever the game's language, as Path of Building only reads
    ///     English), and the slot names it gives the equipment. Socketed runes and soul cores go in by their English names
    ///     ("Rune: Desert Rune", catalog/item-bases.json), and Path of Building gives each what it does on that kind of item. Pure.
    /// </summary>
    public static class PoBItems
    {
        public const string MainHand = "Weapon 1", OffHand = "Weapon 2", MainHandSwap = "Weapon 1 Swap", OffHandSwap = "Weapon 2 Swap";
        public const string Ring1 = "Ring 1", Ring2 = "Ring 2";

        /// <summary>Item classes (BaseItemTypes' ItemClasses ids) that take both hands; a quiver still goes beside a bow.</summary>
        private static readonly HashSet<string> TwoHanded = new(StringComparer.OrdinalIgnoreCase)
        {
            "Two Hand Mace", "Two Hand Sword", "Two Hand Axe", "Warstaff", "Staff", "Bow", "Crossbow",
        };

        private static readonly HashSet<string> OffHands = new(StringComparer.OrdinalIgnoreCase)
        {
            "TowerShield", "Buckler", "Targe", "CrestShield", "Focus", "Quiver",
        };

        private static readonly HashSet<string> Weapons = new(StringComparer.OrdinalIgnoreCase)
        {
            "One Hand Mace", "Two Hand Mace", "Warstaff", "Crossbow", "Spear", "Bow", "Two Hand Sword", "Talisman", "One Hand Sword",
            "Dagger", "Flail", "One Hand Axe", "Two Hand Axe", "Wand", "Staff", "Sceptre", "Claw", "TrapTool",
        };

        /// <summary>Path of Building's slot of a worn item, by the inventory the game keeps it in; null for one it has no slot for.</summary>
        /// <param name="inventory">The InventoryName's name ("Helm1", "Weapon2", "Flask1").</param>
        /// <param name="column">The item's column in the inventory: which flask or charm it is.</param>
        /// <param name="itemClass">The item's class, to tell a flask (life, mana) from a charm in the belt's row.</param>
        public static string? SlotOf(string inventory, int column, string itemClass) => inventory switch
        {
            "Weapon1" => MainHand,
            "Offhand1" => OffHand,
            "Weapon2" => MainHandSwap,
            "Offhand2" => OffHandSwap,
            "Helm1" => "Helmet",
            "BodyArmour1" => "Body Armour",
            "Gloves1" => "Gloves",
            "Boots1" => "Boots",
            "Belt1" => "Belt",
            "Amulet1" => "Amulet",
            "Ring1" => Ring1,
            "Ring2" => Ring2,
            "Flask1" when itemClass.Equals("UtilityFlask", StringComparison.OrdinalIgnoreCase) => $"Charm {Math.Max(1, column - 1)}",
            "Flask1" when column <= 1 => $"Flask {column + 1}",
            _ => null,
        };

        /// <summary>
        ///     The slots an item could be worn in, by its class: a ring either ring slot, a one-handed weapon the main hand (and
        ///     the off hand, for dual wielding), an off-hand piece the off hand; empty for an item that is not worn.
        /// </summary>
        public static IReadOnlyList<string> SlotsFor(string itemClass) => itemClass switch
        {
            "Ring" => new[] { Ring1, Ring2 },
            "Amulet" => new[] { "Amulet" },
            "Belt" => new[] { "Belt" },
            "Helmet" => new[] { "Helmet" },
            "Body Armour" => new[] { "Body Armour" },
            "Gloves" => new[] { "Gloves" },
            "Boots" => new[] { "Boots" },
            "LifeFlask" => new[] { "Flask 1" },
            "ManaFlask" => new[] { "Flask 2" },
            _ when OffHands.Contains(itemClass) => new[] { OffHand },
            _ when TwoHanded.Contains(itemClass) => new[] { MainHand },
            _ when Weapons.Contains(itemClass) => new[] { MainHand, OffHand },
            _ => Array.Empty<string>(),
        };

        /// <summary>Whether a weapon of this class leaves no off hand (a bow keeps its quiver).</summary>
        public static bool TakesBothHands(string itemClass) => TwoHanded.Contains(itemClass);

        /// <summary>Whether the off-hand piece can stay beside a two-handed weapon of this class (a quiver beside a bow).</summary>
        public static bool KeepsOffHand(string weaponClass, string offHandClass) =>
            weaponClass.Equals("Bow", StringComparison.OrdinalIgnoreCase) && offHandClass.Equals("Quiver", StringComparison.OrdinalIgnoreCase);

        /// <summary>An item as the text Path of Building reads.</summary>
        /// <param name="rarity">"NORMAL", "MAGIC", "RARE" or "UNIQUE".</param>
        /// <param name="name">A rare or unique item's own name in English; empty when unknown (the base stands in).</param>
        /// <param name="baseName">The base's English name ("Rope Cuffs").</param>
        /// <param name="sockets">Each socket's rune or soul core by its English name; null for an empty socket. Empty without sockets.</param>
        public static string Text(string rarity, string name, string baseName, int quality, IReadOnlyList<string> implicits, IReadOnlyList<string> explicits, bool corrupted, IReadOnlyList<string?>? sockets = null)
        {
            var text = new StringBuilder("Rarity: ").Append(rarity).Append('\n');
            if (rarity is "RARE" or "UNIQUE")
            {
                text.Append(name.Length > 0 ? name : baseName).Append('\n');
            }

            text.Append(baseName).Append('\n');
            if (quality > 0)
            {
                text.Append("Quality: +").Append(quality).Append("%\n");
            }

            if (sockets is { Count: > 0 })
            {
                text.Append("Sockets: ").Append(string.Join(' ', sockets.Select(_ => "S"))).Append('\n');
                foreach (var rune in sockets)
                {
                    text.Append("Rune: ").Append(rune ?? "None").Append('\n');
                }
            }

            text.Append("Implicits: ").Append(implicits.Count).Append('\n');
            foreach (var line in implicits.Concat(explicits))
            {
                // A line of two parts ("Adds 3 to 5 Physical Damage\nto Attacks") is one line to Path of Building.
                text.Append(line.Replace('\n', ' ').Trim()).Append('\n');
            }

            if (corrupted)
            {
                text.Append("Corrupted\n");
            }

            return text.ToString();
        }

        /// <summary>The item text's rarity word for the game's rarity name (Normal, Magic, Rare, Unique).</summary>
        public static string RarityWord(string rarity) => rarity.ToUpperInvariant() switch
        {
            "MAGIC" => "MAGIC",
            "RARE" => "RARE",
            "UNIQUE" => "UNIQUE",
            _ => "NORMAL",
        };
    }
}
