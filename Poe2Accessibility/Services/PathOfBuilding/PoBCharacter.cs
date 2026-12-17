namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Security;
    using System.Text;

    /// <summary>A gem as Path of Building takes it: its BaseItemTypes id (PoB's gemId, "Metadata/Items/Gem/SkillGemExplosiveGrenade"), level and quality.</summary>
    /// <param name="Part">The part of the skill calculated, from 1 (Path of Building's stat set: Perforate's 3 is Blood Waves); 0 or 1 is the first.</param>
    /// <param name="EffectId">The granted effect the part belongs to ("PerforatePlayer"), which names it in the file; empty without a part.</param>
    /// <param name="Stages">The stages counted, for a skill that builds them up (Path of Building's skillStageCount); 0 is Path of Building's own.</param>
    public sealed record PoBGem(string Id, int Level, int Quality = 0, int Part = 0, string EffectId = "", int Stages = 0);

    /// <summary>A skill gem with the supports socketed in it; <paramref name="Counted"/> when it is in all skills' damage (Path of Building's Full DPS).</summary>
    public sealed record PoBSkill(PoBGem Skill, IReadOnlyList<PoBGem> Supports, bool Counted = true);

    /// <summary>The enemy the numbers are against: its level (0 for the area's), Path of Building's boss answer and whether it is rare.</summary>
    public sealed record PoBEnemy(int Level, string Boss, bool Rare)
    {
        /// <summary>Path of Building's answers to "Is the enemy a Boss?" (ConfigOptions enemyIsBoss).</summary>
        public const string NoBoss = "None", StandardBoss = "Boss", PinnacleBoss = "Pinnacle", UberBoss = "Uber";

        public static readonly string[] Bosses = { NoBoss, StandardBoss, PinnacleBoss, UberBoss };
    }

    /// <summary>
    ///     A character as Path of Building needs it, read from the game: class (English name), level, passives (with the weapon
    ///     set each was taken with and the attribute chosen on attribute nodes), worn items as item text by Path of Building's
    ///     slot names, skill gems with their supports, the act's resistance penalty and the enemy. Changed one thing at a time
    ///     for a what-if and written as a Path of Building file (<see cref="ToXml"/>), whose class and ascendancy ids the
    ///     helper's driver looks up by name. Pure.
    /// </summary>
    public sealed record PoBCharacter(
        string ClassName,
        int Level,
        IReadOnlySet<int> Nodes,
        IReadOnlyDictionary<int, int> WeaponSets,
        IReadOnlyDictionary<int, char> Attributes,
        IReadOnlyDictionary<string, string> Items,
        IReadOnlyList<PoBSkill> Skills,
        int MainSkill,
        int Penalty,
        int AreaLevel,
        PoBEnemy Enemy,
        IReadOnlyList<PoBInput>? Inputs = null,
        IReadOnlySet<string>? InUse = null)
    {
        /// <summary>The slot name of a jewel in the tree's socket: this, then the socket node's id (Path of Building's own "Jewel 26725").</summary>
        public const string JewelSlotPrefix = "Jewel ";
        /// <summary>The skill Path of Building calculates when none is chosen: the one with the most supports, the first of equals; 0 without skills.</summary>
        public static int BiggestSkill(IReadOnlyList<PoBSkill> skills) =>
            skills.Count == 0 ? 0 : skills.Select((skill, at) => (skill.Supports.Count, at)).OrderByDescending(pair => pair.Count).ThenBy(pair => pair.at).First().at + 1;

        /// <summary>The same character with the item in the slot (an empty text takes the slot's item off).</summary>
        public PoBCharacter Wearing(string slot, string text)
        {
            var items = new Dictionary<string, string>(this.Items, StringComparer.Ordinal);
            if (text.Length == 0)
            {
                items.Remove(slot);
            }
            else
            {
                items[slot] = text;
            }

            return this with { Items = items };
        }

        /// <summary>The same character with the nodes taken (with the weapon set paying for them, 0 for skill points) or refunded.</summary>
        public PoBCharacter WithNodes(IEnumerable<int> taken, IEnumerable<int> refunded, int weaponSet = 0)
        {
            var nodes = new HashSet<int>(this.Nodes);
            var sets = new Dictionary<int, int>(this.WeaponSets);
            foreach (var id in taken)
            {
                nodes.Add(id);
                if (weaponSet > 0)
                {
                    sets[id] = weaponSet;
                }
            }

            foreach (var id in refunded)
            {
                nodes.Remove(id);
                sets.Remove(id);
            }

            return this with { Nodes = nodes, WeaponSets = sets };
        }

        /// <summary>The character as a Path of Building (PoE 2) file.</summary>
        public string ToXml()
        {
            var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<PathOfBuilding2>\n");
            xml.Append("<Build level=\"").Append(this.Level).Append("\" className=\"").Append(Escape(this.ClassName))
               .Append("\" ascendClassName=\"None\" mainSocketGroup=\"").Append(Math.Max(1, this.MainSkill)).Append("\" targetVersion=\"0_1\"/>\n");

            xml.Append("<Tree activeSpec=\"1\"><Spec treeVersion=\"LATEST\" nodes=\"").Append(Join(this.Nodes.OrderBy(id => id))).Append("\">");
            foreach (var set in this.WeaponSets.Where(pair => this.Nodes.Contains(pair.Key)).GroupBy(pair => pair.Value).OrderBy(group => group.Key))
            {
                xml.Append("<WeaponSet").Append(set.Key).Append(" nodes=\"").Append(Join(set.Select(pair => pair.Key).OrderBy(id => id))).Append("\"/>");
            }

            var chosen = this.Attributes.Where(pair => this.Nodes.Contains(pair.Key)).ToList();
            xml.Append("<Overrides><AttributeOverride strNodes=\"").Append(Join(chosen.Where(pair => pair.Value == 's').Select(pair => pair.Key).OrderBy(id => id)))
               .Append("\" dexNodes=\"").Append(Join(chosen.Where(pair => pair.Value == 'd').Select(pair => pair.Key).OrderBy(id => id)))
               .Append("\" intNodes=\"").Append(Join(chosen.Where(pair => pair.Value == 'i').Select(pair => pair.Key).OrderBy(id => id))).Append("\"/></Overrides>");
            // A jewel lies in a socket of the tree: the Spec says which item, the item listed with the others (ids as below).
            var itemIds = this.Items.Keys.OrderBy(slot => slot, StringComparer.Ordinal).Select((slot, at) => (slot, at + 1)).ToDictionary(pair => pair.slot, pair => pair.Item2);
            var jewels = itemIds.Where(pair => pair.Key.StartsWith(JewelSlotPrefix, StringComparison.Ordinal)).ToList();
            if (jewels.Count > 0)
            {
                xml.Append("<Sockets>");
                foreach (var (slot, itemId) in jewels)
                {
                    xml.Append("<Socket nodeId=\"").Append(Escape(slot[JewelSlotPrefix.Length..])).Append("\" itemId=\"").Append(itemId).Append("\"/>");
                }

                xml.Append("</Sockets>");
            }

            xml.Append("</Spec></Tree>\n");

            xml.Append("<Skills activeSkillSet=\"1\"><SkillSet id=\"1\">\n");
            foreach (var skill in this.Skills)
            {
                // The skills the player counts make Path of Building's "Full DPS", all skills' damage together; the main skill's is said beside it.
                xml.Append("<Skill enabled=\"true\" includeInFullDPS=\"").Append(skill.Counted ? "true" : "false").Append("\" mainActiveSkill=\"1\">");
                foreach (var gem in skill.Supports.Prepend(skill.Skill))
                {
                    xml.Append("<Gem gemId=\"").Append(Escape(gem.Id)).Append("\" level=\"").Append(Math.Max(1, gem.Level))
                       .Append("\" quality=\"").Append(gem.Quality).Append("\" enabled=\"true\"");
                    if (gem.Stages > 0)
                    {
                        xml.Append(" skillStageCount=\"").Append(gem.Stages).Append("\" skillStageCountCalcs=\"").Append(gem.Stages).Append('"');
                    }

                    if (gem.Part > 1 && gem.EffectId.Length > 0)
                    {
                        // Path of Building reads the part from these, by granted effect, not from a statSetIndex attribute.
                        xml.Append("><StatSetIndex grantedEffect=\"").Append(Escape(gem.EffectId)).Append("\" index=\"").Append(gem.Part)
                           .Append("\"/><StatSetCalcsIndex grantedEffect=\"").Append(Escape(gem.EffectId)).Append("\" index=\"").Append(gem.Part).Append("\"/></Gem>");
                    }
                    else
                    {
                        xml.Append("/>");
                    }
                }

                xml.Append("</Skill>\n");
            }

            xml.Append("</SkillSet></Skills>\n<Items activeItemSet=\"1\">\n");
            var slots = new StringBuilder();
            var id = 0;
            foreach (var (slot, text) in this.Items.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                id++;
                xml.Append("<Item id=\"").Append(id).Append("\">").Append(Escape(text)).Append("</Item>\n");
                if (!slot.StartsWith(JewelSlotPrefix, StringComparison.Ordinal))
                {
                    // A flask or charm counts only switched on, as Path of Building's tick box beside it.
                    slots.Append("<Slot name=\"").Append(Escape(slot)).Append("\" itemId=\"").Append(id).Append('"')
                         .Append(this.InUse?.Contains(slot) == true ? " active=\"true\"" : string.Empty).Append("/>\n");
                }
            }

            xml.Append("<ItemSet id=\"1\">\n").Append(slots).Append("</ItemSet></Items>\n");

            // Path of Building's own defaults are the end of the game's: a -60% penalty and a level 82 boss, which made a
            // campaign character's numbers far from the game's in PoE1Access (28 Nov 2026).
            var enemyLevel = this.Enemy.Level > 0 ? this.Enemy.Level : this.AreaLevel;
            xml.Append("<Config activeConfigSet=\"1\"><ConfigSet id=\"1\">");
            xml.Append("<Input name=\"resistancePenalty\" number=\"").Append(this.Penalty).Append("\"/>");
            if (enemyLevel > 0)
            {
                xml.Append("<Input name=\"enemyLevel\" number=\"").Append(enemyLevel).Append("\"/>");
            }

            xml.Append("<Input name=\"enemyIsBoss\" string=\"").Append(Escape(this.Enemy.Boss)).Append("\"/>");
            if (this.Enemy.Rare)
            {
                xml.Append("<Input name=\"conditionEnemyRareOrUnique\" boolean=\"true\"/>");
            }

            // The Configuration tab's options the player set (PoBOptions); those left alone are Path of Building's defaults.
            foreach (var input in this.Inputs ?? Array.Empty<PoBInput>())
            {
                xml.Append("<Input name=\"").Append(Escape(input.Var)).Append("\" ").Append(input.Kind).Append("=\"").Append(Escape(input.Value)).Append("\"/>");
            }

            xml.Append("</ConfigSet></Config>\n</PathOfBuilding2>\n");
            return xml.ToString();
        }

        private static string Join(IEnumerable<int> ids) => string.Join(",", ids.Select(id => id.ToString(CultureInfo.InvariantCulture)));

        private static string Escape(string text) => SecurityElement.Escape(text) ?? string.Empty;
    }

    /// <summary>The act's elemental resistance penalty, as Path of Building's list has it (Act 1 0%, each act 10% more, the endgame -60%). Pure.</summary>
    public static class PoBPenalty
    {
        public const int Endgame = -60;

        /// <summary>The act of a campaign area id ("G2_4" → 2; "G3_town" → 3), else 0.</summary>
        public static int ActOf(string areaId) =>
            areaId.Length >= 2 && areaId[0] == 'G' && char.IsDigit(areaId[1]) && (areaId.Length == 2 || areaId[2] == '_') ? areaId[1] - '0' : 0;

        /// <summary>
        ///     The penalty in the area: a campaign area's act's; in a hideout, the one of the last area walked in (null when none:
        ///     the endgame's); anywhere else (maps and the endgame's areas), the endgame's.
        /// </summary>
        public static int Of(string areaId, bool hideout, int? lastPenalty) =>
            ActOf(areaId) is var act and > 0 ? -10 * (act - 1) : hideout ? lastPenalty ?? Endgame : Endgame;
    }

    /// <summary>
    ///     The skills a player leaves out of all skills' damage, remembered per character as "name, a tab, skill gem id" lines
    ///     in the settings: a skill not listed is counted, so a new gem counts until it is left out. Pure.
    /// </summary>
    public static class PoBSkillChoices
    {
        /// <summary>The settings menu's key of a skill's entry: this, then the gem id.</summary>
        public const string KeyPrefix = "pob_count:";

        public static IReadOnlySet<string> LeftOut(IEnumerable<string> lines, string character) =>
            lines.Select(line => line.Split('\t', 2)).Where(parts => parts.Length == 2 && parts[0] == character).Select(parts => parts[1]).ToHashSet(StringComparer.Ordinal);

        /// <summary>Counts a skill left out, or leaves out a counted one; true when it is counted now.</summary>
        public static bool Toggle(List<string> lines, string character, string gemId)
        {
            var line = $"{character}\t{gemId}";
            if (lines.Remove(line))
            {
                return true;
            }

            lines.Add(line);
            return false;
        }
    }
}
