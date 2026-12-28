namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The entity listing's pure parts say what they said before they were made cheap (2026-11-10).</summary>
    public static class ListingTests
    {
        private static readonly string[] Names =
        {
            "Renly", "Renly, con misión", "Una", "El molinero hinchado, único", "Beira de la Brea Pútrida, raro", "Lobo, mágico", "Lobo",
            "Campamento de Sierraclara", "Sierraclara", "El bosque singular", "Mansión de Ogham", "Pueblo de Ogham", "Altar de ritual",
            "Ogham Farmlands Or Deadend", "Sala del jefe: Asinia", "Mecanismo antiguo", "Cofre", "Zona inexplorada", "Clearfell",
            "Clearfell Encampment", "The Bloated Miller, unique", "Árbol, raro", "Río", ", raro", "Entrada",
        };

        private static readonly string[] Subjects = { string.Empty, "Asinia", "Beira", "El Rey de la Niebla", "Rey" };

        private static readonly string[] Kinds =
        {
            string.Empty, QuestMatcher.ExitKind, "npc_quest", QuestMatcher.TileNote, MinimapMarks.BossRoomKind, MinimapMarks.SignKind, ExplorationMap.PocketKind, ExplorationMap.SmallKind, "waypoint",
        };

        private static readonly string[] Texts =
        {
            "Busca a Asinia en la Tumba de la consorte", "Habla con Renly", "Encuentra Sierraclara", "Sigue a través del Bosque singular",
            "El lobo rabioso de Ogham", "Infíltrate en la Mansión más allá del pueblo de Ogham", "Busca los altares de ritual y purifícalos",
            "Search for the Miller and find refuge in Clearfell", "Find Ogham Farmlands Or Deadend", "Mata a Beira de la Brea Pútrida",
            "Suelo traicionero", string.Empty, "Registra Sierraclara para encontrar la entrada al Lodazal", "Talk to Renly",
        };

        private static readonly string[] Areas = { string.Empty, "El bosque singular", "Sierraclara", "Clearfell", "Campamento de Sierraclara" };

        private static void ACharacterOutOfPlayWhoWalksIsAnEscort()
        {
            var walking = new WalkingCharacters();
            const uint asala = 813, variant = 42;
            Equal(false, walking.Walks(asala, new Vector2(100, 100)), "first seen: not yet known to walk");
            Equal(false, walking.Walks(variant, new Vector2(500, 500)), "a story variant set aside");
            Equal(false, walking.Walks(asala, new Vector2(130, 100)), "a sway in place is no walk");
            Equal(true, walking.Walks(asala, new Vector2(300, 100)), "walked on: in play");
            Equal(true, walking.Walks(asala, new Vector2(300, 100)), "and stays so while she stands at a gate");
            Equal(false, walking.Walks(variant, new Vector2(500, 500)), "the variant never moves");
            Equal(true, walking.Walked(asala), "followed as an escort");
            walking.Clear();
            Equal(false, walking.Walked(asala), "another area's ids are other entities");
        }

        private static void AQuestBellStopsAfterTheConversation()
        {
            var walking = new WalkingCharacters();
            var here = new Vector2(200, 0);
            var alva = new ScanEntry(2002, ScanCategory.Npcs, "Alva", here.X, here.Y, 0);
            walking.Walks(alva.Id, Vector2.Zero);
            walking.Walks(alva.Id, here);
            Equal(true, walking.Walked(alva.Id), "summoned Alva walked to the player");
            Equal(false, walking.Leads(alva.Id, here, true, 10), "a live marker owns the bell");
            Equal(true, alva.RingsForQuest(true, new[] { "Pide consejo a Alva" }), "current objective");
            Equal(false, walking.Leads(alva.Id, here, false, 20), "quiet after talking");
            Equal(false, alva.RingsForQuest(true, new[] { "Busca un Núcleo de alma pequeño" }), "a stale tracker match cannot ring");
            Equal(true, walking.Leads(alva.Id, here * 2, false, 30), "the escort walks ahead");
            Equal(false, walking.Leads(alva.Id, here * 2, false, 3000), "the escort has stopped");
            Equal(true, walking.Walked(alva.Id), "the beacon can still follow");
            Equal(true, (alva with { Kind = "npc_quest" }).RingsForQuest(false, Array.Empty<string>()), "a new marker rings again");
        }

        private static void WhatTheEscortWorksIsHersAndHerPartingIsSaidOnce()
        {
            Equal(true, EscortWorks.IsWork("Metadata/QuestObjects/Four_Act2/Gates_Switch"), "the first gate's crank");
            Equal(true, EscortWorks.IsWork("Metadata/QuestObjects/Four_Act2/Gates_Switch2"), "the second gate's");
            Equal(false, EscortWorks.IsWork("Metadata/QuestObjects/Four_Act2/Gates_Gate1"), "the gate itself is not worked");
            Equal(true, EscortWorks.IsWorker("Metadata/Monsters/NPC/MarakethMatriarchGate@20"), "Asala, her level after the at sign");
            Equal(false, EscortWorks.IsWorker("Metadata/Monsters/NPC/MarakethMatriarch"), "the caravan's Asala works nothing");

            var works = new EscortWorks();
            const uint crank = 38, asala = 813;
            Equal(false, works.AnyLeft, "nothing met yet");
            works.NoteWork(crank);
            works.NoteWorker(asala);
            Equal(true, works.IsWork(crank) && works.Worker == asala && works.AnyLeft, "met");
            Equal(false, works.Parted(300), "beside the player");
            Equal(false, works.Parted(900), "still within reach of her ring");
            Equal(true, works.Parted(1400), "left behind: said");
            Equal(false, works.Parted(5000), "once");
            Equal(false, works.Parted(900), "on the way back she is not with the player yet");
            Equal(false, works.Parted(1400), "so that is no second parting");
            Equal(false, works.Parted(400), "with the player again");
            Equal(true, works.Parted(1400), "a new parting");
            works.Forget(crank);
            Equal(false, works.AnyLeft, "worked: nothing left to lead her to");
            works.Clear();
            Equal(false, works.Worker.HasValue, "another area's ids are other entities");
        }

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheObjectiveNamesWhatItAlwaysDid), TheObjectiveNamesWhatItAlwaysDid),
            (nameof(ACharacterOutOfPlayWhoWalksIsAnEscort), ACharacterOutOfPlayWhoWalksIsAnEscort),
            (nameof(AQuestBellStopsAfterTheConversation), AQuestBellStopsAfterTheConversation),
            (nameof(WhatTheEscortWorksIsHersAndHerPartingIsSaidOnce), WhatTheEscortWorksIsHersAndHerPartingIsSaidOnce),
            (nameof(AnObjectiveKeptBetweenListingsAnswersTheSame), AnObjectiveKeptBetweenListingsAnswersTheSame),
            (nameof(ANamedTileStandsWhereItAlwaysDid), ANamedTileStandsWhereItAlwaysDid),
            (nameof(ANamedObjectSeenIsKeptAndGoneOnlyOnceTheListHasFilled), ANamedObjectSeenIsKeptAndGoneOnlyOnceTheListHasFilled),
            (nameof(WhatAnInstanceKnewComesBackWithItsLaterFields), WhatAnInstanceKnewComesBackWithItsLaterFields),
            (nameof(ABossLiftSwitchedOffStaysKnownAsUnavailable), ABossLiftSwitchedOffStaysKnownAsUnavailable),
        };

        /// <summary>
        ///     Mektul's crane (oasis1701, 2026-12-27): the only way down to him, off again seconds after "New exit: Arena", was
        ///     gone from the exits and the guide to his room led to the walkway above the pit.
        /// </summary>
        private static void ABossLiftSwitchedOffStaysKnownAsUnavailable()
        {
            Equal(true, BossLifts.IsWay("Metadata/Terrain/Gallows/Act3/3_9/Objects/BossLiftTransitionDown"), "Mektul's crane");
            Equal(true, BossLifts.IsWay("Metadata/Terrain/Gallows/Act1/1_15/Objects/BossElevatorTransitionUp"), "Ogham Manor's lift");
            Equal(true, BossLifts.IsWay("Metadata/Terrain/Gallows/Act2/2_2/Objects/BossTransition"), "a plain way to a boss");
            Equal(false, BossLifts.IsWay("Metadata/MiscellaneousObjects/AreaTransition_Animate"), "the common exit");
            Equal(false, BossLifts.IsWay("Metadata/Monsters/SomeBoss/Objects/AreaTransition_Animate"), "a folder's word is not the file's");

            var lifts = new BossLifts();
            var crane = new ScanEntry(161, ScanCategory.Exits, "Arena", 11369, 18326, 0, QuestMatcher.ExitKind);
            lifts.SwitchedOff(161);
            Equal(0, lifts.Known.Count(), "off before it was ever usable: the lever is not pulled, nothing to tell");
            lifts.Usable(crane);
            Equal("Arena", BossLifts.SpokenName(lifts.Known.Single()), "usable: its name alone");
            lifts.SwitchedOff(161);
            Equal(true, lifts.Known.Single().Dimmed, "off: still known");
            Equal(Announcements.Unavailable("Arena"), BossLifts.SpokenName(lifts.Known.Single()), "and said so");
            Equal("Arena", lifts.Known.Single().Name, "under the same name, or it would be a new exit at each switch");
            lifts.Usable(crane);
            Equal(false, lifts.Known.Single().Dimmed, "on again");
            Equal("Cofre", BossLifts.SpokenName(new ScanEntry(3, ScanCategory.Objects, "Cofre", 0, 0, 0, Dimmed: true)), "other dimmed objects are said as before");
            lifts.Clear();
            Equal(0, lifts.Known.Count(), "another area");
        }

        /// <summary>The owner, 2026-12-15: back in the same instance the scanner had forgotten what was found there.</summary>
        private static void ANamedObjectSeenIsKeptAndGoneOnlyOnceTheListHasFilled()
        {
            var shrine = new ScanEntry(7, ScanCategory.Objects, "Santuario", 1000, 1000, 0);
            Equal(true, Remembering.KeptWhenAway(shrine), "a named object is kept");
            Equal(true, Remembering.KeptWhenAway(shrine with { Category = ScanCategory.Encounters }), "a league device too");
            Equal(false, Remembering.KeptWhenAway(shrine with { Name = string.Empty }), "not one with no name");
            Equal(false, Remembering.KeptWhenAway(shrine with { Timed = true }), "not one against a clock");
            Equal(false, Remembering.KeptWhenAway(shrine with { Category = ScanCategory.Enemies }), "not an enemy");
            Equal(false, Remembering.KeptWhenAway(shrine with { Sound = CueSynth.BarrierSound }), "not a barrier, which may open out of sight");
            Equal(false, Remembering.KeptWhenAway(shrine with { Sound = ClosedDoors.Kind }), "nor a door");

            var near = new Vector2(1200, 1000);
            Equal(false, Remembering.GoneFromItsPlace(shrine, near, 1000), "just arrived: the game's list is still filling");
            Equal(true, Remembering.GoneFromItsPlace(shrine, near, 6000), "near and no longer listed: gone");
            Equal(false, Remembering.GoneFromItsPlace(shrine, new Vector2(5000, 1000), 6000), "far off: kept");
            Equal(false, Remembering.GoneFromItsPlace(shrine with { Category = ScanCategory.Exits }, near, 6000), "an exit stays");
            Equal(true, Remembering.GoneFromItsPlace(shrine with { Category = ScanCategory.Chests }, near, 6000), "an opened chest goes");
        }

        private static void WhatAnInstanceKnewComesBackWithItsLaterFields()
        {
            var directory = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "memory-" + Guid.NewGuid().ToString("N"));
            var log = new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false);
            var shrine = new ScanEntry(7, ScanCategory.Objects, "Santuario de las pruebas", 1, 2, 3, About: "Otorga bendición", Cost: 2, Dimmed: true);
            var snapshot = new AreaMemory.Snapshot(5, Array.Empty<byte>(), "Camp", new() { [7] = shrine }, new() { 7 }, new(),
                DefeatedBosses: new() { "Beira" }, WonAltars: new() { [9] = new Vector2(10, 20) });
            new AreaMemory(directory, log).Keep("ABC", snapshot);
            var back = new AreaMemory(directory, log).Recall("ABC", 5)!;
            Equal(shrine, back.Remembered[7], "the object with what is said of it");
            Equal("Beira", back.DefeatedBosses!.Single(), "the boss slain");
            Equal(new Vector2(10, 20), back.WonAltars![9], "the altar won");

            System.IO.Directory.Delete(directory, true);
        }

        private static void TheObjectiveNamesWhatItAlwaysDid()
        {
            var random = new Random(7);
            var matched = 0;
            for (var run = 0; run < 600; run++)
            {
                var (entries, texts, area, from) = Scene(random);
                var expected = OldTargets(entries, texts, area, from);
                matched += expected.Count > 0 ? 1 : 0;
                Expect(Said(expected), Said(QuestMatcher.Targets(entries, texts, area, from)), $"scene {run}");
            }

            Expect(true, matched > 100, $"scenes with a target: {matched}");
        }

        private static void AnObjectiveKeptBetweenListingsAnswersTheSame()
        {
            var random = new Random(11);
            var memo = new QuestMatcher.Memo();
            for (var run = 0; run < 400; run++)
            {
                var (entries, texts, area, from) = Scene(random);
                var expected = Said(OldTargets(entries, texts, area, from));

                // The same objective several listings in a row, the entities changing under it; then another objective.
                Expect(expected, Said(QuestMatcher.Targets(entries, texts, area, from, memo)), $"scene {run}, first listing");
                Expect(expected, Said(QuestMatcher.Targets(entries, texts.ToList(), area, from, memo)), $"scene {run}, second listing");
                var (others, _, _, _) = Scene(random);
                Expect(Said(OldTargets(others, texts, area, from)), Said(QuestMatcher.Targets(others, texts, area, from, memo)), $"scene {run}, other entities");
            }
        }

        private static void ANamedTileStandsWhereItAlwaysDid()
        {
            var random = new Random(5);
            var files = new[] { "Art/Tiles/arena", "Art/Tiles/arena_floor", "Art/Tiles/stairs", "Art/Tiles/gate" };
            for (var run = 0; run < 200; run++)
            {
                var tiles = new Dictionary<string, List<Vector2>>();
                for (var tile = random.Next(0, 40); tile > 0; tile--)
                {
                    var key = $"{files[random.Next(files.Length)]}.tdtx:{random.Next(4)}-y:{random.Next(4)}";
                    var spots = tiles.TryGetValue(key, out var kept) ? kept : tiles[key] = new List<Vector2>();
                    spots.Add(new Vector2(random.Next(0, 30) * 23, random.Next(0, 30) * 23));
                }

                var reach = 2 * 23f;
                foreach (var key in files.Concat(tiles.Keys.Take(3)).Append("Art/Tiles/none").Append("Art/Tiles/none.tdtx:0-y:0"))
                {
                    var spots = key.Contains(':', StringComparison.Ordinal)
                        ? tiles.TryGetValue(key, out var exact) ? exact : new List<Vector2>()
                        : tiles.Where(tile => tile.Key.StartsWith(key + ".", StringComparison.Ordinal)).SelectMany(tile => tile.Value).ToList();
                    var expected = spots.Count == 0
                        ? Array.Empty<Vector2>()
                        : MinimapMarks.Groups(spots, reach).Select(members => new Vector2(members.Average(member => spots[member].X), members.Average(member => spots[member].Y))).ToArray();
                    Expect(true, spots.SequenceEqual(TilePlaces.Spots(tiles, key)), $"run {run}, the pieces of {key}");
                    Expect(string.Join(" ", expected), string.Join(" ", TilePlaces.Centres(tiles, key, reach)), $"run {run}, the places of {key}");
                }
            }
        }

        private static (List<ScanEntry> Entries, List<string> Texts, string Area, string From) Scene(Random random)
        {
            var categories = Enum.GetValues<ScanCategory>();
            var entries = new List<ScanEntry>();
            for (var count = random.Next(0, 25); count > 0; count--)
            {
                entries.Add(new ScanEntry(
                    (uint)random.Next(1, 18),
                    categories[random.Next(categories.Length)],
                    Names[random.Next(Names.Length)],
                    random.Next(100),
                    random.Next(100),
                    0,
                    Kinds[random.Next(Kinds.Length)],
                    QuestMarked: random.Next(12) == 0,
                    Subject: Subjects[random.Next(Subjects.Length)]));
            }

            // An enemy without its rarity is skipped before its name is cut: the matcher is never asked for the part before a comma it lacks.
            var texts = Enumerable.Range(0, random.Next(0, 4)).Select(_ => Texts[random.Next(Texts.Length)]).ToList();
            return (entries, texts, Areas[random.Next(Areas.Length)], Areas[random.Next(Areas.Length)]);
        }

        private static string Said(IEnumerable<ScanEntry> targets) => string.Join(" | ", targets);

        /// <summary>
        ///     QuestMatcher.Targets as it was before its answers were kept (commit 6f2f3e3), word for word but for the
        ///     corpse exclusions of 2026-11-18, which it carries so the comparison still pins today's behaviour.
        /// </summary>
        private static List<ScanEntry> OldTargets(IReadOnlyList<ScanEntry> entries, IReadOnlyList<string> questTexts, string currentArea, string cameFrom)
        {
            var texts = questTexts.Select(Fold).Where(text => text.Length > 0).ToList();
            var targets = entries.Where(entry => entry.QuestMarked && entry.Category != ScanCategory.Corpses).Select(entry => entry with { Category = ScanCategory.Quest }).ToList();
            if (texts.Count == 0)
            {
                return targets;
            }

            var properNouns = new HashSet<string>(questTexts.SelectMany(text => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1))
                .Where(word => word.Length >= 4 && char.IsUpper(word[0]))
                .Select(word => Fold(word.Trim(',', '.', ':', ';', '!', '?', '\'', '"'))));
            properNouns.ExceptWith(Fold(currentArea).Split(' ', StringSplitOptions.RemoveEmptyEntries));

            foreach (var entry in entries)
            {
                if (entry.Category is ScanCategory.Players or ScanCategory.Items or ScanCategory.Unexplored or ScanCategory.Places or ScanCategory.Corpses ||
                    entry.Kind == MinimapMarks.SignKind ||
                    (entry.Category == ScanCategory.Enemies && !entry.Name.Contains(", ", StringComparison.Ordinal)))
                {
                    continue;
                }

                var name = Fold(entry.Category == ScanCategory.Enemies ? entry.Name[..entry.Name.IndexOf(", ", StringComparison.Ordinal)]
                    : entry.Kind == "npc_quest" && entry.Name.LastIndexOf(", ", StringComparison.Ordinal) is > 0 and var marker ? entry.Name[..marker]
                    : entry.Kind == MinimapMarks.BossRoomKind ? entry.Subject
                    : entry.Name);
                bool Named(string folded) => folded.Length >= 4 &&
                    (texts.Any(text => text != folded && ContainsWord(text, folded)) ||
                     (entry.Kind is not (QuestMatcher.TileNote or MinimapMarks.BossRoomKind or MinimapMarks.LandmarkKind) &&
                      folded.Split(' ').Any(word => word.Length >= 4 && properNouns.Contains(word.Trim(',', '.', ':', ';')))));
                // A plain entry is also named by its other title (a Vaal Beacon as Act 3's "foco antiguo").
                var plain = entry.Category != ScanCategory.Enemies && entry.Kind is not ("npc_quest" or MinimapMarks.BossRoomKind);
                var named = Named(name) || (plain && Named(Fold(entry.Subject)));
                if (named && targets.All(target => target.Id != entry.Id))
                {
                    targets.Add(entry with { Category = ScanCategory.Quest });
                }
            }

            var here = Fold(currentArea).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(word => word.Length >= 4).ToList();
            if (targets.Count == 0 && properNouns.Count == 0 && here.Count > 0 && texts.Any(text => here.All(word => Words(text).Contains(word))))
            {
                var back = Fold(cameFrom);
                var onward = entries.Where(entry => entry.Category == ScanCategory.Exits && entry.Kind == QuestMatcher.ExitKind && Fold(entry.Name) != back).ToList();
                targets.AddRange((onward.Count > 0 ? onward : entries.Where(entry => entry.Category == ScanCategory.Unexplored).OrderBy(entry => ExplorationMap.Rank(entry.Kind)).Take(1))
                    .Select(entry => entry with { Category = ScanCategory.Quest }));
            }

            return targets;
        }

        private static bool ContainsWord(string text, string name)
        {
            var words = Words(text);
            var wanted = Words(name);
            for (var at = 0; wanted.Length > 0 && at + wanted.Length <= words.Length; at++)
            {
                if (wanted.Select((word, i) => SameOrPlural(words[at + i], word)).All(same => same))
                {
                    return true;
                }
            }

            return false;
        }

        private static string[] Words(string text) =>
            text.Split(text.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries);

        private static bool SameOrPlural(string word, string singular) =>
            word == singular || word == singular + "s" || word == singular + "es";

        private static string Fold(string text)
        {
            var decomposed = text.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
            return new string(decomposed.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
        }
    }
}
