namespace Poe2Accessibility.Services
{
    /// <summary>The help a stuck player gets on a find-it step, in order (docs/tutorial.md §4).</summary>
    public enum HelpRung
    {
        None,

        /// <summary>The sound to listen for, said and played.</summary>
        Sound,

        /// <summary>The lost hint toward unexplored ground.</summary>
        LostHint,

        /// <summary>One mention of the scanner, the last resort.</summary>
        Scanner,
    }

    /// <summary>
    ///     Radar first, scanner last: each stall of <see cref="StallMs"/> with no progress (new ground or nearer the target) earns
    ///     the next rung, each rung once per step.
    /// </summary>
    public sealed class HelpLadder
    {
        /// <summary>
        ///     A stall worth help: a quarter of the lost hint's own default (180 s, settings LostHintSeconds), since a tutorial
        ///     player is new to the sounds; three rungs then reach the scanner about when the lost hint alone would sound.
        /// </summary>
        public const int StallMs = 45000;

        private long since;
        private HelpRung given;

        /// <summary>A new step: no rung given, the stall counted from now.</summary>
        public void Restart(long now)
        {
            this.since = now;
            this.given = HelpRung.None;
        }

        /// <summary>The player found new ground or came nearer: the stall starts again.</summary>
        public void Progress(long now) => this.since = now;

        /// <summary>The rung due now, if any; <see cref="Given"/> once it is said.</summary>
        public HelpRung Due(long now) =>
            this.given < HelpRung.Scanner && now - this.since >= StallMs ? this.given + 1 : HelpRung.None;

        public void Given(HelpRung rung, long now)
        {
            this.given = rung;
            this.since = now;
        }
    }
}
