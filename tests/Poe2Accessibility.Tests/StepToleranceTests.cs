namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>A patch that removes or adds content must not fail a whole data step or speak a warning (docs/compatibility.md, "A step that runs away").</summary>
    public static class StepToleranceTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AStoppedStepLeavesBothBundleTurnsFree), AStoppedStepLeavesBothBundleTurnsFree),
            (nameof(AStepQueuedForATurnIsStoppedToo), AStepQueuedForATurnIsStoppedToo),
            (nameof(DroppedBuffersAreNotKept), DroppedBuffersAreNotKept),
            (nameof(TheHeaviestStepIsStoppedOnceAndTheOthersGoOn), TheHeaviestStepIsStoppedOnceAndTheOthersGoOn),
            (nameof(AStepPastTheTimeLimitIsStopped), AStepPastTheTimeLimitIsStopped),
            (nameof(AFewMissingKindsOfAReadableTableAreRemovedContent), AFewMissingKindsOfAReadableTableAreRemovedContent),
            (nameof(ManyMissingKindsOrAShrunkTableAreLost), ManyMissingKindsOrAShrunkTableAreLost),
            (nameof(ARenamedIdIsGuessedAmongTheNewOnes), ARenamedIdIsGuessedAmongTheNewOnes),
            (nameof(ASoundTakesAnotherTakeThenTheNearestBank), ASoundTakesAnotherTakeThenTheNearestBank),
            (nameof(ACueWithNoSampleTakesAnExtractedSibling), ACueWithNoSampleTakesAnExtractedSibling),
            (nameof(ADropEventTakesTheBanksSampleSaidInOtherWords), ADropEventTakesTheBanksSampleSaidInOtherWords),
            (nameof(PartialsAreReadFromResultLinesAndMergedPerStep), PartialsAreReadFromResultLinesAndMergedPerStep),
        };

        private static StepGuard.Budget Stopped(string name)
        {
            var budget = StepGuard.Begin(name);
            budget.Stop("test");
            return budget;
        }

        private static bool Throws(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (StepGuard.StoppedException)
            {
                return true;
            }
        }

        private static void AStoppedStepLeavesBothBundleTurnsFree()
        {
            var threw = Task.Run(() =>
            {
                Stopped("a");
                return Throws(() => BundleBuffers.Take(16));
            }).Result;
            Equal(true, threw, "a stopped step does not get a buffer");
            Equal(BundleBuffers.AtOnce, BundleBuffers.FreeTurns, "its turn is given back");
        }

        private static void DroppedBuffersAreNotKept()
        {
            BundleBuffers.Take(16).Dispose();
            Equal(true, BundleBuffers.Idle > 0, "a returned buffer waits for the next bundle");
            BundleBuffers.Drop();
            Equal(0, BundleBuffers.Idle, "none is kept once the extraction is over");
        }

        private static void AStepQueuedForATurnIsStoppedToo()
        {
            var first = BundleBuffers.Take(16);
            var second = BundleBuffers.Take(16);
            try
            {
                var queued = Task.Run(() =>
                {
                    var budget = StepGuard.Begin("queued");
                    var waiting = Task.Run(() => budget.Stop("limit"));
                    return Throws(() => BundleBuffers.Take(16)) && waiting.IsCompleted;
                });
                Equal(true, queued.Wait(TimeSpan.FromSeconds(10)) && queued.Result, "the wait ends for a stopped step");
            }
            finally
            {
                first.Dispose();
                second.Dispose();
            }

            Equal(BundleBuffers.AtOnce, BundleBuffers.FreeTurns, "the turns are all back");
        }

        private static void TheHeaviestStepIsStoppedOnceAndTheOthersGoOn()
        {
            var running = new[]
            {
                new StepGuard.Running("light", 10, TimeSpan.FromSeconds(5), false),
                new StepGuard.Running("heavy", 900, TimeSpan.FromSeconds(5), false),
            };
            var stops = StepGuard.Decide(running, 4000, 3000, TimeSpan.FromMinutes(4));
            Equal("heavy", string.Join(",", stops.Select(stop => stop.Name)), "only the heaviest is stopped");
            Equal(0, StepGuard.Decide(running, 2000, 3000, TimeSpan.FromMinutes(4)).Count, "under the ceiling nothing is stopped");
            var oneAlreadyStopped = new[] { running[0], running[1] with { Stopped = true } };
            Equal(0, StepGuard.Decide(oneAlreadyStopped, 4000, 3000, TimeSpan.FromMinutes(4)).Count, "no second stop while the first lets go");
        }

        private static void AStepPastTheTimeLimitIsStopped()
        {
            var running = new[] { new StepGuard.Running("slow", 1, TimeSpan.FromMinutes(5), false), new StepGuard.Running("fine", 1, TimeSpan.FromSeconds(3), false) };
            Equal("slow", string.Join(",", StepGuard.Decide(running, 0, 3000, TimeSpan.FromMinutes(4)).Select(stop => stop.Name)), "the slow one only");
        }

        private static void AFewMissingKindsOfAReadableTableAreRemovedContent()
        {
            Equal(KindsVerdict.AllFound, NamedKinds.Judge(0, 3000, 3000), "all found");
            Equal(KindsVerdict.Removed, NamedKinds.Judge(1, 3100, 3000), "one buff gone, as overheated in 1.0");
            Equal(KindsVerdict.Removed, NamedKinds.Judge(1, 3100, 0), "no earlier list to compare");
        }

        private static void ManyMissingKindsOrAShrunkTableAreLost()
        {
            Equal(KindsVerdict.Lost, NamedKinds.Judge(NamedKinds.MostRemoved + 1, 3000, 3000), "four names gone at once is a rename wave");
            Equal(KindsVerdict.Lost, NamedKinds.Judge(1, 1000, 3000), "a table that shrank to a third does not read");
            Equal(KindsVerdict.Lost, NamedKinds.Judge(1, 0, 3000), "an empty table");
        }

        private static void ARenamedIdIsGuessedAmongTheNewOnes()
        {
            var likely = NamedKinds.RenameCandidates("Overheated", new[] { "player_overheat_state", "totem_overheated_aura", "unrelated_thing" });
            Equal("totem_overheated_aura", likely[0], "the id with the same word first");
            Equal(0, NamedKinds.RenameCandidates("HeavyStunned", new[] { "sprinting", "frozen" }).Count, "nothing alike");
        }

        private static void ASoundTakesAnotherTakeThenTheNearestBank()
        {
            var banks = new[] { "Waypoint4.0", "G4_2_2_StatueBreak", "Chests" };
            IReadOnlyList<string>? Samples(string bank) => bank switch
            {
                "Waypoint4.0" => new[] { "WaypointActivate_02", "WaypointActive_01" },
                "G4_2_2_StatueBreak" => new[] { "StatueBreak_Second_03", "StatueBreak_First_01" },
                _ => new[] { "Open_01" },
            };

            var take = SoundFallback.Choose("Waypoint4.0", "WaypointActivate_01", banks, Samples);
            Equal("WaypointActivate_02", take?.Sample, "another take of the same sample");
            var near = SoundFallback.Choose("Breakables_01", "Break_Big_01", banks, Samples);
            Equal("G4_2_2_StatueBreak", near?.Bank, "the bank named like the lost one (Breakables, Break)");
            Equal(true, SoundFallback.Choose("Nothing", "Zzz", banks, Samples) is null, "no word in common, no stand-in");
            Equal(near?.Sample, SoundFallback.Choose("Breakables_01", "Break_Big_01", banks, Samples)?.Sample, "the same choice every time");
        }

        private static void ACueWithNoSampleTakesAnExtractedSibling()
        {
            var made = new[] { "bench_1", "bench_2", "breakable", "item" };
            Equal("bench_1", SoundFallback.Sibling("bench_3", made), "same name without its number");
            Equal("breakable", SoundFallback.Sibling("breakables/barrel", made), "the cue with the most words in common");
            Equal(true, SoundFallback.Sibling("zzz", made) is null, "nothing alike");
        }

        /// <summary>A wooden staff on the ground sounded as a rare alone, or as any item: its event found no sample (the owner, 2026-12-15).</summary>
        private static void ADropEventTakesTheBanksSampleSaidInOtherWords()
        {
            const string items = "Audio/Sound Effects/ItemSounds/4.0/";
            var bank = new[]
            {
                "SteelStaff_Drop_01", "WoodStaff_Drop_01", "Item_Runes_Drop_01", "Item_Socketables_UpgradeRunes_Drop_01", "Item_Expedition_ArcaneFlux_Drop_01",
                "SkillOrb_Drop_01",
            };
            Equal("WoodStaff_Drop_01", DropSampleWords.For(items + "Equipment/Weapons/Staves/WoodenStaff_Drop.ogg", bank), "wooden is the bank's wood");
            Equal("Item_Runes_Drop_01", DropSampleWords.For(items + "Socketables/Rune_Drop.ogg", bank), "a plural behind Item, not the upgrade runes'");
            Equal("Item_Expedition_ArcaneFlux_Drop_01", DropSampleWords.For(items + "Expedition/ArcaneFlux_Drop.ogg", bank), "under the event's own folder");
            Equal(true, DropSampleWords.For(items + "Currency/ArcaneFlux_Drop.ogg", bank) is null, "not under a folder the event is not in");
            Equal(true, DropSampleWords.For(items + "Currency/OrbOfSkill_Drop.ogg", bank) is null, "other words are another sound");
            Equal(true, DropSampleWords.For(items + "Keys/Key_Drop.ogg", new[] { "Item_Key_Drop_01", "Keys_Key_Drop_01" }) is null, "two that add as little: neither");
            Equal(true, DropSampleWords.For(items + "QuestItems/SacramentDagger/Drop.ogg", new[] { "Dagger_Drop_01" }) is null, "an event named by its folder alone");
        }

        private static void PartialsAreReadFromResultLinesAndMergedPerStep()
        {
            var piece = Poe2Access.GameDataSteps.PartialOf("game-names done in 0.3 s; partial: 1 of 9 names gone");
            Equal("game-names", piece?.Command, "the command");
            Equal("1 of 9 names gone", piece?.Reason, "the reason");
            Equal(true, Poe2Access.GameDataSteps.PartialOf("hit-times done in 1.0 s") is null, "a whole step is no partial");
            var merged = Poe2Access.GameDataSteps.MergePartials(new[] { "spectres\told", "sounds\tkept" }, new[] { "spectres" }, new[] { ("spectres", "new") });
            Equal("sounds\tkept|spectres\tnew", string.Join("|", merged), "a rerun step replaces its lines, the others stay");
        }
    }
}
