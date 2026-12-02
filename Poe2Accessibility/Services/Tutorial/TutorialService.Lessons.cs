namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The steps and their pages of <see cref="TutorialService"/>: said in calm windows, a sound after its words, resumed when an enemy cuts one.</summary>
    public sealed partial class TutorialService
    {
        /// <summary>The world stays quiet a moment after a preview, so its first sound is not taken for the preview's.</summary>
        private const int PreviewTailMs = 300;

        private Lesson? stepLesson;

        private long barrierOpenedAt = long.MinValue / 2;

        /// <summary>The passive point's lesson said early: a level gained before the Miller, on the monsters around (the owner, 2026-12-01).</summary>
        private Lesson? pointLesson;

        /// <summary>The passive point's lesson was said: its step, when it comes, passes without it.</summary>
        private bool pointTaught;

        /// <summary>A level gained while the tutorial runs: before the passive point's step, its lesson now, as the game's own box says it.</summary>
        private void PointGained(long now)
        {
            if (!this.Running || this.guide is not { } steps || steps.Current >= TutorialStep.PassivePoint || this.pointLesson != null || this.pointTaught)
            {
                return;
            }

            this.pointLesson = new Lesson(TutorialLessons.Pages(TutorialStep.PassivePoint), now) { Done = () => this.pointTaught = true };
            this.log.Info("Tutorial: a level before the passive point's step, its lesson now");
        }
        private (string Key, long SaidAt, bool Asked)? soundDue;

        /// <summary>L3 was tapped for the next page since the last tick.</summary>
        private bool pressAsked;

        /// <summary>Taps that turned a page in this session: after <see cref="PressHintTaps"/> the page no longer says how.</summary>
        private int pagesTurned;

        /// <summary>The pages that wait for the tap say "tap L3 to go on" until the player has turned this many.</summary>
        private const int PressHintTaps = 2;

        /// <summary>
        ///     L3's tap: the lesson in hand's next page, at once. A lesson's first page still comes by itself, when the player
        ///     is where it belongs; the rest wait for this tap, as in the PoE 1 mod (the owner, 2026-12-02: the calm windows
        ///     between pages took too long). A first page not yet said is said by the tap too, once its place is reached.
        /// </summary>
        /// <returns>Whether a lesson took the tap; otherwise it is the scanner's.</returns>
        public bool NextPage()
        {
            if (this.LessonInHand is not { Finished: false } lesson || this.drill.Running ||
                (!lesson.WaitsForPress && lesson.Step is { } step && !this.PlaceReady(step, lesson, Environment.TickCount64)))
            {
                return false;
            }

            this.pressAsked = true;
            return true;
        }

        /// <summary>The lesson whose pages are said now: a practice's before the step's, the early passive point's before the step's.</summary>
        private Lesson? LessonInHand => this.practiceLesson is { Finished: false } practice ? practice
            : !this.Running || this.PracticeHolds ? null
            : this.pointLesson is { Finished: false } point ? point
            : this.stepLesson;
        private (Lesson Lesson, int Page, long Until, DateTime AskedAt)? inFlight;
        private long quietUntil;
        private int seenBlocks;

        /// <summary>When the Miller was first seen dead in this visit: the passive point's game line comes after it.</summary>
        private long millerDeadAt;

        /// <summary>A page of the current step was said (its radar pages after the walk count too): "Done" confirms it.</summary>
        private bool stepSpoke;

        private void NewStep(long now)
        {
            if (this.guide is not { } steps)
            {
                return;
            }

            var step = steps.Current;
            if (this.walk.Running && this.walkForStep && step >= TutorialStep.Barrier)
            {
                this.walk.Stop(); // it names sounds on through the man's step (he wakes ten seconds in); the fights have the floor
            }

            var pages = step == TutorialStep.PassivePoint && this.pointTaught ? Array.Empty<LessonPage>() : TutorialLessons.Pages(step);
            if (step != TutorialStep.Move && !this.walk.Running && !this.tonesSaid)
            {
                pages = pages.Prepend(new LessonPage(TutorialLessons.TonesPage)).ToList(); // a walk cut short, or a record resumed past it
            }

            this.stepSpoke = false;
            this.stepLesson = step == TutorialStep.Done ? null : new Lesson(pages, now)
            {
                AfterGameLine = TutorialLessons.AfterGameLine(step),
                Step = step,
                Done = step switch
                {
                    TutorialStep.DodgeDrill => () =>
                    {
                        this.SetFlags(TutorialFlags.Drill, TutorialFlags.None);
                        this.world.DrillOver();
                    },
                    TutorialStep.Barrier => this.world.BarrierTaught,
                    TutorialStep.Move => () => this.StartWalk(forStep: true, Environment.TickCount64),
                    _ => null,
                },
            };
            if (step == TutorialStep.Encampment && this.area == TutorialRules.Riverbank)
            {
                // The Miller beaten and the point spent, nothing said until the camp: "no pareció seguir" (the owner, 2026-12-01).
                this.Say(Announcements.TutorialCampNext, null, now);
            }

            this.ladder.Restart(now);
            this.world.NewStep();
            this.Save();
        }

        private void TickSteps(in TutorialFrame frame, in TutorialFacts facts, CalmGate gate, long now)
        {
            var steps = this.guide!;
            if (this.millerDeadAt == 0 && this.world.States.MillerDead)
            {
                this.millerDeadAt = now;
            }

            if (!this.millerCapped && this.world.Seen.MillerAlive)
            {
                // The Miller first seen alive in this visit: no record is past his fight (stage D: a record moved on by mistake).
                // Once only, so a roll in his fight that passes step 7 while he lives is not undone.
                this.millerCapped = true;
                this.capPending |= steps.Current > TutorialStep.MillerDodge;
            }

            if (this.capPending)
            {
                if (now - this.arrivedAt < CalmWindow.ArrivalMs)
                {
                    return; // the area's entities are still coming in: the world's cap waits for them
                }

                this.capPending = false;
                var seen = this.world.Seen;
                var before = steps.Current;
                steps.Cap(TutorialRules.WorldCap(new TutorialArrival(frame.AreaId == TutorialRules.Riverbank, seen.Blocker1Closed, seen.ChestClosed, seen.MillerAlive, frame.Experience)));
                if (steps.Current != before)
                {
                    this.log.Info($"Tutorial: the world shows {this.character} at {steps.Current}, not {before}");
                    this.NewStep(now);
                }
            }

            var was = steps.Current;
            var passed = steps.Update(facts);
            if (steps.Current == was)
            {
                this.TickHelp(frame, gate, now);
                return;
            }

            this.log.Info($"Tutorial: {was} passed{(passed != null ? " by doing it" : " silently")}, now {steps.Current}");
            if (passed is { } done && TutorialLessons.ModConfirms(done) && this.stepSpoke)
            {
                this.PlaySound?.Invoke(TutorialLessons.StepDoneSound);
                this.output.Speak(Announcements.TutorialStepDone, false);
            }

            this.NewStep(now);
            if (steps.Finished)
            {
                this.output.Speak(Announcements.TutorialFinished, false);
                this.mode = Mode.Idle;
            }
        }

        /// <summary>A find-it step's lesson said: a stall earns the next rung, given in a calm window.</summary>
        private void TickHelp(in TutorialFrame frame, CalmGate gate, long now)
        {
            if (this.walk.Running)
            {
                this.ladder.Progress(now); // the walk asks for its own sounds
                return;
            }

            if (TutorialLessons.FindSound(this.guide!.Current) is not { } sound || this.stepLesson is not { Finished: true })
            {
                return;
            }

            if (frame.SeenBlocks > this.seenBlocks || this.world.NearerTarget || this.PracticeHolds)
            {
                this.ladder.Progress(now);
            }

            this.seenBlocks = frame.SeenBlocks;
            var rung = this.ladder.Due(now);
            if (rung == HelpRung.None || gate != CalmGate.Calm || this.Busy)
            {
                return;
            }

            this.log.Info($"Tutorial: help {rung} on {this.guide.Current}");
            switch (rung)
            {
                case HelpRung.Sound:
                    this.Say(Announcements.TutorialListenFor, sound, now);
                    break;
                case HelpRung.LostHint:
                    if (this.LostHint?.Invoke() == true)
                    {
                        this.Say(Announcements.TutorialLostHint, null, now);
                    }

                    break;
                default:
                    this.Say(Announcements.TutorialScannerHint, null, now);
                    break;
            }

            this.ladder.Given(rung, now);
        }

        /// <summary>A sound waits for its words, or a practice holds the floor.</summary>
        private bool Busy => this.soundDue != null || this.drill.Running;

        /// <summary>The lesson in hand (a practice's before the step's): its next page when the gate allows, its sound after the words.</summary>
        private void TickLesson(in TutorialFrame frame, CalmGate gate, long now)
        {
            var asked = this.pressAsked;
            this.pressAsked = false;
            if (asked)
            {
                this.soundDue = null; // tapped on before the last page's sound: the player goes on
            }

            if (this.soundDue is { } due && now > due.SaidAt && !frame.Speaking)
            {
                this.soundDue = null;
                if (CalmWindow.WorldCalm(new CalmFacts(frame.InWorld, frame.EnemyNear && !due.Asked, false)))
                {
                    this.PlaySound?.Invoke(due.Key);
                    this.quietUntil = now + (this.SoundMs?.Invoke(due.Key) ?? 0) + PreviewTailMs;
                }
            }

            if (this.inFlight is { } flying)
            {
                var yields = TutorialLessons.YieldsToGameLine(flying.AskedAt, frame.GameLineUtc, now, flying.Until);
                if (((frame.EnemyNear && !TutorialLessons.SaysNearEnemies(flying.Lesson.Step, flying.Lesson.Pages[flying.Page])) || yields) && now < flying.Until)
                {
                    if (yields)
                    {
                        this.GameLineFirst?.Invoke(flying.AskedAt); // the game's own lines go first; ours comes again after them
                        this.calm.Spoke(now);
                    }

                    flying.Lesson.Next = flying.Page; // cut by an enemy or the game: that page again at the next calm window
                    flying.Lesson.WaitsForPress = false;
                    this.soundDue = null;
                    this.inFlight = null;
                    return;
                }

                if (now >= flying.Until)
                {
                    this.inFlight = null;
                }
            }

            if (this.practiceLesson is { Finished: true } practised)
            {
                practised.Complete(); // the radar practice now waits for a way out crossed, the step's pages go on meanwhile
            }

            if (this.pointLesson is { Finished: true } pointSaid)
            {
                pointSaid.Complete();
            }

            var lesson = this.LessonInHand;
            if (asked && lesson is { Finished: false } && !this.drill.Running)
            {
                this.SayAsked(lesson, now);
                return;
            }

            if (lesson == null || this.Busy)
            {
                return;
            }

            if (lesson.Finished)
            {
                lesson.Complete();
                return;
            }

            if (lesson.WaitsForPress || now - this.barrierOpenedAt < TutorialLessons.AfterBarrierMs)
            {
                return; // the player turns the page, or the game's quest update is due
            }

            var page = lesson.Pages[lesson.Next];
            var text = this.PageText(lesson, page);
            if (lesson.AfterGameLine)
            {
                // The game froze the character for its own lesson: one sentence right behind its line, never a preview.
                // The passive point's line is the one after the Miller fell (the fight's lines came after the step began).
                var passive = lesson.Step == TutorialStep.PassivePoint;
                var since = passive ? Math.Max(lesson.StartedAt, this.millerDeadAt) : lesson.StartedAt - TutorialLessons.GameLineRecentMs;
                if (lesson.Step is { } held && this.PlaceReady(held, lesson, now) &&
                    (frame.GameLineAt > since || (!passive && now - lesson.StartedAt >= CalmWindow.PatienceMs)))
                {
                    this.Chime(lesson, now);
                    this.output.Keep(text, SpeechFloor.SpokenMs(text)); // queued plainly, "Hombre herido, A" replaced it (fourth run)
                    this.Spoken(lesson, page);
                }

                return;
            }

            if (lesson.Step is { } step && (!TutorialLessons.GameLineReady(step, lesson.StartedAt, frame.GameLineAt, now, this.arrivedAt) ||
                                            !this.PlaceReady(step, lesson, now)))
            {
                return;
            }

            if (TutorialLessons.SaysNearEnemies(lesson.Step, page) && frame.InWorld && !frame.Speaking)
            {
                gate = CalmGate.Calm; // a single sentence, said while he stands there
            }

            if (!TutorialLessons.MaySay(page, gate))
            {
                return;
            }

            this.Chime(lesson, now);
            if (gate == CalmGate.Calm)
            {
                this.inFlight = (lesson, lesson.Next, now + SpeechFloor.SpokenMs(text), DateTime.UtcNow);
                this.Say(text, page.Sound, now);
            }
            else
            {
                this.output.Speak(text, false); // the reader never fell silent: queued whole, a page with a sound waits for calm
                this.calm.Spoke(now);
            }

            this.Spoken(lesson, page);
        }

        /// <summary>The page tapped for: said at once over whatever is being said, its sound after it whatever is near.</summary>
        private void SayAsked(Lesson lesson, long now)
        {
            if (lesson.Step is { } step && !this.PlaceReady(step, lesson, now))
            {
                return;
            }

            if (lesson.WaitsForPress)
            {
                this.pagesTurned++;
            }

            var page = lesson.Pages[lesson.Next];
            var text = this.PageText(lesson, page);
            this.inFlight = null; // the player asked for it: no enemy or game line puts it back
            this.Chime(lesson, now);
            this.output.Keep(text, SpeechFloor.SpokenMs(text), true);
            this.calm.Spoke(now);
            this.soundDue = page.Sound == null ? null : (page.Sound, now, true);
            this.log.Info($"Tutorial: page {page.Key} tapped for");
            this.Spoken(lesson, page);
        }

        /// <summary>A page's words, and how to go on while the player is still learning it (a page with more after it).</summary>
        private string PageText(Lesson lesson, LessonPage page)
        {
            var text = page.Key switch
            {
                TutorialLessons.ManHerePage => Announcements.TutorialManHere(this.world.ManSide),
                TutorialLessons.ChestHerePage => Announcements.TutorialChestHere(this.world.TargetSide),
                _ => Announcements.TutorialPage(page.Key),
            };
            return lesson.Next + 1 < lesson.Pages.Count && this.pagesTurned < PressHintTaps
                ? Announcements.Sentences(new[] { text, Announcements.TutorialTapNext })
                : text;
        }

        /// <summary>A page said: the lesson moves on, waiting for the tap if more follow, and what was said of the step and the wall tones is kept.</summary>
        private void Spoken(Lesson lesson, LessonPage page)
        {
            lesson.Said();
            lesson.WaitsForPress = !lesson.Finished;
            this.tonesSaid |= page.Key == TutorialLessons.TonesPage;
            this.stepSpoke |= lesson == this.stepLesson;
        }

        private bool PlaceReady(TutorialStep step, Lesson lesson, long now)
        {
            if (step == TutorialStep.Encampment && this.area != TutorialRules.Encampment)
            {
                return false; // "a camp is safe" is the camp's page: the step begins in the Riverbank as the point is spent
            }

            var states = this.world.States;
            return TutorialLessons.PlaceReady(step, states.MillerSeen, states.MillerDead, this.world.ArenaCheckpointReached, this.world.TargetHeard);
        }

        /// <summary>A lesson's first page comes with the tutorial's message sound, so the player knows the tutorial speaks (D2R).</summary>
        /// <summary>
        ///     The message sound before a lesson's first page, and before any tutorial line after a while of none: a page that
        ///     came alone after a wait had no sound (the owner, 2026-12-01).
        /// </summary>
        private void Chime(Lesson? lesson, long now)
        {
            if ((lesson != null && lesson.Next == 0 && !lesson.AnySaid) || now - this.lastLineAt >= TutorialLessons.ChimeGapMs)
            {
                this.PlaySound?.Invoke(TutorialLessons.MessageSound);
            }

            this.lastLineAt = now;
        }

        private long lastLineAt = long.MinValue / 2;

        /// <summary>Words kept whole, then their sound once the reader is done.</summary>
        private void Say(string text, string? sound, long now)
        {
            this.Chime(null, now);
            this.output.Keep(text, SpeechFloor.SpokenMs(text));
            this.calm.Spoke(now);
            this.soundDue = sound == null ? null : (sound, now, false);
        }

        /// <summary>A run of pages: where it is, and what follows its last.</summary>
        private sealed class Lesson
        {
            public Lesson(IReadOnlyList<LessonPage> pages, long startedAt)
            {
                this.Pages = pages;
                this.StartedAt = startedAt;
            }

            public IReadOnlyList<LessonPage> Pages { get; }

            public long StartedAt { get; }

            public int Next { get; set; }

            public bool AnySaid { get; private set; }

            public bool AfterGameLine { get; init; }

            /// <summary>A page was said and more follow: the next waits for L3's tap (a page cut by an enemy or the game comes again by itself).</summary>
            public bool WaitsForPress { get; set; }

            /// <summary>The step whose pages these are; none for a practice, which waits for no game line.</summary>
            public TutorialStep? Step { get; init; }


            public Action? Done { get; init; }

            public bool Finished => this.Next >= this.Pages.Count;

            private bool completed;

            public void Said()
            {
                this.Next++;
                this.AnySaid = true;
            }

            public void Complete()
            {
                if (!this.completed)
                {
                    this.completed = true;
                    this.Done?.Invoke();
                }
            }
        }
    }
}
