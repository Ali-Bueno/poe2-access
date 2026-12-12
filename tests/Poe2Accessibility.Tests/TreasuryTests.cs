namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The treasury of a Conquerors battlefield: its minimap mark, which has no body to list it by, and its locked door.</summary>
    public static class TreasuryTests
    {
        private const string Village = "Metadata/Terrain/Gallows/Leagues/Conquerors/Battlefields/Act1_Village/Objects/";
        private const string Shared = "Metadata/MiscellaneousObjects/Conquerors/";

        /// <summary>World units a grid cell measures, as the game reports it (250 / 23).</summary>
        private const float CellWorld = 250f / 23f;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheMarkAndTheDoorAreToldByTheirFiles), TheMarkAndTheDoorAreToldByTheirFiles),
            (nameof(AMarkIsListedOnlyWhileTheMinimapDrawsItLit), AMarkIsListedOnlyWhileTheMinimapDrawsItLit),
            (nameof(TheMarkLeadsToItsDoorWhileThatIsShut), TheMarkLeadsToItsDoorWhileThatIsShut),
            (nameof(AnOpenedDoorIsForgottenNearIt), AnOpenedDoorIsForgottenNearIt),
            (nameof(AWayThatEndsAtTheShutDoorAskedForIsWhole), AWayThatEndsAtTheShutDoorAskedForIsWhole),
        };

        private static void TheMarkAndTheDoorAreToldByTheirFiles()
        {
            Equal(true, Treasuries.IsMark(Village + "TreasuryMinimapIcon"), "the village's own mark");
            Equal(true, Treasuries.IsMark(Shared + "TreasuryRoomMinimapIcon"), "the shared one, which the prison uses");
            Equal(false, Treasuries.IsMark(Village + "ArenaMinimapIcon"), "the commander's arena is a boss room, listed as one");
            Equal(false, Treasuries.IsMark(Village + "TreasureDoor"), "a door is not the mark");

            foreach (var door in new[] { Village + "TreasureDoor", Shared + "TreasureDoorIndex1", Shared + "TreasureDoorIndex2",
                         "Metadata/Terrain/Gallows/Leagues/Conquerors/Castles/Ezomyte/Objects/EndgameTreasureDoor" })
            {
                Equal(true, Treasuries.IsDoor(door), door);
            }

            Equal(false, Treasuries.IsDoor("Metadata/MiscellaneousObjects/Door"), "any other door is not remembered");
            Equal(false, Treasuries.IsDoor(Village + "TreasuryMinimapIcon"), "nor is the mark a door");
        }

        /// <summary>Read live in the Corrupted Hamlet with the key in the bag: the Active icon, its hidden byte 0 (`oasis1701`, 2026-12-12).</summary>
        private static void AMarkIsListedOnlyWhileTheMinimapDrawsItLit()
        {
            Equal(true, Treasuries.IsShown("ConquerorsOghamPrisonTreasuryActive", 0), "lit and drawn: the key is there to use");
            Equal(false, Treasuries.IsShown("ConquerorsOghamPrisonTreasuryActive", 1), "hidden until the game reveals it: no sighted player knows it yet");
            Equal(false, Treasuries.IsShown("ConquerorsOghamPrisonTreasuryActive", null), "the hidden byte unread: not told rather than guessed");
            Equal(false, Treasuries.IsShown("ConquerorsOghamPrisonTreasuryInactive", 0), "its key used: nothing left to find by it");
            Equal(false, Treasuries.IsShown(string.Empty, 0), "no icon read");
        }

        /// <summary>
        ///     The mark stands inside the locked hut. The ground a walk reaches nearest to it was behind the hut, 120 cells from the
        ///     door (cells 1784,903 and 1679,851 on the grid saved there, 2026-12-12).
        /// </summary>
        private static void TheMarkLeadsToItsDoorWhileThatIsShut()
        {
            var mark = new Vector2(18745, 9734);
            var door = Entry(134, ScanCategory.Objects, "barrier", 1679, 851);
            var far = Entry(200, ScanCategory.Objects, "barrier", 900, 300);
            Equal(134u, Treasuries.DoorOf(mark, new[] { far, door }, CellWorld)?.Id, "the shut door of that room");
            Equal(null, Treasuries.DoorOf(mark, new[] { far }, CellWorld)?.Id, "a door across the map is another room's");
            Equal(null, Treasuries.DoorOf(mark, new[] { door with { Category = ScanCategory.Chests, Kind = "chest" } }, CellWorld)?.Id, "a chest is no door");
            Equal(null, Treasuries.DoorOf(mark, Array.Empty<ScanEntry>(), CellWorld)?.Id, "opened, or not met yet: the mark's own place");
            Equal(null, Treasuries.DoorOf(mark, new[] { door }, 0)?.Id, "no grid to measure by");
        }

        private static void AnOpenedDoorIsForgottenNearIt()
        {
            var door = Entry(134, ScanCategory.Objects, "barrier", 1679, 851);
            Equal(true, Treasuries.IsDoorEntry(door), "the door as the scanner lists it");
            Equal(false, Treasuries.IsDoorEntry(door with { Kind = MinimapMarks.LandmarkKind, Category = ScanCategory.PointsOfInterest }), "not the mark, which the game keeps loaded");
        }

        /// <summary>
        ///     "Treasury, 12 steps away, the way stops short" of a door the player stood ready to open: the route ended at cell
        ///     1677,849 beside the door at 1679,851 (`oasis1701`, 2026-12-12).
        /// </summary>
        private static void AWayThatEndsAtTheShutDoorAskedForIsWhole()
        {
            var doors = new ClosedDoors();
            var door = new Vector2(1679, 851);
            Equal(false, doors.EndsAt(new Vector2(1677, 849), door, CellWorld), "no door known there: the way does stop short");
            doors.Shut(134, new Vector3(door.X * CellWorld, door.Y * CellWorld, 0));
            Equal(true, doors.EndsAt(new Vector2(1677, 849), door, CellWorld), "the way ends at the door asked for");
            Equal(false, doors.EndsAt(new Vector2(1785, 893), door, CellWorld), "a way that ends behind the building does not reach it");
            Equal(false, doors.EndsAt(new Vector2(1677, 849), new Vector2(1684, 853), CellWorld), "a chest just behind the door is still cut off");

            // The guide searches on another thread: it asks whether the goal is a door before, and where the route ended after.
            Equal(true, doors.IsAt(door, CellWorld) && ClosedDoors.Beside(new Vector2(1677, 849), door), "the guide's two halves say the same");
            Equal(false, doors.IsAt(new Vector2(1684, 853), CellWorld), "what lies behind the door is not the door");
            Equal(false, ClosedDoors.Beside(new Vector2(1785, 893), door), "nor is behind the building beside it");
            doors.Forget(134);
            Equal(false, doors.EndsAt(new Vector2(1677, 849), door, CellWorld), "opened: nothing special about the place");
        }

        private static ScanEntry Entry(uint id, ScanCategory category, string kind, float cellX, float cellY) =>
            new(id, category, "Treasury", cellX * CellWorld, cellY * CellWorld, 0, kind);
    }
}
