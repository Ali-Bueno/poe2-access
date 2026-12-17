namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Models;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>Object sounds, opening and switches, life warnings, phrase tables, captions, places and tooltips.</summary>
    public static class ObjectAndPhraseTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ObjectsPlayTheSoundTheGameGivesThem), ObjectsPlayTheSoundTheGameGivesThem),
            (nameof(OpeningSoundsComeFromTheOpeningAnimation), OpeningSoundsComeFromTheOpeningAnimation),
            (nameof(SwitchesAreToldFromBreakables), SwitchesAreToldFromBreakables),
            (nameof(TwoNpcsAPlayerAndABodyAreAllHeard), TwoNpcsAPlayerAndABodyAreAllHeard),
            (nameof(LifeWarningsSpeakOncePerFall), LifeWarningsSpeakOncePerFall),
            (nameof(PhrasesFollowTheGameLanguage), PhrasesFollowTheGameLanguage),
            (nameof(OtherLanguagesUsePhraseTables), OtherLanguagesUsePhraseTables),
            (nameof(ChatSpeakersGetASpace), ChatSpeakersGetASpace),
            (nameof(SmallCapsCaptionsGetACapital), SmallCapsCaptionsGetACapital),
            (nameof(QuestRewardIconsAreNamed), QuestRewardIconsAreNamed),
            (nameof(MapPiecesAndPropsArePlaced), MapPiecesAndPropsArePlaced),
            (nameof(PlacesAreSaidOnceAsTheyChange), PlacesAreSaidOnceAsTheyChange),
            (nameof(PiecesAheadAreSaidAsTheyComeInSight), PiecesAheadAreSaidAsTheyComeInSight),
            (nameof(AForkIsToldOnceWithoutTheWayBack), AForkIsToldOnceWithoutTheWayBack),
            (nameof(ATooltipLineSwappedInPlaceIsSaid), ATooltipLineSwappedInPlaceIsSaid),
            (nameof(OnlyASwappedLineCutsIn), OnlyASwappedLineCutsIn),
            (nameof(AGameNoticeLetsTheCursorThroughAndIsNotSaidTwice), AGameNoticeLetsTheCursorThroughAndIsNotSaidTwice),
            (nameof(ConfirmGlyphMarksTheEntryBesideIt), ConfirmGlyphMarksTheEntryBesideIt),
            (nameof(HighResolutionGlyphsKeepTheirButtons), HighResolutionGlyphsKeepTheirButtons),
            (nameof(DialogueServicesCanBeReadAgain), DialogueServicesCanBeReadAgain),
            (nameof(AnArmySlotIsSaidByItsRow), AnArmySlotIsSaidByItsRow),
            (nameof(ATroopsPicturesAreItsTagsAndWeakness), ATroopsPicturesAreItsTagsAndWeakness),
        };

        private static void ObjectsPlayTheSoundTheGameGivesThem()
        {
            Breakables.UseObjectSounds(new[] { "Metadata/Chests/Badlands/Effigy_01\tEffigies_Open_01", "Metadata/Chests/G2_1/SnakeLadyPotionChest\tCorpses_Open", "not a line" });
            Equal("Effigies_Open_01", Breakables.Material("Metadata/Chests/Badlands/Effigy_01"), "an object no word names");
            Equal("Effigies_Open_01", Breakables.Material("Metadata/Chests/Badlands/Effigy_01@73"), "an instance's level is not part of its name");
            Equal("Corpses_Open", Breakables.Material("Metadata/Chests/G2_1/SnakeLadyPotionChest"), "a potion is no pot");
            Equal("urn", Breakables.Material("Metadata/Chests/Urns/Urn1"), "a word keeps its tuned sound");
            Equal("", Breakables.Material("Metadata/Chests/Gold/GoldPileSmall"), "the game gives it none: the common sound");
            Breakables.UseObjectSounds(new[] { "Metadata/Chests/CarverTribeCow02\tCarverCowChest_Bundle", "Metadata/Chests/Village/Impale01\tImpale_Open" });
            Equal("CarverCowChest_Bundle", Breakables.BodySound("Metadata/Chests/CarverTribeCow02"), "the tribe's cattle sound as the game sounds them");
            Equal("", Breakables.BodySound("Metadata/Chests/Village/Impale01"), "another body keeps the common body's sound");
            Breakables.UseObjectSounds(Array.Empty<string>());
            Equal(true, MarkDone.Is(new[] { ("burned", 1L) }), "a burned effigy under its quest icon is done");
            Equal(false, MarkDone.Is(new[] { ("burned", 0L) }), "an unburned one is still to do");
            Equal(false, MarkDone.Is(new[] { ("open", 1L) }), "a state no file names as done says nothing");
            Equal(true, MarkRevealed.Is(new[] { ("secret_activated", 0L), ("drained", 0L), ("landmark_revealed", 1L) }), "the Blood Basin once a character reveals it");
            Equal(true, MarkRevealed.Is(new[] { ("entrance_revealed", 1L), ("entrance_found", 0L) }), "an Act 3 exit a character reveals");
            Equal(false, MarkRevealed.Is(new[] { ("landmark_revealed", 0L) }), "not yet revealed");
            Equal(false, MarkRevealed.Is(new[] { ("secret_activated", 0L), ("revealed", 1L) }), "a bat trigger's plain revealed is no map reveal");
            Equal(true, LeaguePieces.IsStrongboxSpent(new[] { ("opened", 1L), ("started", 0L) }), "a landmark box looted from first sight is spent");
            Equal(true, LeaguePieces.IsStrongboxSpent(new[] { ("opened", 1L), ("started", 1L) }), "a box just looted after its ambush is spent");
            Equal(false, LeaguePieces.IsStrongboxSpent(new[] { ("opened", 0L), ("started", 1L) }), "the ambush running: not spent yet");
            Equal(false, LeaguePieces.IsStrongboxSpent(new[] { ("opened", 0L), ("started", 0L) }), "an unopened box, and one that can be opened after its ambush, stay listed");
            Equal(true, LeaguePieces.IsStrongboxSpent(new[] { ("started", 1L), ("robot", 0L), ("opened", 1L) }), "the states' order is the script's: opened wherever it stands");
            Equal(false, LeaguePieces.IsStrongboxSpent(new[] { ("started", 1L), ("robot", 1L) }), "states read without opened: not spent");
            Equal(false, LeaguePieces.IsStrongboxSpent(Array.Empty<(string, long)>()), "no states read: not spent");
            Equal(true, KeyPedestals.Is("Metadata/Terrain/Gallows/Act3/3_9/Objects/KeyPedestal_02"), "the Molten Vault's stone altar takes a quest item");
            Equal(true, KeyPedestals.Is("Metadata/Terrain/Gallows/Act3/3_6_1/Objects/KeyPedestal_Boss"), "as the Machinarium's do");
            Equal(false, KeyPedestals.Is("Metadata/Terrain/Gallows/Act3/3_6_2/Objects/GlyphPowerLineKeyPedestal"), "a power line beside one is not one");
            Equal(true, KeyPedestals.Is("Metadata/Terrain/Gallows/Act1/1_7/Objects/KnightGraveSword"), "the Knight's Grave takes the Knight's Sword");
            Equal(false, KeyPedestals.Is("Metadata/Terrain/Gallows/Act1/1_7/Objects/KnightGraveKnight"), "its statue does not");
            Equal(true, KeyPedestals.Is("Metadata/Terrain/Gallows/Act3/3_2_1/Objects/WaterwaysUnlockControl"), "the Infested Barrens' stone altar takes the Vaal crystal");
            Equal(false, KeyPedestals.Is("Metadata/Terrain/Gallows/Act3/3_2_2/Objects/WaterwaysUnlockControl"), "the Waterways' control of the same file name asks for nothing");
            var random = new Random(3);
            var takes = new List<int> { RoundRobin.Next(6, -1, random) };
            for (var i = 0; i < 200; i++)
            {
                takes.Add(RoundRobin.Next(6, takes[^1], random));
            }

            Equal(true, takes.Zip(takes.Skip(1)).All(pair => pair.First != pair.Second), "the bench's anvil never strikes the same take twice running");
            Equal(6, takes.Distinct().Count(), "and every take is heard");
            Equal(0, RoundRobin.Next(1, 0, random), "one take: that one");
            var loop = CueSynth.BarrierLoop(44100);
            Equal(true, loop.Length >= CueSynth.Barrier(44100).Length && loop[^1] == 0f, "the barrier's loop is its blows, then quiet");
        }

        private static void OpeningSoundsComeFromTheOpeningAnimation()
        {
            const string Lid = "Audio/Sound Effects/Chests/Keth/Lid";
            const string Sounds = "SoundEvents\n{\n animations = '[{\"name\": \"idle\", \"events\": [{\"time\": 0.0, \"filename\": \"Audio/Sound Effects/Hum\"}]},"
                + "{\"name\": \"open\", \"events\": [{\"time\": 0.6, \"filename\": \"Audio/Sound Effects/Chests/Keth/Impact\"}, {\"time\": 0.0, \"filename\": \"" + Lid + "\"}]}]'\n}\n";
            const string Particles = "ParticleEffects\n{\n animations = '[{\"name\": \"open\", \"events\": [{\"time\": 0.0, \"filename\": \"Metadata/fx/dust.pet\"}]}]'\n}\n";
            Equal(Lid, AoSoundEvents.OpeningEvent(Particles + Sounds), "the earliest sound of the open animation, past other blocks' lists");
            Equal(null, AoSoundEvents.OpeningEvent("SoundEvents\n{\n}\n" + Particles), "an empty block does not borrow the next block's list");
            Equal(null, AoSoundEvents.OpeningEvent("SkinMesh\n{\n}\n"), "no sounds");
            Equal(null, AoSoundEvents.OpeningEvent("SoundEvents\n{\n animations = '[{broken]'\n}\n"), "a broken list");

            var files = new Dictionary<string, string> { ["Metadata/Child.ao"] = "version 3\nextends \"Metadata/Base\"\n", ["Metadata/Base.ao"] = Sounds };
            Equal(Lid, AoSoundEvents.OpeningEventOf("Metadata/Child.ao", path => files.GetValueOrDefault(path)), "a parent's sounds");
            Equal(null, AoSoundEvents.OpeningEventOf("Metadata/None.ao", path => files.GetValueOrDefault(path)), "a missing file");

            Equal("event:/Sound Effects/Chests/Keth/LidSG", AoSoundEvents.EventPaths(Lid)[0], "the event name");
            Equal("event:/Sound Effects/Chests/Spawn.ogg", AoSoundEvents.EventPaths("Audio/Sound Effects/Chests/Spawn.ogg%70")[1], "an older name, its volume dropped");
            Equal("Chests_4_0_G2_5_1_Effigies_Open_01", AoSoundEvents.FileName("Audio/Sound Effects/Chests/4.0/G2_5_1/Effigies/Open_01"), "a file name");
        }

        private static void SwitchesAreToldFromBreakables()
        {
            Equal(true, Switches.IsSwitch("Metadata/Terrain/Gallows/Act1/1_8/Objects/MausoleumSecretDoorSwitch"), "the mausoleum's switch");
            Equal(true, Switches.IsSwitch("Metadata/Terrain/Gallows/Act4/4_5_1/Objects/PrisonLever"), "a lever");
            Equal(false, Switches.IsSwitch("Metadata/Chests/Urns/Urn1"), "an urn");
            Equal("boulder", Breakables.Material("Metadata/Chests/Boulders/BoulderDirty1"), "a rock");
            Equal("rubble", Breakables.Material("Metadata/Chests/GoblinChests/GobRockPile01"), "a rock pile before a rock");
            Equal("bigpot", Breakables.Material("Metadata/Chests/TitanValleyPots/Pot01"), "a big pot before a pot");
            Equal("urn", Breakables.Material("Metadata/Chests/GraveyardDungeonChests/CryptUrn01"), "a crypt urn");
            Equal("egg", Breakables.Material("Metadata/Chests/BirdEggChests/BirdEggChest01"), "an egg");
            Equal("", Breakables.Material("Metadata/Chests/Village/Scarecrows/Scarecrow01"), "no material: the common sound");
            Equal(true, Breakables.IsCorpse("Metadata/Chests/CorpseChests_95702/PirateCorpse/PirateCorpseChest01"), "a corpse chest is a body");
            Equal(true, Breakables.IsCorpse("Metadata/Chests/Village/Impale01"), "the village's impaled victim is a body");
            Equal(true, Breakables.IsCorpse("Metadata/Chests/CarverTribeCow02"), "the Carver tribe's slaughtered cattle are remains, not a chest");
            Equal(false, Breakables.IsCorpse("Metadata/Chests/Village/Scarecrows/Scarecrow01"), "a scarecrow is not");
            Equal(false, Switches.IsSwitch("Metadata/Chests/LeverRoom/Chest1"), "only the object's own name counts");
        }

        private static void TwoNpcsAPlayerAndABodyAreAllHeard()
        {
            var scheduler = new EnemyCueScheduler(2, 100, 150, 600);
            var targets = new[]
            {
                new CueTarget(1, CueSynth.Layer.Friend, 0.2f, 0f, 0.8f),
                new CueTarget(2, CueSynth.Layer.Friend, -0.2f, 0f, 0.7f),
                new CueTarget(3, CueSynth.Layer.Friend, 0.5f, 0f, 0.2f),
                new CueTarget(4, CueSynth.Layer.Player, 0.4f, 0f, 0.5f),
                new CueTarget(5, CueSynth.Layer.PlayerDown, 1f, 0f, 0f),
                new CueTarget(6, CueSynth.Layer.None, 0f, 0f, 0.9f),
            };
            var played = new HashSet<uint>();
            for (var now = 0L; now < 2000; now += 10)
            {
                if (scheduler.Next(now, targets) is { } target)
                {
                    played.Add(target.Id);
                }
            }

            Equal("1 2 4 5 6", string.Join(" ", played.Order()), "the two nearest NPCs, the player, the body and the enemy; not the third NPC");
            var taps = CueSynth.Enemy(CueSynth.Layer.Player, 44100);
            var call = CueSynth.Enemy(CueSynth.Layer.PlayerDown, 44100);
            Equal(true, taps.Length > CueSynth.Tap(44100).Length && taps.All(sample => MathF.Abs(sample) <= 1f), "the player's double tap is longer than the NPC's, in range");
            Equal(true, call.Max(MathF.Abs) < taps.Max(MathF.Abs) && call.All(sample => MathF.Abs(sample) <= 1f), "the body's call is softer than the taps, in range");
        }

        private static void LifeWarningsSpeakOncePerFall()
        {
            var alarm = new VitalAlarm(10, 75, 50, 25);
            string Feed(params int[] values) => string.Join(" ", values.Select(value => alarm.Update(value)?.ToString() ?? "-"));
            Equal("- 75 50 - - 25", Feed(100, 70, 49, 45, 51, 20), "each threshold once on the way down");
            Equal("- 50", Feed(61, 40), "re-armed 10 points above");
            Equal("- 25", Feed(100, 10), "a big hit says only the lowest");

            var mana = new VitalAlarm(30, 75, 50, 25, 10);
            string Spend(params int[] values) => string.Join(" ", values.Select(value => mana.Update(value)?.ToString() ?? "-"));
            Equal("- 75 - - 50", Spend(100, 74, 90, 70, 49), "three quarters once, not again from 90");
            Equal("- - 75", Spend(79, 95, 74), "three quarters re-arms nearly full, half only 30 points above");
            Equal("- 50", Spend(80, 49), "half re-armed at 80");
        }

        private static void PhrasesFollowTheGameLanguage()
        {
            try
            {
                Localization.Detect("en");
                Equal("2 of 5", Announcements.ListPosition(2, 5), "english position");
                Equal("Life 25 percent", Announcements.LowLife(25), "english life");
                Equal("Wounded Man, 9 steps, up left, no route", Announcements.ScanEntry("Wounded Man", 9, Announcements.StickDirections[3], 0, null, false), "english scan entry");
                Equal("right", Announcements.StickDirections[0], "english direction");
                Equal("D-pad right", Announcements.ButtonName("DPadRight", false), "english button");

                Localization.Detect("es");
                Equal("2 de 5", Announcements.ListPosition(2, 5), "spanish position");
                Equal("Vida 25 por ciento", Announcements.LowLife(25), "spanish life");
                Equal("Wounded Man, 9 pasos, arriba a la izquierda, sin ruta", Announcements.ScanEntry("Wounded Man", 9, Announcements.StickDirections[3], 0, null, false), "spanish scan entry");
                Equal("Renly, 1 paso, abajo 3, luego izquierda", Announcements.ScanEntry("Renly", 1, "abajo", 3, "izquierda", true), "spanish scan entry with a turn");
                Equal("Punto de control, 40 pasos, abajo a la derecha, rodea: arriba a la izquierda 12, luego derecha",
                    Announcements.ScanEntry("Punto de control", 40, "arriba a la izquierda", 12, "derecha", true, straight: "abajo a la derecha"), "a walk round: the straight line first");
                Equal("Punto de control, 40 pasos, abajo, rodea: izquierda 40",
                    Announcements.ScanEntry("Punto de control", 40, "izquierda", 40, null, true, straight: "abajo"), "a walk round with one leg");
                Equal(true, StickDirection.GoesAround(3, 7, 40, 30), "a first leg opposite the line goes round");
                Equal(false, StickDirection.GoesAround(1, 0, 31, 30), "a leg one octant off, about as long, does not");
                Equal(true, StickDirection.GoesAround(0, 0, 60, 30), "twice the line goes round, whichever way it starts");
                Equal(2, StickDirection.Gap(7, 1), "octants wrap");
                Equal("cruceta derecha", Announcements.ButtonName("DPadRight", false), "spanish button");
                Equal("A", Announcements.ButtonName("Button4", false), "letters stay");
                Equal("Área: Sierraclara, nivel 2.", Announcements.Area("Sierraclara", 2), "area with its level");
                Equal("Área: Sierraclara.", Announcements.Area("Sierraclara"), "area level unknown");
                Equal("Nivel 4, nivel del área 2", Announcements.Levels(4, 2), "levels in the vitals");
                Equal("O GROSSO J, Guerrero, nivel 20", Announcements.OtherPlayer("O_GROSSO_J", "Guerrero", 20), "another player with level");

                Equal("es", Localization.ParseGameLanguage("[GENERAL]\nlanguage=en\n[LANGUAGE]\nlanguage=ES\n"), "ini section");

                // The Taiwanese client's config: its language, else its own default; the Steam one stays English.
                var taiwan = Localization.TaiwanConfigFile;
                Equal("zh-tw", Localization.GameLanguageOf(taiwan, "[DISPLAY]\nfullscreen=true\n"), "taiwan default");
                Equal("zh-TW", Localization.Normalize(Localization.GameLanguageOf(taiwan, null)), "taiwan file not written yet");
                Equal("en", Localization.GameLanguageOf(taiwan, "[LANGUAGE]\nlanguage=en\n"), "taiwan set to english");
                Equal(null, Localization.GameLanguageOf("poe2_production_Config.ini", "[DISPLAY]\n"), "steam default");
                var older = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
                Equal(taiwan, Localization.PickConfig(new (string, DateTime?)[] { ("poe2_production_Config.ini", older), (taiwan, older.AddHours(1)), ("poe2_production_XPA_Config.ini", null) }), "the config written last");
                Equal("poe2_production_Config.ini", Localization.PickConfig(Localization.ConfigFiles.Select(name => (name, (DateTime?)null))), "none written: steam's");
                Localization.Detect("auto");
                Equal(true, Localization.Languages.Contains(Localization.Language), "auto never throws");
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static void OtherLanguagesUsePhraseTables()
        {
            try
            {
                Equal("es", Localization.Normalize("ES"), "upper case code");
                Equal("pt", Localization.Normalize("pt-BR"), "regional code");
                Equal("zh-TW", Localization.Normalize("zh_tw"), "underscore code");
                Equal(null, Localization.Normalize("auto"), "auto is no language");

                Localization.Set("fr", new()
                {
                    ["Life {0} percent"] = "Vie à {0} pour cent",
                    ["left"] = "gauche",
                    ["{0} steps"] = "{0} pas",
                    ["{0}, {1}, {2}{3}"] = "{0} : {1}, {2}{3}",
                    [", no route"] = ", pas de chemin",
                    ["{0} of {1}"] = "{1} / {0} {2}",
                });
                Equal("Vie à 25 pour cent", Announcements.LowLife(25), "interpolated phrase by its format");
                Equal("gauche", Announcements.StickDirections[4], "plain phrase");
                Equal("up", Announcements.StickDirections[2], "missing phrase stays English");
                Equal("Una : 9 pas, gauche, pas de chemin", Announcements.ScanEntry("Una", 9, Announcements.StickDirections[4], 0, null, false), "nested phrases");
                Equal("2 of 5", Announcements.ListPosition(2, 5), "a broken translation falls back to English");
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static void ChatSpeakersGetASpace()
        {
            Equal("Renly: Esto es lo que tengo.", ChatDiff.Spoken("Renly:Esto es lo que tengo."), "speaker glued to the line");
            Equal("Una: Hola", ChatDiff.Spoken("Una: Hola"), "already spaced");
            Equal("Son las 12:30", ChatDiff.Spoken("Son las 12:30"), "a time keeps its colon");
            Equal("zzChopanz: Gran yelmo imperial", ChatDiff.Spoken("#zzChopanz:Gran yelmo imperial"), "global sign dropped");
            Equal("Ana: WTS", ChatDiff.Spoken("$Ana: WTS"), "trade sign dropped");
            Equal("Mantén presionado A para revivir", ControllerGlyphs.WithButton("Mantén presionado {0} para revivir", "A"), "1.0's revive slot filled with the button");
            Equal("Cofre", ControllerGlyphs.WithButton("Cofre", "A"), "a name without the slot kept");
            Equal(true, ChatDiff.IsEmptySpeech("yarkey:"), "a speaker with no words yet");
            Equal(true, ChatDiff.IsEmptySpeech("#zzChopanz: "), "a global speaker with no words yet");
            Equal(false, ChatDiff.IsEmptySpeech("yarkey: Vivo para luchar otro día."), "a remark");
            Equal(false, ChatDiff.IsEmptySpeech("Has entrado en Sierraclara."), "a notice has no speaker");
            var mine = new[] { "yarkey", string.Empty };
            Equal(true, ChatDiff.IsFrom("$yarkey: WTS botas", mine), "own trade line, said whatever the channel setting");
            Equal(true, ChatDiff.IsFrom("#<KAOS> yarkey:hola", mine), "own global line after a guild tag");
            Equal(true, ChatDiff.IsFrom("yarkey: ¡Necesito más tiempo!", mine), "own local remark");
            Equal(false, ChatDiff.IsFrom("#yarkeyz: hola", mine), "another player whose name starts the same");
            Equal(false, ChatDiff.IsFrom("@Para yarkey: hola", mine), "a whisper names its recipient, not the writer");
            Equal(false, ChatDiff.IsFrom("Son las 12:30", mine), "a line without a speaker");
            Equal(true, ChatDiff.IsPlayerChannel("#Ana: hola") && !ChatDiff.IsPlayerChannel("@De Ana: hola"), "whispers are not player channels");
            Equal("De Dahnte: hola", ChatDiff.Spoken("@De Dahnte:hola"), "whisper sign dropped");
            Equal("Ana: vamos", ChatDiff.Spoken("%Ana:vamos"), "party sign dropped");
        }

        private static void SmallCapsCaptionsGetACapital()
        {
            Equal("Reanudar juego", Announcements.Capitalised("reanudar juego"), "game menu entry");
            Equal("Confirmar A", Announcements.Capitalised("confirmar A"), "a button letter is not a capital word");
            Equal("kehgan, Nivel 2 Monje", Announcements.Capitalised("kehgan, Nivel 2 Monje"), "capitals in its words: as written");
            Equal("+ 0.0", Announcements.Capitalised("+ 0.0"), "no letter to raise");
            Equal(string.Empty, Announcements.Capitalised(string.Empty), "empty");
        }

        private static void QuestRewardIconsAreNamed()
        {
            Localization.Detect("es");
            Equal("gema de asistencia", QuestRewards.FromTextureKey("Art/2DItems/QuestItems/RewardSupportGem.dds|0,0,0,0|0"), "support gem");
            Equal("oro", QuestRewards.FromTextureKey("Art/2DItems/QuestItems/RewardGold.dds|0,0,0,0|0"), "gold");
            Equal("NewKind", QuestRewards.FromTextureKey("Art/2DItems/QuestItems/RewardNewKind.dds|0,0,0,0|0"), "a kind not known yet keeps its art name");
            Equal(null, QuestRewards.FromTextureKey("Art/2DItems/Currency/Ruthless/CoinPileTier1.dds|0,0,0,0|0"), "another image");
            Localization.Detect("en");
        }

        private static void MapPiecesAndPropsArePlaced()
        {
            const int sub = 23;
            var catalog = PlaceCatalog.Parse(@"{
                ""tiles"": { ""metadata/terrain/a/bridge_01.tdt"": ""bridge"", ""metadata/terrain/a/town.tdt"": ""mill"" },
                ""tileProps"": { ""metadata/terrain/a/bridge_01.tdt"": [[30, 5, ""cart""]] },
                ""rooms"": [ { ""arm"": ""town.arm"", ""anchors"": [[282, 252, ""waypoint""], [349, 237, ""well""]], ""props"": [[376, 211, ""cart""]] } ]
            }");
            var placements = new List<TilePlacement>
            {
                new("metadata/terrain/a/bridge_01.tdt", 0, 0, 0, new(0, 0)),
                new("metadata/terrain/a/bridge_01.tdt", 1, 0, 0, new(sub, 0)),
                new("metadata/terrain/a/bridge_01.tdt", 0, 0, 3, new(5 * sub, 2 * sub)),
                new("metadata/terrain/a/bridge_01.tdt", 1, 0, 3, new(6 * sub, 2 * sub)),
                new("metadata/terrain/a/bridge_01.tdt", 0, 0, 2, new(9 * sub, 2 * sub)),
                new("metadata/terrain/a/bridge_01.tdt", 0, 0, 9, new(12 * sub, 2 * sub)),
            };
            placements.AddRange(Enumerable.Range(0, 10).Select(i => new TilePlacement("metadata/terrain/a/town.tdt", i, 0, 0, new(i * sub, 10 * sub))));
            placements.AddRange(Enumerable.Range(0, 20).Select(i => new TilePlacement("metadata/terrain/a/grass.tdt", 0, 0, 0, new(i * sub, 20 * sub))));
            placements.AddRange(Enumerable.Range(0, 40).Select(i => new TilePlacement("metadata/terrain/blank.tdt", 0, 0, 0, new(i * sub, 30 * sub))));
            var map = PlaceMap.Build(catalog, placements, sub);
            Equal("bridge", map.KindAt(new Vector2(30, 10)), "a named tile's sub-tiles");
            Equal(null, map.KindAt(new Vector2(30, 10 * sub + 5)), "a kind covering most of the area is the area itself");
            Equal(4, map.Pieces.Count(piece => piece.Kind == "bridge"), "separate bridges");
            Equal($"30,5 {5 * sub + 5},{2 * sub + sub - 1 - 30} {9 * sub + sub - 1 - 30},{2 * sub + sub - 1 - 5}", string.Join(" ", map.Props.Select(prop => $"{prop.Grid.X},{prop.Grid.Y}")), "props turned with their tile, selectors 0, 3 and 2; an unknown turn leaves them out");
            Equal("9", string.Join(",", map.UnknownRotations), "and says which turn it was");
            Equal("5,5 1,6 1,2 5,1", string.Join(" ", Enumerable.Range(4, 4).Select(rotation => PlaceMap.Turn(rotation, new Vector2(1, 5), new Vector2(7, 8)) is { } at ? $"{at.X},{at.Y}" : "?")), "every selector turns the file's cell inside the placed footprint");
            Equal(false, map.MatchRooms(new[] { ("waypoint", new Vector2(282, 252)) }), "one anchor of two does not place a room");
            Equal(true, map.MatchRooms(new[] { ("waypoint", new Vector2(283, 252)), ("well", new Vector2(349, 236)) }), "both anchors place it");
            Equal(4, map.Props.Count, "the room's cart joins the tiles'");
            Equal("stairs down, stairs up, ballroom, columns", string.Join(", ", new[] { "stairs_down", "stairs_up", "ballroom", "pillar" }.Select(Announcements.PlaceName)), "the named kinds have their words");
        }

        private static void PlacesAreSaidOnceAsTheyChange()
        {
            var tracker = new PlaceTracker(23, 14, 45);
            var props = new List<(Vector2 Grid, string Kind)> { (new Vector2(100, 0), "cart") };
            var clock = 0L;
            string Walk(string? kind, float x, long after = 1000) => string.Join("+", tracker.Update(kind, new Vector2(x, 0), props, clock += after));
            Equal("", Walk("bridge", 0), "a piece waits one update");
            Equal("bridge", Walk("bridge", 2), "then it is said");
            Equal("", Walk("bridge", 4), "once");
            Equal("", Walk(null, 20), "plain ground near it keeps the name");
            Equal("", Walk("bridge", 24), "so the bridge's next piece is not news");
            Equal("cart", Walk(null, 90), "a prop in reach");
            Equal("", Walk(null, 95), "said once");
            Equal("", Walk(null, 200), "far away: forgotten");
            Equal("cart", Walk(null, 110), "and said again on the way back");
            Equal("", Walk("stairs", 300), "a new kind waits");
            Equal("stairs", Walk("stairs", 302), "and is said");
            Equal("", Walk(null, 330) + Walk("stairs", 320) + Walk("stairs", 321), "stepping off and on the stairs again nearby is not news");
            Equal("", Walk(null, 500) + Walk("stairs", 520), "far away it waits a step");
            Equal("", Walk("stairs", 522), "and still waits while it was said under 20 s ago");
            Equal("", Walk(null, 700, 30000) + Walk("stairs", 720), "later and far again: a step");
            Equal("stairs", Walk("stairs", 722), "then it is said");

            // A row of graves 30 cells apart was "tumba" 108 times in a day, 71 of them within 10 s of the last (play log 2026-11-13).
            var graveyard = new PlaceTracker(23, 14, 45);
            var graves = new List<(Vector2 Grid, string Kind)> { (new Vector2(0, 0), "tomb"), (new Vector2(30, 0), "tomb"), (new Vector2(60, 0), "tomb"), (new Vector2(70, 0), "cart"), (new Vector2(400, 0), "tomb") };
            string Stroll(float x) => string.Join("+", graveyard.Update(null, new Vector2(x, 0), graves, 0));
            Equal("tomb", Stroll(0), "the first grave");
            Equal("", Stroll(30), "the next one of the row is the same sight");
            Equal("cart", Stroll(62) + Stroll(66), "another kind among them is said");
            Equal("tomb", Stroll(400), "graves met again after leaving the row are news");
        }

        private static void PiecesAheadAreSaidAsTheyComeInSight()
        {
            var ahead = new LandmarkAhead(60, 12, 120);
            var places = new List<(Vector2 Grid, string Kind)>
            {
                (new Vector2(100, 0), "stairs_down"), (new Vector2(105, 10), "stairs_down"), (new Vector2(100, 20), "window"),
                (new Vector2(0, 0), "bridge"), (new Vector2(110, 0), "door"),
            };
            string Walk(float x) => string.Join("+", ahead.Update(new Vector2(x, 0), places).Select(place => $"{place.Kind}@{place.Grid.X}"));
            Equal("", Walk(0), "a piece underfoot on arrival is the step's line, not news ahead");
            Equal("", Walk(30), "nothing else in sight yet");
            Equal("stairs_down@100", Walk(45), "the stairs come in sight: the nearest piece, once for its kind");
            Equal("door@110", Walk(52), "another kind waits for the next update");
            Equal("", Walk(60), "furniture is not said ahead, and nothing twice");
            Equal("", Walk(100), "standing on them says nothing more here");
            Equal("", Walk(300), "far away: forgotten");
            Equal("door@110", Walk(160), "seen again on the way back, nearest first");
            Equal("stairs_down@105", Walk(161), "then the stairs, once for both pieces");
            Equal("bridge@0", Walk(55), "the bridge left behind unsaid is news when it comes in sight");
        }

        private static void AForkIsToldOnceWithoutTheWayBack()
        {
            var forks = new ForkTracker(awayCells: 100);
            string Walk(int? node, float x, string stem = "Fork", bool numbered = true) =>
                forks.Enter(node, new Vector2(x, 0), () => (stem, numbered)) is { } told ? $"{told.Name}{(told.Again ? " again" : string.Empty)}" : string.Empty;
            Equal("", Walk(null, 0), "no fork");
            Equal("Fork 1", Walk(7, 0), "walking into a fork names it");
            Equal("", Walk(7, 1), "staying in it is not news");
            Equal("", Walk(null, 50) + Walk(7, 2), "stepping out and back in nearby is not either");
            Equal("Fork with stairs", Walk(9, 60, "Fork with stairs", false), "a fork named after what stands in it");
            Equal("Fork with stairs 2", Walk(10, 70, "Fork with stairs", false), "a second of that name is numbered");
            Equal("", Walk(null, 300), "going far away");
            Equal("Fork 1 again", Walk(7, 5), "coming back keeps its name and says it was visited");

            // An open desert is one room hundreds of cells across: walking on through it and stepping out to a path's edge is no coming back.
            Equal("Room 1", Walk(20, 1000, "Room"), "walking into a wide room");
            Equal("", Walk(20, 1150) + Walk(20, 1300) + Walk(null, 1310) + Walk(20, 1320), "far from where it was entered, out a step and back in");
            Equal("", Walk(null, 1500), "going far from where the player last stood in it");
            Equal("Room 1 again", Walk(20, 1320), "coming back is news");

            var ways = new List<Vector2> { new(1, 0), new(0, -1), new(-1, 0.1f) };
            Equal(2, ForkTracker.WayBack(ways, new Vector2(-5, 0)), "the way nearest where the player came from is the way back");
            Equal(null, ForkTracker.WayBack(ways, new Vector2(0, 5)), "none within 60° of it: every way is told");

            Equal("Fork 2: dead end left, explored up", Announcements.Fork("Fork 2", false, ForkTracker.Tell(new[] { ("up", ForkWay.Explored), ("left", ForkWay.DeadEnd) })), "no new way: each side still told");
            Equal("Fork 2: Already explored", Announcements.Fork("Fork 2", false, ForkTracker.Tell(new[] { ("up", ForkWay.Explored), ("left", ForkWay.DeadEnd) }, brief: true)), "no new way, brief: said in a word");
            var told = ForkTracker.Tell(new[] { ("left", ForkWay.DeadEnd), ("up", ForkWay.GoesOn), ("right", ForkWay.GoesOn), ("down", ForkWay.Explored) });
            Equal("GoesOn up+right; DeadEnd left; Explored down", string.Join("; ", told.Select(group => $"{group.State} {string.Join("+", group.Sides)}")), "the way on first, sides grouped");
            Equal("Fork 2: goes on up and right, dead end left, explored down", Announcements.Fork("Fork 2", false, told), "said in one line");
            Equal("GoesOn up right", string.Join("; ", ForkTracker.Tell(new[] { ("up right", ForkWay.GoesOn), ("up right", ForkWay.Explored) }).Select(group => $"{group.State} {string.Join("+", group.Sides)}")), "a side that goes on is not also explored");
            var leads = new[] { ("up", Announcements.WayTo("The Red Vale", false)), ("left", Announcements.WayTo("Mud Burrow", false)), ("down", Announcements.WayTo("Grelwood", true)) }
                .ToLookup(lead => lead.Item1, lead => lead.Item2);
            var leading = ForkTracker.Tell(new[] { ("left", ForkWay.DeadEnd), ("up", ForkWay.GoesOn), ("right", ForkWay.GoesOn), ("down", ForkWay.Explored) }, leads);
            Equal("Fork 2: goes on right, goes on up toward The Red Vale, dead end left, explored down toward Grelwood, your quest", Announcements.Fork("Fork 2", false, leading), "a way names the known place it leads to, a dead end none");
            var brief = ForkTracker.Tell(new[] { ("left", ForkWay.DeadEnd), ("up", ForkWay.GoesOn), ("right", ForkWay.GoesOn), ("down", ForkWay.Explored) }, leads, brief: true);
            Equal("Fork 2: goes on right, goes on up toward The Red Vale, explored down toward Grelwood, your quest", Announcements.Fork("Fork 2", false, brief), "brief: the ways on, and an explored way only toward a known place");
            Equal("Fork 2: goes on up and right", Announcements.Fork("Fork 2", false, ForkTracker.Tell(new[] { ("left", ForkWay.DeadEnd), ("up", ForkWay.GoesOn), ("right", ForkWay.GoesOn), ("down", ForkWay.Explored) }, brief: true)), "brief: no dead ends or explored ways");
            Equal("Fork 2, you've been here", Announcements.Fork("Fork 2", true, Array.Empty<(ForkWay, IReadOnlyList<string>)>()), "a place come back to");
            Equal(("Area with fireplace", false), Announcements.ForkName(true, "fireplace"), "named after its furniture");
            Equal(("Ballroom", false), Announcements.ForkName(true, "ballroom"), "a ballroom is a room by itself");
            Equal(("Fork", true), Announcements.ForkName(false, null), "nothing in it: numbered");
            var manor = new Dictionary<string, int> { ["stairs"] = 37, ["organ"] = 1, ["fireplace"] = 13, ["window"] = 25 };
            Equal("organ", ForkTracker.MostTelling(new[] { "stairs", "organ", "window" }, manor), "the rarest piece in the area names the place");
            Equal("ballroom", ForkTracker.MostTelling(new[] { "stairs", "ballroom" }, manor), "a room-piece before any");
            Equal("stairs", ForkTracker.MostTelling(new[] { "stairs" }, manor), "stairs when they are all there is");
            Equal(null, ForkTracker.MostTelling(new[] { "unknown" }, manor), "nothing telling: none");
        }

        private static void ATooltipLineSwappedInPlaceIsSaid()
        {
            var bear = new[] { "Talismán", "Forma de oso", "Equipado: Set de armas" };
            var wolf = new[] { "Talismán", "Forma de hombre lobo", "Equipado: Set de armas" };
            const string focused = "Talismán cambiaformas, Talismán. Forma de oso. Equipado: Set de armas";
            string New(IReadOnlyList<string> said, IReadOnlyList<string> tooltip, string speech) =>
                string.Join(" | ", FocusDetails.NewTooltipLines(said, tooltip, speech));

            Equal("Forma de hombre lobo", New(bear, wolf, focused), "the form changed");
            Equal("Forma de oso", New(wolf, bear, focused), "and changed back, though the focus said it");
            Equal(string.Empty, New(bear, bear, focused), "nothing changed");
            Equal(string.Empty, New(Array.Empty<string>(), bear, focused), "built after the focus: all of it was said");
            Equal("Daño", New(new[] { "Talismán" }, new[] { "Talismán", "Daño" }, "Talismán"), "still building: only what the focus did not hold");
        }

        private static void OnlyASwappedLineCutsIn()
        {
            var bear = new[] { "Talismán", "Forma de oso" };
            Equal(true, FocusDetails.LineSwapped(bear, new[] { "Talismán", "Forma de hombre lobo" }), "another form");
            Equal(false, FocusDetails.LineSwapped(new[] { "Frasco", "Actualmente tiene 6 cargas" }, new[] { "Frasco", "Actualmente tiene 7 cargas" }), "a number ticking");
            Equal(false, FocusDetails.LineSwapped(new[] { "Talismán" }, bear), "still being built");
            Equal(false, FocusDetails.LineSwapped(bear, bear), "nothing changed");
        }

        private static void AGameNoticeLetsTheCursorThroughAndIsNotSaidTwice()
        {
            const string notice = "malgdhler ha recibido +10% a la resistencia al hielo.";
            const string copy = "+10% a la resistencia al hielo";
            var floor = new SpeechFloor();
            var start = new DateTime(2026, 11, 6, 23, 5, 4, DateTimeKind.Utc);
            floor.Sent(new string('x', 200), true, start); // an item's long text, 9 s
            var hold = SpeechFloor.MessageHoldMs(notice);
            Equal(true, floor.Keep(notice, true, hold, start.AddMilliseconds(400), yieldsToMoves: true), "the notice cuts the long text");
            Equal(true, floor.Echoes(copy, start.AddMilliseconds(600)), "the copy on screen is no news");
            Equal(false, floor.Echoes("Inventario lleno", start.AddMilliseconds(600)), "another message is");
            Equal(true, floor.Move("Grebas rústicas", true, start.AddMilliseconds(900)), "the cursor goes out at once");
            Equal(true, floor.Echoes(copy, start.AddMilliseconds(1000)), "a move does not bring the copy back");
            Equal(false, floor.Echoes(copy, start.AddMilliseconds(400 + hold + 1)), "said again once it is over");
        }

        private static void AnArmySlotIsSaidByItsRow()
        {
            // The army window's eight slots, two rows of four 64 px frames (2026-12-11), listed row by row.
            var slots = Enumerable.Range(0, 8).Select(at => (new Vector2(10 + (at % 4 * 70), 1200 + (at / 4 * 70)), new Vector2(64, 64))).ToList();
            Equal<(int, int, int)?>((0, 0, 4), UiSemantics.GridPlace(slots, 0), "the first troop opens row I");
            Equal<(int, int, int)?>((0, 2, 4), UiSemantics.GridPlace(slots, 2), "third of row I");
            Equal<(int, int, int)?>((1, 1, 4), UiSemantics.GridPlace(slots, 5), "second of row II");
            Equal<(int, int, int)?>(null, UiSemantics.GridPlace(slots.Take(4).ToList(), 1), "a single row has no row to tell");
            Equal<(int, int, int)?>(null, UiSemantics.GridPlace(slots, 8), "past the end");
            Localization.Detect("es");
            try
            {
                Equal("fila trasera, 2 de 4", Announcements.ArmyRowPlace(false, false, 2, 4), "row II, the back");
                Equal("enemigo, fila delantera, 1 de 4", Announcements.ArmyRowPlace(true, true, 1, 4), "the enemy grid");
                Equal("Llevas Hendidor ezomita, 7", Announcements.TroopHeld("Hendidor ezomita, 7"), "a troop on the cursor");
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static void ATroopsPicturesAreItsTagsAndWeakness()
        {
            const string folder = "Art/2DArt/UIImages/InGame/Conquerors/";
            Equal("Human", TroopIcons.Word(folder + "IconTagHuman.dds|0,0,28,28|0"), "the head before the name");
            Equal("Melee", TroopIcons.Word(folder + "IconTagMelee.dds|0,0,28,28|0"), "the sword beside it");
            Equal("Weak to fire", TroopIcons.Word(folder + "IconEnemyResistanceFireWeak.dds|0,0,28,28|0"), "the red flame on the portrait");
            Equal("Resists physical damage", TroopIcons.Word(folder + "IconEnemyArmourStrong.dds"), "armour is physical");
            Equal<string?>(null, TroopIcons.Word(folder + "IconPower.dds|0,0,28,28|0"), "power is a unit, said with its number");
            Equal<string?>(null, TroopIcons.Word(folder + "LargePortraitMercenaryAxe.dds"), "the portrait says nothing");
        }

        private static void HighResolutionGlyphsKeepTheirButtons()
        {
            const string folder = "Art/Textures/Interface/2D/2DArt/UIImages/Common/Gamepad/";
            var previous = ControllerGlyphs.PlayStationSeen;
            try
            {
                foreach (var family in new[] { "XboxOne", "DualSense", "DUALSHOCK4", "SteamDeck" })
                {
                    var ps = family is "DualSense" or "DUALSHOCK4";
                    foreach (var file in new[] { "Button4", "Button1", "DPadUp", "RightStickButton2" })
                    {
                        var key = $"{folder}{family}/4K/{file}.dds|0,0,58,58|0";
                        Equal(file, ControllerGlyphs.GlyphFile(key), key);
                        Equal(Announcements.ButtonName(file, ps), ControllerGlyphs.FromTextureKey(key), key);
                    }

                    Equal(Announcements.ButtonName("Button4", ps), ControllerGlyphs.FromMarkup("<<xbox_button_a>>"), family);
                    Equal(Announcements.ButtonName("Button1", ps), ControllerGlyphs.FromTextureKey($"{folder}{family}/Button1.dds"), family);
                }

                Equal(null, ControllerGlyphs.FromTextureKey("Art/Other/4K/Button4.dds"), "not a pad glyph");
            }
            finally
            {
                ControllerGlyphs.FromTextureKey(folder + (previous ? "DualSense" : "XboxOne") + "/Button4.dds");
            }
        }

        private static void DialogueServicesCanBeReadAgain()
        {
            const string shop = "Buy or Sell Items, X";
            var topic = new AccessibleUiNode { Text = "Introduction", Role = UiRole.ListItem, Shortcuts = new[] { shop } };
            Equal("Introduction", Announcements.Focused(topic, true), "moving between topics does not repeat the shop");
            Equal(shop, Announcements.Details(topic), "holding L3 repeats the service and its button");
        }

        private static void ConfirmGlyphMarksTheEntryBesideIt()
        {
            // Three dialogue options stacked 30 px apart, 200 px wide.
            var entries = new List<(System.Numerics.Vector2 Position, System.Numerics.Vector2 Size)>
            {
                (new(100, 100), new(200, 30)),
                (new(100, 130), new(200, 30)),
                (new(100, 160), new(200, 30)),
            };
            Equal(1, UiSemantics.NearestRect(entries, new(150, 145)), "glyph inside the second entry");
            Equal(2, UiSemantics.NearestRect(entries, new(80, 172)), "glyph drawn left of the third entry");
            Equal(0, UiSemantics.NearestRect(entries, new(80, 90)), "glyph above the list");
            Equal(-1, UiSemantics.NearestRect(new List<(System.Numerics.Vector2, System.Numerics.Vector2)>(), new(0, 0)), "no entries");
        }
    }
}
