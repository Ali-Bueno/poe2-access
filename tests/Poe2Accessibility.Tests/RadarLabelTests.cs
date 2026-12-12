namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Newtonsoft.Json;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>Radar-table labels: a name the game has is said as the game names it, the rest as before.</summary>
    public static class RadarLabelTests
    {
        /// <summary>Labels the real radar tables must read in the game's language at least (measured 2026-11-08: 92 of 211).</summary>
        private const int MinNamedLabels = 90;

        /// <summary>Set to 1, the real tables' test lists every label, what it reads as in Spanish and the pieces left as written.</summary>
        private const string ListLabelsVariable = "POE2ACCESS_LIST_LABELS";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AWholeLabelIsTheAreaNameWhateverItsCaseOrApostrophes), AWholeLabelIsTheAreaNameWhateverItsCaseOrApostrophes),
            (nameof(PiecesOfALabelAreNamedByTheGame), PiecesOfALabelAreNamedByTheGame),
            (nameof(ANameWithACommaIsWholeBeforeItsNote), ANameWithACommaIsWholeBeforeItsNote),
            (nameof(CommonWordsAndNotesAreTranslatedNamesAreKept), CommonWordsAndNotesAreTranslatedNamesAreKept),
            (nameof(EnglishSaysTheGamesOwnSpelling), EnglishSaysTheGamesOwnSpelling),
            (nameof(ALanguageWithoutTheTablesKeepsTheLabel), ALanguageWithoutTheTablesKeepsTheLabel),
            (nameof(TheRealTablesNameMostOfWhatTheGameNames), TheRealTablesNameMostOfWhatTheGameNames),
            (nameof(APlaceNamedAfterAQuestItemIsSaidByTheGamesName), APlaceNamedAfterAQuestItemIsSaidByTheGamesName),
            (nameof(APlaceOfTheRadarTableIsNoExit), APlaceOfTheRadarTableIsNoExit),
            (nameof(TheWitchHutIsMarkedInsideHoweverItIsTurned), TheWitchHutIsMarkedInsideHoweverItIsTurned),
            (nameof(ThePlacesOfTheGrelwoodReadAsTheGameNamesThem), ThePlacesOfTheGrelwoodReadAsTheGameNamesThem),
            (nameof(ARoomTheRadarTableNamesTooIsOnePlace), ARoomTheRadarTableNamesTooIsOnePlace),
        };

        private static void APlaceNamedAfterAQuestItemIsSaidByTheGamesName()
        {
            // Aggorat's AggoratOuterArena_02 is where the Sacrificial Heart is stabbed: "Sala del jefe: Sacrificial Dagger" (2026-11-21).
            var table = Table();
            Localization.Detect("es");
            try
            {
                Expect("Daga sacrificial (+2 puntos de pasiva)", table.Localize("Sacrificial Dagger (+2 Passive)"), "the quest item's name in the game's Spanish");
                Equal(true, table.IsQuestItemName(MinimapMarks.WithoutNote("Sacrificial Dagger (+2 Passive)")), "a quest item's place, not a boss's");
                Equal(false, table.IsQuestItemName("Lesser Jeweller's Orb"), "currency is no quest item");
                Equal(false, table.IsQuestItemName("Captain Hartlin"), "a boss is no item");
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static LandmarkTable Table()
        {
            var directory = Path.Join(Path.GetTempPath(), "poe2access-tests", "radar-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var landmarks = Path.Join(directory, "landmarks.json");
            File.WriteAllText(landmarks, "{}");
            File.WriteAllText(Path.Join(directory, "area-names.json"), JsonConvert.SerializeObject(new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new() { ["G4_2_1"] = "Journey's End", ["G1_6"] = "The Galai Gates", ["G1_15"] = "Ogham Manor" },
                ["es"] = new() { ["G4_2_1"] = "El final del viaje", ["G1_6"] = "Las puertas de Galai", ["G1_15"] = "Mansión de Ogham" },
            }));
            File.WriteAllText(Path.Join(directory, "monster-names.json"), JsonConvert.SerializeObject(new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new() { ["Captain Hartlin"] = "Captain Hartlin", ["Zelina"] = "Zelina", ["Zolin"] = "Zolin", ["Mektul, The Forgemaster"] = "Mektul, the Forgemaster", ["Yama"] = "Yama The White", ["Foul Ritual"] = "Foul Ritual" },
                ["es"] = new() { ["Captain Hartlin"] = "Capitán Hartlin", ["Zelina"] = "Zelina", ["Zolin"] = "Zolin", ["Mektul, The Forgemaster"] = "Mektul, el Maestro de la forja", ["Yama"] = "Yama, el Blanco", ["Foul Ritual"] = "Ritual repugnante" },
            }));
            File.WriteAllText(Path.Join(directory, "item-names.json"), JsonConvert.SerializeObject(new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new() { ["CurrencyLesserJeweller"] = "Lesser Jeweller's Orb", ["QuestItems/Gallows/Act3/AggoratDagger"] = "Sacrificial Dagger" },
                ["es"] = new() { ["CurrencyLesserJeweller"] = "Orbe de joyero menor", ["QuestItems/Gallows/Act3/AggoratDagger"] = "Daga sacrificial" },
            }));
            File.WriteAllText(Path.Join(directory, "world-titles.json"), JsonConvert.SerializeObject(new Dictionary<string, Dictionary<string, string>>
            {
                ["en"] = new() { ["icon:TitanActive"] = "Dais of Reckoning", ["label:water"] = "Sacred Water", ["body:metadata/x"] = "Grants Sacred Water" },
                ["es"] = new() { ["icon:TitanActive"] = "Tarima del juicio final", ["label:water"] = "Agua sagrada", ["body:metadata/x"] = "Otorga agua sagrada" },
            }));
            return LandmarkTable.Load(new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false), landmarks);
        }

        private static void AWholeLabelIsTheAreaNameWhateverItsCaseOrApostrophes()
        {
            var table = Table();
            Localization.Detect("es");
            Expect("El final del viaje", table.Localize("Journey's end"), "case");
            Expect("El final del viaje", table.Localize("Journeys End"), "apostrophe");
            Expect("Las puertas de Galai", table.Localize("Galai Gates"), "without The");
            Expect("Las puertas de Galai", table.Localize("The Galai Gates"), "with The");
            Localization.Detect("en");
        }

        private static void PiecesOfALabelAreNamedByTheGame()
        {
            var table = Table();
            Localization.Detect("es");
            Expect("Jefe, Capitán Hartlin", table.Localize("Boss - Captain Hartlin"), "a boss after a common word");
            Expect("Zelina & Zolin", table.Localize("Zelina & Zolin"), "two names");
            Expect("Orok Campfire (Orbe de joyero menor)", table.Localize("Orok Campfire (Lesser Jeweller's Orb)"), "an item in brackets");
            Expect("Arena / El final del viaje", table.Localize("Arena / Journey's End"), "a place after a slash");
            Expect("Tarima del juicio final", table.Localize("Dais of Reckoning"), "a place the game names only on a minimap icon");
            Expect("Sacred Water", table.Localize("Sacred Water"), "a word of the mod's own tables is no name of a place");
            Expect("Otorga agua sagrada", table.WorldBody("Metadata/X"), "what a box says under its title");
            Localization.Detect("en");
        }

        private static void ANameWithACommaIsWholeBeforeItsNote()
        {
            var table = Table();
            Localization.Detect("es");
            Expect("Mektul, el Maestro de la forja (Reforging Bench)", table.Localize("Mektul, The Forgemaster (Reforging Bench)"), "the comma stays inside the name");
            Expect("Mektul, el Maestro de la forja (Tarima del juicio final)", table.Localize("Mektul, The Forgemaster (Dais of Reckoning)"), "a note that is a name of the game's");
            Expect("Mansión de Ogham", table.Localize("Oghams Manor"), "a name the table misspells");
            Localization.Detect("en");
        }

        private static void CommonWordsAndNotesAreTranslatedNamesAreKept()
        {
            var table = Table();
            Localization.Detect("es");
            Expect("Canal Mechanism (punto de ruta)", table.Localize("Canal Mechanism (waypoint)"), "a note in lower case");
            Expect("Crab Rare", table.Localize("Crab Rare"), "no name, no common word: as written");
            Expect("Misión, Humming Pearl", table.Localize("Quest - Humming Pearl"), "a common word, the rest as written");
            Expect(true, table.UnnamedPieces("Quest - Humming Pearl").SequenceEqual(new[] { "Humming Pearl" }), "what is left unnamed");
            Expect("Misión, cofre del muerto", table.Localize("Quest - deadman chest"), "a whole note of the table's in the mod's words");
            Expect(false, table.UnnamedPieces("Quest - deadman chest").Any(), "and nothing of it left unnamed");
            Expect("Campana (recompensas)", table.Localize("Bell (Rewards)"), "a whole note is taken before its pieces");
            Expect("Cofre de la campana (gema de habilidad de nivel 6)", table.Localize("Bell Chest (Skill Gem Level 6)"), "a piece of the mod's and a reward note");
            Expect("Ritual repugnante (nivel 9)", table.Localize("Foul Ritual (Level 9)"), "a level in brackets");
            Expect(false, table.HasGameName("Crab Rare"), "no game name");
            Expect(true, table.HasGameName("Boss - Yama"), "a game name in a piece");
            Localization.Detect("en");
        }

        private static void EnglishSaysTheGamesOwnSpelling()
        {
            var table = Table();
            Localization.Detect("en");
            Expect("Journey's End", table.Localize("Journey's end"), "area");
            Expect("Boss - Yama The White", table.Localize("Boss - Yama"), "monster");
            Expect("Stairs Up", table.Localize("Stairs Up"), "a note stays");
        }

        private static void ALanguageWithoutTheTablesKeepsTheLabel()
        {
            var table = Table();
            Localization.Detect("fr");
            Expect("Boss, Captain Hartlin", table.Localize("Boss - Captain Hartlin"), "no French table: the name as written");
            Localization.Detect("en");
        }

        internal static string? CatalogDirectory()
        {
            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var catalog = Path.Join(directory.FullName, "Poe2Accessibility", "catalog");
                    if (File.Exists(Path.Join(catalog, "important_tgt_files.txt")))
                    {
                        return catalog;
                    }
                }
            }

            return null;
        }

        /// <summary>The radar table's rows as the mod reads them (area, tile key, label): the vendored table with the mod's own over it.</summary>
        internal static List<(string Area, string Key, string Label)> Rows(string catalog)
        {
            var rows = new Dictionary<(string Area, string Key), string>();
            foreach (var file in new[] { "important_tgt_files.txt", "landmarks.json" })
            {
                foreach (var (area, tiles) in JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(Path.Join(catalog, file)))!)
                {
                    foreach (var (key, label) in tiles)
                    {
                        rows[(area, key)] = label;
                    }
                }
            }

            return rows.Select(row => (row.Key.Area, row.Key.Key, row.Value)).ToList();
        }

        private static void APlaceOfTheRadarTableIsNoExit()
        {
            const string woods = "Metadata/Terrain/Woods/";
            Equal(false, MinimapMarks.IsWay(woods + "OldForestWoods/Feature/BurnTheWitch_01", "Areagne's Hut (Support Gem Level 1 and Flasks)"), "a hut leads nowhere");
            Equal(false, MinimapMarks.IsWay(woods + "Village/YurtUna_01.tdtx:3-y:3", "Una's Lute (+2 Passive)"), "nor does a lute");
            Equal(false, MinimapMarks.IsWay(woods + "GrimTangle/areatransitions/GrimtangleTransitionDown_02.tdtx:0-y:0", "Tree of Souls (waypoint)"), "a place on a tile named after a way");
            Equal(true, MinimapMarks.IsWay("Metadata/Terrain/Castle/ThickWall_StairsDown_Cc_01.tdtx:1-y:2", "Stairs Down"), "stairs are a way");
            Equal(true, MinimapMarks.IsWay(woods + "Village/Huts/VillageArena_02_courtyard_side.tdtx:0-y:0", "Way back"), "the way back by its label");
            Equal(true, MinimapMarks.IsWay("Metadata/Terrain/Interlude/Part2/P2_2/PenitentArchive_Exit.tdtx:10-y:7", "Exit"), "an exit by name");
            Equal(true, MinimapMarks.IsWay("Metadata/Terrain/Interlude/Part1/forest_transition_01.tdtx:0-y:0", "Forest 1 of 2"), "a transition tile under a label that is no area's name");
            Equal(true, MinimapMarks.IsWay("Metadata/Terrain/Desert/cart_walkway_02.tdtx:0-y:0", "Dreadnought Vanguard"), "the walkway between two areas");
            Equal(true, MinimapMarks.IsWay("Metadata/Terrain/Interlude/Part3/Cove_01.tdtx:3-y:3", "Howling Caves"), "an area the game's table calls something else");
            Equal(true, MinimapMarks.IsWay("Metadata/Terrain/Jungle/Aggorat/AggoratToSunkenCity_Present_01.tdtx:4-y:8", "Waypoint"), "a tile named for the two areas it joins");

            if (CatalogDirectory() is not { } catalog)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return;
            }

            var table = LandmarkTable.Load(new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false),
                Path.Join(catalog, "important_tgt_files.txt"), Path.Join(catalog, "landmarks.json"));
            var places = Rows(catalog).Where(row => !table.IsAreaName(row.Label) && MinimapMarks.ArenaBoss(row.Key, row.Label) == null && !MinimapMarks.IsWay(row.Key, row.Label)).ToList();
            Console.WriteLine($"    {places.Count} places of the radar table are no exits");
            if (Environment.GetEnvironmentVariable(ListLabelsVariable) == "1")
            {
                places.ForEach(row => Console.WriteLine($"      {row.Area} | {row.Label} | {MinimapMarks.TileFile(row.Key)}"));
            }

            // A row that says it is a way stays among the exits, whatever its tile is called.
            string[] ways = { "stairs", "exit", "entrance", "transition", "way back" };
            Equal(string.Empty, string.Join(", ", places.Where(row => ways.Any(way => row.Label.Contains(way, StringComparison.OrdinalIgnoreCase))).Select(row => row.Label)), "no way among the places");
            foreach (var place in new[] { "Una's Lute (+2 Passive)", "Renly's Tools (Salvaging Bench)", "Narag's Hut", "Armoury", "Relic Altar" })
            {
                Equal(true, places.Any(row => row.Label == place), $"{place} is a place");
            }
        }

        /// <summary>
        ///     The hut's marker stood on its outer edge (sub-tile 0,4 of 6 x 9), outside the back wall, and the guide "arrived"
        ///     there with the cauldron behind it (2026-12-11). A sub-tile's ids count in the placed tile, so which side of the
        ///     room one of them is on depends on the turn; the whole tile is marked near its middle in every turn.
        /// </summary>
        private static void TheWitchHutIsMarkedInsideHoweverItIsTurned()
        {
            if (CatalogDirectory() is not { } catalog)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return;
            }

            const int Tile = 23;
            var hut = Rows(catalog).Where(row => row.Area == "G1_4" && row.Key.Contains("BurnTheWitch", StringComparison.Ordinal)).ToList();
            Equal(1, hut.Count, "the hut is one row");
            var corner = new System.Numerics.Vector2(1311, 690); // where it stood that day
            foreach (var (wide, high) in new[] { (6, 9), (9, 6) })
            {
                var tiles = new Dictionary<string, List<System.Numerics.Vector2>>();
                for (var x = 0; x < wide; x++)
                {
                    for (var y = 0; y < high; y++)
                    {
                        tiles[$"Metadata/Terrain/Woods/OldForestWoods/Feature/BurnTheWitch_01.tdtx:{x}-y:{y}"] = new() { corner + new System.Numerics.Vector2(x * Tile, y * Tile) };
                    }
                }

                var marks = TilePlaces.Centres(tiles, hut[0].Key, 2 * Tile);
                Equal(1, marks.Length, $"one marker, {wide} by {high}");
                var middle = corner + (new System.Numerics.Vector2(wide, high) * Tile / 2);
                Equal(true, System.Numerics.Vector2.Distance(middle, marks[0]) <= Tile, $"in the middle of the room, {wide} by {high}");
            }
        }

        private static void ThePlacesOfTheGrelwoodReadAsTheGameNamesThem()
        {
            if (CatalogDirectory() is not { } catalog)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return;
            }

            var labels = Rows(catalog).Where(row => row.Area == "G1_4").Select(row => row.Label).ToList();
            Equal(true, labels.Contains("Tree of Souls (waypoint)"), "the quest's name for it");
            Equal(false, labels.Any(label => label.Contains("Corpse Tree", StringComparison.OrdinalIgnoreCase)), "not the radar table's own");
        }

        /// <summary>The Tree of Souls was listed under both "Places" (its room) and "Points of interest" (the table's row), some steps apart (user `oasis1701`, 2026-12-11).</summary>
        private static void ARoomTheRadarTableNamesTooIsOnePlace()
        {
            const float Reach = 1000;
            foreach (var language in new[] { "en", "es" })
            {
                Localization.Detect(language);
                var label = LandmarkTable.Load(new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false), Path.Join(Path.GetTempPath(), "poe2access-no-such-table.json")).Localize("Tree of Souls (waypoint)");
                var named = new ScanEntry(1, ScanCategory.PointsOfInterest, label, 0, 0, 0, QuestMatcher.TileNote);
                var room = new ScanEntry(2, ScanCategory.Places, Announcements.RoomName("tree of souls")!, 600, 300, 0, MinimapMarks.NamedRoomKind);
                Equal(true, MinimapMarks.IsSameRoom(named, room, Reach), $"{language}: one place, its note aside ({label}, {room.Name})");
                Equal(false, MinimapMarks.IsSameRoom(named, room with { WorldX = 5000 }, Reach), $"{language}: another room of that name far off");
                Equal(false, MinimapMarks.IsSameRoom(named, room with { Name = "Crypt" }, Reach), $"{language}: another room beside it");
                Equal(false, MinimapMarks.IsSameRoom(named, room with { Kind = "altar" }, Reach), $"{language}: a thing in the place is not the place");
                Equal(false, MinimapMarks.IsSameRoom(named with { Category = ScanCategory.Npcs, Kind = string.Empty }, room, Reach), $"{language}: a character is no place");
            }

            Localization.Detect("en");
        }

        private static void TheRealTablesNameMostOfWhatTheGameNames()
        {
            var catalog = CatalogDirectory();
            if (catalog == null)
            {
                Console.WriteLine("    (catalog folder not found from the test folder: skipped)");
                return;
            }

            var table = LandmarkTable.Load(
                new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false),
                Path.Join(catalog, "landmarks.json"),
                Path.Join(catalog, "important_tgt_files.txt"));
            var labels = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var file in new[] { "landmarks.json", "important_tgt_files.txt" })
            {
                var parsed = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(Path.Join(catalog, file))) ?? new();
                labels.UnionWith(parsed.Values.SelectMany(tiles => tiles.Values).Select(label => label.Trim()));
            }

            Localization.Detect("es");
            var named = labels.Count(table.HasGameName);
            var untouched = labels.Where(label => table.Localize(label) == label).ToList();
            Console.WriteLine($"    {labels.Count} labels, {named} with a game name in Spanish, {untouched.Count} untouched");
            if (Environment.GetEnvironmentVariable(ListLabelsVariable) == "1")
            {
                foreach (var label in labels)
                {
                    Console.WriteLine($"      {(table.Localize(label) == label ? "=" : ">")} {label} | {table.Localize(label)} | unnamed: {string.Join("; ", table.UnnamedPieces(label))}");
                }
            }

            Localization.Detect("en");
            if (named < MinNamedLabels)
            {
                throw new Exception($"only {named} of {labels.Count} labels read in the game's language (expected at least {MinNamedLabels})");
            }
        }
    }
}
