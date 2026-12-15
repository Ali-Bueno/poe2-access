namespace Poe2Accessibility.Services
{
    using System.Numerics;

    /// <summary>What the scanner keeps of a thing once the game stops listing it (<see cref="EntityCatalog"/>), and when it takes it for gone. Pure.</summary>
    public static class Remembering
    {
        /// <summary>The game keeps things awake within this of the player (world units): one remembered nearer and not listed is gone.</summary>
        public const float AwakeWorld = 1000f;

        /// <summary>
        ///     How long after arriving the game may still be filling its list of things around (entities stream in): what is
        ///     remembered near the player is not taken for gone before then.
        /// </summary>
        private const long ArrivalSettleMs = 5000;

        /// <summary>
        ///     A named object or league device seen is kept when the player walks off, as the minimap keeps it: shrines, levers,
        ///     altars were listed only while the game held them awake, so a quick return far from them forgot them (the owner,
        ///     2026-12-15: "al salir de un área y volver rápido el escáner se olvida de los puntos de interés ya descubiertos").
        /// </summary>
        public static bool KeptWhenAway(ScanEntry entry) =>
            entry.Category is ScanCategory.Objects or ScanCategory.Encounters && entry.Name.Length > 0 && !entry.Timed && !Changes(entry);

        /// <summary>
        ///     A door, a barrier or a way that opens may do so out of sight (a quest's gate after its boss): only the game's own
        ///     listing says whether it still stands, so it is never kept from memory.
        /// </summary>
        private static bool Changes(ScanEntry entry) =>
            entry.Sound is ClosedDoors.Kind or CueSynth.BarrierSound || entry.Kind is ClosedDoors.Kind or OpenedWays.Kind;

        /// <summary>
        ///     A remembered thing that may go (opened, used, picked up, a character gone on) is gone when the player stands near
        ///     its place and the game no longer lists it, once the list has had time to fill after arriving.
        /// </summary>
        public static bool GoneFromItsPlace(ScanEntry landmark, Vector2 here, long sinceBoundMs) =>
            sinceBoundMs >= ArrivalSettleMs &&
            (landmark.CanVanish || landmark.Category == ScanCategory.Npcs || Treasuries.IsDoorEntry(landmark) || KeptWhenAway(landmark)) &&
            Vector2.Distance(here, new Vector2(landmark.WorldX, landmark.WorldY)) < AwakeWorld;
    }
}
