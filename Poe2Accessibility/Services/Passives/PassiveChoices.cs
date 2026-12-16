namespace Poe2Accessibility.Services
{
    using System;
    using System.Buffers.Binary;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The choices made on the passive tree's nodes that have one ("+5 to any attribute" taken as Strength), as the
    ///     tree's state lists them: 4-byte entries {u16 the node's graph id, u16 the graph id of the PassiveSkills row
    ///     chosen} (docs/research/passive-tree.md#attribute-choices). Pure.
    /// </summary>
    public static class PassiveChoices
    {
        /// <summary>Choices also look like allocations if only the low word of each entry is checked.</summary>
        public static bool IsChoiceList(ReadOnlySpan<byte> bytes, PassiveTreeCatalog tree)
        {
            if (bytes.IsEmpty || bytes.Length % sizeof(uint) != 0)
            {
                return false;
            }

            while (!bytes.IsEmpty)
            {
                var pair = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                if (tree.VariantOf((int)(pair >> 16)) is not { } variant ||
                    tree.ByGraphId((int)(pair & 0xFFFF))?.Offers != variant.Type)
                {
                    return false;
                }

                bytes = bytes[sizeof(uint)..];
            }

            return true;
        }

        /// <summary>Check all three vector pointers before following a candidate in the tree state.</summary>
        public static int? EntryCount(long first, long last, long end, int limit)
        {
            if (first < 0 || last < first || end < last || (first == 0 && end != 0) ||
                (last - first) % sizeof(uint) != 0 || (end - first) % sizeof(uint) != 0 || (last - first) / sizeof(uint) > limit)
            {
                return null;
            }

            return (int)((last - first) / sizeof(uint));
        }

        /// <returns>
        ///     Each node's choice by its graph id; null when an entry names a node the tree has not or a row that is no
        ///     choice of any node: the list is then another one, or read while the game was writing it.
        /// </returns>
        /// <param name="nodeIds">Every graph id of the tree.</param>
        /// <param name="variantIds">The graph ids of the rows a node can be made (PassiveSkillVariants).</param>
        public static Dictionary<int, int>? Read(IReadOnlyList<uint> entries, IReadOnlySet<int> nodeIds, IReadOnlySet<int> variantIds)
        {
            var choices = new Dictionary<int, int>();
            foreach (var entry in entries)
            {
                var (node, variant) = ((int)(entry & 0xFFFF), (int)(entry >> 16));
                if (!nodeIds.Contains(node) || !variantIds.Contains(variant) || !choices.TryAdd(node, variant))
                {
                    return null;
                }
            }

            return choices;
        }

        /// <summary>A moved list needs proof from both the character and the game's variant table.</summary>
        public static bool Matches(IReadOnlyDictionary<int, int> choices, IReadOnlySet<int> allocated, PassiveTreeCatalog tree, bool searching)
        {
            foreach (var (node, variant) in choices)
            {
                var offer = tree.ByGraphId(node)?.Offers;
                if (!allocated.Contains(node) || (offer == null ? searching || tree.HasOffers : offer != tree.VariantOf(variant)?.Type))
                {
                    return false;
                }
            }

            // A valid empty vector can be the neighbour left behind after a patch.
            return !allocated.Any(id => tree.ByGraphId(id)?.Offers == PassiveTreeCatalog.AttributeVariantType && !choices.ContainsKey(id));
        }

        /// <summary>How many nodes were given each choice, the most taken first, ties by the choice's id: what the list's header counts.</summary>
        public static IReadOnlyList<(int Variant, int Nodes)> Counts(IEnumerable<int> chosen) =>
            chosen.GroupBy(variant => variant).Select(group => (Variant: group.Key, Nodes: group.Count()))
                .OrderByDescending(entry => entry.Nodes).ThenBy(entry => entry.Variant).ToList();
    }
}
