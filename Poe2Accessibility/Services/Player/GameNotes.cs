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
    }
}
