namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>The radar learnt by walking, in the first step and the radar practice (docs/tutorial.md §3).</summary>
    public sealed partial class TutorialService
    {
        private readonly RadarWalk walk = new();
        private bool walkForStep;
        private bool tonesSaid;

        /// <summary>Which way to walk to hear a kind of radar sound soon, in words ("a la derecha"); null when the radar has none.</summary>
        public Func<RadarKind, string?>? WayTo { get; set; }

        /// <summary>The radar played a cue (<see cref="Radar.Sounded"/>): its kind is named the first time the walk hears it.</summary>
        public void RadarSounded(RadarReading reading, RadarSynth.Direction direction, bool pips)
        {
            if (!this.walk.Running || RadarWalk.KindOf(reading) is not { } kind)
            {
                return;
            }

            var now = Environment.TickCount64;
            var named = this.walk.Heard(kind, now);
            var pipsNamed = pips && this.walk.PipsHeard();
            if (named || pipsNamed)
            {
                this.output.Speak(Announcements.RadarHeard(named ? kind : null, Announcements.RadarSide(direction), pipsNamed), false);
                this.calm.Spoke(now);
            }
        }

        /// <summary>The radar practice's last page said: it is over, a way out crossed or not.</summary>
        private void RadarPracticeOver()
        {
            this.PlaySound?.Invoke(TutorialLessons.StepDoneSound);
            this.output.Speak(Announcements.RadarPracticeDone, false);
            this.StopPractice();
        }

        private void StartWalk(bool forStep, long now)
        {
            this.walkForStep = forStep;
            this.walk.Start(now);
        }

        /// <summary>Asks for the next sound in calm, again after a while; once a wall and open floor are heard, the radar's last page.</summary>
        private void TickWalk(CalmGate gate, long now)
        {
            if (!this.walk.Running)
            {
                return;
            }

            this.walk.Expire(now);
            if (this.walk.Done)
            {
                this.walk.Stop();
                if (!this.walkForStep)
                {
                    this.practiceLesson = new Lesson(TutorialLessons.RadarAfterWalk, now) { Done = this.RadarPracticeOver };
                }
                else if (this.guide?.Current == TutorialStep.Move)
                {
                    this.stepLesson = new Lesson(TutorialLessons.RadarAfterWalk, now) { Step = TutorialStep.Move };
                }

                // Done in a later step: the wall tones go before the next step's pages (NewStep), not over the man's.

                return;
            }

            // Asked for in the first step only (later the game has the floor), after the step's own pages.
            if (gate != CalmGate.Calm || this.Busy || !this.walk.NudgeDue(now) || this.walk.Next is not { } kind ||
                (this.walkForStep && (this.guide?.Current != TutorialStep.Move || this.stepLesson is { Finished: false })))
            {
                return;
            }

            var way = this.WayTo?.Invoke(kind);
            if (kind == RadarKind.Exit && way == null)
            {
                // No way out the radar sounds: where the way goes on (the man is past the start room's opening), then done.
                if (this.world.ManSide is { } on)
                {
                    this.Say(Announcements.RadarWayOn(on), null, now);
                }

                this.walk.Skip(kind);
                return;
            }

            this.Say(Announcements.RadarGo(kind, way), null, now);
            this.walk.Nudged(now);
        }
    }
}
