namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using static Check;
    using Verdict = SkillThreats.Verdict;

    /// <summary>
    ///     The extractor's per-skill verdicts (<see cref="SkillVerdicts"/>): a skill judged with everything it sets off, and the
    ///     "skill|" lines of hit-times.txt; docs/research/dodge-timing.md, "Per-skill verdicts, 2026-12-03".
    /// </summary>
    public static class SkillVerdictTests
    {
        private const string NoBlock = "noblock";
        private const string NoParry = "noparry";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ATriggerOfASummonIsCalm), ATriggerOfASummonIsCalm),
            (nameof(ATriggerOfAMuteSkillKeepsItsGuess), ATriggerOfAMuteSkillKeepsItsGuess),
            (nameof(HarmBelowWinsAndFlagsClimb), HarmBelowWinsAndFlagsClimb),
            (nameof(WordsSettleOnlyAMuteSkill), WordsSettleOnlyAMuteSkill),
            (nameof(ACycleEnds), ACycleEnds),
            (nameof(LinesFollowTheContract), LinesFollowTheContract),
        };

        private static SkillVerdicts Verdicts(
            (string Id, string Kind, Verdict Own, bool Guess)[] skills, Dictionary<int, List<int>> links, Dictionary<int, string[]>? flags = null) =>
            new(row => new SkillFacts(skills[row].Id, skills[row].Kind, skills[row].Own, skills[row].Guess),
                (flags ?? new Dictionary<int, string[]>()).ToDictionary(pair => pair.Key, pair => new SortedSet<string>(pair.Value, StringComparer.Ordinal)), links);

        private static void ATriggerOfASummonIsCalm()
        {
            // The Bloated Miller warned six times for GTSwollenMillerZombieSummon, a trigger whose only skill summons zombies.
            var verdicts = Verdicts(new[]
            {
                ("GTSwollenMillerZombieSummon", "geometry_trigger", Verdict.Ranged, true),
                ("SSMMillerZombieHoardSpawn", "summon_specific_monsters_on_target", Verdict.Calm, false),
            }, new() { [0] = new() { 1 } });
            Equal(Verdict.Calm, verdicts.Of(0), "a trigger that only summons is calm");
        }

        private static void ATriggerOfAMuteSkillKeepsItsGuess()
        {
            var verdicts = Verdicts(new[]
            {
                ("GTCarrionCroneIceSpikeField", "geometry_trigger", Verdict.Ranged, true),
                ("SOCarrionCroneIceSpike", "spawn_object", Verdict.Mute, false),
                ("GTSomethingUnlinked", "geometry_trigger", Verdict.Ranged, true),
            }, new() { [0] = new() { 1 } });
            Equal(Verdict.Ranged, verdicts.Of(0), "the ice spike field still sets off hits");
            Equal(Verdict.Mute, verdicts.Of(1), "the spike itself stays unknown");
            Equal(Verdict.Ranged, verdicts.Of(2), "a trigger naming no skill keeps the guess");
        }

        private static void HarmBelowWinsAndFlagsClimb()
        {
            var verdicts = Verdicts(new[]
            {
                ("GTBirdStorm", "geometry_trigger", Verdict.Ranged, true),
                ("GAMutantBirdBirdStorm", "geometry_attack", Verdict.Melee, false),
                ("EASSummonWithABlast", "empty_action_spell", Verdict.Calm, false),
                ("GSBlast", "geometry_spell", Verdict.Ranged, false),
            }, new() { [0] = new() { 1 }, [2] = new() { 3 } }, new() { [1] = new[] { NoBlock } });
            Equal(Verdict.Melee, verdicts.Of(0), "a trigger is the blow it sets off");
            Equal(true, verdicts.FlagsOf(0).Contains(NoBlock), "an unblockable child makes its trigger unblockable");
            Equal(Verdict.Ranged, verdicts.Of(2), "harm below beats a calm parent");
        }

        private static void WordsSettleOnlyAMuteSkill()
        {
            var verdicts = Verdicts(new[]
            {
                ("EASSummonScarabs", "empty_action_spell", Verdict.Mute, false),
                ("BalbalaHideAndSeekSlam", "empty_action_attack", Verdict.Mute, false),
                ("EASBlackstriderRunemarkedTeleportStrike", "empty_action_spell", Verdict.Mute, false),
                ("FungalCascadeSpawn", "spawn_object", Verdict.Mute, false),
                ("GSSummonedNova", "geometry_spell", Verdict.Ranged, false),
                ("DeliriumBeamMonsterTBGeneric", "trigger_beam", Verdict.Mute, false),
            }, new());
            Equal(Verdict.Calm, verdicts.Of(0), "a mute summon by its words");
            Equal(Verdict.Mute, verdicts.Of(1), "an attack shell's words do not settle it");
            Equal(Verdict.Mute, verdicts.Of(2), "a blow word beside a calm one keeps it unknown");
            Equal(Verdict.Mute, verdicts.Of(3), "a spawned object may hurt");
            Equal(Verdict.Ranged, verdicts.Of(4), "the data's damage beats the words");
            Equal(Verdict.Mute, verdicts.Of(5), "no calm word, no verdict");
            Equal(true, SkillVerdicts.SaysCalm("SSMMillerZombieHoardSpawn"), "a whole word");
            Equal(false, SkillVerdicts.SaysCalm("DjinnFireRune"), "Rune is not Run: words, not fragments");
        }

        private static void ACycleEnds()
        {
            var verdicts = Verdicts(new[]
            {
                ("EGSabreSpiderEmerge", "execute_geal", Verdict.Mute, false),
                ("EGLoopBack", "execute_geal", Verdict.Mute, false),
            }, new() { [0] = new() { 1 }, [1] = new() { 0 } }, new() { [1] = new[] { NoParry } });
            Equal(Verdict.Calm, verdicts.Of(0), "a cycle ends, the words still settle");
            Equal(true, verdicts.FlagsOf(0).Contains(NoParry), "flags cross the cycle once");
        }

        private static void LinesFollowTheContract()
        {
            var verdicts = Verdicts(new[]
            {
                ("GTBirdStorm", "geometry_trigger", Verdict.Ranged, true),
                ("GAMutantBirdBirdStorm", "geometry_attack", Verdict.Melee, false),
                ("TCSwollenMillerCharge", "table_charge", Verdict.Mute, false),
                ("EASNothingKnown", "empty_action_spell", Verdict.Mute, false),
            }, new() { [0] = new() { 1 } }, new() { [1] = new[] { NoBlock }, [2] = new[] { NoBlock, NoParry } });
            var lines = verdicts.Lines(new[] { 0, 2, 3 }).ToList();
            Equal(string.Join(" ", new[]
            {
                "skill|GAMutantBirdBirdStorm=-;melee,noblock", "skill|GTBirdStorm=-;melee,noblock", "skill|TCSwollenMillerCharge=-;noblock,noparry",
            }), string.Join(" ", lines), "a set-off skill gets its own line; a mute skill only its flags; nothing known, no line");
        }
    }
}
