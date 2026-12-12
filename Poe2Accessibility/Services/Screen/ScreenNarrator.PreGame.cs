namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>Pre-game rules of <see cref="ScreenNarrator"/>: popups, the top layer, selectors and the screen's hints.</summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>Before the game: popups, the top layer, closing popups and selectors.</summary>
        private void OnPreGameChange(ScreenChange change, ScreenSnapshot snapshot, AccessibleUiNode? focus, IntPtr focusLayer, IReadOnlyList<ScreenText> legends)
        {
            if (this.OnAccountWindow(change) is not { } kept)
            {
                return;
            }

            change = kept;
            var top = snapshot.TopInteractive;
            if (change.Kind == ScreenChangeKind.TextsAppeared && change.Layer.Address == top?.Address && IsLockedWhileWorking(change.Texts))
            {
                // Log In pressed: every control of the screen greys out while it connects, and each was read "unavailable"
                // (2026-12-11). What it is doing is the news: its own line ("Conectando con el servidor..."), else the notice
                // corner's ("> Conectando al servidor...").
                var working = change.Texts.Where(text => !text.IsControl).Select(text => text.Text)
                    .DefaultIfEmpty(snapshot.Layers.Where(layer => layer.Name == NoticeLayerName).SelectMany(layer => layer.Texts)
                        .LastOrDefault(text => IsConnectionProgress(text.Text))?.Text.TrimStart('>', ' ') ?? string.Empty)
                    .Where(text => text.Length > 0 && !this.JustNarrated(text)).ToList();
                if (working.Count > 0)
                {
                    this.Speak("screen working", Announcements.Sentences(working), true);
                }

                return;
            }

            var selected = this.SelectorChoice?.Invoke(change.Layer.Address);
            var choiceSwapped = selected != null && this.lastSelectorChoice != null && selected != this.lastSelectorChoice;
            this.lastSelectorChoice = selected ?? this.lastSelectorChoice;
            switch (change.Kind)
            {
                case ScreenChangeKind.TopLayerChanged:
                    var returning = this.lastTop != IntPtr.Zero;
                    this.lastTop = change.Layer.Address;
                    if (focus != null && focusLayer == change.Layer.Address && !this.ReadScreenMessages && (this.JustFocused() || this.deferredFocus != null))
                    {
                        // The game menu: its title came with the state, and its other lines (the R3 tip, the pause banner)
                        // are the same every time it opens, so each is said once a session, after the focus.
                        var menuTexts = new HashSet<string>(focus.ListItems) { focus.Text, focus.Value };
                        var lines = change.Texts.Where(text => !text.IsControl && !menuTexts.Contains(text.Text) && !this.SaidTitle.StartsWith(text.Text, StringComparison.Ordinal) &&
                                                               this.screenLinesSaid.Add(text.Text)).ToList();
                        if (lines.Count > 0)
                        {
                            this.SayAfterFocus(Describe(lines));
                        }
                    }
                    else if (focus != null && focusLayer == change.Layer.Address && this.ReadScreenMessages && (this.JustFocused() || this.deferredFocus != null) &&
                             this.selectedTab(change.Layer.Address) is { Length: > 0 } openedTab)
                    {
                        // A tabbed page (the options) shows its rows as labels: its title, the tab, the focus, never the list.
                        var title = change.Texts.FirstOrDefault(text => !text.IsControl)?.Text ?? string.Empty;
                        this.Speak("tabbed screen", Announcements.Sentences(new[] { title, Announcements.InContext(Announcements.TabTitle(openedTab), this.lastFocusSpeech) }), true);
                    }
                    else if (focus != null && focusLayer == change.Layer.Address && this.ReadScreenMessages && (this.JustFocused() || this.deferredFocus != null))
                    {
                        // A screen opened with its focus (delete character: "Are you sure…? yarkey…", then Cancel):
                        // its message, then the focus.
                        var focusTexts = new HashSet<string>(focus.ListItems) { focus.Text, focus.Value };
                        // A caption ending in a colon names a field ("League filter:"), it is not the screen's message.
                        var screenMessage = Describe(change.Texts.Where(text => !text.IsControl && !focusTexts.Contains(text.Text) &&
                                                                                !text.Text.TrimEnd().EndsWith(':')));
                        if (screenMessage.Length > 0)
                        {
                            this.Speak("screen with focus", Announcements.Sentences(new[] { screenMessage, this.lastFocusSpeech }), true);
                        }
                    }
                    else if (focus == null || focusLayer != change.Layer.Address)
                    {
                        // The same screen reported again right after its texts were read (class choice: the class and
                        // its quote, then the screen with its title): only what was not said yet.
                        var recent = (DateTime.UtcNow - this.recentTexts.At).TotalMilliseconds < RecentTextsMs ? this.recentTexts.Texts : new HashSet<string>();
                        var unsaid = change.Texts.Where(text => !recent.Contains(text.Text)).ToList();
                        if (this.ReadScreenMessages && this.selectedTab(change.Layer.Address) is { Length: > 0 } shownTab)
                        {
                            // The options opened with nothing focused (the owner's, 2026-12-11): the title and the tab, never
                            // the page's thirty rows; what the cursor lands on follows.
                            var heading = change.Texts.FirstOrDefault(text => !text.IsControl)?.Text ?? string.Empty;
                            this.Speak("tabbed screen without focus", Announcements.Sentences(new[] { heading, Announcements.TabTitle(shownTab) }), true);
                            break;
                        }

                        // A window nothing focuses is worked by its own buttons, drawn inside it: the 1.0 terms of use
                        // ("Accept, R3"; Continue stays locked until then) were silent, as no focus read them after
                        // (2026-12-11). The bar's own legends are read by OnPreGameHints.
                        var bar = snapshot.Layers.Where(layer => layer.IsHintBar).SelectMany(layer => layer.Texts).Select(text => Describe(new[] { text })).ToHashSet();
                        var windowButtons = legends.Where(legend => !bar.Contains(Describe(new[] { legend })) && !recent.Contains(legend.Text)).ToList();
                        if (unsaid.Count > 0 || windowButtons.Count > 0)
                        {
                            // Title and message, then the window's buttons, then its controls: the terms' "Continue A,
                            // unavailable" came before their title, as the tree holds the button row first (2026-12-11).
                            var heard = unsaid.Where(text => !text.IsControl).Concat(windowButtons).Concat(unsaid.Where(text => text.IsControl));
                            // The screen behind's button bar, cut by this one, is not said again after it: the login's
                            // "Log In, A…" followed the terms of use (2026-12-11).
                            this.cuttableHints = null;
                            this.Speak("top layer", Describe(heard), unsaid.Count == change.Texts.Count);
                        }
                    }
                    else if (returning && !this.JustFocused())
                    {
                        // A popup closed: the focus underneath did not move, so the tracker stays silent.
                        this.Speak("top layer, focus", this.Focused(focus), true);
                    }

                    break;
                case ScreenChangeKind.LayerOpened:
                    if (change.Layer.Address != top?.Address && !change.Layer.HasControls && !IsBehind(change.Layer, top))
                    {
                        this.Speak("layer", Describe(change.Texts), false);
                    }

                    break;
                case ScreenChangeKind.TextsAppeared when change.Layer.Address == focusLayer && this.JustFocused() && change.Texts.Count >= PageChangeTexts:
                    // A new page in the same layer (options tab switch): the tab, then the focus — never the page's labels.
                    var tab = this.selectedTab(change.Layer.Address);
                    this.Speak("page with focus", tab.Length > 0 ? Announcements.InContext(Announcements.TabTitle(tab), this.lastFocusSpeech) : this.lastFocusSpeech, true);
                    break;
                case ScreenChangeKind.TextsAppeared when change.Layer.Address == focusLayer && this.JustFocused() &&
                                                         change.Texts.All(text => text.Name.EndsWith(PopupSuffix, StringComparison.Ordinal)):
                    // A description the focused control shows beside itself (the league selector's league_combobox_popup):
                    // after the control, like a tooltip.
                    this.Speak("popup of focus", Describe(change.Texts), false);
                    break;
                case ScreenChangeKind.TextsAppeared when change.Layer.Address == focusLayer && this.JustFocused():
                    // A popup built inside the focused layer (exit confirmation): its message, then the focused button.
                    var items = new HashSet<string>(focus?.ListItems ?? Array.Empty<string>());
                    var message = Describe(change.Texts.Where(text => !text.IsControl && text.Text != focus?.Text && !items.Contains(text.Text) &&
                                                                     !(focus?.Value.Contains(text.Text, StringComparison.Ordinal) ?? false)));
                    if (message.Length > 0)
                    {
                        this.Speak("message with focus", Announcements.Sentences(new[] { message, this.lastFocusSpeech }), true);
                    }
                    else if (choiceSwapped)
                    {
                        // X in the name step swaps the class for its variant and focuses the name field: the card the
                        // variant brings (a control's caption) is the news, the field was just said.
                        this.Speak("choice swapped", Describe(change.Texts.Where(text => text.Text != focus?.Text &&
                                                                                        !(focus?.Value.Contains(text.Text, StringComparison.Ordinal) ?? false))), true);
                    }

                    break;
                case ScreenChangeKind.TextsAppeared when !this.inGame && change.Layer.Name == NoticeLayerName && IsBehind(change.Layer, top):
                    // The pre-game notice corner sits under the screen it reports on ("Input method set to Controller"
                    // on a fresh install's first button press, 2026-10-24); its connection log ("> Connecting…") is
                    // the state's own announcement, its other lines are news ("> No league to migrate from", a disconnect).
                    // A disconnect's reason is also the body of the popup in front, which reads it ("El reino está en
                    // mantenimiento", test 2026-12-08): said once.
                    var notices = change.Texts.Where(text => !IsConnectionProgress(text.Text))
                        .Select(text => text with { Text = text.Text.TrimStart('>', ' ') })
                        .Where(text => !this.JustNarrated(text.Text) && !(top?.Texts.Any(shown => shown.Text == text.Text) ?? false)).ToList();
                    if (notices.Count > 0 && this.deferredFocus != null)
                    {
                        // The press that switched the input also moved the focus: the focus first, the notice after.
                        this.hintAfterFocus = Announcements.Sentences(new[] { this.hintAfterFocus, Describe(notices) }.Where(part => part.Length > 0));
                    }
                    else if (notices.Count > 0)
                    {
                        this.Speak("notice", Describe(notices), false);
                    }

                    break;
                case ScreenChangeKind.TextsAppeared:
                    if (IsBehind(change.Layer, top) && change.Layer.Address != focusLayer)
                    {
                        break;
                    }

                    var own = focus == null ? new HashSet<string>() : new HashSet<string> { focus.Text, focus.Value };
                    var navigatingWithoutFocus = change.Layer.Address == top?.Address && focusLayer != change.Layer.Address;
                    // A window nothing focuses is worked by its own buttons: one that changes is news, first (R3 on the terms'
                    // "Accept": "Aceptar, marcado, clic del stick derecho. Continuar A", 2026-12-11).
                    // Only a control's own caption paired with its glyph: a legend label of the screen is not news here.
                    var buttons = navigatingWithoutFocus ? legends.Where(legend => legend.IsControl && legend.Name != HintEntryLabel) : Enumerable.Empty<ScreenText>();
                    var fresh = buttons.Concat(change.Texts).Where(text => !own.Contains(text.Text)).ToList();
                    var freshTexts = new HashSet<string>(fresh.Select(text => text.Text));
                    if (fresh.Count > 0 && navigatingWithoutFocus && this.SelectorPosition?.Invoke(change.Layer.Address) is { } position &&
                        position != this.lastSelectorPosition)
                    {
                        // A choice moved with the stick (the class of character creation): where it is, after its name.
                        this.lastSelectorPosition = position;
                        // The name sits before its quote, the longest text; the screen's title can come first ("Elige tu clase").
                        var quote = fresh.IndexOf(fresh.MaxBy(text => text.Text.Length)!);
                        var named = Math.Max(0, quote - 1);
                        fresh[named] = fresh[named] with { Text = $"{fresh[named].Text}, {position}" };
                    }

                    if (fresh.Count > 0)
                    {
                        this.Speak("appeared", Describe(fresh), navigatingWithoutFocus);
                        // As shown, not with the position: the screen's title arriving next must find the class said.
                        this.recentTexts = (freshTexts, DateTime.UtcNow);
                    }

                    break;
            }
        }

        /// <summary>A hint-bar entry's element name: the bar's own legends, read by <see cref="OnPreGameHints"/>.</summary>
        private const string HintEntryLabel = "entry_label";

        /// <summary>
        ///     Every control that changed went grey together (two at least) with nothing else but what the screen is doing: a
        ///     screen locked while it works (the login while it connects).
        /// </summary>
        private static bool IsLockedWhileWorking(IReadOnlyList<ScreenText> texts) =>
            texts.Count(text => text.IsControl) >= 2 && texts.All(text => text.IsControl ? !text.IsEnabled : IsWorkingLine(text.Text));

        /// <summary>A line saying the screen is busy: it ends in an ellipsis ("Conectando con el servidor...").</summary>
        private static bool IsWorkingLine(string text) => text.EndsWith("...", StringComparison.Ordinal) || text.EndsWith('…');

        /// <summary>A line of the notice corner's log still under way: "> Connecting to login server...".</summary>
        private static bool IsConnectionProgress(string text) =>
            text.StartsWith('>') && (text.EndsWith("...", StringComparison.Ordinal) || text.EndsWith('…'));

        /// <summary>
        ///     Per frame before the game (login, character selection and creation): the controller hints are how a
        ///     player learns these screens ("Change class, left stick"; "Next class information, D-pad left and
        ///     right"), so a new set is read after what is being said, once it has settled.
        /// </summary>
        public void OnPreGameHints(ScreenSnapshot snapshot)
        {
            if (this.FocusLayer?.Invoke() is { } focusLayer && focusLayer != IntPtr.Zero &&
                snapshot.Find(focusLayer)?.Texts.Any(text => text.Name == GameLayout.InGameUi.MessageLabelName) == true)
            {
                // A message box holds the focus ("Disconnected… OK"): the bar still shows the screen behind it ("Press
                // to play, A"), which is not what A does now (2026-10-24).
                return;
            }

            var legends = snapshot.Layers.Where(layer => layer.IsHintBar).SelectMany(layer => layer.Texts).ToList();
            var hints = Describe(legends);
            if (hints.Length > 0 && hints == this.staleHints.Text && (DateTime.UtcNow - this.staleHints.Since).TotalMilliseconds < StaleHintsMs)
            {
                // The bar still showed the login's buttons as character selection opened: they were read after the
                // character as if they were its own (2026-10-25).
                return;
            }

            if (hints == this.lastHints)
            {
                this.pendingHints = (hints, DateTime.MinValue);
                return;
            }

            if (hints != this.pendingHints.Text)
            {
                this.pendingHints = (hints, DateTime.UtcNow);
                return;
            }

            if ((DateTime.UtcNow - this.pendingHints.Since).TotalMilliseconds >= HintsSettleMs)
            {
                // A new screen reads all its hints; a focus move on the same screen only the ones it added
                // ("Start in town, LT plus A" on a character), never the whole bar again.
                var fresh = legends.Where(legend => !this.spokenHints.Contains(Describe(new[] { legend }))).ToList();
                this.lastHints = hints;
                foreach (var legend in legends)
                {
                    this.spokenHints.Add(Describe(new[] { legend }));
                }

                if (this.deferredFocus != null)
                {
                    // The focus waiting for its screen goes first and the bar after it: back at character selection
                    // the buttons were said first and cut off by the character 60 ms later (2026-10-24).
                    this.hintAfterFocus = Announcements.Sentences(new[] { this.hintAfterFocus, Describe(fresh) }.Where(part => part.Length > 0));
                }
                else
                {
                    this.Speak("pre-game hints", Describe(fresh), false);
                    this.cuttableHints = (Describe(fresh), DateTime.UtcNow);
                }
            }
        }
    }
}
