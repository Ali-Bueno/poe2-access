namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     Single speech sink. Everything the plugin says goes through here so the backend (PRISM) can be
    ///     swapped or mocked in one place. Callers speak on events only, never per frame.
    /// </summary>
    public interface IAccessibilityOutputService : IDisposable
    {
        string BackendName { get; }

        /// <param name="interrupt">true only on context changes (new screen); false for incremental info.</param>
        void Speak(string text, bool interrupt = false);

        /// <summary>
        ///     Speaks a value that changes by itself (a life percentage, a boss's, a count of steps or charges): when it has
        ///     to wait behind a kept line for longer than the number stays true, it is not said (<see cref="SpeechFloor.ReadingFreshMs"/>).
        /// </summary>
        void SpeakReading(string text, bool interrupt = false) => this.Speak(text, interrupt);

        /// <summary>
        ///     D2R "Urge": interrupts, then any interrupting phrase in the next <paramref name="holdMs"/> queues behind
        ///     it instead of cutting it off (low life, arrival, a status that began). News that is not urgent
        ///     (<paramref name="yieldsToMoves"/>) is still cut by the player's own move (<see cref="Moved"/>).
        /// </summary>
        void Urge(string text, int holdMs = 1500, bool yieldsToMoves = false);

        /// <summary>
        ///     Says a tutorial lesson whole: for <paramref name="holdMs"/> once it starts, what would cut it waits and follows
        ///     it (only the latest of what interrupts). A message (<paramref name="yieldsToMoves"/>) holds only until the
        ///     player's own move.
        /// </summary>
        void Keep(string text, int holdMs, bool interrupt = false, bool yieldsToMoves = false) => this.Speak(text, interrupt);

        /// <summary>What the player just asked for: cuts what is being said, even a kept line, and drops what waited behind it.</summary>
        void TakeFloor(string text) => this.Speak(text, true);

        /// <summary>
        ///     What the player's press at <paramref name="askedAt"/> brought (a character's first words, a panel's first line):
        ///     cuts in, and lines kept before that press hold it back no more; a line kept since holds as ever.
        /// </summary>
        void Answer(string text, DateTime askedAt) => this.Speak(text, true);

        /// <summary>
        ///     A word that decides a fight within the second ("stop, inside"): cuts everything, urgent news too, and nothing
        ///     cuts it for <paramref name="holdMs"/> but another one, and nothing is said before it.
        /// </summary>
        void Command(string text, int holdMs) => this.Urge(text, holdMs);

        /// <summary>
        ///     The player's own move (the cursor to another cell, a step onto what A uses): interrupts even a message or a
        ///     page being kept; never a lesson, nor urgent news.
        /// </summary>
        void Moved(string text) => this.Speak(text, true);

        /// <summary>
        ///     Queues a short warning like <see cref="Speak"/>; an interrupting phrase in the next moment starts with it, so
        ///     the warning is never dropped and nothing waits behind it (life and mana).
        /// </summary>
        void Mention(string text) => this.Speak(text);

        /// <summary>
        ///     <see cref="Mention"/> for a warning that must be heard however late (life at its last mark, a partner down): it
        ///     does not age behind a kept line as a reading does.
        /// </summary>
        void MentionNews(string text) => this.Mention(text);

        /// <summary>Forget the last vitals warning when it no longer applies, without interrupting other speech.</summary>
        void ForgetWarning()
        {
        }

        /// <summary>
        ///     A line only worth hearing now (the enemies that appeared): the next one takes its place, said or waiting, and a
        ///     warning (<see cref="Mention"/>) cuts it. It never cuts another line, and is dropped when it waits too long.
        /// </summary>
        void SpeakPassing(string text) => this.Speak(text);

        /// <summary>Re-speak the last announcement (user hotkey).</summary>
        void Repeat();

        void Stop();

        /// <summary>Another screen of the game: what waits behind a kept line is not said; what is being said goes on.</summary>
        void DropWaiting()
        {
        }

        /// <summary>
        ///     Stops what was asked before <paramref name="since"/> and says again, queued, what was asked from then on:
        ///     closing a panel stops its long tooltip but not the world's first words after it ("Alijo, A").
        /// </summary>
        void StopBefore(DateTime since) => this.Stop();

        /// <summary>Whether a phrase holding <paramref name="fragment"/> was asked for since then (the last seconds are kept).</summary>
        bool SaidSince(string fragment, DateTime since) => false;

        /// <summary>Whether something asked for is estimated still being said (<see cref="SpeechFloor.Quiet"/>).</summary>
        bool Speaking => false;
    }

    /// <summary>Fallback when PRISM cannot be initialised: the plugin keeps logging but stays silent.</summary>
    public sealed class NullOutputService : IAccessibilityOutputService
    {
        public string BackendName => "none";

        public void Speak(string text, bool interrupt = false)
        {
        }

        public void Urge(string text, int holdMs = 1500, bool yieldsToMoves = false)
        {
        }

        public void Repeat()
        {
        }

        public void Stop()
        {
        }

        public void Dispose()
        {
        }
    }
}
