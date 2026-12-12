namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     Names the game's files hold that the game never shows: GGG's "do not translate" notes, with brackets
    ///     ("[DNT-UNUSED] Axe Chop") or, since 1.0, without ("DNT-UNUSED Random Map", on nearly every Atlas map node). Pure.
    /// </summary>
    public static class GameNotes
    {
        private const string Mark = "DNT";

        public static bool IsNote(string name) => name.AsSpan().TrimStart().TrimStart('[').StartsWith(Mark, StringComparison.Ordinal);

        /// <summary>
        ///     The name a note stands before, for what must be named all the same: a monster that fights is one, whatever its name
        ///     carries ("[DNT] Raised Husk" → "Raised Husk"). Any other name as it is.
        /// </summary>
        public static string WithoutNote(string name) =>
            IsNote(name) && name.Trim() is var whole && whole.IndexOf(' ') is > 0 and var end ? whole[(end + 1)..].TrimStart() : name;
    }
}
