namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>What the world map's picture of an area says of it.</summary>
    public enum MapAreaState
    {
        /// <summary>Nothing to say: no such pin, or its bytes do not read as flags.</summary>
        None,
        Unknown,
        Visited,
        Waypoint,

        /// <summary>Entered, its waypoint not told (a travel map).</summary>
        Entered,
    }

    /// <summary>What the map's pictures say of an area: its own name where the marker has another's, entered or not, the areas behind it never entered, what is left within it (both as they are said) and what is done.</summary>
    /// <param name="LastWaypoint">Whether the pin draws the player's ghost marker, which 0.5.5 added for the last waypoint used (UNSURE: docs/research/map-marks.md §1).</param>
    public sealed record MapAreaPictures(string RealName, MapAreaState State, IReadOnlyList<(string Name, string Line)> Unvisited,
        IReadOnlyList<(string Name, string Line)> Pending, IReadOnlyList<string> Done, bool LastWaypoint = false)
    {
        public static readonly MapAreaPictures Empty = new(string.Empty, MapAreaState.None, Array.Empty<(string, string)>(), Array.Empty<(string, string)>(), Array.Empty<string>());
    }

    /// <summary>
    ///     The eight bytes a pin keeps its state in, written together by the game (<see cref="GameLayout.MapPinRow.StateOffset"/>).
    ///     Read whole and only when they can be a shown pin's: read 8 bytes short on 1.0, the pin's place passed for a state
    ///     and every area on the map was said "Visited" (2026-12-12).
    /// </summary>
    public readonly record struct MapPinState(byte Known, byte Entered, byte Waypoint, bool Ghost, byte Page)
    {
        public const int Length = 8;

        private const int EnteredByte = 1;

        /// <summary>The player's ghost marker, LIKELY the last waypoint used (docs/research/map-marks.md §1).</summary>
        private const int GhostByte = 5;

        private const int WaypointByte = 6;

        /// <summary>The kind of page the pin is on, after seven flags.</summary>
        private const int PageByte = 7;

        /// <summary>A travel map's page (the ship's, the caravan's), where the flags say what can be travelled to; no kind is above it.</summary>
        private const byte TravelPage = 3;

        public bool OnTravelMap => this.Page == TravelPage;

        public MapAreaState Area => MapAreaStates.Of(this.Known, this.Entered, this.Waypoint);

        /// <summary>The state of a shown pin, null when the bytes cannot be one: seven flags, the first set, and a page's kind.</summary>
        public static MapPinState? Read(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length != Length || bytes[PageByte] > TravelPage || bytes[..PageByte].IndexOfAnyExceptInRange((byte)0, (byte)1) >= 0)
            {
                return null;
            }

            var state = new MapPinState(bytes[0], bytes[EnteredByte], bytes[WaypointByte], bytes[GhostByte] == 1, bytes[PageByte]);
            return state.Known == 1 || state.OnTravelMap ? state : null;
        }
    }

    /// <summary>The state of an area from its pin's bytes.</summary>
    public static class MapAreaStates
    {
        /// <summary>The bytes must be flags of a shown pin that agree: what is not known was never entered, and a hidden pin says nothing.</summary>
        public static MapAreaState Of(byte known, byte visited, byte waypoint) => (known, visited, waypoint) switch
        {
            (1, 0, 0 or 1) => MapAreaState.Unknown,
            (1, 1, 0) => MapAreaState.Visited,
            (1, 1, 1) => MapAreaState.Waypoint,
            _ => MapAreaState.None,
        };

        /// <summary>
        ///     Whether a pin is its area's own, the one whose bytes are the area's state: its Id is the area's, or its MapPins row
        ///     keys an area and also lists it among the areas it stands for (the list the game finds the player's own area in,
        ///     docs/research/map-marks.md §1). The 1.0 tables (2026-12-17): the 94 pins of an area's Id list it, and so do four
        ///     keyed under another Id, Lightless Passage (G2_Abyss_Intro, area Abyss_Intro), The Well of Souls, The Temple of Chaos
        ///     and Act 5's town (G5_Town, area G5_town). No caravan stop, recruit or thing within an area lists its area, and of
        ///     an area's other pins (G1_15_Underground) only G4_10_1 does, The Excavation's one pin. A mission has no area key and takes its area from the list,
        ///     so the list says nothing of it; its state stays untold, as a mission won stays "never entered".
        /// </summary>
        /// <param name="keyed">Whether the pin's row has an area key of its own.</param>
        /// <param name="listsArea">Whether the pin's row lists the area.</param>
        public static bool IsAreaPin(string pinId, string areaId, bool keyed, bool listsArea) => (keyed && listsArea) || (pinId.Length > 0 && pinId == areaId);

        /// <summary>
        ///     Whether a pin stands for its area as a place to go: its own pin, or another keyed to it that is no thing within it
        ///     and no caravan stop, which is the area's marker on another layer. On The Venom Crypts' underground view
        ///     (2026-12-19) the cursor and the player's own pin were G3_4_Underground, keyed to G3_4 without listing it.
        /// </summary>
        /// <param name="ownPin">Whether it is the area's own pin (<see cref="IsAreaPin"/>).</param>
        /// <param name="keyed">Whether the pin's area key is the area.</param>
        /// <param name="thing">Whether the pin draws a thing within the area (a content icon).</param>
        /// <param name="stop">Whether the pin is a stop of the caravan (<see cref="QuestMarkPlaces.IsStop"/>).</param>
        public static bool StandsForArea(bool ownPin, bool keyed, bool thing, bool stop) => ownPin || (keyed && !thing && !stop);
    }
}
