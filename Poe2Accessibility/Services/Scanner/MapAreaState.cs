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
    }
}
