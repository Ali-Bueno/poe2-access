namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     The open ground of a Conquerors battlefield, left for last once the castle opens: the exploring guide led back to it,
    ///     away from the commander, in the Corrupted Hamlet and the Crimson Cemetery (`oasis1701`, 2026-12-12).
    /// </summary>
    public static class BattlefieldTests
    {
        private const string Shared = "Metadata/MiscellaneousObjects/Conquerors/";
        private const int Width = 1600, Height = 600, Row = Width / 2;

        /// <summary>The gateway through the castle's wall, and the cells its force field closes.</summary>
        private const int GateLeft = 700, GateRight = 708, GateTop = 290, GateBottom = 310;
        private static readonly Vector2 AtTheGate = new(660, 300);

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(OnlyTheCastlesForceFieldIsTheGate), OnlyTheCastlesForceFieldIsTheGate),
            (nameof(TheGroundHeldIsTakenOnceAsTheForceFieldFirstOpens), TheGroundHeldIsTakenOnceAsTheForceFieldFirstOpens),
            (nameof(TheBattlefieldComesAfterAllTheCastlesGround), TheBattlefieldComesAfterAllTheCastlesGround),
            (nameof(CastleGroundIsListedHoweverMuchOfTheBattlefieldIsNearer), CastleGroundIsListedHoweverMuchOfTheBattlefieldIsNearer),
            (nameof(ABlockOnTheCastlesWallGoesToTheSideWithMoreOfIt), ABlockOnTheCastlesWallGoesToTheSideWithMoreOfIt),
            (nameof(TheGuideLeavesTheBattlefieldOnlyForSomethingBetter), TheGuideLeavesTheBattlefieldOnlyForSomethingBetter),
            (nameof(TheBattlefieldIsKeptWithTheArea), TheBattlefieldIsKeptWithTheArea),
            (nameof(TheBattlefieldIsNamed), TheBattlefieldIsNamed),
        };

        /// <summary>Every battlefield's entrance room holds one to three of them (the rooms' files, build of 2026-12-12); a siege map's gate and the arena's are others.</summary>
        private static void OnlyTheCastlesForceFieldIsTheGate()
        {
            Equal(true, Battlefield.IsGate(Shared + "CastleForceFieldDoor"), "the force field up until the army is beaten");
            foreach (var other in new[] { Shared + "CastleForceFieldController", Shared + "CastleDoor", Shared + "CastleDoorInteractable", Shared + "CastleDoorOpen",
                         "Metadata/MiscellaneousObjects/BossForceFieldDoorVisuals", "Metadata/MiscellaneousObjects/Door", string.Empty })
            {
                Equal(false, Battlefield.IsGate(other), other);
            }
        }

        private static void TheGroundHeldIsTakenOnceAsTheForceFieldFirstOpens()
        {
            var (first, second) = (new byte[4], new byte[4]);
            var field = new Battlefield();
            Equal(null, field.Opened(), "never seen shut (the mod started after it opened): nothing is known of it");
            field.Shut(first, 2, new Vector2(1, 1));
            field.Shut(second, 2, new Vector2(2, 1));
            var held = field.Opened();
            Equal(true, ReferenceEquals(second, held?.Grid) && held?.From == new Vector2(2, 1), "the ground as it was last held");
            Equal(null, field.Opened(), "its second door, 0.3 s later, changes nothing");
            field.Shut(first, 2, new Vector2(3, 1));
            Equal(null, field.Opened(), "a force field up again behind the player does not make the castle the battlefield");

            field.Clear();
            field.Shut(first, 2, new Vector2(1, 1));
            Equal(true, field.Opened() != null, "another area starts over");

            field.Clear();
            field.Restored();
            field.Shut(first, 2, new Vector2(1, 1));
            Equal(null, field.Opened(), "back in an area whose battlefield was kept: it stays as it was");
        }

        /// <summary>The castle's wall between a battlefield and a castle, with the gateway open or held by the force field.</summary>
        private static byte[] Map(bool open, params (int Left, int Top, int Right, int Bottom)[] castle)
        {
            var rooms = new List<(int, int, int, int)> { (20, 10, GateLeft, 590) };
            if (open)
            {
                rooms.Add((GateLeft, GateTop, GateRight, GateBottom));
            }

            rooms.AddRange(castle);
            return MapRadarTests.Carved(Width, Height, rooms.ToArray());
        }

        /// <summary>The player came along the middle of the battlefield to the gate: what lies to the sides is unseen.</summary>
        private static ExplorationMap Crossed()
        {
            var map = new ExplorationMap();
            for (var x = 60; x <= 740; x += 20)
            {
                map.Visit(new Vector2(x, 300), Width, Height);
            }

            return map;
        }

        private static void TheBattlefieldComesAfterAllTheCastlesGround()
        {
            (int, int, int, int)[] shortBranch = { (GateRight, 280, 1010, 320) };
            var open = Map(true, shortBranch);
            var map = Crossed();
            var before = map.Frontier(open, Row, AtTheGate, 8);
            Equal(true, before[0].Cell.X < GateLeft && before[0].Size >= UnseenSize.Medium, "as it was: the battlefield's sides first, being larger than what is left of the castle");

            Equal(true, map.LeaveForLast(ExplorationMap.GroundOf(Map(false, shortBranch), Row, AtTheGate)), "the ground held while the force field was up");
            Equal(true, map.OnBattlefield(new Vector2(100, 60)) && !map.OnBattlefield(new Vector2(900, 300)), "it ends at the gate");
            var after = map.Frontier(open, Row, AtTheGate, 8);
            var castle = after.Where(place => place.Cell.X > GateRight).ToList();
            Equal(true, castle.Count > 0 && castle.All(place => !place.OnBattlefield), "the castle's ground is not the battlefield's");
            Equal(true, after.Where(place => place.Cell.X < GateLeft).All(place => place.OnBattlefield), "and the battlefield's is told apart");
            Equal(false, after[0].OnBattlefield, "the castle's first");
            Equal(true, after.Any(place => place.OnBattlefield), "the battlefield stays listed: it is unexplored");

            Equal(true, ExplorationMap.Rank(ExplorationMap.SmallKind) < ExplorationMap.Rank(ExplorationMap.BattlefieldKind) &&
                        ExplorationMap.Rank(ClosedDoors.Kind) < ExplorationMap.Rank(ExplorationMap.BattlefieldKind) &&
                        ExplorationMap.Rank(ExplorationMap.BarrierGroundKind) < ExplorationMap.Rank(ExplorationMap.BattlefieldKind),
                "a castle's small room, its door to open and its gate still to be broken all come before it");
            Equal(true, ExplorationMap.Rank(ExplorationMap.BattlefieldKind) < ExplorationMap.Rank(ExplorationMap.PocketKind), "a nook, which the guide never leads to, after it");
        }

        private static void CastleGroundIsListedHoweverMuchOfTheBattlefieldIsNearer()
        {
            (int, int, int, int)[] shortBranch = { (GateRight, 280, 1010, 320) };
            var map = Crossed();
            map.LeaveForLast(ExplorationMap.GroundOf(Map(false, shortBranch), Row, AtTheGate));
            var only = map.Frontier(Map(true, shortBranch), Row, AtTheGate, 1);
            Equal(false, only.Single().OnBattlefield, "the one place kept is the castle's");
        }

        /// <summary>A wall four cells thick inside one block of eight: the block is the side's that has more ground in it.</summary>
        private static void ABlockOnTheCastlesWallGoesToTheSideWithMoreOfIt()
        {
            const int W = 160, H = 80;
            var mostlyField = MapRadarTests.Carved(W, H, (8, 8, 70, 72), (72, 8, 150, 72)); // block 64-71: six columns of the field, none of the castle
            var blocks = ExplorationMap.GroundOf(mostlyField, W / 2, new Vector2(20, 40));
            Equal(true, blocks[(5 * 20) + 8], "block 8 is the field's");
            Equal(false, blocks[(5 * 20) + 9], "block 9 the castle's");

            var mostlyCastle = MapRadarTests.Carved(W, H, (8, 8, 66, 72), (68, 8, 150, 72)); // two columns against four
            blocks = ExplorationMap.GroundOf(mostlyCastle, W / 2, new Vector2(20, 40));
            Equal(false, blocks[(5 * 20) + 8], "two columns of it do not make the block the field's");
        }

        private static void TheGuideLeavesTheBattlefieldOnlyForSomethingBetter()
        {
            static ScanEntry Place(uint id, string kind) => new(id, ScanCategory.Unexplored, kind, 0, 0, 0, kind);
            var (field, castle) = (Place(1, string.Empty), Place(2, string.Empty));
            var (door, gate) = (Place(3, ClosedDoors.Kind), Place(4, ExplorationMap.BarrierGroundKind));
            var told = Place(1, ExplorationMap.BattlefieldKind);
            Equal(true, Battlefield.GuideLeaves(true, false, field, true, castle), "led to the battlefield as the castle opens: on to the castle");
            Equal(true, Battlefield.GuideLeaves(true, false, told, true, castle), "its entry told apart since: the same");
            Equal(true, Battlefield.GuideLeaves(true, false, field, true, door), "to its gate to open (the Cemetery's Iron Gate)");
            Equal(true, Battlefield.GuideLeaves(true, false, field, true, gate), "to its gate still to be broken");
            Equal(false, Battlefield.GuideLeaves(true, false, field, true, Place(5, ExplorationMap.BattlefieldKind)), "nothing but the battlefield left: it goes on there");
            Equal(false, Battlefield.GuideLeaves(true, false, field, true, null), "nothing known yet: it waits");
            Equal(false, Battlefield.GuideLeaves(true, true, told, true, castle), "the player asked for the battlefield's ground by name, or it was left once already");
            Equal(false, Battlefield.GuideLeaves(true, false, castle, false, castle), "led through the castle already");
            Equal(false, Battlefield.GuideLeaves(false, false, field, true, castle), "a plain guide keeps its target");

            // A shut gate's entry stands before it, on the battlefield: "Next: …" was to be said of it at every look.
            Equal(false, Battlefield.GuideLeaves(true, false, gate, true, gate), "at the castle's gate: the gate's own rule, still closed or through it");
            Equal(false, Battlefield.GuideLeaves(true, false, gate, true, castle), "nor is a gate the player chose left for something else");
            Equal(false, Battlefield.GuideLeaves(true, false, castle, true, castle), "a place is never left for itself");
        }

        private static void TheBattlefieldIsKeptWithTheArea()
        {
            var map = Crossed();
            Equal(0, map.SaveBattlefield().Length, "no battlefield: nothing to keep");
            map.LeaveForLast(ExplorationMap.GroundOf(Map(false), Row, AtTheGate));

            var back = new ExplorationMap();
            Equal(false, back.LoadBattlefield(map.SaveBattlefield()), "not before the map it belongs to");
            Equal(true, back.Load(map.Save()) && back.LoadBattlefield(map.SaveBattlefield()), "back in the area");
            Equal(true, back.OnBattlefield(new Vector2(100, 60)) && !back.OnBattlefield(new Vector2(900, 300)), "as it was");
            Equal(false, back.LoadBattlefield(new byte[] { 1, 2, 3 }), "bytes that are none");
            back.Reset();
            Equal(false, back.OnBattlefield(new Vector2(100, 60)), "another area has none");
            Equal(false, back.LeaveForLast(new bool[7]), "nor takes one of another size");

            var directory = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "battlefield-" + Guid.NewGuid().ToString("N"));
            var log = new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false);
            var snapshot = new AreaMemory.Snapshot(5, map.Save(), "Camp", new(), new(), new(), QuestSteps: new() { "step" }, Battlefield: map.SaveBattlefield());
            new AreaMemory(directory, log).Keep("ABC", snapshot);
            var fromDisk = new AreaMemory(directory, log).Recall("ABC", 5)!;
            Equal(true, fromDisk.Battlefield!.SequenceEqual(snapshot.Battlefield!) && fromDisk.QuestSteps!.Single() == "step", "after a host restart too");

            // A file written before the battlefield was kept ends at the quest steps.
            var file = System.IO.Path.Join(directory, "ABC.bin");
            var bytes = System.IO.File.ReadAllBytes(file);
            System.IO.File.WriteAllBytes(file, bytes[..^(4 + snapshot.Battlefield!.Length + 12)]); // 12: the counts written after it since 2026-12-15
            var older = new AreaMemory(directory, log).Recall("ABC", 5)!;
            Equal(true, older.Battlefield is not { Length: > 0 } && older.QuestSteps!.Single() == "step", "an older file still reads");
            System.IO.Directory.Delete(directory, true);
        }

        private static void TheBattlefieldIsNamed()
        {
            Equal("Unexplored ground on the battlefield", Announcements.UnexploredOnBattlefield(UnseenSize.Medium, Array.Empty<string>()), "the entry");
            Equal("Large unexplored ground on the battlefield", Announcements.UnexploredOnBattlefield(UnseenSize.Large, Array.Empty<string>()), "its size first, as the rest");
        }
    }
}
