namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The world map's pictures: what a thing within an area is, whether it is done, and whether an area was entered.</summary>
    public static class MapContentTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(APictureTellsItsKindAndWhetherItIsDone), APictureTellsItsKindAndWhetherItIsDone),
            (nameof(AThingIsSaidWithItsState), AThingIsSaidWithItsState),
            (nameof(AnAreasThingsAreSaidByTheirState), AnAreasThingsAreSaidByTheirState),
            (nameof(AnAreaStateNeedsFlagsThatAgree), AnAreaStateNeedsFlagsThatAgree),
            (nameof(APinsStateIsReadFromItsOwnBytes), APinsStateIsReadFromItsOwnBytes),
            (nameof(BytesThatAreNoStateTellNothing), BytesThatAreNoStateTellNothing),
            (nameof(APopupWhoseWordsChangedIsHeard), APopupWhoseWordsChangedIsHeard),
            (nameof(BehindAStopAreTheAreasNoTownLeadsTo), BehindAStopAreTheAreasNoTownLeadsTo),
            (nameof(WhatIsLeftIsSaidWithWhatItIs), WhatIsLeftIsSaidWithWhatItIs),
        };

        // The Spires of Deshar's map on opening said "Pending: Locust Master of Lelag Leng", and the player asked whether
        // the quest still wanted something there: the popup's "Rare Monster Encounter" was left out (2026-12-17).
        private static void WhatIsLeftIsSaidWithWhatItIs()
        {
            Localization.Set("en", new());
            static string Kind(string picture) => picture switch
            {
                "WorldMapContentRareMonster" => "Rare Monster Encounter", "WorldMapContentBoss" => "Boss Encounter", _ => string.Empty,
            };
            var (pending, done) = MapContentIcons.ByState(new[]
            {
                ("Locust Master of Lelag Leng", "WorldMapContentRareMonster"),
                ("Sisters of Garukhan", "WorldMapContentShrineDone"),
                ("Tor Gul, the Defiler", "WorldMapContentBossDone"),
                ("Rare Monster Encounter", "WorldMapContentRareMonster"),
            }, Kind);
            Equal("Locust Master of Lelag Leng, a Rare Monster Encounter", string.Join(" | ", pending), "left: with its kind; the legend's own word is no thing");
            Equal("Sisters of Garukhan | Tor Gul, the Defiler", string.Join(" | ", done), "done: by name, in map order");
        }

        private static void APictureTellsItsKindAndWhetherItIsDone()
        {
            const string Folder = "Art/Textures/Interface/2D/2DArt/UIImages/InGame/WorldMap/";
            Equal(("WorldMapContentBoss", true), MapContentIcons.Read(Folder + "WorldMapContentBossDone.dds|0,0,64,64|0")!.Value, "a slain boss");
            Equal(("WorldMapContentRareMonster", false), MapContentIcons.Read(Folder + "WorldMapContentRareMonster.dds|0,0,64,64|0")!.Value, "a rare monster left");
            Equal(("WorldMapContentTreasureMapFragments2", true), MapContentIcons.Read("Act4/WorldMapContentTreasureMapFragments2Done")!.Value, "a MapPins icon");
            Equal(("WorldMapFarmlandRune", true), MapContentIcons.Read(Folder + "Act1/WorldMapFarmlandRuneDone.dds|0,0,99,99|0")!.Value, "a runestone");
            Equal(("WorldMapContentGoddessOfJusticeRightActive", true), MapContentIcons.Read("Act4/WorldMapContentGoddessOfJusticeRightActive")!.Value, "a chosen scale");
            Equal(("WorldMapContentGoddessOfJustice", false), MapContentIcons.Read("Act4/WorldMapContentGoddessOfJustice")!.Value, "no scale chosen");
            Equal(true, MapContentIcons.Read(Folder + "4K/WorldMapInfoBg.dds|0,0,9,9|0") == null, "a frame");
            Equal(true, MapContentIcons.Read("Act4/WorldMapBorder_clouds_compass") == null, "the map's border");
            Equal(true, MapContentIcons.Read(string.Empty) == null, "no icon");
        }

        private static void AThingIsSaidWithItsState()
        {
            try
            {
                Localization.Detect("es");
                static string Kind(string picture) => picture == "WorldMapContentRareMonster" ? "Encuentro de monstruo raro" : string.Empty;
                Equal("Azote de los cielos, completado", MapContentIcons.Describe("Azote de los cielos", "WorldMapContentBossDone", Kind), "done");
                Equal("Cangrejo muerto, Encuentro de monstruo raro, pendiente", MapContentIcons.Describe("Cangrejo muerto", "WorldMapContentRareMonster", Kind), "left");
                Equal("Trozo de mapa rasgado, pendiente", MapContentIcons.Describe("Trozo de mapa rasgado", "Act4/WorldMapContentTreasureMapFragments1", Kind), "no word for the picture");
                Equal("Encuentro de monstruo raro", MapContentIcons.Describe("Encuentro de monstruo raro", "WorldMapContentRareMonster", Kind), "the map's legend");
                Equal("Kingsmarch", MapContentIcons.Describe("Kingsmarch", "Art/Other.dds|", Kind), "no such picture");
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static void BehindAStopAreTheAreasNoTownLeadsTo()
        {
            var connections = new Dictionary<string, string[]>
            {
                ["town"] = new[] { "keth", "deshar" },
                ["keth"] = new[] { "town", "lost city" },
                ["lost city"] = new[] { "keth", "shrines" },
                ["shrines"] = new[] { "lost city", "deshar" },
                ["deshar"] = new[] { "town", "spires" },
            };
            var catalog = new QuestGoalCatalog(new Dictionary<string, Dictionary<string, string[]>>(), connections);
            var towns = new HashSet<string> { "town" };
            Equal("lost city, shrines", string.Join(", ", catalog.Behind("keth", towns)), "behind Keth");
            Equal("spires", string.Join(", ", catalog.Behind("deshar", towns)), "behind Deshar");
            Equal(0, catalog.Behind("nowhere", towns).Count, "an unknown area");
        }

        // The popups a player quoted, whose state came after each name, over and over (2026-12-12).
        private static void AnAreasThingsAreSaidByTheirState()
        {
            Localization.Set("en", new());
            static string Kind(string picture) => picture switch { "WorldMapContentRareMonster" => "Rare Monster Encounter", "WorldMapContentBoss" => "Boss Encounter", _ => string.Empty };
            static Models.ScreenText Thing(long at, string name, string art) =>
                ScreenFixtures.Text(at, MapContentIcons.Describe(name, art, Kind)) with { MapThing = MapContentIcons.Thing(name, art, Kind) };

            Equal("Ogham Farmlands. Monster level: 12. Pending: Una's Hut. Crop Circle, a Rare Monster Encounter", ScreenNarrator.Describe(new[]
            {
                ScreenFixtures.Text(1, "Ogham Farmlands"), ScreenFixtures.Text(2, "Monster level: 12"),
                Thing(3, "Una's Hut", "WorldMapContentQuest"), Thing(4, "Crop Circle", "WorldMapContentRareMonster"),
            }), "what is left");
            Equal("Tomb of the Consort. Pending: Embattled Trove. Completed: Asinia, the Praetor's Consort. Forgotten Riches. Travel, A", ScreenNarrator.Describe(new[]
            {
                ScreenFixtures.Text(1, "Tomb of the Consort"), Thing(2, "Asinia, the Praetor's Consort", "WorldMapContentBossDone"), Thing(3, "Embattled Trove", "WorldMapContentChest"),
                Thing(4, "Forgotten Riches", "WorldMapContentChestDone"), ScreenFixtures.Text(5, "Travel") with { Button = "A" },
            }), "both, what is left first whatever order the map draws");
            Equal("Count Geonor, an Act Boss Encounter", Announcements.MapThingKind("Count Geonor", "Act Boss Encounter"), "the one kind that takes \"an\"");
            Equal(null, MapContentIcons.Thing("Boss Encounter", "WorldMapContentBoss", Kind), "the map's legend is no thing");
        }

        private static void AnAreaStateNeedsFlagsThatAgree()
        {
            Equal(MapAreaState.Unknown, MapAreaStates.Of(1, 0, 0), "never entered");
            Equal(MapAreaState.Visited, MapAreaStates.Of(1, 1, 0), "entered");
            Equal(MapAreaState.Waypoint, MapAreaStates.Of(1, 1, 1), "its waypoint active");
            Equal(MapAreaState.None, MapAreaStates.Of(0, 0, 0), "a hidden pin");
            Equal(MapAreaState.None, MapAreaStates.Of(0, 1, 1), "entered and hidden");
            Equal(MapAreaState.None, MapAreaStates.Of(1, 7, 0), "no flags");
        }

        // The pins of Act 1 as 1.0 kept them (docs/research/evidence/map-pin-state-2026-12-12.txt).
        private static void APinsStateIsReadFromItsOwnBytes()
        {
            var town = MapPinState.Read(Convert.FromHexString("0101000001000100"));
            Equal(MapAreaState.Waypoint, town?.Area, "Clearfell Encampment");
            Equal(false, town?.OnTravelMap, "the waypoint's map is no travel map");
            Equal(MapAreaState.Waypoint, MapPinState.Read(Convert.FromHexString("0101010000000100"))?.Area, "Hunting Grounds, marked for a quest");
            Equal(MapAreaState.Unknown, MapPinState.Read(Convert.FromHexString("0100010000000000"))?.Area, "Ogham Village, marked and never entered");
            Equal(MapAreaState.Visited, MapPinState.Read(Convert.FromHexString("0101000000000000"))?.Area, "an area without a waypoint");
            Equal(true, MapPinState.Read(Convert.FromHexString("0101000000000103"))?.OnTravelMap, "a stop of the ship's map");
            Equal(true, MapPinState.Read(Convert.FromHexString("0101000000010100"))?.Ghost, "the last waypoint used");
        }

        // The tomb after its boss, as the popup was read at 14:29 on 2026-12-12 and cut off by the old words 434 ms later.
        private static void APopupWhoseWordsChangedIsHeard()
        {
            const string Popup = "Tomb of the Consort. With Asinia's second death, the cycle of vengeance is finally ended. Pending: Embattled Trove";
            var tomb = new MapPinWords("Tomb of the Consort", "A time of plague stacked bodies ten high. Now, they roam.", "With Asinia's second death, the cycle of vengeance is finally ended.");
            Equal(true, tomb.Heard(start => Popup.Contains(start, StringComparison.Ordinal)), "the changed words were read");
            Equal(true, tomb.Heard(start => "Tomb of the Consort. A time of plague stacked bodies ten high. Now, they roam.".Contains(start, StringComparison.Ordinal)), "or the first ones");
            Equal(false, tomb.Heard(start => "Tomb of the Consort".Contains(start, StringComparison.Ordinal)), "its name alone is no popup");
            Equal("With Asinia's second death, the cycle of vengeance is finally ended.", tomb.Shown(text => Popup.Contains(text, StringComparison.Ordinal)), "what the popup shows is said");
            Equal("A time of plague stacked bodies ten high. Now, they roam.", tomb.Shown(_ => false), "not seen there, nothing new is claimed");

            var village = new MapPinWords("Threatened Village", string.Empty, string.Empty);
            Equal(true, village.Heard(start => start == "Threatened Village"), "a pin without words is known by its name");
            Equal(false, new MapPinWords(string.Empty, string.Empty, string.Empty).Any, "a decoration");
            Equal("One line and another", new MapPinWords("Pin", "One line\r\nand another", string.Empty).Shown(_ => true), "line breaks are spaces");
        }

        private static void BytesThatAreNoStateTellNothing()
        {
            // What the mod read 8 bytes short on 1.0: the pin's place, whose last byte was taken for a travel map's, so a village
            // never entered was said "Visited" and no waypoint was told (2026-12-12).
            Equal(null, MapPinState.Read(Convert.FromHexString("11559A4472BC6344")), "Ogham Village's place on the map");
            Equal(null, MapPinState.Read(Convert.FromHexString("A12DDB441930AA43")), "the town's");
            Equal(null, MapPinState.Read(new byte[MapPinState.Length]), "a shown pin is known");
            Equal(null, MapPinState.Read(Convert.FromHexString("01010000010001")), "cut short");
        }
    }
}
