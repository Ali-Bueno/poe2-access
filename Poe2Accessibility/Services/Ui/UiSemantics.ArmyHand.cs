namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using GameReader.Plugin;

    /// <summary>The Conquerors' troop held on the cursor for <see cref="UiSemantics"/>.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>A troop slot's frame (the player's `EntityFrame.dds`, the enemy's `EntityFrameRed.dds`), in reserves and grids alike.</summary>
        private const string TroopFramePrefix = "entityframe";

        /// <summary>The folder of the troops' portraits (`Portraits/Ezomyte/MediumPortraitMercenaryAxe.dds`).</summary>
        private const string TroopPortraitFolder = "/Portraits/";

        /// <summary>How deep under a screen layer the held troop's portrait is looked for: it was at depth 3 (live 2026-12-12).</summary>
        private const int HeldTroopDepth = 4;

        /// <summary>At most this many elements are looked at per layer, so a large panel costs little.</summary>
        private const int HeldTroopNodesPerLayer = 64;

        /// <summary>Each portrait's troop name, as the slot showing it was read ("Hendidor ezomita"): the held one has no tooltip.</summary>
        private readonly Dictionary<string, string> troopNames = new(StringComparer.Ordinal);

        /// <summary>
        ///     A troop counts as put down only after this long with nothing on the cursor: the cursor's layer is drawn anew while A
        ///     is held to split a stack, and "Llevas Hendidor ezomita, 1" came back every two seconds (2026-12-12).
        /// </summary>
        private const int TroopPutDownMs = 1000;

        /// <summary>The troop on the cursor last said (portrait and count), to say a new one once.</summary>
        private string? troopHeldTold;

        /// <summary>When a slot read last found a troop on the cursor.</summary>
        private long troopHeldSeenAt = long.MinValue / 2;

        /// <summary>
        ///     "Llevas Hendidor ezomita, 7" on the first troop slot read after A picked a troop up; null otherwise. A on a troop
        ///     in the reserves puts it on the cursor, in a screen layer of its own (its portrait and count, live 2026-12-12), and
        ///     moves the focus to the formation's first slot: nothing said a troop was held (user 2026-12-12: "no me da feedback
        ///     al pulsar sobre algún soldado").
        /// </summary>
        private string? TroopHeldNews(in UiElementReader.ElementInfo slot, string label)
        {
            if (this.elements.ReadTextureKey(slot) is not { } frame || !ArtWords.Stem(frame).StartsWith(TroopFramePrefix, StringComparison.Ordinal))
            {
                return null;
            }

            this.LearnTroopName(slot, label);
            var held = this.HeldTroop(slot);
            var now = Environment.TickCount64;
            if (held is null)
            {
                this.troopHeldTold = now - this.troopHeldSeenAt >= TroopPutDownMs ? null : this.troopHeldTold;
                return null;
            }

            this.troopHeldSeenAt = now;
            if (held == this.troopHeldTold)
            {
                return null;
            }

            this.troopHeldTold = held;
            return Announcements.TroopHeld(held);
        }

        /// <summary>The name a slot shows for its portrait: the label without its count ("Hendidor ezomita, 7").</summary>
        private void LearnTroopName(in UiElementReader.ElementInfo slot, string label)
        {
            var comma = label.LastIndexOf(", ", StringComparison.Ordinal);
            if (comma <= 0 || this.TroopPortrait(slot, 1) is not { } portrait)
            {
                return;
            }

            this.troopNames[ArtWords.Stem(portrait.Key)] = label[..comma];
        }

        /// <summary>A troop portrait at most <paramref name="depth"/> levels under an element, with its texture key.</summary>
        private (UiElementReader.ElementInfo Info, string Key)? TroopPortrait(in UiElementReader.ElementInfo root, int depth, int budget = HeldTroopNodesPerLayer)
        {
            var queue = new Queue<(UiElementReader.ElementInfo Info, int Depth)>();
            queue.Enqueue((root, 0));
            while (queue.Count > 0 && budget-- > 0)
            {
                var (info, level) = queue.Dequeue();
                if (level > 0 && this.elements.ReadTextureKey(info) is { } key && key.Contains(TroopPortraitFolder, StringComparison.Ordinal))
                {
                    return (info, key);
                }

                if (level >= depth)
                {
                    continue;
                }

                foreach (var address in this.elements.ReadChildren(info))
                {
                    if (this.elements.TryReadElement(address, out var child) && child.IsVisibleFlag)
                    {
                        queue.Enqueue((child, level + 1));
                    }
                }
            }

            return null;
        }

        /// <summary>
        ///     The troop on the cursor ("Hendidor ezomita, 7"): a troop portrait in a screen layer other than the slot's own;
        ///     null when none is held.
        /// </summary>
        private string? HeldTroop(in UiElementReader.ElementInfo slot)
        {
            // The layers are the children of the root's second level: the slot's last ancestors are the root, the layers'
            // container and its own layer.
            var chain = this.elements.ReadAncestors(slot, 32);
            if (chain.Count < 3)
            {
                return null;
            }

            var (container, ownLayer) = (chain[^2], chain[^3].Address);
            foreach (var address in this.elements.ReadChildren(container))
            {
                if (address == ownLayer || !this.elements.TryReadElement(address, out var layer) || !layer.IsVisibleFlag ||
                    this.TroopPortrait(layer, HeldTroopDepth) is not { } portrait)
                {
                    continue;
                }

                var name = this.troopNames.TryGetValue(ArtWords.Stem(portrait.Key), out var known) ? known : ArtWords.Words(portrait.Key);
                var count = this.FindDescendantText(portrait.Info, 1, null).Trim();
                return count.Length > 0 ? $"{name}, {count}" : name;
            }

            return null;
        }
    }
}
