namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Text.RegularExpressions;

    /// <summary>
    ///     What an entity's minimap icon (a MinimapIcons.dat row) or a tile of the area's layout tells the scanner about the
    ///     map's marks: signs, quest targets, boss rooms (docs/research/minimap.md).
    /// </summary>
    public static class MinimapMarks
    {
        /// <summary>Readable signs and plaques ("Pueblo de Ogham", "Proclamación de Asinia"): typed NPC by the game, never characters.</summary>
        public const string StoryGlyph = MinimapIconIds.StoryGlyph;

        public const string SignKind = "sign";

        public const string BossRoomKind = "boss_room";

        public const string LandmarkKind = "landmark";

        /// <summary>A scanner entry's kind for a named room the player has seen (the scanner's places).</summary>
        public const string NamedRoomKind = "named_room";

        /// <summary>What the quest's own icon marks and has no kind of its own; also the key of the sound it makes, whose volume it follows.</summary>
        public const string QuestObjectKind = "quest_item";

        /// <summary>
        ///     A ritual altar's icon, "RitualRuneFinished" once done: the league's altars and the campaign's own (Freythorn's
        ///     CanopyRitualAltar, the King in the Mists' CanopyBossRitualAltar; their .ot files, 2026-10-29).
        /// </summary>
        public const string RitualIcon = MinimapIconIds.Ritual;

        /// <summary>
        ///     An essence: a crystal (Metadata/MiscellaneousObjects/Monolith, component Monolith) holding a rare monster at the same
        ///     grid cell; A frees the monster, which drops the essence when slain (dump 2026-11-10, Mansión de Ogham).
        /// </summary>
        public const string EssenceIcon = MinimapIconIds.Essence;

        public const string RitualDoneIcon = MinimapIconIds.RitualDone;

        public const string RitualDoneKind = "ritual_done";

        public static bool IsRitualAltar(string icon) => icon.StartsWith(RitualIcon, StringComparison.Ordinal);

        /// <summary>
        ///     The scanner kind of a league device by its icon. A finished altar has its own: it stays listed, the tribute is
        ///     spent there, but its sound drew the player to nothing (user 2026-11-04).
        /// </summary>
        public static string DeviceKind(string icon) => icon == RitualDoneIcon ? RitualDoneKind : IsRitualAltar(icon) ? "ritual" : IsQuestIcon(icon) ? QuestObjectKind : "encounter";

        /// <summary>
        ///     How far (grid cells) the minimap points to a campaign boss's room: MinimapIcons +0x12 (the pointer's reach) is
        ///     400 for MillerActive, CroneActive, MudBurrowerActive, HusbandActive, WifeActive; the radar table names these arenas.
        /// </summary>
        public const float CampaignBossPointerCells = 400;

        /// <summary>
        ///     How far (grid cells) the minimap marks a rare or unique monster: MinimapIcons +0x12 is 250 on RareMonsterAlive and
        ///     UniqueMonsterAlive (rows 802-805), tested as a squared distance each frame (0x214CCE0; docs/research/map-marks.md §4).
        /// </summary>
        public const float MonsterIconCells = 250;

        /// <summary>The same for a map boss's house (LootFilterLargeRedUpsideDownHouse, the arenas the table does not name): 250.</summary>
        public const float MapBossPointerCells = 250;

        /// <summary>The object marking a boss's arena (Metadata/Monsters/Crowbell/Objects/BossRoomMinimapIcon); its icon turns grey once the boss is dead.</summary>
        private const string BossRoomObject = "BossRoomMinimapIcon";

        /// <summary>The same for a Conquerors battlefield (Battlefields/Act1/ForestCamp/Objects/ArenaMinimapIcon, icon ConquerorsBossActive).</summary>
        private const string BattleArenaObject = "/ArenaMinimapIcon";

        /// <summary>
        ///     How the game names the files of the objects that are only a mark on the minimap: 331 of them, secret places, boss
        ///     rooms, a temple's rooms and treasuries (`Poe2UiExtract cat-all MinimapIcon`, 2026-12-12). All but two have no Render.
        /// </summary>
        private const string MarkFile = "MinimapIcon";

        /// <summary>An arena's tile and its mark this near (grid cells) are one arena: the tile's place is its corner's, the mark stands in the middle.</summary>
        private const float SameArenaCells = 100f;

        /// <summary>A radar-table label "Boss - Captain Hartlin": the name follows.</summary>
        private const string BossLabelPrefix = "Boss - ";

        /// <summary>Words of a tile file or label that mean a boss's arena (the radar table and the game's own tile names).</summary>
        private static readonly string[] ArenaWords = { "boss", "arena" };

        /// <summary>Words of a tile file that lead to an arena or sit beside it rather than hold it.</summary>
        private static readonly string[] WayWords = { "transition", "stairs", "door", "entrance", "_side", "medallion" };

        /// <summary>Radar-table labels of an arena-named tile that is not where the boss is fought.</summary>
        /// <remarks>The last four are places the game marks as a secret or a landmark, with no boss (`Poe2UiExtract note-marks`, 2026-12-12).</remarks>
        private static readonly string[] NotBosses =
        {
            "entrance", "transition", "beacon", "medallion", "stairs", "boss stairs", "forgotten corpses", "idol 1", "rares", "crop circle",
        };

        /// <summary>Words of a tile file or label that mean a way on: stairs, a door, a transition, a walkway between two areas.</summary>
        private static readonly string[] OnwardWords = { "transition", "stair", "door", "entrance", "exit", "walkway", "way back", "_to_" };

        /// <summary>A tile file named for the two areas it joins ("AggoratToSunkenCity_Present_01").</summary>
        private static readonly Regex JoinsAreas = new("[a-z]To[A-Z]", RegexOptions.CultureInvariant);

        /// <summary>Radar-table labels of ways whose tile and words do not say so: the caves past the Glacial Tarn, the end of the gates.</summary>
        private static readonly string[] OnwardLabels = { "howling caves", "gates end" };

        /// <summary>Radar-table labels of places on a tile named after a way: the Hooded One's tree stands on "GrimtangleTransitionDown_02".</summary>
        private static readonly string[] PlaceLabels = { "tree of souls" };

        /// <summary>Radar-table labels that call the place a boss room and name no one.</summary>
        private static readonly string[] BareLabels = { "boss", "bosses", "arena", "boss room" };

        /// <summary>The icon of a boss already slain or a secret already found: the "…Inactive" rows (unlabelled) and a map boss's grey house.</summary>
        public static bool IsSpent(string icon) =>
            icon.EndsWith("Inactive", StringComparison.Ordinal) || icon.EndsWith("InActive", StringComparison.Ordinal) ||
            icon.Contains("Grey", StringComparison.Ordinal);

        /// <summary>
        ///     A mark the game lights on what is still to do and dims once done (`RustObeliskActive` → `RustObeliskInactive`,
        ///     docs/research/minimap.md): on a named object to use it is the quest's, whatever the tracker says.
        /// </summary>
        public static bool IsLitMark(string icon) =>
            icon != MinimapIconIds.ReforgingBench && icon.EndsWith("Active", StringComparison.Ordinal) && !icon.EndsWith("NotActive", StringComparison.Ordinal) && !IsSpent(icon);

        /// <summary>Whether an object is only a mark on the minimap, by its file; a treasury's is listed on its own (<see cref="Treasuries"/>).</summary>
        public static bool IsMarkObject(string path) =>
            path.AsSpan(path.LastIndexOf('/') + 1).Contains(MarkFile, StringComparison.OrdinalIgnoreCase) && !Treasuries.IsMark(path);

        /// <summary>What a mark's lit and spent icons share ("HuntingGroundsSecret" of "…Active" and "…Inactive").</summary>
        public static string MarkKey(string icon)
        {
            foreach (var state in new[] { "Inactive", "InActive", "Active" })
            {
                if (icon.EndsWith(state, StringComparison.Ordinal))
                {
                    return icon[..^state.Length];
                }
            }

            return icon;
        }

        /// <summary>
        ///     What the scanner lists a mark with no body as: <see cref="PointOfInterest"/> while the minimap draws it. The game
        ///     hides some until they are found (Act 4's waterfall), and a hidden byte that cannot be read tells nothing.
        /// </summary>
        public static (string Kind, string Label, bool Defeated)? MarkShown(string path, string icon, string label, byte? hidden) =>
            hidden == 0 ? PointOfInterest(path, icon, label) : null;

        /// <summary>
        ///     Whether a boss room known from the area's tiles and one the game marks are the same arena, to be said once: by the
        ///     name, side by side, or the area's only tile and only mark within the mark's reach of each other.
        /// </summary>
        public static bool IsSameArena(ScanEntry tile, ScanEntry mark, int tileRooms, int markRooms, float worldPerCell)
        {
            if (tile.Subject.Length > 0 && string.Equals(tile.Subject, mark.Subject, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var cells = Vector2.Distance(new Vector2(tile.WorldX, tile.WorldY), new Vector2(mark.WorldX, mark.WorldY)) / worldPerCell;
            return cells <= (tileRooms == 1 && markRooms == 1 ? MapBossPointerCells : SameArenaCells);
        }

        /// <summary>
        ///     One arena's entry where the game marks the fight: the tile's, as its name tells the reward and its id is the one the
        ///     guide follows, at the mark's place, and with the mark's name when it has none of its own.
        /// </summary>
        public static ScanEntry AtTheMark(ScanEntry tile, ScanEntry mark)
        {
            var placed = tile with { WorldX = mark.WorldX, WorldY = mark.WorldY };
            return tile.Subject.Length == 0 && mark.Subject.Length > 0 ? placed with { Name = mark.Name, Subject = mark.Subject } : placed;
        }

        public static bool IsBossRoom(string path) => 
            path.Contains(BossRoomObject, StringComparison.OrdinalIgnoreCase) || path.Contains(BattleArenaObject, StringComparison.OrdinalIgnoreCase);

        public static bool IsQuestIcon(string icon) => Array.IndexOf(MinimapIconIds.Quest, icon) >= 0;

        /// <summary>
        ///     The boss in a radar-table label of a tile ("Asinia", "Beira of the Rotten (10% Cold Res)"), empty when the label
        ///     names no one ("Boss", "Bosses", the tile's own file name); null when the tile is no boss's arena: the file
        ///     names none ("TombBoss_ArenaFloor", "HagWitchArena_03", "Qimah_bossroom") and neither does the label
        ///     ("Crowbell Arena (+2 Passive)" on DolmenDeAzutan_03), or the tile is a way in ("Arena_Transition_01",
        ///     "HoltenBossStairsDown_01") or a thing beside it ("Medallion", "Beacon").
        /// </summary>
        public static string? ArenaBoss(string tileKey, string label)
        {
            var file = TileFile(tileKey);
            var trimmed = label.Trim();
            if (HasAny(file, WayWords) || Array.IndexOf(NotBosses, WithoutNote(trimmed).ToLowerInvariant()) >= 0 ||
                !(HasAny(file, ArenaWords) || HasAny(trimmed, ArenaWords)))
            {
                return null;
            }

            if (Array.IndexOf(BareLabels, trimmed.ToLowerInvariant()) >= 0 || trimmed == file || (trimmed.Contains('_') && !trimmed.Contains(' ')))
            {
                return string.Empty;
            }

            return trimmed.StartsWith(BossLabelPrefix, StringComparison.OrdinalIgnoreCase) ? trimmed[BossLabelPrefix.Length..].Trim() : trimmed;
        }

        /// <summary>
        ///     Whether a radar-table row that names no area is still a way on ("Stairs Down", "Way back", a transition tile), not a
        ///     place to visit: Areagne's hut, Una's lute and Renly's tools were listed among the exits (user `oasis1701`,
        ///     2026-12-11). By the tile's file and the label; a row in doubt stays a way.
        /// </summary>
        public static bool IsWay(string tileKey, string label)
        {
            var name = WithoutNote(label).ToLowerInvariant();
            return Array.IndexOf(PlaceLabels, name) < 0 &&
                   (Array.IndexOf(OnwardLabels, name) >= 0 || HasAny(TileFile(tileKey), OnwardWords) || JoinsAreas.IsMatch(TileFile(tileKey)) || HasAny(label, OnwardWords));
        }

        /// <summary>
        ///     Whether a named room is a place the radar table names too, its note aside: the Tree of Souls was listed under both,
        ///     the room by its centre and the row by its tile's corner (user `oasis1701`, 2026-12-11).
        /// </summary>
        public static bool IsSameRoom(ScanEntry named, ScanEntry room, float reachWorld) =>
            named.IsNamedGround && room.Kind == NamedRoomKind &&
            string.Equals(WithoutNote(named.Name), room.Name, StringComparison.OrdinalIgnoreCase) &&
            Vector2.Distance(new Vector2(named.WorldX, named.WorldY), new Vector2(room.WorldX, room.WorldY)) <= reachWorld;

        /// <summary>A label without the radar table's reward note: "Beira of the Rotten (10% Cold Res)" → "Beira of the Rotten".</summary>
        public static string WithoutNote(string label)
        {
            var note = label.IndexOf(" (", StringComparison.Ordinal);
            return (note > 0 ? label[..note] : label).Trim();
        }

        /// <summary>
        ///     Whether the boss of a room known only from the area's tiles is slain. The tiles and the radar table's reward
        ///     note never change, so the answer comes from what was seen: the game's own boss-room mark gone spent (the same
        ///     boss by its label, or the area's one mark for its one room) or a boss of that name seen defeated here.
        /// </summary>
        /// <param name="subject">Whom the room's label names, without the reward note; empty for an unnamed arena.</param>
        /// <param name="tileRooms">How many boss rooms the area's tiles hold.</param>
        /// <param name="gameMarks">The game's boss-room marks seen in this area: their label and whether the icon is spent.</param>
        /// <param name="defeated">Names of the bosses whose defeat was seen in this area.</param>
        public static bool RoomDefeated(string subject, int tileRooms, IReadOnlyCollection<(string Label, bool Spent)> gameMarks, IReadOnlyCollection<string> defeated)
        {
            bool Same(string name) => subject.Length > 0 && name.Length > 0 &&
                                      (name.Contains(subject, StringComparison.OrdinalIgnoreCase) || subject.Contains(name, StringComparison.OrdinalIgnoreCase));
            if (defeated.Any(Same) || gameMarks.Any(mark => mark.Spent && Same(mark.Label)))
            {
                return true;
            }

            // One arena and one mark are the same room whatever each is called; a mark still live says the boss is too.
            return tileRooms == 1 && gameMarks.Count == 1 && gameMarks.First().Spent;
        }

        /// <summary>Whether a tile the radar table does not name holds a boss's arena, from its file alone.</summary>
        public static bool IsArenaTile(string tileKey) => ArenaBoss(tileKey, string.Empty) != null;

        /// <summary>The tile's file name without folder, extension or sub-tile ("…/TombBoss_ArenaFloor.tdtx:2-y:2" → "TombBoss_ArenaFloor").</summary>
        public static string TileFile(string tileKey)
        {
            var start = tileKey.LastIndexOf('/') + 1;
            var end = tileKey.IndexOf(".tdt", start, StringComparison.OrdinalIgnoreCase);
            return end < 0 ? tileKey[start..] : tileKey[start..end];
        }

        /// <summary>
        ///     The groups <paramref name="spots"/> fall into (indices into it), a spot within <paramref name="reach"/> of
        ///     another joining its group: one arena's pieces lie side by side, two arenas tiles apart.
        /// </summary>
        public static List<List<int>> Groups(IReadOnlyList<Vector2> spots, float reach)
        {
            var grouped = new bool[spots.Count];
            var groups = new List<List<int>>();
            for (var seed = 0; seed < spots.Count; seed++)
            {
                if (grouped[seed])
                {
                    continue;
                }

                var members = new List<int> { seed };
                grouped[seed] = true;
                for (var next = 0; next < members.Count; next++)
                {
                    for (var other = 0; other < spots.Count; other++)
                    {
                        if (!grouped[other] && Vector2.Distance(spots[members[next]], spots[other]) <= reach)
                        {
                            grouped[other] = true;
                            members.Add(other);
                        }
                    }
                }

                groups.Add(members);
            }

            return groups;
        }

        /// <summary>A radar-table label of a way that leads to the boss ("Boss stairs"), not of the arena itself.</summary>
        public static bool IsBossWay(string label) => label.Contains(ArenaWords[0], StringComparison.OrdinalIgnoreCase) && HasAny(label, WayWords);

        /// <summary>
        ///     The nearest of the game's exits within <paramref name="reachCells"/> that a radar-table note names in more words
        ///     (the game's "Stairs" under the note "Boss stairs"), or -1: one way, told by the note.
        /// </summary>
        public static int NotedExit(IReadOnlyList<(string Name, Vector2 Cell)> exits, string note, Vector2 noteCell, float reachCells)
        {
            var noteWords = note.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var best = -1;
            var bestAway = reachCells;
            for (var i = 0; i < exits.Count; i++)
            {
                var words = exits[i].Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var away = Vector2.Distance(exits[i].Cell, noteCell);
                if (words.Length > 0 && words.Length < noteWords.Length && away <= bestAway &&
                    words.All(word => noteWords.Contains(word, StringComparer.OrdinalIgnoreCase)))
                {
                    (best, bestAway) = (i, away);
                }
            }

            return best;
        }

        private static bool HasAny(string text, string[] words) => words.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        ///     The scanner's kind for a mark the minimap draws with a label or as a boss's arena, with its label and whether the
        ///     boss is slain; null for what is no point of interest (unlabelled icons, a secret already found, a sign).
        /// </summary>
        public static (string Kind, string Label, bool Defeated)? PointOfInterest(string path, string icon, string label)
        {
            if (IsBossRoom(path))
            {
                return (BossRoomKind, label, IsSpent(icon));
            }

            return label.Length > 0 && !IsSpent(icon) && icon != StoryGlyph ? (IsQuestIcon(icon) ? QuestObjectKind : LandmarkKind, label, false) : null;
        }

        /// <summary>The kind of an entity with this icon: under the quest's own, one without a kind is a quest object, and sounds like one (user 2026-11-07).</summary>
        public static string KindUnder(string icon, string kind) => kind.Length == 0 && IsQuestIcon(icon) ? QuestObjectKind : kind;

        public const string StashKind = "stash";

        public const string WellKind = "well";

        /// <summary>A crafting or salvage bench (`CraftingBenchIcon`): it sounded nothing (the owner, 2026-11-19).</summary>
        public const string BenchKind = "bench";

        /// <summary>The Reforging Bench: it rang as a quest object for its "Active" icon (the owner, 2026-11-24).</summary>
        public const string ReforgeKind = "reforging_bench";

        /// <summary>The Verisium Anvil: its icon is no `CraftingBench*`, so it sounded nothing (the owner, 2026-11-26).</summary>
        public const string AnvilKind = "verisium_anvil";

        /// <summary>The Map Device that opens the Atlas: it sounded only while a quest named it (the owner, 2026-11-28).</summary>
        public const string MapDeviceKind = "map_device";

        /// <summary>A town service by its minimap icon ("StashPlayer", "HealingWell"; entity dump of G2_town, 0.5.5f), or empty.</summary>
        public static string ServiceKind(string icon) =>
            icon.StartsWith("Stash", StringComparison.Ordinal) ? StashKind : icon == "HealingWell" ? WellKind
            : icon.StartsWith("CraftingBench", StringComparison.Ordinal) ? BenchKind
            : icon is MinimapIconIds.ReforgingBench or MinimapIconIds.ConquerorsBench || icon.StartsWith(MinimapIconIds.TempleBenchPrefix, StringComparison.Ordinal) ? ReforgeKind
            : icon == MinimapIconIds.VerisiumAnvil ? AnvilKind
            : icon == MinimapIconIds.MapDevice ? MapDeviceKind : string.Empty;

        /// <summary>The kinds <see cref="ServiceKind"/> gives: with a sound of their own, never the quest object's.</summary>
        public static bool IsService(string kind) => kind is StashKind or WellKind or BenchKind or ReforgeKind or AnvilKind or MapDeviceKind;

        /// <summary>
        ///     A named barrier a campaign area made for itself, such as the Ancient Seal at Balbala's door (Act2/2_2/Objects/BossDoor,
        ///     user 2026-11-07), and not a dungeon's plain door (Metadata/MiscellaneousObjects/Door), a hideout's or a league's.
        /// </summary>
        public static bool IsStoryBarrier(string path) => path.StartsWith("Metadata/Terrain/Gallows/Act", StringComparison.Ordinal);

        /// <summary>
        ///     A cage the quest wants opened by its file (RisuCage, KaruiElderCage): of the 62 objects with a quest icon only these
        ///     and three others have no display_text (sweep of the .ot files, 2026-11-07).
        /// </summary>
        public static bool IsCage(string path) => path.EndsWith("Cage", StringComparison.Ordinal);

        /// <summary>A character's name without their title: "Risu" of "Risu, Desertora faridun".</summary>
        public static string BareName(string name) => name.Split(',')[0].Trim();
    }
}
