namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     An attack judged by the skill playing it (hit-times.txt's <c>skill|</c> lines) and the names said for unblockable
    ///     attacks (catalog/attack-names.json); docs/research/dodge-timing.md, "Per-skill verdicts, 2026-12-03".
    /// </summary>
    public static class SkillJudgementTests
    {
        private const string Miller = "Metadata/Monsters/SwollenMiller/SwollenMillerBoss";

        private static readonly string[] HitTimes =
        {
            $"{Miller}|153=928/2500;ranged,noblock",
            $"{Miller}|135=-;ranged,noblock,noparry,lead",
            $"{Miller}|11=-;ranged,noblock,noparry",
            "skill|GTSwollenMillerZombieSummon=-;calm",
            "skill|TCSwollenMillerCharge=-;ranged,noblock,noparry",
            "skill|SwollenMillerSlam=-;melee",
            "skill|EASSomethingMute=-;noparry",
        };

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ASkillLineGivesItsOwnKindAndFlags), ASkillLineGivesItsOwnKindAndFlags),
            (nameof(ASkillWithoutALineIsUnknown), ASkillWithoutALineIsUnknown),
            (nameof(SkillLinesLeaveTheAnimationLinesAsTheyWere), SkillLinesLeaveTheAnimationLinesAsTheyWere),
            (nameof(ALeadStageIsMarked), ALeadStageIsMarked),
            (nameof(AnAttackNameFallsBackToEnglish), AnAttackNameFallsBackToEnglish),
            (nameof(TheShippedAttackNamesParse), TheShippedAttackNamesParse),
        };

        private static DodgeTimings Timings()
        {
            var timings = new DodgeTimings();
            timings.AddHitTimes(HitTimes);
            return timings;
        }

        private static void ASkillLineGivesItsOwnKindAndFlags()
        {
            var timings = Timings();
            Equal<DodgeThreat?>(DodgeThreat.None, timings.SkillThreat("GTSwollenMillerZombieSummon"), "the Miller's zombie summon is calm");
            Equal(true, timings.CanBlock(DodgeTimings.SkillKey("GTSwollenMillerZombieSummon")), "a summon is not unblockable");
            Equal<DodgeThreat?>(DodgeThreat.Ranged, timings.SkillThreat("TCSwollenMillerCharge"), "the charge reaches from afar");
            Equal(false, timings.CanBlock(DodgeTimings.SkillKey("TCSwollenMillerCharge")), "the charge is unblockable");
            Equal<DodgeThreat?>(DodgeThreat.Melee, timings.SkillThreat("SwollenMillerSlam"), "the slam is a blow");
            Equal<DodgeThreat?>(null, timings.SkillThreat("EASSomethingMute"), "a flag-only line gives no kind");
            Equal(true, timings.KnowsSkill("EASSomethingMute"), "a flag-only line is still the skill's own");
            Equal(false, timings.CanParry(DodgeTimings.SkillKey("EASSomethingMute")), "its flag holds");
        }

        private static void ASkillWithoutALineIsUnknown()
        {
            var timings = Timings();
            Equal(false, timings.KnowsSkill("MeleeAtAnimationSpeed"), "no line, not known: the animation's line decides");
            Equal<DodgeThreat?>(null, timings.SkillThreat("MeleeAtAnimationSpeed"), "no kind");
        }

        private static void SkillLinesLeaveTheAnimationLinesAsTheyWere()
        {
            var timings = Timings();
            Equal(false, timings.CanBlock(DodgeTimings.Key(Miller, 153)), "the animation's own flag stands");
            Equal<DodgeThreat?>(DodgeThreat.Ranged, timings.Threat(DodgeTimings.Key(Miller, 153)), "the animation's own kind stands");
            Equal<int?>(928, timings.FileHit(DodgeTimings.Key(Miller, 153)), "its time stands");
            Equal(1, timings.FileTimes, "skill lines are never timed");
        }

        private static void ALeadStageIsMarked()
        {
            var timings = Timings();
            Equal(true, timings.IsLead(DodgeTimings.Key(Miller, 135)), "ChargeStart leads into the charge");
            Equal(false, timings.IsLead(DodgeTimings.Key(Miller, 11)), "ChargeEnd lands the blow");
            Equal(false, timings.CanBlock(DodgeTimings.Key(Miller, 135)), "a lead stage keeps its flags");
        }

        private static void AnAttackNameFallsBackToEnglish()
        {
            var names = AttackNames.Parse("""{ "en": { "TCSwollenMillerCharge": "Charge", "SwollenMillerSlam": "Slam" }, "es": { "TCSwollenMillerCharge": "Embestida" } }""");
            Equal("Embestida", names.Of("TCSwollenMillerCharge", "es"), "Spanish where written");
            Equal("Slam", names.Of("SwollenMillerSlam", "es"), "English where Spanish is missing");
            Equal("Charge", names.Of("TCSwollenMillerCharge", "de"), "English for a language without the table");
            Equal<string?>(null, names.Of("GTSwollenMillerZombieSummon", "es"), "nothing for a skill without a name");
            Equal(2, names.Count, "counted by the English names");
        }

        private static void TheShippedAttackNamesParse()
        {
            var directory = AppContext.BaseDirectory;
            while (!File.Exists(Path.Join(directory, "Poe2Accessibility", "catalog", AttackNames.File)))
            {
                directory = Path.GetDirectoryName(directory) ?? throw new InvalidOperationException("catalog not found");
            }

            var names = AttackNames.Load(Path.Join(directory, "Poe2Accessibility", "catalog", AttackNames.File), out var problem);
            Equal<string?>(null, problem, "the shipped table reads");
            Equal(true, names.Count >= 0, "it parses");
        }
    }
}
