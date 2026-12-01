namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;

    /// <summary>The start question and the practices (radar, dodge drill) of <see cref="TutorialService"/>.</summary>
    public sealed partial class TutorialService
    {
        /// <summary>The unanswered question is said again this often while it waits (owner, 2026-11-30).</summary>
        private const int QuestionRepeatMs = 30000;

        /// <summary>The start room's first line alone this long: the game waits for a move, and the mod says so.</summary>
        private const int MoveHintMs = 8000;

        /// <summary>No objective by then (a visit with no lines of the game's): the question in calm anyway.</summary>
        private const int QuestionPatienceMs = 120000;

        /// <summary>The move hint again while the game still waits (a push while the character got up did not count, 2026-12-01).</summary>
        private const int MoveHintRepeatMs = 20000;

        private long firstLineAt;
        private long objectiveAt;
        private long moveHintAt;

        /// <summary>The dodge step's drill gives up after this many rounds: no step waits on what may never happen.</summary>
        private const int MaxDrillRounds = 3;

        private long? questionSaidAt;
        private Practice practiceAsked;
        private Practice practiceRunning;
        private Lesson? practiceLesson;
        private bool drillForStep;
        private bool drillResume;
        private bool drillStopped;
        private int drillRounds;
        private DateTime drillRoundAt = DateTime.MaxValue;

        /// <summary>A practice asked for, saying its pages or running its drill: the step's pages and the help ladder wait (stage A finding 5).</summary>
        private bool PracticeHolds => this.practiceAsked != Practice.None || this.practiceLesson is { Finished: false } || this.practiceRunning == Practice.Dodge;

        private enum Practice
        {
            None,
            Radar,
            Dodge,
        }

        /// <summary>
        ///     Whether the game's objective came, the second line of the start room ("find a way to a safe place"), which the
        ///     game shows only on the first push of a stick; until then, after a while, the mod says the game waits for a move
        ///     (the owner, 2026-12-01: a blind player could think the game hung). A visit with no lines asks after a minute.
        /// </summary>
        private bool ObjectiveShown(in TutorialFrame frame, CalmGate gate, long now)
        {
            if (this.firstLineAt == 0 && frame.GameLineAt > 0 && frame.GameLineAt >= this.arrivedAt)
            {
                this.firstLineAt = frame.GameLineAt;
            }

            if (this.objectiveAt == 0 && this.firstLineAt > 0 && frame.GameLineAt > this.firstLineAt)
            {
                this.objectiveAt = now;
            }

            if (this.objectiveAt > 0 || now - this.arrivedAt >= QuestionPatienceMs)
            {
                return true;
            }

            if (this.firstLineAt > 0 && now - this.firstLineAt >= MoveHintMs && now - this.moveHintAt >= MoveHintRepeatMs && gate is CalmGate.Calm or CalmGate.Impatient)
            {
                this.moveHintAt = now;
                this.output.Speak(Announcements.TutorialMoveToBegin, false);
                this.calm.Spoke(now);
            }

            return false;
        }

        private void TickQuestion(in TutorialFrame frame, CalmGate gate, in TutorialFacts facts, long now)
        {
            if (this.questionSaidAt != null && facts.BarrierOpened && frame.AreaId == TutorialRules.Riverbank)
            {
                this.Answer(StartAnswer.NotNow, now, quietly: true); // walked out of the start room without an answer
                return;
            }

            if (!this.ObjectiveShown(frame, gate, now))
            {
                return;
            }

            // Right behind the game's "find a way to a safe place", also when it was asked before it on the patience (live run).
            var objectiveNews = this.objectiveAt > 0 && (this.questionSaidAt is not { } asked || asked < this.objectiveAt);
            if (this.questionSaidAt is not { } saidAt || now - saidAt >= QuestionRepeatMs || objectiveNews)
            {
                var behindGame = objectiveNews && frame.InWorld && !frame.EnemyNear;
                if ((gate is CalmGate.Calm or CalmGate.Impatient || behindGame) && !this.Busy)
                {
                    this.PlaySound?.Invoke(TutorialLessons.MessageSound);
                    this.output.Keep(Announcements.TutorialQuestion, SpeechFloor.SpokenMs(Announcements.TutorialQuestion));
                    this.calm.Spoke(now);
                    this.questionSaidAt = now;
                }

                if (this.questionSaidAt == null)
                {
                    return;
                }
            }

            if (!frame.InWorld)
            {
                return; // the trigger and the stick belong to the panel or menu
            }

            var pad = frame.Pad;
            var flick = this.flicks.Update(now, pad.IsDown(GameLayout.PadButtons.LeftTrigger), pad.IsDown(GameLayout.PadButtons.RightStick), pad.RightX, pad.RightY);
            if (flick.Answer == StartAnswer.None)
            {
                return;
            }

            if (flick.Confirmed)
            {
                this.Answer(flick.Answer, now, quietly: false);
            }
            else
            {
                this.output.TakeFloor(Announcements.TutorialArmed(flick.Answer));
                this.questionSaidAt = now; // the player is answering: no repeat over it
            }
        }

        private void Answer(StartAnswer answer, long now, bool quietly)
        {
            this.log.Info($"Tutorial: {this.character} answered {answer}{(quietly ? " (left without answering)" : string.Empty)}");
            this.questionSaidAt = null;
            this.mode = Mode.Idle;
            switch (answer)
            {
                case StartAnswer.Yes:
                    this.SetFlags(TutorialFlags.None, TutorialFlags.Later | TutorialFlags.Off);
                    this.StartRunning(this.entry?.Step ?? TutorialStep.Move, now);
                    break;
                case StartAnswer.NotNow:
                    this.SetFlags(TutorialFlags.Later, TutorialFlags.None);
                    break;
                default:
                    this.NeverAsk?.Invoke();
                    break;
            }

            if (!quietly)
            {
                this.output.TakeFloor(Announcements.TutorialAnswered(answer));
                this.calm.Spoke(now);
            }
        }

        /// <summary>A practice asked from the menu starts in a calm window; the drill's blows and verdicts run here too.</summary>
        private void TickPractice(in TutorialFrame frame, CalmGate gate, bool exitCrossed, bool pressed, long now)
        {
            if (this.practiceAsked != Practice.None && gate == CalmGate.Calm && !this.Busy)
            {
                this.StopPractice();
                this.practiceRunning = this.practiceAsked;
                this.practiceAsked = Practice.None;
                this.practiceLesson = new Lesson(this.practiceRunning == Practice.Radar ? TutorialLessons.RadarPractice : TutorialLessons.DrillPages, now)
                {
                    Done = this.practiceRunning == Practice.Dodge ? () => this.StartDrill(forStep: false) : () => this.StartWalk(forStep: false, Environment.TickCount64),
                };
            }

            if (this.practiceRunning == Practice.Radar && this.practiceLesson is { Finished: true } && !this.walk.Running && exitCrossed)
            {
                this.RadarPracticeOver();
            }

            this.TickDrill(frame, gate, pressed, now);
        }

        /// <summary>Whether this practice is asked for or running (its pages, its drill, or the radar's wait for a way out).</summary>
        private bool PracticeOn(Practice practice) => this.practiceAsked == practice || this.practiceRunning == practice;

        /// <summary>
        ///     The menu's entry for a practice: one at a time (stage D: a radar practice started by mistake ran on beside the
        ///     drill). On a practice that runs it stops it; otherwise it stops the other one and asks for this one.
        /// </summary>
        private string AskPractice(Practice practice)
        {
            var lines = new System.Collections.Generic.List<string>();
            foreach (var other in new[] { Practice.Radar, Practice.Dodge }.Where(this.PracticeOn))
            {
                lines.Add(Announcements.PracticeStopped(other == Practice.Radar));
            }

            var stopping = this.PracticeOn(practice);
            this.practiceAsked = Practice.None;
            this.StopPractice();
            if (!stopping)
            {
                this.practiceAsked = practice;
                lines.Add(Announcements.PracticeQueued);
            }

            this.log.Info($"Tutorial: {practice} practice {(stopping ? "stopped" : "asked for")} from the menu");
            return Announcements.Sentences(lines);
        }

        private void StartDrill(bool forStep)
        {
            this.drillForStep = forStep;
            this.drillRounds = 0;
            this.drillResume = true;
        }

        private void TickDrill(in TutorialFrame frame, CalmGate gate, bool pressed, long now)
        {
            var gameSpoke = frame.GameLineUtc > this.drillRoundAt;
            if (this.drill.Running && (frame.EnemyNear || !frame.InWorld || gameSpoke))
            {
                // An enemy, a panel or the game's own line (stage C: a checkpoint's lesson cut by "A tiempo"): the round waits.
                this.drill.Stop();
                this.drillResume = true;
                if (frame.EnemyNear)
                {
                    this.output.Speak(Announcements.DrillStopped, false);
                    this.drillStopped = true;
                }

                return;
            }

            if (!this.drill.Running)
            {
                if (this.drillResume && gate == CalmGate.Calm && this.soundDue == null)
                {
                    this.drillResume = false;
                    if (this.drillStopped)
                    {
                        this.drillStopped = false;
                        this.output.Speak(Announcements.DrillResumed, false); // it came back with nothing said, a warning 6 s later (fourth run)
                        this.calm.Spoke(now);
                    }

                    this.drill.Start(now);
                    this.drillRoundAt = DateTime.UtcNow;
                    this.log.Info($"Tutorial: dodge drill round {this.drillRounds + 1}{(this.drillForStep ? " (the step's)" : string.Empty)}");
                }

                return;
            }

            var news = pressed ? this.drill.Pressed(now) : default;
            if (news.Kind == DrillEventKind.None)
            {
                news = this.drill.Tick(now);
            }

            switch (news.Kind)
            {
                case DrillEventKind.Warn:
                    this.log.Info($"Tutorial: drill warning {(news.Left ? "left" : "right")}");
                    this.PlayDodge?.Invoke(news.Left);
                    break;
                case DrillEventKind.Verdict:
                    this.output.Speak(Announcements.DrillVerdictLine(news.Verdict), false); // never over a game line
                    break;
                case DrillEventKind.RoundOver:
                    this.RoundOver(news, now);
                    break;
            }
        }

        private void RoundOver(DrillEvent news, long now)
        {
            this.drillRounds++;
            this.log.Info($"Tutorial: dodge drill round over, {news.InTime} in time{(news.Passed ? ", passed" : string.Empty)}");
            var again = !news.Passed && this.drillForStep && this.drillRounds < MaxDrillRounds;
            if (news.Passed)
            {
                this.PlaySound?.Invoke(TutorialLessons.StepDoneSound);
            }

            this.output.Speak(Announcements.DrillVerdictLine(news.Verdict) + ". " + (again || news.Passed ? Announcements.DrillRound(news.InTime, news.Passed) : Announcements.DrillOverUnpassed(news.InTime)), false);
            this.calm.Spoke(now);
            if (again)
            {
                this.drillResume = true;
                return;
            }

            if (this.drillForStep)
            {
                this.SetFlags(TutorialFlags.Drill, TutorialFlags.None);
                this.world.DrillOver();
            }

            this.StopPractice();
        }

        private void StopPractice()
        {
            if (!this.walkForStep)
            {
                this.walk.Stop();
            }

            this.drill.Stop();
            this.drillResume = false;
            this.practiceLesson = null;
            this.practiceRunning = Practice.None;
            this.soundDue = null;
            this.inFlight = null;
        }
    }
}
