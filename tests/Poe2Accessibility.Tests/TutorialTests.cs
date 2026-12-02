namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The mod tutorial's pure parts (docs/tutorial.md): calm windows, steps, help, the drill, the question, the record.</summary>
    public static class TutorialTests
    {
        private const int LeadMs = 500;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ACalmWindowWaitsForTheArrivalTheSilenceAndNoEnemy), ACalmWindowWaitsForTheArrivalTheSilenceAndNoEnemy),
            (nameof(AReaderThatNeverStopsGetsTheShortFormAfterThePatience), AReaderThatNeverStopsGetsTheShortFormAfterThePatience),
            (nameof(AnEventPassesOnlyTheCurrentStep), AnEventPassesOnlyTheCurrentStep),
            (nameof(ALaterStateClosesEarlierStepsSilently), ALaterStateClosesEarlierStepsSilently),
            (nameof(TalkingToTheManIsDoneByTheStepItself), TalkingToTheManIsDoneByTheStepItself),
            (nameof(ARecordResumesAndEveryStepHasAnEnd), ARecordResumesAndEveryStepHasAnEnd),
            (nameof(TheRiverbankWarnsOfEveryMonsterOnlyWhileTheTutorialRuns), TheRiverbankWarnsOfEveryMonsterOnlyWhileTheTutorialRuns),
            (nameof(ARecreatedCharacterDoesNotInheritAFinishedRecord), ARecreatedCharacterDoesNotInheritAFinishedRecord),
            (nameof(TheWorldPullsARecordBackToTheStartRoom), TheWorldPullsARecordBackToTheStartRoom),
            (nameof(TheQuestionIsForANewCharacterInTheRiverbank), TheQuestionIsForANewCharacterInTheRiverbank),
            (nameof(TheHelpLadderClimbsOnStallsOnly), TheHelpLadderClimbsOnStallsOnly),
            (nameof(ARollIsJudgedAgainstTheBlow), ARollIsJudgedAgainstTheBlow),
            (nameof(TheDrillPassesAtThreeOfFour), TheDrillPassesAtThreeOfFour),
            (nameof(ABlowNoRollAnswersIsMissed), ABlowNoRollAnswersIsMissed),
            (nameof(TwoFlicksTheSameWayWithTheTriggerAnswer), TwoFlicksTheSameWayWithTheTriggerAnswer),
            (nameof(ARollStartsWhenTheAnimationTurnsToOne), ARollStartsWhenTheAnimationTurnsToOne),
            (nameof(TheRecordWritesAndReadsItsLines), TheRecordWritesAndReadsItsLines),
            (nameof(EveryPageHasItsOwnWords), EveryPageHasItsOwnWords),
            (nameof(ARollBeforeTheWarningIsNoAnswerAndDelaysIt), ARollBeforeTheWarningIsNoAnswerAndDelaysIt),
            (nameof(OnlyTheFirstStepGoesBeforeTheGamesLine), OnlyTheFirstStepGoesBeforeTheGamesLine),
            (nameof(TheRadarWalkNamesEachSoundOnceAndAsksForTheNext), TheRadarWalkNamesEachSoundOnceAndAsksForTheNext),
            (nameof(APageWithASoundWaitsForCalm), APageWithASoundWaitsForCalm),
            (nameof(DoneIsSaidOnlyForWhatTheGameDoesNotAcknowledge), DoneIsSaidOnlyForWhatTheGameDoesNotAcknowledge),
            (nameof(AHoldInGameplayWaitsForTheReleaseOrBecomesTheMenu), AHoldInGameplayWaitsForTheReleaseOrBecomesTheMenu),
            (nameof(ATargetFoundAgainSoonIsNotNamedAgain), ATargetFoundAgainSoonIsNotNamedAgain),
            (nameof(TheRadarsPreviewsAreAsLoudAsItsWall), TheRadarsPreviewsAreAsLoudAsItsWall),
            (nameof(APageGivesWayToTheGamesLine), APageGivesWayToTheGamesLine),
            (nameof(AKillBeforeItsStepStillPassesIt), AKillBeforeItsStepStillPassesIt),
            (nameof(ALetGoAtTheMenusTimeOpensTheMenu), ALetGoAtTheMenusTimeOpensTheMenu),
            (nameof(AChatListThatBeginsToFillIsTheChat), AChatListThatBeginsToFillIsTheChat),
            (nameof(TheDrillsWarningsAlternateSides), TheDrillsWarningsAlternateSides),
            (nameof(AnOpenBarrierPassesOnlyTheBarriersStep), AnOpenBarrierPassesOnlyTheBarriersStep),
            (nameof(TheDrillWaitsForTheMillersApproach), TheDrillWaitsForTheMillersApproach),
            (nameof(TheGamesOwnLevelUpNoticeIsKnown), TheGamesOwnLevelUpNoticeIsKnown),
            (nameof(OnlyARollInTheMillersFightPassesHisStep), OnlyARollInTheMillersFightPassesHisStep),
            (nameof(ALivingMillerPullsARecordBackToHisFight), ALivingMillerPullsARecordBackToHisFight),
            (nameof(TheSameLineSoonAgainIsARepeat), TheSameLineSoonAgainIsARepeat),
            (nameof(ABuffRenewedSoonIsNotNamedAgain), ABuffRenewedSoonIsNotNamedAgain),
            (nameof(PlaceNewsIsSkippedInAFight), PlaceNewsIsSkippedInAFight),
        };

        private static readonly CalmFacts Calm = new(true, false, false);

        private static void ACalmWindowWaitsForTheArrivalTheSilenceAndNoEnemy()
        {
            var window = new CalmWindow();
            window.Arrived(0);
            Equal(CalmGate.Wait, window.Check(Calm, 1000), "an area's own lines first");
            Equal(CalmGate.Wait, window.Check(Calm, CalmWindow.ArrivalMs), "then a silence");
            Equal(CalmGate.Calm, window.Check(Calm, CalmWindow.ArrivalMs + CalmWindow.QuietMs), "calm");
            Equal(CalmGate.Wait, window.Check(Calm with { EnemyNear = true }, 5000), "an enemy closes it");
            Equal(CalmGate.Wait, window.Check(Calm, 5100), "the silence counts again");
            Equal(CalmGate.Calm, window.Check(Calm, 5100 + CalmWindow.QuietMs), "calm again");
            Equal(CalmGate.Wait, window.Check(Calm with { InWorld = false }, 7000), "a panel closes it");
            window.Spoke(8000);
            Equal(CalmGate.Wait, window.Check(Calm with { Speaking = true }, 8100), "the page being said");
        }

        private static void AReaderThatNeverStopsGetsTheShortFormAfterThePatience()
        {
            var window = new CalmWindow();
            window.Arrived(0);
            var speaking = Calm with { Speaking = true };
            var start = CalmWindow.ArrivalMs;
            Equal(CalmGate.Wait, window.Check(speaking, start), "calm world, the reader speaking");
            Equal(CalmGate.Wait, window.Check(speaking, start + CalmWindow.PatienceMs - 1), "patience");
            Equal(CalmGate.Impatient, window.Check(speaking, start + CalmWindow.PatienceMs), "its end");
            Equal(CalmGate.Wait, window.Check(speaking with { EnemyNear = true }, start + CalmWindow.PatienceMs + 1), "never over an enemy");
        }

        private static void AnEventPassesOnlyTheCurrentStep()
        {
            var guide = new TutorialGuide(TutorialStep.Move);
            Equal<TutorialStep?>(null, guide.Update(new TutorialFacts { Kill = true }), "a kill is the fourth step's");
            Equal(TutorialStep.Move, guide.Current, "still moving");
            Equal<TutorialStep?>(TutorialStep.Move, guide.Update(new TutorialFacts { ExitCrossed = true }), "a way out crossed");
            Equal(TutorialStep.WoundedMan, guide.Current, "the wounded man next");
            Equal<TutorialStep?>(null, guide.Update(new TutorialFacts { ManTalked = true, Kill = true }), "his talk: a state, the game's own news follows");
            Equal(TutorialStep.Barrier, guide.Current, "the kill's event was not the man's step's: it does not carry over");
        }

        private static void ALaterStateClosesEarlierStepsSilently()
        {
            var guide = new TutorialGuide(TutorialStep.Move);
            Equal<TutorialStep?>(null, guide.Update(new TutorialFacts { ChestOpened = true }), "passed silently");
            Equal(TutorialStep.MillerDodge, guide.Current, "a chest opened is past every step before it");
            Equal<TutorialStep?>(null, guide.Update(new TutorialFacts { MillerSeen = true, MillerEngaged = true, LateBarrierOpen = true }), "the Miller fights");
            Equal(TutorialStep.MillerDodge, guide.Current, "the drill never waits on the fight");
            Equal<TutorialStep?>(TutorialStep.MillerDodge, guide.Update(new TutorialFacts { MillerSeen = true, Rolled = true }), "a roll at the freeze");
        }

        /// <summary>The man's talk plays the done sound (the owner, 2026-12-02); a later state passing it does not.</summary>
        private static void TalkingToTheManIsDoneByTheStepItself()
        {
            Equal(true, TutorialGuide.DoneByOwn(TutorialStep.WoundedMan, new TutorialFacts { ManTalked = true }), "talked to");
            Equal(false, TutorialGuide.DoneByOwn(TutorialStep.WoundedMan, new TutorialFacts { ChestOpened = true }), "passed by the chest");
            Equal(true, TutorialLessons.DoneSound(TutorialStep.WoundedMan) && !TutorialLessons.DoneSound(TutorialStep.DodgeDrill), "the man's step has it, the lessons' end not");
        }

        private static void ARecordResumesAndEveryStepHasAnEnd()
        {
            var guide = new TutorialGuide(TutorialStep.DodgeDrill);
            guide.Update(default);
            Equal(TutorialStep.DodgeDrill, guide.Current, "resumed where it was");
            guide.Update(new TutorialFacts { DrillOver = true });
            Equal(TutorialStep.FirstKill, guide.Current, "the drill over: the first drowned next");
            guide.Update(new TutorialFacts { ReachedTown = true });
            Equal(TutorialStep.Encampment, guide.Current, "the camp closes the Riverbank's steps");
            guide.Update(new TutorialFacts { LeftTown = true });
            Equal(true, guide.Finished, "leaving the camp ends it, guide used or not");
            Equal(TutorialStep.Move, new TutorialGuide((TutorialStep)0).Current, "a step before the first is the first");
        }

        private static void TheRiverbankWarnsOfEveryMonsterOnlyWhileTheTutorialRuns()
        {
            Equal(false, TutorialRules.AllMonstersWarn(false, TutorialRules.Riverbank, false), "tutorial off: the owner's setting, off");
            Equal(true, TutorialRules.AllMonstersWarn(false, TutorialRules.Riverbank, true), "tutorial off: the owner's setting, on");
            Equal(true, TutorialRules.AllMonstersWarn(true, TutorialRules.Riverbank, false), "running in the Riverbank");
            Equal(false, TutorialRules.AllMonstersWarn(true, TutorialRules.Encampment, false), "running elsewhere: the owner's");
        }

        private static void ARecreatedCharacterDoesNotInheritAFinishedRecord()
        {
            var finished = new TutorialEntry(TutorialStep.Done, TutorialFlags.Drill, 5, 9000);
            Equal(false, finished.SameCharacter(1, 0), "level 1 against a level-5 record: a new character");
            Equal(false, finished.SameCharacter(5, 8000), "less experience at the same level");
            Equal(true, finished.SameCharacter(5, 9000), "the same one");
            Equal(true, finished.SameCharacter(6, 0), "a higher level");
        }

        private static void TheWorldPullsARecordBackToTheStartRoom()
        {
            var recorded = new TutorialEntry(TutorialStep.Barrier, TutorialFlags.None, 1, 0);
            Equal(true, recorded.SameCharacter(1, 0), "no experience either way: the record cannot tell");
            var guide = new TutorialGuide(recorded.Step);
            guide.Cap(TutorialRules.WorldCap(new TutorialArrival(true, true, false, false, 0)));
            Equal(TutorialStep.Move, guide.Current, "the start room's barrier closed with no experience: the start");
            Equal(TutorialStep.Done, TutorialRules.WorldCap(new TutorialArrival(true, true, false, false, 40)), "with experience the barrier says nothing");
            Equal(TutorialStep.Chest, TutorialRules.WorldCap(new TutorialArrival(true, false, true, true, 40)), "a chest still closed");
            Equal(TutorialStep.MillerDodge, TutorialRules.WorldCap(new TutorialArrival(true, false, false, true, 40)), "the Miller alive");
            Equal(TutorialStep.Done, TutorialRules.WorldCap(new TutorialArrival(false, true, true, true, 0)), "elsewhere the world caps nothing");
            guide = new TutorialGuide(TutorialStep.Chest);
            guide.Cap(TutorialStep.MillerDodge);
            Equal(TutorialStep.Chest, guide.Current, "a cap never moves a step forward");
        }

        private static void TheQuestionIsForANewCharacterInTheRiverbank()
        {
            Equal(true, TutorialRules.Asks(true, false, 1, TutorialRules.Riverbank), "new, level 1, Riverbank");
            Equal(false, TutorialRules.Asks(false, false, 1, TutorialRules.Riverbank), "the setting off: never asked");
            Equal(false, TutorialRules.Asks(true, true, 1, TutorialRules.Riverbank), "a record answers it");
            Equal(false, TutorialRules.Asks(true, false, 2, TutorialRules.Riverbank), "an older character");
            Equal(false, TutorialRules.Asks(true, false, 1, TutorialRules.Encampment), "elsewhere");
        }

        private static void TheHelpLadderClimbsOnStallsOnly()
        {
            var ladder = new HelpLadder();
            ladder.Restart(0);
            Equal(HelpRung.None, ladder.Due(HelpLadder.StallMs - 1), "not stuck yet");
            Equal(HelpRung.Sound, ladder.Due(HelpLadder.StallMs), "the sound first");
            ladder.Given(HelpRung.Sound, HelpLadder.StallMs);
            ladder.Progress(60000);
            Equal(HelpRung.None, ladder.Due(60000 + HelpLadder.StallMs - 1), "progress restarts the stall");
            Equal(HelpRung.LostHint, ladder.Due(60000 + HelpLadder.StallMs), "then the lost hint");
            ladder.Given(HelpRung.LostHint, 110000);
            Equal(HelpRung.Scanner, ladder.Due(110000 + HelpLadder.StallMs), "the scanner last");
            ladder.Given(HelpRung.Scanner, 200000);
            Equal(HelpRung.None, ladder.Due(10000000), "said once a step");
            ladder.Restart(0);
            Equal(HelpRung.Sound, ladder.Due(HelpLadder.StallMs), "a new step starts again");
        }

        private static void ARollIsJudgedAgainstTheBlow()
        {
            const long blow = 10000;
            Equal(DrillVerdict.InTime, DodgeDrill.Judge(blow - 300, blow), "on the warning");
            Equal(DrillVerdict.InTime, DodgeDrill.Judge(blow - DodgeDrill.GuardMs, blow), "the guard's edge");
            Equal(DrillVerdict.Early, DodgeDrill.Judge(blow - DodgeDrill.GuardMs - 1, blow), "the roll's guard over before the blow");
            Equal(DrillVerdict.InTime, DodgeDrill.Judge(blow - DodgeDrill.LatencyMs, blow), "the latency's edge");
            Equal(DrillVerdict.Late, DodgeDrill.Judge(blow - DodgeDrill.LatencyMs + 1, blow), "too close to roll");
            Equal(DrillVerdict.Late, DodgeDrill.Judge(blow + 100, blow), "after the blow");
        }

        /// <summary>Runs the drill until its warning, then rolls <paramref name="before"/> ms ahead of the blow.</summary>
        private static DrillEvent Blow(DodgeDrill drill, ref long now, int? before)
        {
            while (drill.Tick(now).Kind != DrillEventKind.Warn)
            {
                now += 10;
                if (now > 1000000)
                {
                    throw new InvalidOperationException("no warning");
                }
            }

            var blow = now + LeadMs;
            if (before is not { } lead)
            {
                for (; now <= blow + DodgeDrill.LateGraceMs; now += 10)
                {
                    if (drill.Tick(now) is { Kind: not DrillEventKind.None } missed)
                    {
                        return missed;
                    }
                }

                throw new InvalidOperationException("no verdict");
            }

            now = blow - lead;
            return drill.Pressed(now);
        }

        private static void TheDrillPassesAtThreeOfFour()
        {
            var drill = new DodgeDrill(LeadMs, new Random(7));
            long now = 0;
            Equal(DrillEventKind.None, drill.Pressed(now).Kind, "nothing before it starts");
            drill.Start(now);
            Equal(DrillEventKind.None, drill.Pressed(now + 1).Kind, "a roll long before any blow is nothing");
            Equal(DrillVerdict.InTime, Blow(drill, ref now, 250).Verdict, "first");
            Equal(DrillVerdict.Late, Blow(drill, ref now, 30).Verdict, "second, late");
            Equal(DrillVerdict.InTime, Blow(drill, ref now, 200).Verdict, "third");
            var last = Blow(drill, ref now, 300);
            Equal((DrillEventKind.RoundOver, 3, true), (last.Kind, last.InTime, last.Passed), "three of four");
            Equal(false, drill.Running, "the round is over");
        }

        private static void ABlowNoRollAnswersIsMissed()
        {
            var drill = new DodgeDrill(LeadMs, new Random(3));
            long now = 0;
            drill.Start(now);
            var first = Blow(drill, ref now, null);
            Equal((DrillEventKind.Verdict, DrillVerdict.Missed), (first.Kind, first.Verdict), "no roll");
            Blow(drill, ref now, null);
            Blow(drill, ref now, null);
            var last = Blow(drill, ref now, null);
            Equal((DrillEventKind.RoundOver, 0, false), (last.Kind, last.InTime, last.Passed), "none in time");
        }

        private static void TwoFlicksTheSameWayWithTheTriggerAnswer()
        {
            var flicks = new AnswerFlicks();
            Equal(StartAnswer.None, flicks.Update(0, false, false, 0, 1).Answer, "no trigger: nothing");
            Equal(StartAnswer.None, flicks.Update(10, true, false, 0, 1).Answer, "the stick was already out");
            flicks.Update(20, true, false, 0, 0);
            Equal(new AnswerFlick(StartAnswer.Yes, false), flicks.Update(30, true, false, 0, 1), "up names yes");
            flicks.Update(40, true, false, 0, 0);
            Equal(new AnswerFlick(StartAnswer.Yes, true), flicks.Update(50, true, false, 0, 1), "again confirms");
            flicks.Update(60, true, false, 0, 0);
            Equal(new AnswerFlick(StartAnswer.Never, false), flicks.Update(70, true, false, 1, 0), "right names never");
            flicks.Update(80, true, false, 0, 0);
            Equal(new AnswerFlick(StartAnswer.NotNow, false), flicks.Update(90, true, false, 0, -1), "another direction starts over");
            flicks.Update(100, true, false, 0, 0);
            Equal(new AnswerFlick(StartAnswer.NotNow, false), flicks.Update(100 + AnswerFlicks.ConfirmMs + 1, true, false, 0, -1), "too slow: named again");
            flicks.Update(5000, false, false, 0, 0);
            flicks.Update(5010, true, false, 0, 0);
            Equal(new AnswerFlick(StartAnswer.NotNow, false), flicks.Update(5020, true, false, 0, -1), "letting the trigger go starts over");
            Equal(StartAnswer.None, flicks.Update(5030, true, true, 0, 0).Answer, "R3 (the map glance) is no answer");
            Equal(new AnswerFlick(StartAnswer.None, false), flicks.Update(5040, true, false, 0, -1), "the stick pressed in counts as out until it is back");
        }

        private static void ARollStartsWhenTheAnimationTurnsToOne()
        {
            var stance = new RollStance();
            Equal(false, stance.Update("Idle"), "standing");
            Equal(true, stance.Update("DodgeRollSprint"), "a roll begins");
            Equal(false, stance.Update("DodgeRollSprint"), "the same roll");
            Equal(false, stance.Update("Run"), "over");
            Equal(true, stance.Update("FloatDodgeRollBack"), "a floating roll");
            Equal(false, RollStance.IsRoll(null), "no name");
        }

        private static void TheRecordWritesAndReadsItsLines()
        {
            var entry = new TutorialEntry(TutorialStep.Chest, TutorialFlags.Later | TutorialFlags.Drill, 1, 25);
            var line = TutorialRecord.Format("tutoBruja", entry);
            Equal("tutoBruja\t6\t1\t25\tlater,drill", line, "the line");
            Equal(("tutoBruja", entry), TutorialRecord.Parse(line), "read back");
            Equal(("x", entry with { Flags = TutorialFlags.None }), TutorialRecord.Parse("x\t6\t1\t25"), "no flags");
            Equal(null, TutorialRecord.Parse("x\t99\t1\t0"), "no such step");
            Equal(null, TutorialRecord.Parse("\t3\t1\t0"), "no name");
            Equal(null, TutorialRecord.Parse("x\t3"), "too short");
            var path = Path.Combine(Path.GetTempPath(), $"poe2-tutorial-{Guid.NewGuid():N}.txt");
            try
            {
                new TutorialRecord(path).Set("tutoBruja", entry);
                var again = new TutorialRecord(path);
                Equal<TutorialEntry?>(entry, again.Get("tutoBruja"), "kept across sessions");
                again.Remove("tutoBruja");
                Equal<TutorialEntry?>(null, new TutorialRecord(path).Get("tutoBruja"), "removed for good");
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static void EveryPageHasItsOwnWords()
        {
            var keys = Enum.GetValues<TutorialStep>().SelectMany(step => TutorialLessons.Pages(step)).Select(page => page.Key).Distinct().ToList();
            var texts = keys.Select(Announcements.TutorialPage).ToList();
            Equal(keys.Count, texts.Distinct().Count(), "a key with no words of its own falls on another's");
            Equal(true, texts.All(text => text.Split(". ").Length <= 2), "a page is one or two sentences");
            Equal("radar_exit", TutorialLessons.FindSound(TutorialStep.Move), "the first step listens for a way out");
            Equal(null, TutorialLessons.FindSound(TutorialStep.Barrier), "only the find-it steps get help");
            Equal(true, !TutorialLessons.AfterGameLine(TutorialStep.MillerDodge) && TutorialLessons.AfterGameLine(TutorialStep.PassivePoint), "the passive point follows the game's line; the Miller's freeze is not waited for");
        }

        private static void ARollBeforeTheWarningIsNoAnswerAndDelaysIt()
        {
            var drill = new DodgeDrill(LeadMs, new Random(5));
            drill.Start(0);
            long now;
            long lastRoll = 0;
            for (now = 0; now < 20000; now += 10)
            {
                if (now % 900 == 0)
                {
                    lastRoll = now;
                    Equal(DrillEventKind.None, drill.Pressed(now).Kind, $"a roll before any warning, at {now}");
                }

                Equal(DrillEventKind.None, drill.Tick(now).Kind, $"rolling on: no warning while a roll runs, at {now}");
            }

            while (drill.Tick(now).Kind != DrillEventKind.Warn)
            {
                now += 10;
            }

            Equal(true, now >= lastRoll + DodgeDrill.RollMs, "the warning once the last roll is over");
            Equal(DrillVerdict.InTime, drill.Pressed(now + 200).Verdict, "then judged as ever");
        }

        private static void TheRadarWalkNamesEachSoundOnceAndAsksForTheNext()
        {
            var walk = new RadarWalk();
            Equal(false, walk.Heard(RadarKind.Wall, 0), "nothing is named before the walk");
            walk.Start(1000);
            Equal(RadarKind.Wall, walk.Next, "a wall first");
            Equal(true, walk.NudgeDue(1000), "asked for at once");
            walk.Nudged(1000);
            Equal(false, walk.NudgeDue(1000 + RadarWalk.NudgeMs - 1), "not again too soon");
            Equal(true, walk.Heard(RadarKind.Exit, 2000), "a way out heard first is named");
            Equal(RadarKind.Wall, walk.Next, "the wall is still asked for");
            Equal(true, walk.NudgeDue(2000), "at once after the name");
            Equal(false, walk.Heard(RadarKind.Exit, 3000), "named once");
            Equal(true, walk.PipsHeard(), "the pips named the first time");
            Equal(false, walk.PipsHeard(), "and only then");
            walk.Heard(RadarKind.Wall, 4000);
            Equal(RadarKind.Open, walk.Next, "then open floor");
            walk.Heard(RadarKind.Open, 5000);
            Equal(true, walk.Done, "all three heard");
            walk.Start(10000);
            walk.Heard(RadarKind.Wall, 10000);
            walk.Heard(RadarKind.Open, 10000);
            Equal(RadarKind.Exit, walk.Next, "the way out last");
            walk.Nudged(10000);
            walk.Nudged(10000 + RadarWalk.NudgeMs);
            Equal(false, walk.Expire(10000 + (2 * RadarWalk.NudgeMs) - 1), "asked twice: still waited for a while");
            Equal(true, walk.Expire(10000 + (2 * RadarWalk.NudgeMs)) && walk.Done, "then left to the ear");
            Equal(RadarKind.Exit, RadarWalk.KindOf(RadarReading.Exit), "readings map to kinds");
            var quiet = new RadarWalk();
            quiet.Start(0);
            quiet.Nudged(0);
            quiet.Nudged(RadarWalk.NudgeMs);
            Equal(false, quiet.NudgeDue(10 * RadarWalk.NudgeMs), "asked twice, then left to the ear");
            Equal(null, RadarWalk.KindOf(RadarReading.Unknown), "an unknown one to none");
        }

        private static void OnlyTheFirstStepGoesBeforeTheGamesLine()
        {
            const int settled = TutorialLessons.StepSettleMs;
            Equal(false, TutorialLessons.GameLineReady(TutorialStep.Move, 1000, 0, 1000), "every step settles first, the game's line its chance");
            Equal(false, TutorialLessons.GameLineReady(TutorialStep.Move, 1000, 0, 1000 + settled, 500), "the radar waits for the game's first objective");
            Equal(true, TutorialLessons.GameLineReady(TutorialStep.Move, 1000, 800, 1000 + settled, 500), "which may come before the step, in this visit");
            Equal(false, TutorialLessons.GameLineReady(TutorialStep.Move, 1000, 400, 1000 + settled, 500), "not one from before the area");
            Equal(true, TutorialLessons.GameLineReady(TutorialStep.Move, 1000, 0, 1000 + TutorialLessons.MoveLinePatienceMs, 500), "a player who never moves hears it after a while");
            Equal(false, TutorialLessons.GameLineReady(TutorialStep.Chest, 10000, 0, 10000 + settled), "another step waits for the game's line");
            Equal(true, TutorialLessons.GameLineReady(TutorialStep.Chest, 10000, 13000, 13000), "which came");
            Equal(true, TutorialLessons.GameLineReady(TutorialStep.WoundedMan, 10000, 9983, 10000 + settled), "a line a frame before the step is its line");
            Equal(true, TutorialLessons.GameLineReady(TutorialStep.Chest, 10000, 0, 10000 + CalmWindow.PatienceMs), "or the patience ran out");
        }

        private static void APageGivesWayToTheGamesLine()
        {
            var asked = new DateTime(2026, 12, 1, 0, 41, 45, DateTimeKind.Utc);
            Equal(true, TutorialLessons.YieldsToGameLine(asked, asked.AddMilliseconds(4), 1000, 4000), "the game's line 4 ms after the page, the page still said");
            Equal(false, TutorialLessons.YieldsToGameLine(asked, asked.AddMilliseconds(-4), 1000, 4000), "a line before the page went first already");
            Equal(false, TutorialLessons.YieldsToGameLine(asked, asked.AddSeconds(5), 5000, 4000), "the page was over");
        }

        private static void AKillBeforeItsStepStillPassesIt()
        {
            var guide = new TutorialGuide(TutorialStep.DodgeDrill);
            guide.Update(new TutorialFacts { Experienced = true });
            Equal(TutorialStep.DodgeDrill, guide.Current, "a kill during the drill's lessons does not pass them");
            guide.Update(new TutorialFacts { Experienced = true, DrillOver = true });
            Equal(TutorialStep.Chest, guide.Current, "the drill, then the kill already made");
            guide.Update(new TutorialFacts { Experienced = true });
            Equal(TutorialStep.Chest, guide.Current, "a kill does not pass the chest ahead");
        }

        private static void APageWithASoundWaitsForCalm()
        {
            var withSound = new LessonPage("radar_wall", "radar_wall");
            var words = new LessonPage("radar_walk");
            Equal(true, TutorialLessons.MaySay(withSound, CalmGate.Calm), "calm");
            Equal(false, TutorialLessons.MaySay(withSound, CalmGate.Impatient), "never its words over a talking reader without the sound");
            Equal(true, TutorialLessons.MaySay(words, CalmGate.Impatient), "words alone queue up");
            Equal(false, TutorialLessons.MaySay(words, CalmGate.Wait), "not while waiting");
        }

        private static void DoneIsSaidOnlyForWhatTheGameDoesNotAcknowledge()
        {
            var guide = new TutorialGuide(TutorialStep.Move);
            Equal<TutorialStep?>(null, guide.Update(new TutorialFacts { ManAwake = true }), "the man woke on his own: not the player's doing");
            Equal(TutorialStep.WoundedMan, guide.Current, "the step passed all the same");
            Equal(true, TutorialLessons.ModConfirms(TutorialStep.Move) && TutorialLessons.ModConfirms(TutorialStep.Encampment), "the radar's way out and the guide");
            Equal(false, TutorialLessons.ModConfirms(TutorialStep.FirstKill) || TutorialLessons.ModConfirms(TutorialStep.MillerDodge), "a kill or a roll in a fight is the game's");
        }

        private static void AHoldInGameplayWaitsForTheReleaseOrBecomesTheMenu()
        {
            var gestures = new L3Gestures { HoldOnRelease = true };
            gestures.Update(0, true, 0, 0);
            Equal(0, gestures.Update(L3Gestures.HoldMs + 10, true, 0, 0).Count, "nothing said at the hold's time");
            Equal(PadGesture.LongHold, gestures.Update(L3Gestures.LongHoldMs, true, 0, 0).Single(), "the menu");
            Equal(0, gestures.Update(L3Gestures.LongHoldMs + 100, false, 0, 0).Count, "and no hold after it");
            gestures.Update(5000, true, 0, 0);
            gestures.Update(5000 + L3Gestures.HoldMs, true, 0, 0);
            Equal(PadGesture.Hold, gestures.Update(5000 + L3Gestures.HoldMs + 100, false, 0, 0).Single(), "a hold let go before the menu");
            var menus = new L3Gestures();
            menus.Update(0, true, 0, 0);
            Equal(PadGesture.Hold, menus.Update(L3Gestures.HoldMs, true, 0, 0).Single(), "in menus a hold reads at once, as before");
        }

        private static void ATargetFoundAgainSoonIsNotNamedAgain()
        {
            var repeat = new TargetRepeat();
            Equal(true, repeat.Says(49, 0), "first time");
            repeat.Seen(49, 0);
            repeat.Seen(49, 2000);
            Equal(false, repeat.Says(49, 2000 + 3800), "back after a roll out of reach");
            Equal(true, repeat.Says(50, 2000 + 3800), "another target");
            Equal(true, repeat.Says(49, 2000 + TargetRepeat.QuietMs), "away for a while: news again");
        }

        private static void TheRadarsPreviewsAreAsLoudAsItsWall()
        {
            const int rate = 44100;
            static float Peak(float[] samples) => samples.Max(MathF.Abs);
            var wall = Peak(RadarSynth.Cue(RadarReading.Wall, RadarSynth.Direction.Left, rate));
            var open = Peak(RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate));
            var unexplored = Peak(RadarSynth.WithUnexploredTail(RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate), RadarSynth.Direction.Left, rate));
            Equal(true, open >= wall / 2 && unexplored >= wall / 2, $"open {open:F3}, unexplored {unexplored:F3} against the wall's {wall:F3}");
        }

        private static void ALetGoAtTheMenusTimeOpensTheMenu()
        {
            var gestures = new L3Gestures { HoldOnRelease = true };
            gestures.Update(0, true, 0, 0);
            gestures.Update(L3Gestures.HoldMs + 100, true, 0, 0);
            Equal(PadGesture.LongHold, gestures.Update(L3Gestures.LongHoldMs, false, 0, 0).Single(), "let go on the frame the menu was due: the menu, no hold");
        }

        private static void AChatListThatBeginsToFillIsTheChat()
        {
            var watched = new IntPtr(0x10);
            var message = new IntPtr(0x20);
            var before = new Dictionary<IntPtr, int> { [watched] = 4 };
            Equal<IntPtr?>(message, ChatDiff.NewlyFilled(before, new Dictionary<IntPtr, int> { [watched] = 4, [message] = 1 }, watched, 5), "the empty chat's first line");
            Equal<IntPtr?>(null, ChatDiff.NewlyFilled(new Dictionary<IntPtr, int> { [watched] = 4, [message] = 1 }, new Dictionary<IntPtr, int> { [watched] = 4, [message] = 2 }, watched, 5), "a list that already held lines");
            Equal<IntPtr?>(null, ChatDiff.NewlyFilled(before, new Dictionary<IntPtr, int> { [watched] = 4, [message] = 1, [new IntPtr(0x30)] = 1 }, watched, 5), "two at once: none is sure");
            Equal<IntPtr?>(null, ChatDiff.NewlyFilled(before, new Dictionary<IntPtr, int> { [watched] = 4, [message] = 40 }, watched, 5), "a list full at once is no fresh chat");
        }

        private static void TheDrillsWarningsAlternateSides()
        {
            var drill = new DodgeDrill(LeadMs, new Random(11));
            drill.Start(0);
            var sides = new List<bool>();
            for (long now = 0; sides.Count < DodgeDrill.Trials && now < 100000; now += 10)
            {
                if (drill.Tick(now) is { Kind: DrillEventKind.Warn } warn)
                {
                    sides.Add(warn.Left);
                }
            }

            Equal(DodgeDrill.Trials, sides.Count, "every blow warned");
            Equal(true, sides.Zip(sides.Skip(1)).All(pair => pair.First != pair.Second), "left, right, left, right: rolls away carry the player back and forth");
        }

        private static void AnOpenBarrierPassesOnlyTheBarriersStep()
        {
            var guide = new TutorialGuide(TutorialStep.Chest);
            guide.Update(new TutorialFacts { AnyBarrierOpen = true, StartBarrierOpen = true });
            Equal(TutorialStep.Chest, guide.Current, "a barrier open says nothing of the chest ahead");
            Equal<TutorialStep?>(null, guide.Update(new TutorialFacts { AnyBarrierOpen = true, ChestOpened = true }), "silently");
            Equal(TutorialStep.MillerDodge, guide.Current, "the bridge found open on coming back passes the barrier's step");
            Equal(false, TutorialLessons.PlaceReady(TutorialStep.Chest, false, targetHeard: false), "the chest's page waits for its sound to be heard");
            Equal(true, TutorialLessons.SaysNearEnemies(TutorialStep.Chest, new LessonPage(TutorialLessons.ChestHerePage)), "and is said with the drowned around");
        }

        private static void TheDrillWaitsForTheMillersApproach()
        {
            var guide = new TutorialGuide(TutorialStep.DodgeDrill);
            guide.Update(new TutorialFacts { MillerSeen = true });
            Equal(TutorialStep.DodgeDrill, guide.Current, "the Miller seen, not fighting: the drill's time");
            Equal(true, TutorialLessons.PlaceReady(TutorialStep.DodgeDrill, false) && TutorialLessons.PlaceReady(TutorialStep.Barrier, false), "the barrier's and the fight's lessons right after the man, before the way on");
            Equal(true, TutorialLessons.PlaceReady(TutorialStep.Chest, false), "other steps anywhere");
        }

        private static void TheGamesOwnLevelUpNoticeIsKnown()
        {
            var names = new[] { "tutoBrujapfcw" };
            Equal(true, ChatDiff.IsLevelNotice("tutoBrujapfcw (Bruja) es ahora nivel 2", names, 2), "the game's notice");
            Equal(false, ChatDiff.IsLevelNotice("tutoBrujapfcw (Bruja) es ahora nivel 2", names, 3), "another level");
            Equal(false, ChatDiff.IsLevelNotice("otro (Monje) es ahora nivel 2", names, 2), "another player's");
            Equal(false, ChatDiff.IsLevelNotice("tutoBrujapfcw: tengo nivel 2", names, 2), "a line said, not a notice");
        }

        private static void OnlyARollInTheMillersFightPassesHisStep()
        {
            Equal(false, TutorialRules.FightRoll(true, false, false), "a roll with the Miller seen, not fighting");
            Equal(false, TutorialRules.FightRoll(true, true, true), "a drill's roll");
            Equal(true, TutorialRules.FightRoll(true, true, false), "a roll in his fight");
            Equal(true, TutorialLessons.PlaceReady(TutorialStep.MillerDodge, false, atArenaCheckpoint: true) && !TutorialLessons.PlaceReady(TutorialStep.MillerDodge, true, atArenaCheckpoint: false), "the boss lessons at the arena's checkpoint, not at his sight");
            Equal(true, TutorialRules.SaysDodge(true, TutorialRules.Riverbank) && !TutorialRules.SaysDodge(false, TutorialRules.Riverbank) && !TutorialRules.SaysDodge(true, "G1_2"), "the word beside the warning in the tutorial's Riverbank only");
        }

        private static void ALivingMillerPullsARecordBackToHisFight()
        {
            var guide = new TutorialGuide(TutorialStep.PassivePoint);
            guide.Cap(TutorialRules.WorldCap(new TutorialArrival(true, false, false, true, 668)));
            Equal(TutorialStep.MillerDodge, guide.Current, "step 8 cannot be ahead of a living Miller");
        }

        private static void TheSameLineSoonAgainIsARepeat()
        {
            var lines = new RecentLines(10000);
            Equal(true, lines.Fresh("Cangrejo puercoespín|5", 0), "first");
            Equal(false, lines.Fresh("Cangrejo puercoespín|5", 2800), "the same kind the same way");
            Equal(true, lines.Fresh("Cangrejo puercoespín|1", 3700), "another way");
            Equal(true, lines.Fresh("Cangrejo puercoespín|5", 10000), "later: news again");
        }

        private static void ABuffRenewedSoonIsNotNamedAgain()
        {
            var buffs = new HarmfulBuffs(new() { ["en"] = new() { ["flammability"] = "Flammability" } });
            Func<string, bool> none = _ => false;
            buffs.Begun(Array.Empty<string>(), 0, "en", none);
            Equal("Flammability", string.Join(",", buffs.Begun(new[] { "flammability" }, 1000, "en", none)), "begun");
            buffs.Begun(Array.Empty<string>(), 1000 + HarmfulBuffs.HoldMs, "en", none);
            Equal(string.Empty, string.Join(",", buffs.Begun(new[] { "flammability" }, 13000, "en", none)), "back 12 s later: not named again");
            buffs.Begun(Array.Empty<string>(), 13000 + HarmfulBuffs.HoldMs, "en", none);
            Equal("Flammability", string.Join(",", buffs.Begun(new[] { "flammability" }, 1000 + HarmfulBuffs.RenameMs + HarmfulBuffs.HoldMs + 1000, "en", none)), "much later: named");
        }

        private static void PlaceNewsIsSkippedInAFight()
        {
            Equal(true, SpeechPriority.QuietInFight(SpeechKind.Places, false), "a place's name");
            Equal(false, SpeechPriority.QuietInFight(SpeechKind.Places, true), "a map's hint or a discovery still speaks");
            Equal(false, SpeechPriority.QuietInFight(SpeechKind.LifeAndMana, false), "life");
        }
    }
}
