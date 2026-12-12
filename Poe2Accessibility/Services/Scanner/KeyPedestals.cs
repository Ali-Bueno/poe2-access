namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     Stone altars that take a quest item: the game's own `KeyPedestal` objects (Jiquani's Machinarium's four for Small
    ///     Soul Cores, `Metadata/Terrain/Gallows/Act3/3_6_1/Objects/KeyPedestal_*`; the Molten Vault's for Frost Cores,
    ///     `…/3_9/Objects/KeyPedestal_02`). The Molten Vault's quest names neither the core nor the altar ("Despeja la Cámara
    ///     fundida"), so the altar went unheard with the core in hand (the owner, 2026-11-19). A used one leaves play. Pure.
    /// </summary>
    public static class KeyPedestals
    {
        /// <summary>A scanner entry's kind for the place of the very item carried (<see cref="Takers"/>, <see cref="TakesCarried"/>).</summary>
        public const string HeldKind = "held_item_place";

        /// <summary>
        ///     How near (world units) such a place is said aloud, once: 110 grid cells of 250/23 units, the radius in which the
        ///     Knight's Grave lights a beam over itself for whoever carries the sword (the ControlZone of its .ot file).
        /// </summary>
        public const float NewsWorld = 110f * 250f / 23f;

        private const string PathPart = "/KeyPedestal";

        /// <summary>
        ///     Objects of another name that the game lets the player target only with the quest item in hand (the Targetable
        ///     block's <c>required_quest_flag</c>, "…Held", in their .ot files): the Knight's Grave for the Knight's Sword, whose
        ///     quest is on no tracker and whose grave has no icon of its own, so nothing listed it until it was on screen (user
        ///     `oasis1701`, 2026-12-12); the Infested Barrens' stone altar for the Vaal crystal.
        /// </summary>
        private static readonly string[] Takers =
        {
            "Metadata/Terrain/Gallows/Act1/1_7/Objects/KnightGraveSword",
            "Metadata/Terrain/Gallows/Act3/3_2_1/Objects/WaterwaysUnlockControl",
        };

        /// <summary>An object that takes a quest item; it counts and sounds as the quest's while the player carries one.</summary>
        public static bool Is(string path) => TakesItsOwn(path) || path.Contains(PathPart, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        ///     An object in play only for its own quest item, so that one listed means that item is carried. Not a `KeyPedestal`:
        ///     the player can target it with any item or none, and a league's own quest item is carried all along.
        /// </summary>
        public static bool TakesItsOwn(string path) => Takers.Contains(path, StringComparer.OrdinalIgnoreCase);

        /// <summary>Whether an entry is the place of the item carried.</summary>
        public static bool IsPlace(ScanEntry entry) => entry.Kind == HeldKind && entry.QuestMarked;

        /// <summary>
        ///     Whether a place met before stays listed though the game no longer holds it: past the game's range, while a quest
        ///     item is carried. Objects are not remembered otherwise, and the Knight's Grave was gone some 25 steps on.
        /// </summary>
        public static bool IsKept(ScanEntry entry, bool loaded, bool carrying) => IsPlace(entry) && !loaded && carrying;

        /// <summary>Whether to say the place aloud at this distance (world units).</summary>
        public static bool IsNews(ScanEntry entry, float distance) => IsPlace(entry) && distance <= NewsWorld;

        /// <summary>
        ///     What a lost player is led toward among the quest's targets: the tracker's before an item's place, which stays
        ///     listed across the area and may be a side errand.
        /// </summary>
        public static ScanEntry? FirstGoal(IReadOnlyList<ScanEntry> targets) => targets.FirstOrDefault(target => !IsPlace(target)) ?? targets.FirstOrDefault();

        /// <summary>
        ///     An object the game names after a quest item the player carries ("Colocar corazón sacrificial" with the
        ///     Corazón sacrificial in the bag, Aggorat): where that item is used.
        /// </summary>
        public static bool TakesCarried(string name, IEnumerable<string> carried) =>
            name.Length > 0 && carried.Any(item => item.Length > 0 && !string.Equals(item, name, StringComparison.OrdinalIgnoreCase) &&
                                                   name.Contains(item, StringComparison.OrdinalIgnoreCase));
    }
}
