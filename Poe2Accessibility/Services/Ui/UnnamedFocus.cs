namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using Poe2Accessibility.Models;

    /// <summary>Pure: which focus reads without a name, and the log line a developer fixes it from (docs/research/ui-unseen-panels.md).</summary>
    public static class UnnamedFocus
    {
        /// <summary>The log prefix of a focus nothing named, and of a control named by its art; both are greppable in a player's log.</summary>
        public const string FocusPrefix = "Unnamed focus:";

        public const string ArtPrefix = "Control named from its art:";

        /// <summary>Elements remembered as logged before the memory starts over.</summary>
        public const int MaxLogged = 2000;

        /// <summary>How long a control named by its id must keep the focus to count as a fault: one a panel builds and the focus leaves in a frame is no one's reading (the gem upgrade's "New option", 2026-12-14).</summary>
        public const int IdNameSettleMs = 400;

        /// <summary>Whether an id-named focus has been held long enough to be kept as a finding.</summary>
        public static bool IdNameSettled(bool stillFocused, long heldMs) => stillFocused && heldMs >= IdNameSettleMs;

        /// <summary>Ancestors a log line lists.</summary>
        public const int MaxAncestors = 5;

        /// <summary>Kinds of <see cref="UiFindings"/>: no name at all, a name made of the control's internal id, of its picture's file.</summary>
        public const string UnnamedKind = "Unnamed";

        public const string IdNameKind = "IdName";

        public const string ArtKind = "ArtName";

        /// <summary>"Empty" said for a control only its id named (the passive tree filter's options button, 2026-12-13).</summary>
        public const string GuessedEmptyKind = "GuessedEmpty";

        /// <summary>A menu where moving focused nothing and nothing was said.</summary>
        public const string MuteMenuKind = "MuteMenu";

        /// <summary>Ancestors in a control's signature: enough to tell one window's controls from another's.</summary>
        public const int SignatureHops = 6;

        /// <summary>How far above a faulty control its surroundings start, how deep below that they go, and how many lines at most.</summary>
        public const int SurroundingLevels = 3;

        public const int SurroundingDepth = 3;

        public const int MaxSurroundingLines = 60;

        /// <summary>Lines of a whole panel written with a mute menu.</summary>
        public const int MaxPanelLines = 300;

        public const int MaxPanelDepth = 14;

        /// <summary>Elements the audit walks under one panel.</summary>
        public const int MaxAuditNodes = 6000;

        /// <summary>The most one audit may hold the mod's loop; what is left of the panel is not read.</summary>
        public const int AuditBudgetMs = 1500;

        /// <summary>Children past which the audit does not go in: a tree or map read by its own reader under the focus (2026-12-13: "botón, 57 de 1671").</summary>
        public const int MaxAuditFanOut = 400;

        /// <summary>True when the focus is announced with no label, value or tooltip title: a bare role word or only a position.</summary>
        public static bool Is(string text, string value, int tooltipLines, bool emptyCell) =>
            text.Length == 0 && value.Length == 0 && tooltipLines == 0 && !emptyCell;

        /// <summary>
        ///     What is wrong with how a control is named, or null. A box, slider, list or field with no label is unnamed even
        ///     with its value and tooltip ("marcado, casilla de verificación, 1 de 3" and a description: the skill popup's
        ///     boxes, 2026-12-13), since those never say what the control is; any other control only when nothing at all
        ///     names it (an icon button's tooltip title is its name). A label humanised from the control's id is a fault too:
        ///     it is the game's internal English, not what the screen shows.
        /// </summary>
        public static string? Kind(string text, string value, int tooltipLines, bool emptyCell, UiRole role, bool namedById, bool guessedEmpty = false)
        {
            if (emptyCell)
            {
                return null;
            }

            if (text.Length == 0)
            {
                return role is UiRole.CheckBox or UiRole.Slider or UiRole.ComboBox or UiRole.TextField || Is(text, value, tooltipLines, emptyCell) ? UnnamedKind : null;
            }

            return namedById ? IdNameKind : guessedEmpty ? GuessedEmptyKind : null;
        }

        /// <summary>One element of a fault's surroundings: "0,2,1 I name "text" art=stem", the faulty one marked "<<".</summary>
        public static string TreeLine(string path, string name, bool interactive, string text, string art, bool marked)
        {
            var parts = new List<string> { path.Length == 0 ? "." : path };
            if (name.Length > 0)
            {
                parts.Add(name);
            }

            if (interactive)
            {
                parts.Add("I");
            }

            if (text.Length > 0)
            {
                parts.Add($"\"{text}\"");
            }

            if (art.Length > 0)
            {
                parts.Add($"art={art}");
            }

            if (marked)
            {
                parts.Add("<<");
            }

            return string.Join(" ", parts);
        }

        public static string Details(string role, IReadOnlyList<string> ancestors, IReadOnlyList<string> art, int children, string layer) =>
            $"role={role} ancestors=[{string.Join(" < ", ancestors)}] art=[{string.Join(", ", art)}] children={children} layer=\"{layer}\"";
    }
}
