namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>When a tutorial lesson already said is said again. Pure.</summary>
    public static class LessonReminder
    {
        /// <summary>
        ///     A lesson shown again during play is said again after this long: the low-mana lesson came back 28 s after it
        ///     was said and held the character until the D-pad right flask, in silence (2026-10-24).
        /// </summary>
        public const int RepeatMs = 5000;

        /// <summary>
        ///     A lesson still pending comes back whenever a panel closes or the focus moves: said again once this long has
        ///     passed, so it is not lost behind other lines (the passive point, 2026-10-26) nor repeated on every move.
        /// </summary>
        public const int RemindMs = 60000;

        /// <summary>
        ///     A lesson that asks for no button (the checkpoint's "Los puntos de control rellenan…") holds nobody: shown again
        ///     during play it is said again only after this long (read three times in two minutes, 2026-12-01).
        /// </summary>
        public const int InfoRepeatMs = 600000;

        private static readonly System.Text.RegularExpressions.Regex ButtonWord = new(
            @"\[[^\]]{1,12}\]|\b(?:A|B|X|Y|RT|LT|RB|LB|R3|L3|View|Menu)\b", System.Text.RegularExpressions.RegexOptions.Compiled);

        /// <summary>Whether a lesson's line names a pad button ("Presiona RT…", "…gema de habilidad [A]"): the game may wait for it.</summary>
        public static bool AsksAButton(string text) => ButtonWord.IsMatch(text);

        /// <summary>Whether a lesson said <paramref name="since"/> ago is said again; <paramref name="boxBack"/>: in a menu or with a panel just closed.</summary>
        public static bool IsDue(TimeSpan since, bool boxBack, bool asksAButton = true) =>
            since.TotalMilliseconds >= (boxBack ? RemindMs : asksAButton ? RepeatMs : InfoRepeatMs);
    }
}
