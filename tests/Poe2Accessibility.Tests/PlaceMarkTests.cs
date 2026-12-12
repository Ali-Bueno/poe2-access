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

        /// <summary>The game's mark and the three hollows as they stood that day, the real one first (grid cells).</summary>
        private static readonly Vector2 Mark = new(517.5f, 386.5f);
        private const string Hollow = "Metadata/Terrain/Woods/Features_Cairns/GrassHole_01";
        private static readonly Dictionary<string, List<Vector2>> Hollows = Pieces(Hollow, 3, new(483, 345), new(621, 621), new(1035, 897));

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AMarkWithNoBodyIsToldByItsFile), AMarkWithNoBodyIsToldByItsFile),
            (nameof(ALitAndASpentIconAreOneMark), ALitAndASpentIconAreOneMark),
            (nameof(AMarkIsListedAsTheMinimapDrawsIt), AMarkIsListedAsTheMinimapDrawsIt),
            (nameof(TheMarkSpeaksForTheNotesOnItsPlace), TheMarkSpeaksForTheNotesOnItsPlace),
            (nameof(ADonePlaceStaysOutAfterARestart), ADonePlaceStaysOutAfterARestart),
            (nameof(AWonAltarStandsOnItsSitesTile), AWonAltarStandsOnItsSitesTile),
            (nameof(OnlyPlacesTheGameMarksWaitForIt), OnlyPlacesTheGameMarksWaitForIt),
            (nameof(OneArenaIsNotListedTwice), OneArenaIsNotListedTwice),
            (nameof(AnArenaStandsWhereTheGameMarksIt), AnArenaStandsWhereTheGameMarksIt),
            (nameof(TheCrowbellsRoomIsWhereItWaits), TheCrowbellsRoomIsWhereItWaits),
            (nameof(ASecretOnAnArenasTileIsNoBossRoom), ASecretOnAnArenasTileIsNoBossRoom),
            (nameof(AMarkIsDrawnWithinItsIconsReach), AMarkIsDrawnWithinItsIconsReach),
            (nameof(AFarMarkIsKnownAndNotListed), AFarMarkIsKnownAndNotListed),
            (nameof(AFarMarkKeepsItsNoteOut), AFarMarkKeepsItsNoteOut),
            (nameof(AFarMarkIsTheQuestsUnlessABosss), AFarMarkIsTheQuestsUnlessABosss),
            (nameof(AFarMarkStillCorrectsAListedArena), AFarMarkStillCorrectsAListedArena),
            (nameof(AFarSpentMarkTellsTheDefeat), AFarSpentMarkTellsTheDefeat),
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
        private static void TheMarkSpeaksForTheNotesOnItsPlace()
        {
            const string label = "Dryadic Ritual (Support gem)";
            var hollows = TilePlaces.Centres(Hollows, Hollow, 2 * Tile);
            Equal(3, hollows.Length, "the note's tile stands three times");
            var ground = Array.ConvertAll(hollows, cell => TilePlaces.Ground(Hollows, Hollow, cell, 2 * Tile));
            Equal(true, TilePlaces.Holds(ground[0], Mark), "the game's mark stands in one of them");
            Equal(false, TilePlaces.Holds(ground[1], Mark) || TilePlaces.Holds(ground[2], Mark), "and in no other");

            var mark = At(110, label, Mark);
            Equal(110u, PlaceNotes.MarkOf(label, hollows[0], ground[0], new[] { mark }, CellWorld)?.Id, "said by its mark, not a second time by the table");
            Equal(null, PlaceNotes.MarkOf(label, hollows[2], ground[2], new[] { mark }, CellWorld)?.Id, "a mark across the map is not this place's (the Titans' three Ancient Seals)");
            Equal(110u, PlaceNotes.MarkOf("Una's Lute (+2 Passive)", hollows[0], ground[0], new[] { mark with { Name = "Una's Hut" } }, CellWorld)?.Id,
                  "one place under two names: the mark stands on the note's tile");
            Equal(null, PlaceNotes.MarkOf("Crop Circle", hollows[0], Array.Empty<Vector2>(), new[] { mark }, CellWorld)?.Id, "an arena goes by its name alone");
            Equal(null, PlaceNotes.MarkOf(label, hollows[0], ground[0], new[] { mark with { Kind = QuestMatcher.TileNote } }, CellWorld)?.Id, "another thing remembered there is no mark");
            Equal("Una's Hut, Una's Lute (+2 Passive)", Announcements.PlaceOfTwoNames("Una's Hut", "Una's Lute (+2 Passive)"), "both names are said");
        }

        /// <summary>The ritual done, the mod started again far from it: the note must not bring it back.</summary>
        private static void ADonePlaceStaysOutAfterARestart()
        {
            const string label = "Dryadic Ritual (Support gem)";
            var done = At(110, label, Mark) with { Kind = PlaceNotes.DoneKind };
            var directory = Path.Join(Path.GetTempPath(), "poe2access-marks-" + Guid.NewGuid().ToString("N"));
            try
            {
                var log = new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false);
                new AreaMemory(directory, log).Keep("ABC", new AreaMemory.Snapshot(5, Array.Empty<byte>(), "Camp", new() { [done.Id] = done }, new(), new()));
                var back = new AreaMemory(directory, log).Recall("ABC", 5)!.Remembered;
                Equal(true, PlaceNotes.IsDone(back[done.Id]), "known again as done, which the listing leaves out");
                var told = PlaceNotes.MarkOf(label, TilePlaces.Centres(Hollows, Hollow, 2 * Tile)[0], Array.Empty<Vector2>(), back.Values, CellWorld);
                Equal(true, told != null && PlaceNotes.IsDone(told), "and it still speaks for the note");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }

            Equal(false, PlaceNotes.IsDone(At(110, label, Mark)), "one still to do is listed");
        }

        /// <summary>"Ritual Site" stayed listed after its ritual: the note is a piece of the clearing 105 cells from the altar (cells read live that day).</summary>
        private static void AWonAltarStandsOnItsSitesTile()
        {
            const string clearing = "Metadata/Terrain/Woods/HuntingGrounds/RitualClearing01.tdtx:0-y:4";
            var tiles = Pieces("Metadata/Terrain/Woods/HuntingGrounds/RitualClearing01", 9, new Vector2(1035, 1035));
            var note = TilePlaces.Centres(tiles, clearing, 2 * Tile)[0];
            Equal(new Vector2(1035, 1127), note, "where the scanner listed it");
            var ground = TilePlaces.Ground(tiles, clearing, note, 2 * Tile);
            Equal(81, ground.Count, "the whole clearing, not the piece the note names");
            Equal(true, TilePlaces.Holds(ground, new Vector2(1139, 1139)), "the altar stands in it");
            Equal(false, TilePlaces.Holds(ground, new Vector2(1242, 1139)), "the next tile is past its edge");
            Equal(0, TilePlaces.Ground(tiles, "Metadata/Terrain/Woods/Other.tdtx:0-y:0", note, 2 * Tile).Count, "a tile the area lacks");
        }

        /// <summary>
        ///     A place is held back only where the game's own rooms place its mark (catalog/place-marks.json): left to the name
        ///     alone, five places of the table would have vanished from the scanner with no mark to take their place.
        /// </summary>
        private static void OnlyPlacesTheGameMarksWaitForIt()
        {
            if (Table() is not { } table)
            {
                return;
            }

            foreach (var (area, label) in new[]
                     {
                         ("G1_4", "Areagne's Hut (Support Gem Level 1 and Flasks)"), ("G1_11", "Dryadic Ritual (Support gem)"), ("G2_5_1", "Fossilised Memorial (Support Gem Level 1)"),
                         ("G2_9_2", "Sisters of Garukhan (10% Lightning Res)"), ("G3_1", "Orok Campfire (Lesser Jeweller's Orb)"), ("G3_2_1", "Larva Hollow"),
                         ("G3_2_1", "Troubled Camp (WEAPONS vendor)"), ("G4_1_1", "Voltaxic spire"),
                     })
            {
                Equal(true, table.IsMarkedByTheGame(area, label), $"{area} {label}: the game says where and whether it is done");
            }

            foreach (var (area, label) in new[]
                     {
                         ("G1_9", "Embattled Trove (Support Gem Level 1)"), ("G2_6", "Ancient Seal"), ("G3_11", "Waypoint"), ("G2_1", "Raiders Cliffs"), ("G2_4_3", "The Vestibule"),
                         ("G1_11", "Ritual Site (Level 4 Skill Gem)"), ("G2_4_3", "Elemental Offering (Res Ring)"), ("G1_1", "Dryadic Ritual (Support gem)"),
                     })
            {
                Equal(false, table.IsMarkedByTheGame(area, label), $"{area} {label}: no mark of its own there, so the table's word stays");
            }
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

        /// <summary>Two bosses' notes are on a wall or a door 81 and 138 cells from where the game marks the fight (note-marks, 2026-12-12).</summary>
        private static void AnArenaStandsWhereTheGameMarksIt()
        {
            var tile = Room(0x80000001, "The Oubliette (10% Fire Res)", 500, 500) with { WorldZ = 7 };
            var merged = MinimapMarks.AtTheMark(tile, Room(9, "The Oubliette", 600, 560));
            Equal((600 * CellWorld, 560 * CellWorld), (merged.WorldX, merged.WorldY), "the mark's place");
            Equal((tile.Id, tile.Name, tile.Subject), (merged.Id, merged.Name, merged.Subject), "under the note's name, which tells the reward, and its id, which the guide follows");
            var unnamed = MinimapMarks.AtTheMark(tile with { Name = "Boss room", Subject = string.Empty }, Room(9, "Officer's Camp", 600, 560));
            Equal(("Boss room: Officer's Camp", "Officer's Camp"), (unnamed.Name, unnamed.Subject), "an arena with no name of its own takes the mark's");
        }

        /// <summary>
        ///     The guide "arrived" at the Crowbell's room with nothing there (user `oasis1701`, 2026-12-12): the table had it on the
        ///     last of the arena's three grounds, 518 cells from the stone where the boss waits and the game marks it.
        /// </summary>
        private static void TheCrowbellsRoomIsWhereItWaits()
        {
            if (RadarLabelTests.CatalogDirectory() is not { } catalog)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return;
            }

            var rows = RadarLabelTests.Rows(catalog).FindAll(row => row.Area == "G1_11" && row.Label.Contains("Crowbell", StringComparison.Ordinal));
            Equal(1, rows.Count, "one row for it");
            Equal("CairnBrecon", MinimapMarks.TileFile(rows[0].Key), "on the stone's tile");
            Equal("The Crowbell (+2 Passive)", MinimapMarks.ArenaBoss(rows[0].Key, rows[0].Label), "a boss room, named after the boss so that its defeat is known");
        }

        /// <summary>The game marks a secret or a landmark there and no boss (note-marks, 2026-12-12), and they were said as boss rooms.</summary>
        private static void ASecretOnAnArenasTileIsNoBossRoom()
        {
            foreach (var (tile, label) in new[] { ("bossroom_02", "Forgotten Corpses"), ("aggoratarena_past_01", "Idol 1"), ("goblincavearena_02", "Rares"), ("Bosstile_01", "Crop Circle (Skill Gem Level 4)") })
            {
                Equal(null, MinimapMarks.ArenaBoss($"Metadata/Terrain/Any/{tile}.tdtx:0-y:0", label), label);
            }

            Equal("Goblin Arena1", MinimapMarks.ArenaBoss("Metadata/Terrain/Any/goblincavearena_01.tdtx:0-y:0", "Goblin Arena1"), "the boss beside the rares is one still");
        }

        /// <summary>
        ///     "On the map: The Winter Henge, 112 steps" on arriving in Ogham Farmlands: the client had its three marks at once, at
        ///     the distances below, and all were said (user `oasis1701`, 2026-12-12).
        /// </summary>
        private static void AMarkIsDrawnWithinItsIconsReach()
        {
            foreach (var (name, cells) in new[] { ("The Winter Henge", 954f), ("Una's Home", 1069f), ("Crop Circle", 1599f) })
            {
                Equal(false, MinimapPointer.MarkDrawn(false, cells, 250), $"{name}, {cells} cells off");
            }

            Equal(true, MinimapPointer.MarkDrawn(false, 187, 250), "the Crowbell's, where the client loaded it");
            Equal(true, MinimapPointer.MarkDrawn(false, 250, 250), "at the very edge, as the game's own test");
            Equal(true, MinimapPointer.MarkDrawn(false, 398, 400), "a campaign boss whose icon reaches farther");
            Equal(true, MinimapPointer.MarkDrawn(false, 3000, 100000), "an icon the game points to map-wide");
            Equal(false, MinimapPointer.MarkDrawn(false, 954, 0), "a reach not read is the usual one");
            Equal(true, MinimapPointer.MarkDrawn(false, 240, 0), "and not none");
            Equal(true, MinimapPointer.MarkDrawn(true, 2000, 250), "in a town the minimap draws them all");
        }

        private static void AFarMarkIsKnownAndNotListed()
        {
            var (marks, found, remembered) = (new PlaceMarks(), new Dictionary<uint, ScanEntry>(), new Dictionary<uint, ScanEntry>());
            var henge = At(20, "The Winter Henge", Mark);
            marks.Set(henge, false, found, remembered);
            Equal((0, 0), (found.Count, remembered.Count), "neither listed nor kept with the instance, whose places are all listed");
            Equal(true, marks.IsHeldBack(20), "and known");

            marks.Set(henge, true, found, remembered);
            Equal((true, true), (found.ContainsKey(20), remembered.ContainsKey(20)), "listed and remembered once the minimap draws it");
            Equal(false, marks.IsHeldBack(20), "and no longer held back");

            marks.Set(henge, false, found, remembered);
            marks.Forget(20);
            Equal(false, marks.IsHeldBack(20), "done or hidden: not known any more");
        }

        /// <summary>The note on the same tile must not name the place while its mark is held back.</summary>
        private static void AFarMarkKeepsItsNoteOut()
        {
            const string label = "Una's Lute (+2 Passive)";
            var (marks, found, remembered) = (new PlaceMarks(), new Dictionary<uint, ScanEntry>(), new Dictionary<uint, ScanEntry>());
            var ground = TilePlaces.Ground(Hollows, Hollow, TilePlaces.Centres(Hollows, Hollow, 2 * Tile)[0], 2 * Tile);
            marks.Set(At(21, "Una's Home", Mark), false, found, remembered);
            Equal(21u, PlaceNotes.MarkOf(label, Mark, ground, marks.Known(remembered.Values), CellWorld)?.Id, "the mark speaks for the note, drawn or not");
            Equal(false, marks.Tell(21, false, found, remembered), "a place never told waits for the minimap");
            Equal(0, found.Count, "so nothing is listed of it");

            // The guide says a place "completed" when it left the list with no mark in its stead.
            Equal(true, marks.Tell(21, true, found, remembered), "one told by its note already goes on under its mark");
            Equal((true, true, false), (found.ContainsKey(21), remembered.ContainsKey(21), marks.IsHeldBack(21)), "listed from then on");
            Equal(false, marks.Tell(21, true, found, remembered), "a mark already listed has nothing to change");
        }

        private static void AFarMarkIsTheQuestsUnlessABosss()
        {
            var (marks, found, remembered) = (new PlaceMarks(), new Dictionary<uint, ScanEntry>(), new Dictionary<uint, ScanEntry>());
            marks.Set(At(20, "The Winter Henge", Mark), false, found, remembered);
            marks.Set(Room(7, "The Hunt Stone", 1541, 299), false, found, remembered);
            var known = new List<ScanEntry>(marks.ForTheQuest());
            Equal(1, known.Count, "the lost hint knows every place the client has, but no boss's");
            Equal(20u, known[0].Id, "the henge");
        }

        /// <summary>A boss room is listed from its tile up to 400 cells off, and most marks are drawn within 250.</summary>
        private static void AFarMarkStillCorrectsAListedArena()
        {
            var (marks, found, remembered) = (new PlaceMarks(), new Dictionary<uint, ScanEntry>(), new Dictionary<uint, ScanEntry>());
            var tile = Room(0x80000001, "The Oubliette (10% Fire Res)", 500, 500);
            marks.Set(Room(9, "The Oubliette", 600, 560), false, found, remembered);
            marks.MergeArenas(found, 1, CellWorld);
            Equal(0, found.Count, "an arena not listed stays so");

            found[tile.Id] = tile;
            marks.MergeArenas(found, 1, CellWorld);
            Equal(1, found.Count, "the mark is no second entry");
            Equal((600 * CellWorld, 560 * CellWorld), (found[tile.Id].WorldX, found[tile.Id].WorldY), "the room listed stands where the game marks it");

            found.Clear();
            found[tile.Id] = tile;
            marks.Set(Room(9, "The Oubliette", 600, 560), true, found, remembered);
            marks.MergeArenas(found, 1, CellWorld);
            Equal(1, found.Count, "a drawn mark gives way to the tile's entry");
            Equal(600 * CellWorld, found[tile.Id].WorldX, "at the mark's place too");
        }

        private static void AFarSpentMarkTellsTheDefeat()
        {
            var (marks, found, remembered) = (new PlaceMarks(), new Dictionary<uint, ScanEntry>(), new Dictionary<uint, ScanEntry>());
            marks.Set(Room(9, "The Oubliette", 600, 560) with { Name = Announcements.BossRoomDefeated("The Oubliette") }, false, found, remembered);
            Equal(true, MinimapMarks.RoomDefeated("The Oubliette", 1, marks.Arenas(found), Array.Empty<string>()), "its room is not said as one still to fight");
            marks.Set(Room(9, "The Oubliette", 600, 560), false, found, remembered);
            Equal(false, MinimapMarks.RoomDefeated("The Oubliette", 1, marks.Arenas(found), Array.Empty<string>()), "a live one is");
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
            if (Table() is not { } table)
            {
                return;
            }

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

        private static LandmarkTable? Table()
        {
            if (RadarLabelTests.CatalogDirectory() is not { } catalog)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return null;
            }

            Localization.Detect("en");
            return LandmarkTable.Load(new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false), Path.Join(catalog, "landmarks.json"), Path.Join(catalog, "important_tgt_files.txt"));
        }

        /// <summary>A tile file's pieces, <paramref name="side"/> by <paramref name="side"/>, at each of the corners.</summary>
        private static Dictionary<string, List<Vector2>> Pieces(string file, int side, params Vector2[] corners)
        {
            var tiles = new Dictionary<string, List<Vector2>>();
            for (var x = 0; x < side; x++)
            {
                for (var y = 0; y < side; y++)
                {
                    tiles[$"{file}.tdtx:{x}-y:{y}"] = new List<Vector2>(Array.ConvertAll(corners, corner => corner + new Vector2(x * Tile, y * Tile)));
                }
            }

            return tiles;
        }

        private static ScanEntry At(uint id, string name, Vector2 cell) =>
            new(id, ScanCategory.PointsOfInterest, name, cell.X * CellWorld, cell.Y * CellWorld, 0, MinimapMarks.LandmarkKind);

        private static ScanEntry Room(uint id, string subject, float cellX, float cellY) =>
            new(id, ScanCategory.PointsOfInterest, "Boss room: " + subject, cellX * CellWorld, cellY * CellWorld, 0, MinimapMarks.BossRoomKind, Subject: subject);
    }
}
