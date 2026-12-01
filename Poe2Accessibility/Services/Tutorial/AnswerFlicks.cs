namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>The answers to the tutorial's start question.</summary>
    public enum StartAnswer
    {
        None,
        Yes,

        /// <summary>Asked again the next time this character enters the game.</summary>
        NotNow,

        /// <summary>The question is never asked again, for any character.</summary>
        Never,
    }

    /// <summary>A flick read: the answer it stands for, and whether it was the second, confirming one.</summary>
    public readonly record struct AnswerFlick(StartAnswer Answer, bool Confirmed);

    /// <summary>
    ///     The start question's gesture (docs/tutorial.md §6): the left trigger held and the right stick flicked twice the same
    ///     way, up yes, down not now, right never; the first flick names the answer, the second confirms it. The stick's
    ///     thresholds are L3's flicks'; without the trigger, a press of R3 (the map glance) or another direction, it starts over.
    /// </summary>
    public sealed class AnswerFlicks
    {
        /// <summary>The second flick's time: long enough to hear which answer it confirms.</summary>
        public const int ConfirmMs = 2000;

        private bool stickOut;
        private StartAnswer armed;
        private long armedAt;

        /// <summary>Per frame; the flick this frame completed, or a default with no answer.</summary>
        public AnswerFlick Update(long now, bool leftTrigger, bool r3, float rightX, float rightY)
        {
            var magnitude = Math.Max(Math.Abs(rightX), Math.Abs(rightY));
            if (!leftTrigger || r3)
            {
                this.armed = StartAnswer.None;
                this.stickOut = r3 || magnitude > L3Gestures.FlickRelease;
                return default;
            }

            if (this.stickOut)
            {
                this.stickOut = magnitude > L3Gestures.FlickRelease;
                return default;
            }

            if (magnitude < L3Gestures.FlickPress)
            {
                return default;
            }

            this.stickOut = true;
            var answer = Math.Abs(rightY) >= Math.Abs(rightX)
                ? rightY > 0 ? StartAnswer.Yes : StartAnswer.NotNow
                : rightX > 0 ? StartAnswer.Never : StartAnswer.None;
            if (answer != StartAnswer.None && answer == this.armed && now - this.armedAt <= ConfirmMs)
            {
                this.armed = StartAnswer.None;
                return new AnswerFlick(answer, true);
            }

            (this.armed, this.armedAt) = (answer, now);
            return new AnswerFlick(answer, false);
        }
    }
}
