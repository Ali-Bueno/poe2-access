namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     The account window of <see cref="ScreenNarrator"/>: what a Steam account with no Path of Exile account meets after
    ///     the terms of use (1.0, live 2026-12-11 on a second Steam account; docs/research/ui-layers.md, "The account window").
    ///     It takes no focus and draws no button glyphs: Y opens the account-name field, LB creates the account (from the
    ///     field too), RB shows a link to log in to an existing account in a web browser, B closes the window (from the field
    ///     too); on the link, A is Finished. Every press measured live.
    /// </summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>The window's element (the layer's name; LoginState dumps since 2026-09-14).</summary>
        public const string AccountWindowName = "link_account_prompt_window";

        /// <summary>The account-name field opens on Y (live 2026-12-11).</summary>
        private const string AccountFieldButton = "Button2";

        /// <summary>Create: LB, from the window or the field (live 2026-12-11).</summary>
        private const string AccountCreateButton = "ShoulderButtonLeft";

        /// <summary>Link: RB (live 2026-12-11).</summary>
        private const string AccountLinkButton = "ShoulderButtonRight";

        /// <summary>Finished, under the link: A (live 2026-12-11).</summary>
        private const string AccountDoneButton = "Button4";

        /// <summary>Closes the window, from the field too (live 2026-12-11).</summary>
        private const string AccountCloseButton = "Button3";

        /// <summary>The window's buttons by their caption's element, so a caption that turns usable later says its button.</summary>
        private readonly Dictionary<IntPtr, string> accountButtons = new();

        /// <summary>The link last put in the clipboard, so its window coming back on top does not copy and say it again.</summary>
        private string accountLink = string.Empty;

        private static string Pad(string glyphFile) => Announcements.ButtonName(glyphFile, ControllerGlyphs.PlayStationSeen);

        /// <summary>Whether a text is the web address the link view shows.</summary>
        public static bool IsAccountLink(string text) => text.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        ///     The window's texts as they should be heard: its title, then each side as on screen, top to bottom: its heading, its
        ///     message, its field and its button with the button that presses it. The tree holds a side's button before its
        ///     field and message (dump 2026-12-11). A side with a field is the one that creates; the other links. Texts of
        ///     another shape are left as they are.
        /// </summary>
        public static List<ScreenText> AccountWindowTexts(IReadOnlyList<ScreenText> texts)
        {
            var headings = Enumerable.Range(0, texts.Count)
                .Where(at => !texts[at].IsControl && at + 1 < texts.Count && texts[at + 1].IsControl && !IsAccountLink(texts[at + 1].Text)).ToList();
            if (headings.Count == 0)
            {
                return texts.ToList();
            }

            var heard = texts.Take(headings[0]).ToList();
            for (var side = 0; side < headings.Count; side++)
            {
                var end = side + 1 < headings.Count ? headings[side + 1] : texts.Count;
                var rest = texts.Skip(headings[side] + 1).Take(end - headings[side] - 1).ToList();
                var words = rest.Where(text => !text.IsControl).ToList();
                var message = words.MaxBy(text => text.Text.Length);
                var fields = words.Where(text => !ReferenceEquals(text, message)).ToList();
                heard.Add(texts[headings[side]]);
                if (message != null)
                {
                    heard.Add(message);
                }

                heard.AddRange(fields.Select(field => field with { Text = Announcements.AccountNameField(field.Text, Pad(AccountFieldButton)) }));
                heard.AddRange(rest.Where(text => text.IsControl).Select(button =>
                    button with { Button = Pad(IsAccountLink(button.Text) ? string.Empty : fields.Count > 0 ? AccountCreateButton : AccountLinkButton) }));
            }

            return heard;
        }

        /// <summary>
        ///     The account window's changes: its opening read in screen order with its buttons, the link view (its address put
        ///     in the clipboard), and its buttons turning usable with their buttons. Returns the change left for the usual rules,
        ///     or null when it was said here.
        /// </summary>
        private ScreenChange? OnAccountWindow(ScreenChange change)
        {
            if (change.Layer.Name != AccountWindowName)
            {
                return change;
            }

            var link = change.Texts.FirstOrDefault(text => IsAccountLink(text.Text));
            if (link != null && change.Kind is ScreenChangeKind.TopLayerChanged or ScreenChangeKind.TextsAppeared)
            {
                if (link.Text == this.accountLink && change.Kind == ScreenChangeKind.TopLayerChanged)
                {
                    return null;
                }

                this.accountLink = link.Text;
                var copied = this.CopyToClipboard?.Invoke(link.Text) == true;
                var done = change.Texts.Where(text => text.IsControl && !IsAccountLink(text.Text))
                    .Select(text => text with { Button = Pad(AccountDoneButton) });
                this.Speak("account link", Announcements.Sentences(new[] { Announcements.AccountLink(copied ? string.Empty : link.Text), Describe(done) }), true);
                return null;
            }

            if (change.Kind == ScreenChangeKind.TopLayerChanged)
            {
                this.accountLink = string.Empty;
                var heard = AccountWindowTexts(change.Texts);
                foreach (var button in heard.Where(text => text.Button.Length > 0))
                {
                    this.accountButtons[button.Address] = button.Button;
                }

                this.Speak("account window", Announcements.Sentences(new[] { Describe(heard), Announcements.WithButton(Announcements.AccountClose, Pad(AccountCloseButton)) }), true);
                this.recentTexts = (change.Texts.Select(text => text.Text).ToHashSet(), DateTime.UtcNow);
                return null;
            }

            // "crear" usable once a name is typed: with its button.
            return change with
            {
                Texts = change.Texts.Select(text => this.accountButtons.TryGetValue(text.Address, out var button) ? text with { Button = button } : text).ToList(),
            };
        }

        /// <summary>The account-name field: how to fill it, after its name (the game shows no glyph, and its keyboard is no help).</summary>
        private string AccountFieldHelp(AccessibleUiNode node) =>
            !this.inGame && node.Role == UiRole.TextField && this.FocusLayer?.Invoke() is { } layer && this.seenSnapshot?.Find(layer)?.Name == AccountWindowName
                ? Announcements.AccountNameHelp(Pad(AccountCreateButton), Pad(AccountCloseButton))
                : string.Empty;
    }
}
