namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The Cosmetics panel of <see cref="UiSemantics"/>: what a slot holds and the owned cosmetics' tiles, named by their art.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>A slot or a tile sits this many levels under its container at most (dump 2026-12-03: 2 and 7).</summary>
        private const int CosmeticHops = 10;

        /// <summary>The icon that draws a cosmetic is this deep under its slot or tile.</summary>
        private const int CosmeticArtDepth = 2;

        public enum CosmeticSpot
        {
            Slot,
            Tile,
        }

        /// <summary>Whether a control is a Cosmetics slot or a tile of the owned list; null for anything else.</summary>
        private CosmeticSpot? CosmeticPlace(in UiElementReader.ElementInfo info)
        {
            if (!info.HasFlagBit(GameLayout.Element.InteractiveFlagBit))
            {
                return null;
            }

            foreach (var ancestor in this.elements.ReadAncestors(info, CosmeticHops))
            {
                if (ancestor.Name == GameLayout.InGameUi.CosmeticSlotsName)
                {
                    return CosmeticSpot.Slot;
                }

                if (ancestor.Name == GameLayout.InGameUi.CosmeticListName)
                {
                    return CosmeticSpot.Tile;
                }
            }

            return null;
        }

        /// <summary>
        ///     A slot says what it holds after its kind ("Efecto para arma, Llamas eternas"), or "vacío"; a tile is the
        ///     cosmetic, its marks ("En uso, Equipado") and its place in the list.
        /// </summary>
        private (string Label, string Value, string Position) WithCosmetic(in UiElementReader.ElementInfo info, CosmeticSpot spot, string label, string value, string position)
        {
            var name = this.CosmeticArtName(info);
            if (spot == CosmeticSpot.Slot)
            {
                // The tooltip, once up, titles a filled slot with the cosmetic itself ("Mascota Perro fantasma").
                return name == null ? (label, Announcements.Empty, position)
                    : name.StartsWith(label, StringComparison.CurrentCultureIgnoreCase) ? (name, string.Empty, position)
                    : (label, name, position);
            }

            var marks = string.Join(", ", this.VisibleTexts(info, CosmeticArtDepth + 1));
            return (name ?? label, name == null ? value : marks, this.TilePosition(info) is { Length: > 0 } place ? place : position);
        }

        /// <summary>The cosmetic an icon under the control draws, by its art (catalog/cosmetic-art.json); null for none.</summary>
        private string? CosmeticArtName(in UiElementReader.ElementInfo info)
        {
            var queue = new Queue<(UiElementReader.ElementInfo Node, int Depth)>();
            queue.Enqueue((info, 0));
            while (queue.Count > 0)
            {
                var (node, depth) = queue.Dequeue();
                if (this.CosmeticTextureKey(node) is { } key && CosmeticIcons.FromTextureKey(key) is { Length: > 0 } name)
                {
                    return name;
                }

                if (depth >= CosmeticArtDepth)
                {
                    continue;
                }

                foreach (var child in this.elements.ReadChildren(node))
                {
                    if (this.elements.TryReadElement(child, out var element) && element.IsVisibleFlag)
                    {
                        queue.Enqueue((element, depth + 1));
                    }
                }
            }

            return null;
        }

        private string? CosmeticTextureKey(in UiElementReader.ElementInfo node) =>
            this.elements.ReadTextureKey(node) ??
            (this.reader.TryRead<IntPtr>(node.Address + GameLayout.Image.CosmeticTextureOffset, out var texture) ? this.elements.ReadTextureKey(texture) : null);

        private List<string> VisibleTexts(in UiElementReader.ElementInfo info, int depth)
        {
            var texts = new List<string>();
            foreach (var child in this.elements.ReadChildren(info))
            {
                if (!this.elements.TryReadElement(child, out var element) || !element.IsVisibleFlag)
                {
                    continue;
                }

                if (this.elements.TryReadSpokenText(child, out var text) && text.Trim().Length > 0)
                {
                    texts.Add(text.Trim());
                }
                else if (depth > 1)
                {
                    texts.AddRange(this.VisibleTexts(element, depth - 1));
                }
            }

            return texts;
        }

        /// <summary>"1 de 2": the tile among the list's tiles.</summary>
        private string TilePosition(in UiElementReader.ElementInfo tile)
        {
            if (!this.elements.TryReadElement(tile.Raw.ParentPtr, out var row))
            {
                return string.Empty;
            }

            var tiles = this.elements.ReadChildren(row)
                .Where(child => this.elements.TryReadElement(child, out var element) && element.IsVisibleFlag && element.HasFlagBit(GameLayout.Element.InteractiveFlagBit))
                .ToList();
            var index = tiles.IndexOf(tile.Address);
            return index < 0 ? string.Empty : Announcements.ListPosition(index + 1, tiles.Count);
        }

        /// <summary>The free cursor on a tile of the owned cosmetics while the game keeps the list focused: the tile is told.</summary>
        public bool CosmeticTileOverList(IntPtr focused, IntPtr hovered) =>
            this.elements.TryReadElement(focused, out var list) && list.Name == GameLayout.InGameUi.CosmeticListName &&
            this.elements.TryReadElement(hovered, out var tile) && this.CosmeticPlace(tile) == CosmeticSpot.Tile;
    }
}
