namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameOffsets.Natives;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>The treasuries of the Conquerors battlefields: listed by their minimap mark, which has no body (<see cref="Treasuries"/>).</summary>
    public sealed partial class EntityCatalog
    {
        /// <summary>Where an entity the game does not draw stands, in world units; null when it cannot be told (set by the plugin).</summary>
        public Func<Entity, Vector2?> PlaceOfUndrawn { get; set; } = _ => null;

        /// <summary>The treasury that has no place to list it at, said in the log once.</summary>
        private (string Instance, uint Id) unplacedTreasury;

        /// <summary>
        ///     Lists a treasury while the minimap shows it, as far as the game holds its mark (177 cells is the farthest seen). It
        ///     stands at its door while that is known shut: the mark is inside the room, and the ground nearest to it can be behind the building.
        ///     Not held to its icon's reach as the other marks are: the game hides it until revealed, and its key was won beyond that reach (docs/research/minimap.md).
        /// </summary>
        /// <param name="loaded">The shut treasury doors the game holds now, seen or not.</param>
        private void ListTreasury(Entity mark, IReadOnlyList<ScanEntry> loaded, Dictionary<uint, ScanEntry> found, StdTuple3D<float> player, float worldPerCell)
        {
            if (!mark.TryGetComponent<MinimapIcon>(out var icon))
            {
                return;
            }

            byte? hidden = this.memory.TryRead<byte>(icon.Address + GameLayout.MinimapIconRow.ComponentHiddenOffset, out var flag) ? flag : null;
            if (!Treasuries.IsShown(icon.IconName ?? string.Empty, hidden))
            {
                this.remembered.Remove(mark.Id); // not revealed yet, or its key was used
                return;
            }

            // The battlefield's own name for it ("Treasure Hutch"), else the icon's ("Treasury Vault").
            var name = this.landmarks.MarkName(mark.Path ?? string.Empty);
            name = name.Length > 0 ? name : MinimapIconLabel.Of(this.memory, this.elements, icon);
            if (name.Length == 0 || this.PlaceOfUndrawn(mark) is not { } inside)
            {
                if (this.unplacedTreasury != (this.instance, mark.Id))
                {
                    this.unplacedTreasury = (this.instance, mark.Id);
                    this.log.Info($"Treasury on the minimap, not listed yet: {mark.Path}, {(name.Length == 0 ? "no name" : "its place not found")}");
                }

                return;
            }

            var door = Treasuries.DoorOf(inside, loaded.Concat(this.remembered.Values), worldPerCell);
            var entry = new ScanEntry(mark.Id, ScanCategory.PointsOfInterest, name, door?.WorldX ?? inside.X, door?.WorldY ?? inside.Y, door?.WorldZ ?? player.Z, MinimapMarks.LandmarkKind);
            if (this.sighted.Add(mark.Id))
            {
                var away = Vector2.Distance(new Vector2(player.X, player.Y), inside) / worldPerCell;
                this.log.Info($"Treasury on the minimap: {mark.Path}, {away:F0} cells away, {(door == null ? "its door not met yet" : "at its shut door")}");
            }

            found[mark.Id] = entry;
            this.remembered[mark.Id] = entry;
        }
    }
}
