namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;
    using GameReader.Plugin;

    /// <summary>The Conquerors' army grids for <see cref="UiSemantics"/>: a slot said by its row, as the window numbers them.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>
        ///     The player's grid (the army window and a mission's formation) draws its rows' numerals ("I", "II") and the empty
        ///     slots' silhouettes (an axe in row I, a bow in row II) in its own background picture, not as elements (2026-12-11):
        ///     the grid's art is the only mark.
        /// </summary>
        private const string ArmyGridArt = "compositionbg";

        /// <summary>
        ///     The enemy's grid in a mission's window (`CompositionEnemyBg2x2.dds`, red slot frames, live 2026-12-12). Its rows
        ///     face the player's: the top row is its back (a Guard Archer stood there, its two Guard Swordsmen in the bottom row).
        /// </summary>
        private const string EnemyArmyGridArtPrefix = "compositionenemybg";

        /// <summary>
        ///     A troop slot of a Conquerors' army grid by its row and its place in that row ("fila delantera, 3 de 4"), as a
        ///     sighted player reads the grid's numerals; empty for any other control. The enemy's hidden slots count, so a troop
        ///     keeps the column it is drawn in.
        /// </summary>
        private string ArmyRowPlace(in UiElementReader.ElementInfo slot)
        {
            if (!this.elements.TryReadElement(slot.Raw.ParentPtr, out var grid) || this.elements.ReadTextureKey(grid) is not { } art)
            {
                return string.Empty;
            }

            var stem = ArtWords.Stem(art);
            var enemy = stem.StartsWith(EnemyArmyGridArtPrefix, StringComparison.Ordinal);
            if (!enemy && stem != ArmyGridArt)
            {
                return string.Empty;
            }

            var rects = new List<(Vector2 Position, Vector2 Size)>();
            var index = -1;
            foreach (var address in this.elements.ReadChildren(grid))
            {
                if (!this.elements.TryReadElement(address, out var child) || (!enemy && !child.IsVisibleFlag) || child.Raw.Vtable != slot.Raw.Vtable)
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

            if (GridPlace(rects, index) is not { } place)
            {
                return string.Empty;
            }

            var front = enemy ? place.Row > 0 : place.Row == 0;
            return Announcements.ArmyRowPlace(front, enemy, place.Column + 1, place.Width);
        }
    }
}
