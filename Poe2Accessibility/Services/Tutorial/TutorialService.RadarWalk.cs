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

        private void StartWalk(bool forStep, long now)
        {
            this.walkForStep = forStep;
            this.walk.Start(now);
        }

        /// <summary>Asks for the next sound in calm, again after a while; once all three are heard, the radar's last pages.</summary>
        private void TickWalk(CalmGate gate, long now)
        {
            if (!this.walk.Running)
            {
                return;
            }

            if (this.walk.Done)
            {
                this.walk.Stop();
                var after = new Lesson(TutorialLessons.RadarAfterWalk, now) { Step = this.walkForStep ? TutorialStep.Move : null };
                if (this.walkForStep)
                {
                    this.stepLesson = after;
                }
                else
                {
                    this.practiceLesson = after;
                }

                return;
            }

            if (gate != CalmGate.Calm || this.Busy || !this.walk.NudgeDue(now) || this.walk.Next is not { } kind)
            {
                return;
            }

            this.Say(Announcements.RadarGo(kind, this.WayTo?.Invoke(kind)), null, now);
            this.walk.Nudged(now);
        }
    }
}
