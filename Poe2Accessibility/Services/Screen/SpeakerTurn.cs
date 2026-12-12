namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>Pure: who speaks in a dialogue, named before a line only when it is another speaker's turn.</summary>
    public sealed class SpeakerTurn
    {
        /// <summary>The screen reports the new name within a snapshot or two of the line that named it.</summary>
        private const int ScreenLagMs = 1500;

        private string last = string.Empty;
        private string shown = string.Empty;
        private (string Name, DateTime At) said = (string.Empty, DateTime.MinValue);

        /// <summary>The dialogue ended or another screen came: its speaker is news again, and its name is not known.</summary>
        public void Forget()
        {
            this.ForgetTurn();
            this.shown = string.Empty;
        }

        /// <summary>The speaker is news again in the same dialogue (what named it was never said).</summary>
        public void ForgetTurn()
        {
            this.last = string.Empty;
            this.said = (string.Empty, DateTime.MinValue);
        }

        /// <summary>
        ///     Who speaks a line: the dialogue's name label, else the name it showed last. The game hides the label on some
        ///     lines: the Hooded One's in Kingsmarch, after his list named him, were read whole in English (2026-11-28).
        /// </summary>
        public string Speaking(string label)
        {
            this.shown = label.Length > 0 ? label : this.shown;
            return this.shown;
        }

        /// <summary>The name to say before the line, empty while the same one speaks.</summary>
        public string Next(string speaker)
        {
            if (speaker.Length == 0 || speaker == this.last)
            {
                return string.Empty;
            }

            this.last = speaker;
            return speaker;
        }

        /// <summary>Same, for a line that is being said now.</summary>
        public string Say(string speaker, DateTime now)
        {
            var name = this.Next(speaker);
            this.said = name.Length > 0 ? (name, now) : this.said;
            return name;
        }

        /// <summary>The line named this speaker a moment ago: the label the screen reports is the same news.</summary>
        public bool JustSaid(string name, DateTime now) => name == this.said.Name && (now - this.said.At).TotalMilliseconds < ScreenLagMs;
    }
}
