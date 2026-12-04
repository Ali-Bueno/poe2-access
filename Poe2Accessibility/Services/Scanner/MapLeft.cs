namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using GameReader.RemoteEnums;

    /// <summary>
    ///     What is still to do among the things the player has found in the area, as the minimap marks them: rare and unique
    ///     monsters alive, strongboxes not opened, shrines not taken. Pure.
    /// </summary>
    public static class MapLeft
    {
        public static (int Rares, int Uniques, int Strongboxes, int Shrines) Count(IEnumerable<ScanEntry> entries)
        {
            var (rares, uniques, strongboxes, shrines) = (0, 0, 0, 0);
            foreach (var entry in entries)
            {
                if (entry.Category == ScanCategory.Enemies)
                {
                    rares += entry.Rank == Rarity.Rare ? 1 : 0;
                    uniques += entry.Rank == Rarity.Unique ? 1 : 0;
                }
                else if (entry.Category == ScanCategory.Chests && !entry.Dimmed)
                {
                    strongboxes += entry.Strongbox ? 1 : 0;
                    shrines += entry.Kind == ShrineKind ? 1 : 0;
                }
            }

            return (rares, uniques, strongboxes, shrines);
        }

        public static string Describe(IEnumerable<ScanEntry> entries)
        {
            var (rares, uniques, strongboxes, shrines) = Count(entries);
            return Announcements.MapLeft(rares, uniques, strongboxes, shrines);
        }

        /// <summary>The scanner's kind for a shrine (<see cref="EntityCatalog"/>).</summary>
        public const string ShrineKind = "shrine";
    }
}
