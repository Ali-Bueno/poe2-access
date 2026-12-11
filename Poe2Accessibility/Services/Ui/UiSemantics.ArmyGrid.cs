namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Numerics;
    using GameReader.Plugin;

    /// <summary>The Conquerors' army grid for <see cref="UiSemantics"/>: a slot said by its row, as the window numbers them.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>
        ///     The army window's slot grid draws its rows' numerals ("I", "II") and the empty slots' silhouettes (an axe in row
        ///     I, a bow in row II) in its own background picture, not as elements (2026-12-11): the grid's art is the only mark.
        /// </summary>
        private const string ArmyGridArt = "compositionbg";

        /// <summary>
        ///     A troop slot of the Conquerors' army by its row and its place in that row ("fila 1, 3 de 4"), as a sighted player
        ///     reads the grid's numerals; empty for any other control.
        /// </summary>
        private string ArmyRowPlace(in UiElementReader.ElementInfo slot)
        {
            if (!this.elements.TryReadElement(slot.Raw.ParentPtr, out var grid) || this.elements.ReadTextureKey(grid) is not { } art ||
                ArtWords.Stem(art) != ArmyGridArt)
            {
                return string.Empty;
            }

            var rects = new List<(Vector2 Position, Vector2 Size)>();
            var index = -1;
            foreach (var address in this.elements.ReadChildren(grid))
            {
                if (!this.elements.TryReadElement(address, out var child) || !child.IsVisibleFlag || child.Raw.Vtable != slot.Raw.Vtable)
                {
                    continue;
                }

                if (this.LayoutRect(address) is not { } rect)
                {
                    return string.Empty;
                }

                index = address == slot.Address ? rects.Count : index;
                rects.Add(rect);
            }

            return GridPlace(rects, index) is { } place ? Announcements.ArmyRowPlace(place.Row + 1, place.Column + 1, place.Width) : string.Empty;
        }
    }
}
