namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;

    /// <summary>The world map's quest marks: the nearest active waypoint over the map's connections, and what is said of a mark.</summary>
    public static class QuestMarkTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheWaypointNextDoorIsOneExitAway), TheWaypointNextDoorIsOneExitAway),
            (nameof(AMarkWithItsOwnWaypointNeedsNoOther), AMarkWithItsOwnWaypointNeedsNoOther),
            (nameof(WaypointsAsNearAreAllNamed), WaypointsAsNearAreAllNamed),
            (nameof(AFartherWaypointCountsItsExits), AFartherWaypointCountsItsExits),
            (nameof(NoWaypointWithinReachIsNone), NoWaypointWithinReachIsNone),
            (nameof(ALoopOfAreasEndsTheWalk), ALoopOfAreasEndsTheWalk),
            (nameof(AMarkedPlaceSaysTheClosestTeleport), AMarkedPlaceSaysTheClosestTeleport),
            (nameof(AWayNotReadClaimsNoWaypoint), AWayNotReadClaimsNoWaypoint),
            (nameof(AMarkedPinSaysItHasAQuestMarker), AMarkedPinSaysItHasAQuestMarker),
            (nameof(AQuestOfTheListSaysWhereItIsMarked), AQuestOfTheListSaysWhereItIsMarked),
            (nameof(ACaravanStopIsAPinOfTheTownUnderAnotherName), ACaravanStopIsAPinOfTheTownUnderAnotherName),
            (nameof(ADesertStopIsMarkedOnlyWhereAStepNamesIt), ADesertStopIsMarkedOnlyWhereAStepNamesIt),
            (nameof(EveryPinOfAMarkedAreaKeepsItsMark), EveryPinOfAMarkedAreaKeepsItsMark),
            (nameof(AnAreaPinListsItsAreaWhateverItsId), AnAreaPinListsItsAreaWhateverItsId),
            (nameof(AnAreaCarriesTheMarkOfTheStopOverIt), AnAreaCarriesTheMarkOfTheStopOverIt),
            (nameof(AMissionUnderTheCursorIsTheOneItsPopupNames), AMissionUnderTheCursorIsTheOneItsPopupNames),
            (nameof(AMissionWaitsForAFreshPopupAtSettleTime), AMissionWaitsForAFreshPopupAtSettleTime),
            (nameof(AnAreaSaysTheAreasItConnectsTo), AnAreaSaysTheAreasItConnectsTo),
            (nameof(ConnectionsKeepTheTablesOrderOnce), ConnectionsKeepTheTablesOrderOnce),
            (nameof(AnAreasPinOnAnotherLayerStandsForIt), AnAreasPinOnAnotherLayerStandsForIt),
        };

        // On The Venom Crypts' underground view (2026-12-19) the cursor and the player's own pin were G3_4_Underground, keyed to
        // G3_4 without listing it, so the Crypts named no connection there; its things and missions still say none.
        private static void AnAreasPinOnAnotherLayerStandsForIt()
        {
            Expect(true, MapAreaStates.StandsForArea(ownPin: true, keyed: true, thing: false, stop: false), "its own pin");
            Expect(true, MapAreaStates.StandsForArea(ownPin: false, keyed: true, thing: false, stop: false), "its underground pin");
            Expect(false, MapAreaStates.StandsForArea(ownPin: false, keyed: true, thing: true, stop: false), "a thing within it (G3_2_1_ExplorerCamp)");
            Expect(false, MapAreaStates.StandsForArea(ownPin: false, keyed: false, thing: false, stop: false), "a mission, with no area key");
            Expect(false, MapAreaStates.StandsForArea(ownPin: false, keyed: true, thing: false, stop: true), "a caravan stop over the town's area");
        }

        // Jungle Ruins on the Act 3 map (2026-12-19): the town, Infested Barrens, The Matlan Waterways and The Venom Crypts, each a
        // pin the map draws, the names alone (the user: "just connected and the names").
        private static void AnAreaSaysTheAreasItConnectsTo()
        {
            Expect("Connected to: Ziggurat Encampment, Infested Barrens, The Matlan Waterways and The Venom Crypts",
                Announcements.ConnectedTo(new[] { "Ziggurat Encampment", "Infested Barrens", "The Matlan Waterways", "The Venom Crypts" }), "four");
            Expect("Connected to: Jungle Ruins and The Azak Bog", Announcements.ConnectedTo(new[] { "Jungle Ruins", "The Azak Bog" }), "two");
            Expect("Connected to: Jungle Ruins", Announcements.ConnectedTo(new[] { "Jungle Ruins" }), "one");
            Expect(string.Empty, Announcements.ConnectedTo(Array.Empty<string>()), "none: nothing said");
        }

        private static void ConnectionsKeepTheTablesOrderOnce()
        {
            var names = new Dictionary<int, string> { [1] = "Jungle Ruins", [2] = "Ziggurat Encampment", [3] = "Infested Barrens", [4] = string.Empty, [5] = "Infested Barrens" };
            Expect("Ziggurat Encampment|Infested Barrens", string.Join("|", MapConnections.Names(1, new[] { 2, 1, 3, 2, 4, 5 }, id => names[id])),
                "the area itself, a repeat, an empty name and a second row of one name left out");
            Expect(0, MapConnections.Names(1, null, id => names[id]).Count, "a list that did not read");
            Expect(0, MapConnections.Names(1, new[] { 1 }, id => names[id]).Count, "only itself");

            // The tables write some names apart only by case ("El acorazado" and "El Acorazado", UiSemantics.SameName).
            var spelled = new Dictionary<int, string> { [1] = "Jungle Ruins", [2] = "Ziggurat Encampment", [3] = "Infested Barrens", [6] = "Jungle ruins", [7] = "infested barrens" };
            Expect("Ziggurat Encampment|Infested Barrens", string.Join("|", MapConnections.Names(1, new[] { 2, 6, 3, 7 }, id => spelled[id])),
                "another row named as the area itself, and a name written apart only by case, left out");
        }

        private static void AMissionWaitsForAFreshPopupAtSettleTime()
        {
            var poll = new MissionPopupPoll();
            var start = DateTime.UnixEpoch;
            Expect(true, poll.Due(start), "first look");
            Expect(true, poll.Due(start.AddMilliseconds(250)), "second look");
            Expect(true, poll.Due(start.AddMilliseconds(500)), "last look before settling");
            Expect(false, poll.Due(start.AddMilliseconds(700)), "do not settle from the previous look");
            Expect(true, poll.Due(start.AddMilliseconds(750)), "check the current popup");
        }

        // With the cursor on Fortified Gate (1.0, live 2026-12-17) the canvas kept no hovered pin, so nothing was said after a
        // mission's popup, its quest marker included. The popup's title is the mission pin's own name.
        private static void AMissionUnderTheCursorIsTheOneItsPopupNames()
        {
            var missions = new[] { ((IntPtr)276, "Fortified Gate"), ((IntPtr)272, "Bandit Caravan"), ((IntPtr)275, "Serpent Clan Stronghold") };
            Expect((IntPtr?)276, MapPinPopups.ByTitle(missions, "Fortified Gate"), "the mission its popup names");
            Expect(null, MapPinPopups.ByTitle(missions, null), "no popup shown");
            Expect(null, MapPinPopups.ByTitle(missions, "Keth"), "a popup of no mission");
            Expect(null, MapPinPopups.ByTitle(new[] { ((IntPtr)1, "Camp"), ((IntPtr)2, "Camp") }, "Camp"), "two missions of one name: neither");
            Expect((IntPtr?)276, MapPinPopups.ByTitle(new[] { ((IntPtr)276, "Fortified Gate"), ((IntPtr)276, "Fortified Gate") }, "Fortified Gate"), "one pin met twice");
        }

        // The Act 2 map (1.0, live 2026-12-17) draws the caravan's stops dimmed, each over the area it travels to, and the
        // game's mark over the Trial's stop sits right on the Trial; the cursor lands on the area, never on the stop.
        private static void AnAreaCarriesTheMarkOfTheStopOverIt()
        {
            var trial = new QuestMark(new[] { "Ascent to Power" }, "Trial of the Sekhemas", MapAreaState.None, (IntPtr)151, Array.Empty<string>(), QuestMark.NotKnown) { Stop = true };
            var gates = new QuestMark(new[] { "The Trail of Corruption" }, "Traitor's Passage", MapAreaState.None, (IntPtr)145, Array.Empty<string>(), QuestMark.NotKnown) { Stop = true };
            var passage = new QuestMark(new[] { "The Well of Souls" }, "Lightless Passage", MapAreaState.Waypoint, (IntPtr)204, Array.Empty<string>(), 0);
            var marks = new[] { trial, gates, passage };
            string? On(IntPtr key, bool stop, params string[] names) => QuestMarkPlaces.MarkOn(marks, key, stop, names) is { } mark ? string.Join(", ", mark.Quests) : null;

            Expect("Ascent to Power", On((IntPtr)13, false, "Trial of the Sekhemas", "Trial of the Sekhemas"), "the Trial's own area pin");
            Expect("The Trail of Corruption", On((IntPtr)2, false, "traitor's passage", "Traitor's Passage"), "a name the tables write in other capitals");
            Expect("Ascent to Power", On((IntPtr)151, true, "Trial of the Sekhemas"), "the stop itself, on the desert map");
            Expect("The Well of Souls", On((IntPtr)204, false, "Lightless Passage", "Lightless Passage"), "an area's own mark");
            Expect(null, On((IntPtr)139, true, "Vastiri Outskirts"), "a stop no quest names");
            Expect(null, On((IntPtr)1, false, "Vastiri Outskirts", "Vastiri Outskirts"), "an area under no marked stop");

            var both = new[] { trial, passage with { Key = (IntPtr)13, Place = "Trial of the Sekhemas" } };
            Expect("The Well of Souls, Ascent to Power", QuestMarkPlaces.MarkOn(both, (IntPtr)13, false, new[] { "Trial of the Sekhemas" }) is { } mark ? string.Join(", ", mark.Quests) : null,
                "the area's own quests, then its stop's");
        }

        // Lightless Passage (1.0, live 2026-12-17): its pin is G2_Abyss_Intro, its area Abyss_Intro, so no pin carries the
        // area's Id. The game marked it for "The Well of Souls" and the mod said nothing, as it took only a pin of the area's
        // Id for the area's own; the pin's row lists the area it stands for, as every pin of an area's Id does (the 1.0 tables).
        private static void AnAreaPinListsItsAreaWhateverItsId()
        {
            Expect(true, MapAreaStates.IsAreaPin("G2_Abyss_Intro", "Abyss_Intro", keyed: true, listsArea: true), "Lightless Passage");
            Expect(true, MapAreaStates.IsAreaPin("G5_Town", "G5_town", keyed: true, listsArea: true), "Act 5's town, its Id in other capitals");
            Expect(true, MapAreaStates.IsAreaPin("G1_15", "G1_15", keyed: true, listsArea: true), "an area's own pin");
            Expect(true, MapAreaStates.IsAreaPin("G1_15", "G1_15", keyed: true, listsArea: false), "an area's Id alone, as the mod read it before");
            Expect(true, MapAreaStates.IsAreaPin("G1_1", "G1_1", keyed: false, listsArea: true), "The Riverbank, its area only in the list");
            Expect(false, MapAreaStates.IsAreaPin("G2_Abyss_Intro_Underground", "Abyss_Intro", keyed: true, listsArea: false), "its underground twin");
            Expect(false, MapAreaStates.IsAreaPin("G2_town_marker_titans", "G2_town", keyed: true, listsArea: false), "a caravan stop");
            Expect(false, MapAreaStates.IsAreaPin("G2_Conquerors_Quest_Recruit16", "G2_1", keyed: true, listsArea: false), "a recruit in Vastiri Outskirts");

            // A mission's pin has no area key and its area comes from the list, which therefore always names it: Fortified
            // Gate (G2_Conquerors_Quest_Mission5, list Conquerors_FaridunGates). Its state is not told, as a mission won stays
            // "never entered".
            Expect(false, MapAreaStates.IsAreaPin("G2_Conquerors_Quest_Mission5", "Conquerors_FaridunGates", keyed: false, listsArea: true), "a mission");
            Expect(false, MapAreaStates.IsAreaPin(string.Empty, string.Empty, keyed: false, listsArea: false), "Ids that did not read");
        }

        /// <summary>The quests' marks as their keys and quests ("G1_15: The Mad Wolf of Ogham | …").</summary>
        private static string Marks(IEnumerable<(string Key, bool Stop, IReadOnlyList<string> Quests)> marks) =>
            string.Join(" | ", marks.Select(mark => $"{mark.Key}: {string.Join(", ", mark.Quests)}"));

        private static void ACaravanStopIsAPinOfTheTownUnderAnotherName()
        {
            Expect(true, QuestMarkPlaces.IsStop("Valley of the Titans", "The Ardura Caravan", areaIsTown: true), "G2_town_marker_titans");
            Expect(false, QuestMarkPlaces.IsStop("The Ardura Caravan", "The Ardura Caravan", areaIsTown: true), "the town's own pin");
            Expect(false, QuestMarkPlaces.IsStop("the ardura caravan", "The Ardura Caravan", areaIsTown: true), "the town under other capitals");
            Expect(false, QuestMarkPlaces.IsStop("Ogham Manor", "Ogham Manor", areaIsTown: false), "an area's own pin");
            Expect(false, QuestMarkPlaces.IsStop("Isle of Kin", "Kingsmarch", areaIsTown: false), "a ship's marker names its own island's area");
            Expect(false, QuestMarkPlaces.IsStop(string.Empty, "The Ardura Caravan", areaIsTown: true), "a pin without a name");
        }

        // The desert map as the 1.0 tables have it (2026-12-17): the caravan's eleven stops are pins of its own area, G2_town.
        // "A Crown of Stone" (PryTheFlameRuby, order 9) names the Valley of the Titans' stop, "Ascent to Power" (order 11) the
        // Trial's. The game's popup named each quest on its own stop alone, and every stop was said "Quest marker here" with
        // both quests. Later, with The Trail of Corruption on Traitor's Passage's stop, the game's mark byte and a screenshot
        // showed marks over those two stops and no other.
        private static void ADesertStopIsMarkedOnlyWhereAStepNamesIt()
        {
            static (string, string, bool) Stop(string quest, string pin) => (quest, QuestMarkPlaces.KeyOf(pin, "G2_town", stop: true), true);
            var marks = QuestMarkPlaces.Group(new[] { Stop("A Crown of Stone", "G2_town_marker_titans"), Stop("Ascent to Power", "G2_town_marker_ascendancy") }, _ => true);
            Expect("G2_town_marker_titans: A Crown of Stone | G2_town_marker_ascendancy: Ascent to Power", Marks(marks), "one mark on each stop a step names");

            string? MarkOn(string pin) => marks.Where(mark => mark.Key == QuestMarkPlaces.KeyOf(pin, "G2_town", stop: true)).Select(mark => string.Join(", ", mark.Quests)).FirstOrDefault();
            Expect(null, MarkOn("G2_town_marker0"), "Vastiri Outskirts, named by no step");
            Expect(null, MarkOn("G2_town_marker_keth"), "Keth, named by no step");
            Expect("A Crown of Stone", MarkOn("G2_town_marker_titans"), "Valley of the Titans");
            Expect("Ascent to Power", MarkOn("G2_town_marker_ascendancy"), "Trial of the Sekhemas");

            var hidden = QuestMarkPlaces.Group(new[] { Stop("A Crown of Stone", "G2_town_marker_titans") }, key => key != "G2_town_marker_titans");
            Expect(string.Empty, Marks(hidden), "a stop the map does not draw has no mark");
        }

        // Act 1 as measured live (2026-11-27): the step names MapPins G1_15 and the game marks all four pins of the area,
        // the one drawn among them included. An area's mark stays the area's.
        private static void EveryPinOfAMarkedAreaKeepsItsMark()
        {
            var marks = QuestMarkPlaces.Group(new[]
            {
                ("The Mad Wolf of Ogham", QuestMarkPlaces.KeyOf("G1_15", "G1_15", stop: false), false),
                ("Treacherous Ground", QuestMarkPlaces.KeyOf("G1_15_IronCount", "G1_15", stop: false), false),
                ("The Mad Wolf of Ogham", QuestMarkPlaces.KeyOf("G1_15_Candlemass", "G1_15", stop: false), false),
            }, _ => true);
            Expect("G1_15: The Mad Wolf of Ogham, Treacherous Ground", Marks(marks), "one mark on the area, each quest once");
            Expect("G1_15", QuestMarkPlaces.KeyOf("G1_15_Underground", "G1_15", stop: false), "another pin of the area finds it");
        }

        // Act 1's west as the live map had it (2026-11-27): Ogham Manor's one exit is the Ramparts, whose waypoint is active.
        private static readonly Dictionary<string, string[]> Act1 = new()
        {
            ["G1_15"] = new[] { "G1_14" },
            ["G1_14"] = new[] { "G1_13_2", "G1_15" },
            ["G1_13_2"] = new[] { "G1_13_1", "G1_14" },
            ["G1_13_1"] = new[] { "G1_11", "G1_13_2" },
            ["G1_11"] = new[] { "G1_13_1" },
        };

        private static IEnumerable<string> Next(string area) => Act1.TryGetValue(area, out var next) ? next : Array.Empty<string>();

        private static void Expect<T>(T expected, T actual, string what) => Check.Expect(expected, actual, what);

        private static void TheWaypointNextDoorIsOneExitAway()
        {
            var (steps, goals) = QuestMarkRoutes.Nearest("G1_15", Next, area => area is "G1_14" or "G1_13_2");
            Expect(1, steps, "exits");
            Expect("G1_14", string.Join(",", goals), "waypoints");
        }

        private static void AMarkWithItsOwnWaypointNeedsNoOther()
        {
            var (steps, goals) = QuestMarkRoutes.Nearest("G1_14", Next, area => area is "G1_14" or "G1_13_2");
            Expect(0, steps, "exits");
            Expect("G1_14", string.Join(",", goals), "its own");
        }

        private static void WaypointsAsNearAreAllNamed()
        {
            var (steps, goals) = QuestMarkRoutes.Nearest("G1_14", Next, area => area is "G1_15" or "G1_13_2");
            Expect(1, steps, "exits");
            Expect("G1_13_2,G1_15", string.Join(",", goals), "both, in the order found");
        }

        private static void AFartherWaypointCountsItsExits()
        {
            var (steps, goals) = QuestMarkRoutes.Nearest("G1_15", Next, area => area == "G1_13_1");
            Expect(3, steps, "exits");
            Expect("G1_13_1", string.Join(",", goals), "waypoint");
        }

        private static void NoWaypointWithinReachIsNone()
        {
            var (steps, goals) = QuestMarkRoutes.Nearest("G1_15", Next, _ => false);
            Expect(-1, steps, "exits");
            Expect(0, goals.Count, "waypoints");
        }

        private static void ALoopOfAreasEndsTheWalk()
        {
            var loop = new Dictionary<int, int[]> { [1] = new[] { 2 }, [2] = new[] { 3 }, [3] = new[] { 1 } };
            var (steps, _) = QuestMarkRoutes.Nearest(1, area => loop[area], _ => false);
            Expect(-1, steps, "a loop with no waypoint");

            // A line of areas, each leading to the next: the walk reaches as far as it says and no further.
            IEnumerable<int> Line(int area) => new[] { area + 1 };
            var (reached, ends) = QuestMarkRoutes.Nearest(0, Line, area => area == QuestMarkRoutes.MaxSteps);
            Expect(QuestMarkRoutes.MaxSteps, reached, "a waypoint at the walk's last step is found");
            Expect(1, ends.Count, "that one");
            var (beyond, none) = QuestMarkRoutes.Nearest(0, Line, area => area == QuestMarkRoutes.MaxSteps + 1);
            Expect(QuestMark.NoneNear, beyond, "one step further is out of reach");
            Expect(0, none.Count, "and not named");
        }

        private static QuestMark Manor(IReadOnlyList<string> waypoints, int steps, MapAreaState state = MapAreaState.Unknown) =>
            new(new[] { "The Mad Wolf of Ogham" }, "Ogham Manor", state, IntPtr.Zero, waypoints, steps);

        private static void AMarkedPlaceSaysTheClosestTeleport()
        {
            Expect("Closest teleport: The Manor Ramparts, one area away", Announcements.ClosestTeleport(Manor(new[] { "The Manor Ramparts" }, 1)), "next door");
            Expect("Closest teleport: The Manor Ramparts or Ogham Village, 2 areas away", Announcements.ClosestTeleport(Manor(new[] { "The Manor Ramparts", "Ogham Village" }, 2)), "two as near");
            Expect("No active waypoint near it", Announcements.ClosestTeleport(Manor(Array.Empty<string>(), QuestMark.NoneNear)), "none near");
            Expect(string.Empty, Announcements.ClosestTeleport(Manor(Array.Empty<string>(), 0, MapAreaState.Waypoint)), "its own waypoint: its state says so");
        }

        // Connections that did not read, a travel map or a mission: nothing is said of waypoints, rather than "none near".
        private static void AWayNotReadClaimsNoWaypoint() =>
            Expect(string.Empty, Announcements.ClosestTeleport(Manor(Array.Empty<string>(), QuestMark.NotKnown)), "not known");

        private static void AMarkedPinSaysItHasAQuestMarker()
        {
            Expect("Quest marker here", Announcements.QuestMarkerHere(Array.Empty<string>()), "its popup named the quest");
            Expect("Quest marker here: Finding the Forge", Announcements.QuestMarkerHere(new[] { "Finding the Forge" }), "a quest the popup left out");
        }

        private static void AQuestOfTheListSaysWhereItIsMarked() =>
            Expect("marked on Ogham Manor and The Manor Ramparts", Announcements.QuestMarkedOn(new[] { "Ogham Manor", "The Manor Ramparts" }), "list");
    }
}
