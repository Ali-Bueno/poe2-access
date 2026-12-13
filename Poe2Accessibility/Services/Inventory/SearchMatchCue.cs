namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     When the cursor's arrival on an item a panel's search lights is heard: once per arrival, so a stash or merchant
    ///     scrolled fast tells its lit items by ear. The same item described again (its tooltip filling, its cell read late)
    ///     is not a new arrival; leaving it for anything else is. Pure.
    /// </summary>
    public sealed class SearchMatchCue
    {
        /// <summary>Its sound's glossary key.</summary>
        public const string SoundKey = "search_match";

        private IntPtr last;

        /// <summary>The focus now rests on <paramref name="litItem"/> (zero: on nothing lit); whether to play the cue.</summary>
        public bool Due(IntPtr litItem)
        {
            var due = litItem != IntPtr.Zero && litItem != this.last;
            this.last = litItem;
            return due;
        }
    }
}
