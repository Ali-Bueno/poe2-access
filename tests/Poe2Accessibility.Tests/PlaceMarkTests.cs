namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     The minimap marks that have no body (secret places, boss rooms, a temple's rooms) and what they make of the radar
    ///     table's notes: the Dryadic Ritual of the Hunting Grounds, whose note's tile stood three times (user `oasis1701`, 2026-12-12).
    /// </summary>
    public static class PlaceMarkTests
    {
        private const string Act1 = "Metadata/Terrain/Gallows/Act1/";
        private const float CellWorld = 250f / 23f;
        private const int Tile = 23;

        /// <summary>Where the three hollows' first pieces stood that day, the real one first, and the game's mark (grid cells).</summary>
        private static readonly Vector2[] HollowCorners = { new(483, 345), new(621, 621), new(1035, 897) };
        private static readonly Vector2 Mark = new(517.5f, 386.5f);

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AMarkWithNoBodyIsToldByItsFile), AMarkWithNoBodyIsToldByItsFile),
            (nameof(ALitAndASpentIconAreOneMark), ALitAndASpentIconAreOneMark),
            (nameof(AMarkIsListedAsTheMinimapDrawsIt), AMarkIsListedAsTheMinimapDrawsIt),
            (nameof(TheMarkTellsWhichHollowIsTheRitual), TheMarkTellsWhichHollowIsTheRitual),
            (nameof(AHollowWithNoMarkNearIsEmpty), AHollowWithNoMarkNearIsEmpty),
            (nameof(WhatWasFoundOutOutlivesARestart), WhatWasFoundOutOutlivesARestart),
            (nameof(OneArenaIsNotListedTwice), OneArenaIsNotListedTwice),
            (nameof(AMarkIsNamedGround), AMarkIsNamedGround),
            (nameof(AMarkIsTheQuestsOnlyByItsWholeName), AMarkIsTheQuestsOnlyByItsWholeName),
            (nameof(TheRadarTableKnowsItsMarks), TheRadarTableKnowsItsMarks),
            (nameof(ADevelopersNoteIsNoName), ADevelopersNoteIsNoName),
        };

        /// <summary>Files of the 331 the game has (Poe2UiExtract cat-all MinimapIcon, 2026-12-12), one or more of each group.</summary>
        private static void AMarkWithNoBodyIsToldByItsFile()
        {
            foreach (var path in new[]
                     {
                         Act1 + "1_11/Objects/SecretRoomMinimapIcon", Act1 + "1_13_1/Objects/SecretRoomMinimapIcon2", Act1 + "1_5/Objects/CampMinimapIcon",
                         "Metadata/Terrain/Gallows/Act2/2_4_2/Objects/SecretRoomMinimapIconBeetle", "Metadata/Terrain/Gallows/Act5/5_16/Objects/ChestMinimapIcon_01",
                         "Metadata/Monsters/Crowbell/Objects/BossRoomMinimapIcon", "Metadata/Terrain/Gallows/Act4/4_3_1/Objects/SharkBossRoomMinimapIcon",
                         "Metadata/Terrain/Gallows/Leagues/Conquerors/Battlefields/Act1_Village/Objects/ArenaMinimapIcon",
                         "Metadata/Terrain/Gallows/Leagues/Incursion/Objects/MinimapIcons/AlchemyRoomT2MinimapIcon",
                     })
            {
                Equal(true, MinimapMarks.IsMarkObject(path), path);
            }

            Equal(false, MinimapMarks.IsMarkObject("Metadata/Terrain/Gallows/Leagues/Conquerors/Battlefields/Act1_Village/Objects/TreasuryMinimapIcon"),
                  "a treasury leads to its door and is listed on its own");
            Equal(false, MinimapMarks.IsMarkObject(Act1 + "1_11/Objects/Henge/MiddleMarker"), "a marker of the fight's, not the minimap's");
            Equal(false, MinimapMarks.IsMarkObject("Metadata/Terrain/Gallows/Leagues/Incursion/Objects/MinimapIcons/Lever"), "the folder's name says nothing");
        }

        private static void ALitAndASpentIconAreOneMark()
        {
            foreach (var icon in new[] { "HuntingGroundsSecretActive", "HuntingGroundsSecretInactive" })
            {
                Equal("HuntingGroundsSecret", MinimapMarks.MarkKey(icon), icon);
            }

            Equal("TitanGrottoEntrance", MinimapMarks.MarkKey("TitanGrottoEntranceInActive"), "as the table spells one of them");
            Equal("Waypoint", MinimapMarks.MarkKey("Waypoint"), "an icon with no pair");
        }

        private static void AMarkIsListedAsTheMinimapDrawsIt()
        {
            const string ritual = Act1 + "1_11/Objects/SecretRoomMinimapIcon";
            const string arena = "Metadata/Monsters/Crowbell/Objects/BossRoomMinimapIcon";
            Equal((MinimapMarks.LandmarkKind, "Dryadic Ritual", false), MinimapMarks.MarkShown(ritual, "HuntingGroundsSecretActive", "Dryadic Ritual", 0), "lit");
            Equal(null, MinimapMarks.MarkShown(ritual, "HuntingGroundsSecretInactive", "Dryadic Ritual", 0), "its gem taken: nothing left to find");
            Equal(null, MinimapMarks.MarkShown(ritual, "HuntingGroundsSecretActive", "Dryadic Ritual", 1), "hidden until the game shows it (Act 4's waterfall)");
            Equal(null, MinimapMarks.MarkShown(ritual, "HuntingGroundsSecretActive", "Dryadic Ritual", null), "the hidden byte unread: not told rather than guessed");
            Equal(null, MinimapMarks.MarkShown(ritual, "ConquerorsEncounter", string.Empty, 0), "no label: the minimap names nothing");
            Equal((MinimapMarks.BossRoomKind, "The Hunt Stone", false), MinimapMarks.MarkShown(arena, "CrowbellActive", "The Hunt Stone", 0), "a boss's arena");
            Equal((MinimapMarks.BossRoomKind, "The Hunt Stone", true), MinimapMarks.MarkShown(arena, "CrowbellInactive", "The Hunt Stone", 0), "and once its boss is dead");
        }

        /// <summary>The guide led to the second hollow and "arrived" where nothing stood, the ritual 300 cells away.</summary>
        private static void TheMarkTellsWhichHollowIsTheRitual()
        {
            var hollows = Hollows();
            Equal(3, hollows.Length, "the note's tile stands three times");
            Equal(true, Vector2.Distance(hollows[0], Mark) <= Tile + 1, $"the real one is marked near its middle ({hollows[0]})");

            Equal(true, PlaceNotes.IsTold(hollows, new[] { Mark }), "the mark stands at one of them: it is the ritual, and the note's places go");
            Equal(false, PlaceNotes.IsTold(hollows, Array.Empty<Vector2>()), "no mark met yet: any of them may be it");
            Equal(false, PlaceNotes.IsTold(new[] { hollows[2] }, new[] { Mark }), "a mark of the same icon elsewhere is another place's (the Titans' three Ancient Seals)");

            Equal(true, PlaceNotes.IsInDoubt(3, 0), "three, none looked at");
            Equal(true, PlaceNotes.IsInDoubt(3, 1), "two left");
            Equal(false, PlaceNotes.IsInDoubt(3, 2), "the one left is it");
            Equal(false, PlaceNotes.IsInDoubt(1, 0), "a tile that stands once is the place");
        }

        private static void AHollowWithNoMarkNearIsEmpty()
        {
            var hollows = Hollows();
            Equal(true, PlaceNotes.IsEmpty(hollows[1], new Vector2(660, 660), false), "by it, and the game holds no such mark");
            Equal(false, PlaceNotes.IsEmpty(hollows[1], new Vector2(660, 660), true), "the mark is loaded, its place not known yet");
            Equal(false, PlaceNotes.IsEmpty(hollows[1], new Vector2(506, 436), false), "too far to tell: the game may not have sent it");
        }

        /// <summary>The ritual done and a copy looked at: the mod started again, far from both, must not offer the three hollows anew.</summary>
        private static void WhatWasFoundOutOutlivesARestart()
        {
            const string label = "Dryadic Ritual (Support gem)";
            var hollows = Hollows();
            var done = new ScanEntry(110, ScanCategory.PointsOfInterest, label, Mark.X * CellWorld, Mark.Y * CellWorld, 0, PlaceNotes.DoneKind);
            var empty = new ScanEntry(0x80000501, ScanCategory.PointsOfInterest, label, hollows[1].X * CellWorld, hollows[1].Y * CellWorld, 0, PlaceNotes.EmptyKind);
            var directory = Path.Join(Path.GetTempPath(), "poe2access-marks-" + Guid.NewGuid().ToString("N"));
            try
            {
                var log = new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false);
                new AreaMemory(directory, log).Keep("ABC", new AreaMemory.Snapshot(5, Array.Empty<byte>(), "Camp", new() { [done.Id] = done, [empty.Id] = empty }, new(), new()));
                var back = new AreaMemory(directory, log).Recall("ABC", 5)!.Remembered;
                Equal(true, PlaceNotes.IsKnowledge(back[done.Id]) && PlaceNotes.IsKnowledge(back[empty.Id]), "both known again, and neither listed");
                var marks = PlaceNotes.MarksOf(back.Values, label, CellWorld);
                Equal(1, marks.Count, "the copy is no mark");
                Equal(true, PlaceNotes.IsTold(hollows, marks.ConvertAll(mark => mark.Cell)), "the done ritual still stands for all three");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }

            var lit = done with { Kind = MinimapMarks.LandmarkKind };
            Equal(false, PlaceNotes.IsKnowledge(lit), "one still to do is listed");
            Equal(1, PlaceNotes.MarksOf(new[] { lit, lit with { Name = "Crop Circle" } }, label, CellWorld).Count, "and stands for its own note only");
        }

        private static void OneArenaIsNotListedTwice()
        {
            var tile = Room(0x80000001, "Crowbell Arena", 966, 276);
            Equal(true, MinimapMarks.IsSameArena(tile, Room(7, "The Hunt Stone", 1000, 320), 2, 2, CellWorld), "beside it, whatever each is called");
            Equal(true, MinimapMarks.IsSameArena(tile, Room(7, "The Hunt Stone", 1150, 276), 1, 1, CellWorld), "the area's one arena and one mark, across a wide arena");
            Equal(false, MinimapMarks.IsSameArena(tile, Room(7, "The Hunt Stone", 1150, 276), 2, 1, CellWorld), "with another arena there it may be that one's");
            Equal(false, MinimapMarks.IsSameArena(tile, Room(7, "The Hunt Stone", 1541, 276), 1, 1, CellWorld), "the length of the map away");
            Equal(true, MinimapMarks.IsSameArena(tile, Room(7, "crowbell arena", 1541, 276), 2, 2, CellWorld), "the same name is the same arena");
            Equal(false, MinimapMarks.IsSameArena(tile with { Subject = string.Empty }, Room(7, string.Empty, 1541, 276), 2, 2, CellWorld), "two without a name are not the same for that");
        }

        private static void AMarkIsNamedGround()
        {
            var mark = new ScanEntry(110, ScanCategory.PointsOfInterest, "Dryadic Ritual", 0, 0, 0, MinimapMarks.LandmarkKind);
            Equal(true, mark.IsNamedGround, "it takes the note's place for hints, checkpoints and dead ends");
            Equal(false, (mark with { Kind = MinimapMarks.BossRoomKind }).IsNamedGround, "an arena is told apart, as it was");
        }

        /// <summary>As the radar table's notes and the boss rooms: a proper noun in common does not make a place the quest's.</summary>
        private static void AMarkIsTheQuestsOnlyByItsWholeName()
        {
            bool IsQuests(ScanEntry mark, string objective) => QuestMatcher.Targets(new[] { mark }, new[] { objective }).Count > 0;
            var sisters = new ScanEntry(110, ScanCategory.PointsOfInterest, "Sisters of Garukhan (10% Lightning Res)", 0, 0, 0, MinimapMarks.LandmarkKind, Subject: "Sisters of Garukhan");
            Equal(false, IsQuests(sisters, "Follow the winds of Garukhan to the summit"), "a name they share is not the place");
            Equal(true, IsQuests(sisters, "Pray to the Sisters of Garukhan"), "its whole name is, the reward's note aside");
        }

        private static void TheRadarTableKnowsItsMarks()
        {
            if (RadarLabelTests.CatalogDirectory() is not { } catalog)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return;
            }

            Localization.Detect("en");
            var table = LandmarkTable.Load(new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false), Path.Join(catalog, "landmarks.json"), Path.Join(catalog, "important_tgt_files.txt"));
            Equal(true, table.MarksNamed("Dryadic Ritual (Support gem)").Contains("HuntingGroundsSecret"), "the note's name is the icon's, its reward aside");
            Equal(true, table.MarksNamed("Sisters of Garukhan (10% Lightning Res)").Contains("SacredSpiresShrineLandmark"), "in any act");
            Equal(0, table.MarksNamed("Ogham Farmlands Or Deadend").Count, "a note no icon is named after");
            Equal("Dryadic Ritual (Support gem)", table.NoteOfMark("G1_11", "HuntingGroundsSecret"), "the mark keeps the note's word of the reward");
            Equal(string.Empty, table.NoteOfMark("G1_7", "HuntingGroundsSecret"), "another area's table has none");
            Localization.Detect("es");
            Equal(table.Localize("Dryadic Ritual (Support gem)"), table.NoteOfMark("G1_11", "HuntingGroundsSecret"), "in the player's language");
            Localization.Detect("en");
        }

        /// <summary>The ritual's stones were said as "[DNT-UNUSED] Avian Sigel - The Pale One"; some monsters of 1.0 carry such a note too.</summary>
        private static void ADevelopersNoteIsNoName()
        {
            Equal(true, GameNotes.IsNote("[DNT-UNUSED] Avian Sigel - The Pale One"), "a stone the game never names");
            Equal("Raised Husk", GameNotes.WithoutNote("[DNT] Raised Husk"), "a monster keeps its name");
            Equal("Random Map", GameNotes.WithoutNote("DNT-UNUSED Random Map"), "without brackets");
            Equal("Cultivated Grove", GameNotes.WithoutNote("Cultivated Grove"), "any other name as it is");
            Equal("[DNT]", GameNotes.WithoutNote("[DNT]"), "a note alone: nothing to keep");
        }

        /// <summary>The hollows as the radar table's own row places them.</summary>
        private static Vector2[] Hollows()
        {
            var tiles = new Dictionary<string, List<Vector2>>();
            for (var x = 0; x < 3; x++)
            {
                for (var y = 0; y < 3; y++)
                {
                    var spots = new List<Vector2>();
                    foreach (var corner in HollowCorners)
                    {
                        spots.Add(corner + new Vector2(x * Tile, y * Tile));
                    }

                    tiles[$"Metadata/Terrain/Woods/Features_Cairns/GrassHole_01.tdtx:{x}-y:{y}"] = spots;
                }
            }

            var row = "Metadata/Terrain/Woods/Features_Cairns/GrassHole_01";
            if (RadarLabelTests.CatalogDirectory() is { } catalog)
            {
                row = RadarLabelTests.Rows(catalog).Find(entry => entry.Area == "G1_11" && entry.Key.Contains("GrassHole", StringComparison.Ordinal)).Key;
            }

            return TilePlaces.Centres(tiles, row, 2 * Tile);
        }

        private static ScanEntry Room(uint id, string subject, float cellX, float cellY) =>
            new(id, ScanCategory.PointsOfInterest, "Boss room: " + subject, cellX * CellWorld, cellY * CellWorld, 0, MinimapMarks.BossRoomKind, Subject: subject);
    }
}
