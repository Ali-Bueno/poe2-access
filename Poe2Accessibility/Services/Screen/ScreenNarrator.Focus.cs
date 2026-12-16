namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>Focus rules of <see cref="ScreenNarrator"/>: the cursor's move, its late tooltip, a changed value, a tab switch, and the per-frame waits behind them.</summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>A focus the game moved with a press the mod answers itself: said after that answer, not over it (set by the plugin).</summary>
        public Func<AccessibleUiNode, bool>? FocusBehindAnswer { get; set; }

        private bool focusBehindAnswer;

        /// <summary>The focus's layer placed again under the layer container found after it: the same panel, its section still known.</summary>
        public void FocusLayerPlaced(IntPtr from, IntPtr to)
        {
            this.lastFocusLayer = this.lastFocusLayer == from ? to : this.lastFocusLayer;
            this.focusSeenIn = this.focusSeenIn == from ? to : this.focusSeenIn;
        }

        public void OnFocusChanged(AccessibleUiNode node)
        {
            if (this.besideFocus is { } beside && beside.Focus != node.Address)
            {
                this.besideFocus = null;
                this.log.Info($"Dropped, the cursor moved on before its focus was said: {beside.Text}");
            }

            this.FocusForInspect(node);
            this.NoteBattlefieldSpot(node);
            this.focusBehindAnswer = this.FocusBehindAnswer?.Invoke(node) == true;
            this.lastFocusAt = DateTime.UtcNow;
            this.pieceSaidAt = Environment.TickCount64;
            if (node.Name == EngraveChoiceName && node.Text.Length > 0)
            {
                this.Engraving = (node.Text, this.Engraving.Category);
            }

            if (this.pendingPage is { Browsed: true } landed && !node.IsHovered && !node.IsPassiveNode)
            {
                // The panel was reported before its cursor (a slow first read of the cell): it is a page to move through,
                // not a free cursor's, so only its tab goes before the focus, as when the focus comes first.
                this.pendingPage = landed with { Page = string.Empty };
            }

            this.unnamedFocus = node.Text.Length == 0 && node.Value.Length == 0 ? node.Address : IntPtr.Zero;
            if (this.inGame && node.NamedByControlId && node.Role is UiRole.Panel or UiRole.Unknown)
            {
                // Only a control id names it ("skillgem socket", inspect "layout"): a tooltip that appears now says
                // more, so wait for one and fall back to the id in Tick.
                this.pendingFocus = node;
                this.lastFocusSpeech = this.Focused(node);
                return;
            }

            this.pendingFocus = null;

            this.valueOwner = node.Address;
            this.lastValue = node.Value;
            this.lastText = node.Text;
            this.lastRow = node.Position;
            this.lastSocket = node.Socket;
            this.lastExpanded = node.IsExpanded;
            this.tooltipSaid = this.ReadTooltips || node.IsHovered ? node.Tooltip : Array.Empty<string>();
            var focused = this.Focused(node);
            var layer = this.FocusLayer?.Invoke() ?? IntPtr.Zero;
            if (layer != this.lastFocusLayer)
            {
                this.lastGroup = string.Empty; // another screen: its section is news
                this.speaker.Forget();
            }

            if (node.Group.Length > 0 && node.Group != this.lastGroup)
            {
                focused = Announcements.InContext(node.Group, focused);
            }

            if (node.Group.Length > 0)
            {
                // A control without a group of its own (the FPS limit's number beside its check box) does not leave
                // the section: coming back is not news.
                this.lastGroup = node.Group;
            }
            else if (node.Position.Length > 0)
            {
                // A list of its own without a heading (the Character panel's stat tiles): coming back to the stat list
                // names its section again.
                this.lastGroup = string.Empty;
            }

            var text = focused;
            if (this.AccountFieldHelp(node) is { Length: > 0 } fieldHelp)
            {
                text = Announcements.Sentences(new[] { text, fieldHelp });
            }

            var standing = (node.StandingNotesOf, string.Join(' ', node.StandingNotes));
            var heard = node.StandingNotes.Count > 0 && standing == this.standingNotesSaid;
            var notes = node.Context == this.notesContext ? new List<string>()
                : node.PanelNotes.Where(note => !focused.Contains(note.TrimEnd('.'), StringComparison.Ordinal) && !(heard && node.StandingNotes.Contains(note))).ToList();
            if (node.Context != this.notesContext && node.StandingNotes.Count > 0)
            {
                this.standingNotesSaid = standing;
            }

            if (notes.Count > 0)
            {
                // Entering a panel: the lines it shows besides the part the focus is in, before the focus (kept due
                // until said: a focus waiting for its layer can be overtaken by the next), unless the focus says them
                // (Party's "You are not in a party" heads its buttons).
                text = Announcements.InContext(Announcements.Sentences(notes), text);
            }

            var gold = this.goldDue && node.Context.Length > 0 ? this.GoldOf?.Invoke(node.Context) ?? string.Empty : string.Empty;
            if (gold.Length > 0)
            {
                this.goldDue = false;
                text = Announcements.InContext(gold, text);
            }

            if (node.Context.Length > 0 && node.Context != this.lastContext)
            {
                if (!this.JustChosen(node.Context))
                {
                    text = Announcements.InContext(this.SaidContext(node.Context, node.Address), text);
                }

                this.lastContext = node.Context;
            }

            this.lastFocusSpeech = focused;
            var intoNewLayer = layer != this.lastFocusLayer ||
                               (this.SinceConfirm?.Invoke() ?? long.MaxValue) < ConfirmOpensMs || this.heldFavours != null;
            this.deferredFavours = this.openingDue && this.heldFavours == null && this.inGame && this.InFavoursWindow?.Invoke(node.Address) == true;
            this.openingDue = false;
            intoNewLayer |= this.deferredFavours;
            this.lastFocusLayer = layer;
            var speaks = this.speaker.Speaking(this.SpeakerIn?.Invoke(layer) ?? string.Empty);
            // Crafting buttons show only the stack count until their tooltip names the currency. Keep both in
            // the same move so a use confirmation can resume the name as well as the number.
            var awaitsName = this.inGame && this.ReadTooltips && node is
                { Role: UiRole.Button, Name.Length: 0, Tooltip.Count: 0, Value.Length: 0 } && int.TryParse(node.Text, out _);
            this.waitingForButtonName = awaitsName && !intoNewLayer;
            if (intoNewLayer || awaitsName)
            {
                text = this.WithSpeaker(node, speaks, this.speaker.Next(speaks), text);
                this.deferredFocus = (text, DateTime.UtcNow, node);
                this.deferredGold = gold;
                this.SayShortcuts(node, afterDeferredFocus: true);
                return;
            }

            text = this.WithSpeaker(node, speaks, this.speaker.Say(speaks, DateTime.UtcNow), text);
            this.notesContext = node.Context;
            this.deferredFocus = null;
            if (this.QuietForInspectToggle(node))
            {
                // Advanced info toggled in Inspect Mode: the game put its cursor on the rebuilt tooltip, and the table says
                // the row instead (user, 2026-11-25).
                this.log.Debug($"Focus left to Inspect Mode's table: {text}");
                return;
            }

            this.NoteNarrated(text);
            this.SayMove(this.WithPendingPage(text));
            this.SayShortcuts(node, afterDeferredFocus: false);
        }

        private bool waitingForButtonName;

        /// <summary>The shortcuts said since the focus last came to a panel (<see cref="AccessibleUiNode.Shortcuts"/>).</summary>
        private readonly HashSet<string> shortcutsSaid = new(StringComparer.Ordinal);

        /// <summary>
        ///     The buttons of the choices beside the focused list, each once per opening and after the focus: coming back from
        ///     a topic to an NPC's list does not say "Comprar o vender objetos, X" again.
        /// </summary>
        private void SayShortcuts(AccessibleUiNode node, bool afterDeferredFocus)
        {
            var fresh = node.Shortcuts.Where(this.shortcutsSaid.Add).ToList();
            if (fresh.Count == 0)
            {
                return;
            }

            if (afterDeferredFocus)
            {
                this.hintAfterFocus = Announcements.Sentences(new[] { this.hintAfterFocus, Announcements.Sentences(fresh) });
            }
            else
            {
                this.Speak("shortcuts of focus", Announcements.Sentences(fresh), false);
            }
        }

        /// <summary>The cursor's new place: the player's own move ends a message's hold, the game's refresh does not.</summary>
        private void SayMove(string text)
        {
            this.heldFavours = null; // moved on: the window's explanation would follow another item's line
            if (this.focusBehindAnswer)
            {
                this.output.Speak(text, false);
            }
            else if ((this.SinceDirection?.Invoke() ?? long.MaxValue) < DirectionMovesMs)
            {
                this.output.Moved(text);
            }
            else
            {
                this.output.Speak(text, true);
            }
        }

        /// <summary>
        ///     The focused element's tooltip appeared or changed after it was announced (an item's tooltip is built a
        ///     moment after the cursor lands): read it after what is being said, or name an id-only focus with it.
        /// </summary>
        public void OnTooltipChanged(AccessibleUiNode node)
        {
            if (this.pendingFocus?.Address == node.Address)
            {
                this.OnFocusChanged(node);
                return;
            }

            if (this.deferredFocus is { } waiting && waiting.Node.Address == node.Address && node.Address == this.valueOwner &&
                waiting.Text.EndsWith(this.lastFocusSpeech, StringComparison.Ordinal))
            {
                // Its line is not said yet: the tooltip joins it instead of going first and being cut by it (a merchant's
                // opening lost the item's lines, live 2026-11-10).
                var named = waiting.Text[..^this.lastFocusSpeech.Length];
                this.tooltipSaid = this.ReadTooltips || node.IsHovered ? node.Tooltip : Array.Empty<string>();
                this.lastFocusSpeech = this.Focused(node);
                var text = named + this.lastFocusSpeech;
                if (this.waitingForButtonName && node.Tooltip.Count > 0)
                {
                    this.deferredFocus = null;
                    this.notesContext = node.Context;
                    this.NoteNarrated(text);
                    this.SayMove(this.WithPendingPage(text));
                    return;
                }

                this.deferredFocus = (text, waiting.At, node);
                return;
            }

            if ((this.ReadTooltips || node.IsHovered) && node.Tooltip.Count > 0 && node.Address == this.valueOwner)
            {
                // Only what was not said yet: a passive node is named before its tooltip is built, its stats and
                // links follow; a title the focus announcement already holds is not news either.
                var said = this.tooltipSaid;
                this.tooltipSaid = node.Tooltip;
                var fresh = FocusDetails.NewTooltipLines(said, node.Tooltip, this.lastFocusSpeech);
                if (fresh.Count > 0 && this.HoldInspectBurst(node, fresh))
                {
                    return; // R3's advanced lines as Inspect Mode opens: they wait for the table's opening
                }
                if (node.TooltipNews.Count > 0)
                {
                    // The tree's count of unconfirmed changes joins the node's lines (UiSemantics.TreeNews): where the
                    // screen's own reading of it got through first, it is not said again. Only those lines: a node's
                    // stats are often the last node's too ("+5 to Strength"), and are said each time.
                    fresh.RemoveAll(line => node.TooltipNews.Contains(line) && this.JustNarrated(line));
                }

                if (fresh.Count > 0 && !FocusDetails.Detailed(said, node.Tooltip))
                {
                    this.Speak("tooltip of focus", Announcements.Sentences(fresh), FocusDetails.LineSwapped(said, node.Tooltip));
                }
            }
        }

        /// <summary>
        ///     A focus readout after the speaker's name when it is news; an NPC dialogue's line box whose lines are not read
        ///     (voiced in English) says only who speaks, at every line.
        /// </summary>
        private string WithSpeaker(AccessibleUiNode node, string speaks, string name, string text) =>
            speaks.Length > 0 && node.Role == UiRole.Panel && node.Position.Length == 0 && node.ListItems.Count == 0 &&
            this.ReadsDialogueLines?.Invoke() == false
                ? speaks
                : Announcements.InContext(name, text);

        private string Focused(AccessibleUiNode node)
        {
            if (node.Role != UiRole.Link)
            {
                this.lastLinkRow = string.Empty;
                return Announcements.Focused(node, this.ReadTooltips);
            }

            // Moving between the links of one item in inspect mode ("Cetro", "Espíritu", "Set de armas") re-read the
            // whole item each time: its text is said when the focus comes to it, then only the links.
            var newRow = node.Value != this.lastLinkRow;
            this.lastLinkRow = node.Value;
            return Announcements.Link(node, newRow);
        }

        /// <summary>Per frame: a focus named only by its control id is spoken once no tooltip described it in time.</summary>
        public void Tick()
        {
            this.TickBackToPlay();
            this.TickFocusLeftForPanel();
            this.TickTabKey();
            this.TickInspect();
            this.TickBattlefieldSpot();
            this.TickFieldPower();
            this.TickHiring();
            if (this.deferredFocus is { } gone && !this.inGame && this.FocusLayer?.Invoke() is { } layer && layer != IntPtr.Zero && this.seenSnapshot?.Find(layer) == null)
            {
                // Its box closed before it was said: the disconnect notice's "Ok", which the A that first took the focus also
                // pressed, was said over the login screen (2026-12-11). Pre-game only: in game a snapshot may stop short of a layer.
                this.deferredFocus = null;
                this.log.Debug($"Focus not said, its layer closed: {gone.Text}");
            }

            if (this.deferredFocus is { } deferred && (DateTime.UtcNow - deferred.At).TotalMilliseconds >= NewLayerFocusDelayMs && !this.AwaitsTribute(deferred.At) &&
                !this.AwaitsItsLayer(deferred.At))
            {
                this.deferredFocus = null;
                this.deferredFavours = false;
                this.notesContext = deferred.Node.Context;
                var text = deferred.Text;
                if (deferred.Node.Context.Length == 0 && this.Refresh?.Invoke(deferred.Node) is { Context.Length: > 0 } fresh &&
                    fresh.Context != this.lastContext)
                {
                    // The panel finished building after its focus arrived (Skills beside the inventory): its title now.
                    text = Announcements.InContext(this.SaidContext(fresh.Context, fresh.Address), text);
                    this.lastContext = fresh.Context;
                }

                // A message that cut in while the focus waited is not cut off by it: "Waiting for the player to accept
                // the trade invitation…" over the party panel the focus went back to was cut by the panel's lines
                // (user 2026-10-28).
                if (this.heldFavours is { } favours && this.tributeShown is { } tribute)
                {
                    // The favours window: what is left to spend before anything else, then the place, then what the window explains.
                    this.heldFavours = null;
                    this.tributeBalance.Told(tribute, Environment.TickCount64);
                    this.Speak("focus after tribute", Announcements.Sentences(new[] { tribute, text }), this.cutInAt < deferred.At);
                    this.Speak("favours", Describe(favours.Lines.Where(line => line.Text != deferred.Node.Context)), false);
                }
                else if (!this.SayHeldPage(deferred.Node))
                {
                    this.Speak("focus in a new layer", this.WithPendingPage(text), this.cutInAt < deferred.At, Hold.Answer);
                }
            }

            if (this.deferredFocus == null && this.hintAfterFocus.Length > 0 && this.Inspect?.OpeningDue != true)
            {
                // The waiting focus was said (here or with a popup's message): the hint now.
                this.Speak("objective after focus", this.hintAfterFocus, false);
                this.hintAfterFocus = string.Empty;
            }

            if (this.deferredFocus == null && this.besideFocus is { } beside)
            {
                this.besideFocus = null;
                this.output.Speak(beside.Text, false);
            }

            if (this.pendingPage is { } pending && this.deferredFocus == null &&
                (DateTime.UtcNow - pending.At).TotalMilliseconds >= (this.FocusPending?.Invoke() == true ? HeldPageMs : NewLayerFocusDelayMs))
            {
                // No focus came with the page (Challenges: a free cursor): the page alone, after its tab.
                this.Speak("tab", this.WithPendingPage(string.Empty), true);
            }

            if (this.pendingFocus != null && !this.JustFocused())
            {
                this.Speak("focus by control id", this.lastFocusSpeech, true);
                this.pendingFocus = null;
            }

            if (this.panelLegends.Text.Length > 0 && (DateTime.UtcNow - this.panelLegends.At).TotalMilliseconds >= FocusTextMergeMs &&
                this.OpeningWaits?.Invoke() != true)
            {
                this.Speak("panel actions", this.panelLegends.Text, false);
                this.panelLegends = (string.Empty, DateTime.MinValue);
                this.panelLegendsSaidAt = DateTime.UtcNow;
            }
        }

        /// <summary>
        ///     In game, a focus whose layer the screen has not reported open yet waits for it a while longer, so the box opens
        ///     with it: the Conquerors' army reported its window 317 ms after its first troop took the focus, and the troop said
        ///     alone was cut 2 ms later by the window's own line with it (2026-12-11). Capped, as a snapshot may stop short of a
        ///     layer.
        /// </summary>
        private bool AwaitsItsLayer(DateTime focusedAt) =>
            this.inGame && (DateTime.UtcNow - focusedAt).TotalMilliseconds < 2 * NewLayerFocusDelayMs &&
            this.FocusLayer?.Invoke() is { } layer && layer != IntPtr.Zero && this.seenSnapshot is { } seen && seen.Find(layer) == null;

        /// <summary>The layer the focus was last seen in, per frame; zero while nothing is focused.</summary>
        private IntPtr focusSeenIn;

        /// <summary>A panel left on top, and when, after a box over it closed with the focus and gave the panel none.</summary>
        private (IntPtr Panel, DateTime At)? focusLeftFor;

        /// <summary>
        ///     A box closed with the focus and left the panel under it on top with nothing focused: the Conquerors' army closed
        ///     with B leaves the mission map with no mission chosen and its legends gone, and nothing was said (2026-12-11). The
        ///     panel's title says where the player is; the box's layer is forgotten, so opening it again is an opening (its
        ///     focus waits for its texts) and not a move inside it ("Hendidor ezomita…" cut by the window's own line).
        /// </summary>
        private void TickFocusLeftForPanel()
        {
            var layer = this.inGame ? this.FocusLayer?.Invoke() ?? IntPtr.Zero : IntPtr.Zero;
            var now = DateTime.UtcNow;
            if (layer != IntPtr.Zero)
            {
                (this.focusSeenIn, this.focusLeftFor) = (layer, null);
                return;
            }

            if (this.focusSeenIn != IntPtr.Zero)
            {
                var top = this.seenTop;
                this.focusLeftFor = top != IntPtr.Zero && top != this.HudLayer && top != this.focusSeenIn ? (top, now) : null;
                this.focusSeenIn = IntPtr.Zero;
            }

            if (this.focusLeftFor is not { } left || (now - left.At).TotalMilliseconds < BackToPlayMs)
            {
                return;
            }

            this.focusLeftFor = null;
            if (this.seenTop != left.Panel || this.seenSnapshot?.Find(left.Panel) is not { } panel ||
                panel.Texts.FirstOrDefault(text => !text.IsControl && !IsNumber(text.Text))?.Text is not { Length: > 0 } title)
            {
                return;
            }

            this.lastFocusLayer = IntPtr.Zero;
            this.lastFocusSpeech = string.Empty;
            this.log.Debug($"Focus left for the panel under it: {title}");
            this.Speak("focus left for the panel", title, true);
        }

        /// <summary>
        ///     Back to play from a panel or an NPC (the focus gone, only the HUD on top): what the panel was saying, a long
        ///     tooltip, stops with it (user 2026-10-28); what the world says from then on follows. The HUD stays on top
        ///     under an NPC dialogue, so no screen change marks its closing: the focus does. A free-cursor panel (the
        ///     world map) is on top itself and keeps talking.
        /// </summary>
        private void TickBackToPlay()
        {
            var focused = this.inGame && (this.FocusLayer?.Invoke() ?? IntPtr.Zero) != IntPtr.Zero;
            if (!this.inGame || focused || !(this.seenTop == IntPtr.Zero || this.seenTop == this.HudLayer))
            {
                // A panel nothing focuses counts too: the mission map opens with no focus, and closing it said nothing (2026-12-11).
                this.panelShown |= focused || (this.inGame && this.seenTop != IntPtr.Zero && this.seenTop != this.HudLayer);
                this.unfocusedSince = DateTime.MaxValue;
                return;
            }

            var now = DateTime.UtcNow;
            if (!this.panelShown)
            {
                return;
            }

            if (this.unfocusedSince == DateTime.MaxValue)
            {
                this.unfocusedSince = now;
            }
            else if ((now - this.unfocusedSince).TotalMilliseconds >= BackToPlayMs)
            {
                this.panelShown = false;
                this.PanelsClosed();
                this.speaker.Forget();
                this.shortcutsSaid.Clear();
                (this.tabbedLayer, this.tabbedTab) = (IntPtr.Zero, string.Empty);
                this.deferredFocus = null;
                this.pendingPage = null;
                this.hintAfterFocus = string.Empty;
                this.besideFocus = null;
                this.output.StopBefore(this.unfocusedSince);
                this.log.Debug("Back to play: what the panel was saying stopped");
                this.BackToPlay?.Invoke(); // closing the mission map left the player at Varric in silence (2026-12-11)
            }
        }

        /// <summary>LB or RB pressed (the game's own pad state): a tab switch that leaves the focus in place is said in Tick.</summary>
        public void OnTabKey()
        {
            if (this.inGame && (this.FocusLayer?.Invoke() ?? IntPtr.Zero) != IntPtr.Zero)
            {
                this.tabKeyAt = DateTime.UtcNow;
            }
        }

        /// <summary>
        ///     LB/RB switched a merchant's or the stash's tab while the focus stayed in the inventory beside it: nothing
        ///     on screen moves the focus, so the new tab was silent (2026-10-28). Read once the page is redrawn, unless a
        ///     focus that moved already said it.
        /// </summary>
        private void TickTabKey()
        {
            if (this.tabKeyAt == DateTime.MaxValue || (DateTime.UtcNow - this.tabKeyAt).TotalMilliseconds < TabSwitchMs)
            {
                return;
            }

            var pressed = this.tabKeyAt;
            if ((this.FocusLayer?.Invoke() ?? IntPtr.Zero) == IntPtr.Zero && (DateTime.UtcNow - pressed).TotalMilliseconds < TabFocusWaitMs)
            {
                // The cursor was in the grid the switch rebuilt: it comes back naming the tab, which was said twice.
                return;
            }

            this.tabKeyAt = DateTime.MaxValue;
            // A merchant that opened on the inventory's side never named its tabs' layer: they lie in the focus's own.
            var layer = this.tabbedLayer != IntPtr.Zero ? this.tabbedLayer : this.FocusLayer?.Invoke() ?? IntPtr.Zero;
            var tab = this.selectedTab(layer);
            // LB/RB switched another window's pages over the tabbed one (the support engraving window's categories over the
            // stash): its own tab stayed, and naming it cut the category off ("tab 1" over "Contagion. Selected Build
            // Plan…", tester 2026-11-26). Kept on every switch, the ones a moved focus said too: a switch back is news.
            var stayed = layer == this.tabbedLayer && tab == this.tabbedTab;
            if (layer == this.tabbedLayer && tab.Length > 0)
            {
                this.tabbedTab = tab;
            }

            if (this.lastFocusAt >= pressed || this.deferredFocus != null)
            {
                return;
            }

            if (tab.Length > 0 && tab != this.lastContext && !stayed)
            {
                this.lastContext = tab;
                this.Speak("tab without focus move", this.SaidContext(Announcements.TabTitle(tab), layer), true);
            }
        }

        /// <summary>
        ///     How many items the panel's search lights on the tab shown where an element is (a grid of its page, or the window
        ///     holding it), and whether every item there was searched, read as the tab is said
        ///     (SearchHighlightWatch.ShownPageLit); null: never.
        /// </summary>
        public Func<IntPtr, (int Lit, bool Whole)>? ShownTabLit { get; set; }

        /// <summary>
        ///     A context as said: its last part, the tab of the page shown at <paramref name="from"/>, says so when the
        ///     search lights items on it, and how many ("tab 2 has 3 highlighted items"); with items there not searched yet the
        ///     count could fall short, so it is left out. Only the words change: the context kept to tell a new one stays as
        ///     it was.
        /// </summary>
        private string SaidContext(string context, IntPtr from)
        {
            var cut = context.LastIndexOf(". ", StringComparison.Ordinal);
            var tab = cut < 0 ? context : context[(cut + 2)..];
            return tab.Length > 0 && from != IntPtr.Zero && this.ShownTabLit?.Invoke(from) is { Lit: > 0 } shown
                ? context[..(cut < 0 ? 0 : cut + 2)] + Announcements.TabWithHighlights(tab, shown.Whole ? shown.Lit : null)
                : context;
        }

        /// <summary>A page's place as said (<see cref="FocusDetails.PagePlace"/>): with the tab's note only when the place is the tab.</summary>
        private string SaidPlace(string place, string tab, IntPtr layer) =>
            place == Announcements.TabTitle(tab) ? this.SaidContext(place, layer) : place;

        /// <summary>
        ///     The cursor on another cell or row of the control it was in: said as a move, and the new place's tooltip is what
        ///     counts as said from now on (a line the last cell's item shared was left out of the next one's late tooltip).
        /// </summary>
        private void MovedWithin(AccessibleUiNode node, string whole)
        {
            this.lastFocusSpeech = whole;
            this.pieceSaidAt = Environment.TickCount64;
            this.tooltipSaid = this.ReadTooltips || node.IsHovered ? node.Tooltip : Array.Empty<string>();
            this.SayMove(whole);
        }

        /// <summary>When a panel row's figure last changed under the cursor (<see cref="FocusNews.HeldStill"/>).</summary>
        private long lastFigureAt = long.MinValue / 2;

        /// <summary>Only the new value; a text field echoes just the typed or deleted characters.</summary>
        public void OnValueChanged(AccessibleUiNode node)
        {
            var before = node.Address == this.valueOwner ? this.lastValue : string.Empty;
            if (before.Length == 0 && node.Address == this.valueOwner && node.Role == UiRole.Panel && node.Value.Length > 0 &&
                (DateTime.UtcNow - this.lastFocusAt).TotalMilliseconds < LateValueMs)
            {
                // A sheet's number comes with its widget's tooltip markup, which the game can finish a frame after the
                // tooltip's text (a resistance read "-1%" after its whole description, 2026-11-07): the widget again, whole.
                this.OnFocusChanged(node);
                return;
            }

            if (this.inGame && node.Name == EngraveChoiceName && node.Text != this.lastText && (this.SinceConfirm?.Invoke() ?? long.MaxValue) < ConfirmOpensMs)
            {
                // LB/RB wrote the next category's first choice into the focused one: that page's focus, waiting for the
                // category that comes a moment later ("Concentrated Area…", then "Intelligence Gems. Concentrated Area…" 130 ms
                // later, five times in a tester's run, 2026-11-26).
                this.OnFocusChanged(node);
                return;
            }

            var sameOwner = node.Address == this.valueOwner;
            var wasExpanded = sameOwner && this.lastExpanded;
            var textBefore = this.lastText;
            var rowChanged = sameOwner && FocusNews.RowChanged(this.lastRow, node.Position);
            this.lastExpanded = node.IsExpanded;
            this.valueOwner = node.Address;
            this.lastValue = node.Value;
            this.lastText = node.Text;
            this.lastRow = node.Position;
            var socketBefore = sameOwner ? this.lastSocket : string.Empty;
            this.lastSocket = node.Socket;
            if (this.deferredFocus is { } waiting && waiting.Node.Address == node.Address)
            {
                // The focus moved before its new layer settled (a vendor opening: the cursor jumps from an empty cell
                // to the first item): the waiting readout says where it is now, not where it was.
                var now = this.Focused(node);
                this.lastFocusSpeech = now;
                this.speaker.ForgetTurn(); // what waited is not said: its speaker still is to be
                var speaks = this.speaker.Speaking(this.SpeakerIn?.Invoke(this.lastFocusLayer) ?? string.Empty);
                now = this.WithSpeaker(node, speaks, this.speaker.Next(speaks), now);
                now = this.deferredGold.Length > 0 ? Announcements.InContext(this.deferredGold, now) : now;
                this.deferredFocus = (node.Context.Length > 0 && waiting.Text.StartsWith(node.Context, StringComparison.Ordinal)
                    ? Announcements.InContext(this.SaidContext(node.Context, node.Address), now)
                    : now, waiting.At, node);
                return;
            }

            if (this.pendingFocus?.Address == node.Address || (this.unnamedFocus == node.Address && node.Text.Length > 0))
            {
                // Its caption arrived after the focus, which only a control id or nothing named: the whole focus, once.
                this.OnFocusChanged(node);
                return;
            }

            if (rowChanged && node.Role is not (UiRole.GridCell or UiRole.ItemSlot or UiRole.ListItem))
            {
                // Another row of a list focused as one element, with the same text or none ("vacío, 3 de 10"): a move.
                this.MovedWithin(node, this.Focused(node));
                return;
            }

            if (node.IsCollapsible && node.IsExpanded != wasExpanded && !rowChanged && node.Text == textBefore)
            {
                // A opened or closed the row: its state; the lines it shows follow as the screen reports them.
                this.collapsedAt = node.IsExpanded ? DateTime.MinValue : DateTime.UtcNow;
                this.output.Speak(node.IsExpanded ? Announcements.Expanded : Announcements.Collapsed, true);
                return;
            }

            if (node.Role == UiRole.Panel && sameOwner && !rowChanged && node.Value == before && FocusNews.ChangedNumbers(node.Role, textBefore, node.Text) is { } figure)
            {
                // A Skills row's level or DPS changed under a resting cursor: that part alone, unless it keeps moving.
                var now = Environment.TickCount64;
                var still = FocusNews.HeldStill(now - this.lastFigureAt);
                this.lastFigureAt = now;
                this.lastFocusSpeech = this.Focused(node);
                if (still)
                {
                    this.output.Speak(figure, true);
                }

                return;
            }

            if (node.Role is UiRole.GridCell or UiRole.ItemSlot or UiRole.ListItem)
            {
                var whole = this.Focused(node);
                this.lastFocusSpeech = whole;
                if (sameOwner && !rowChanged && node.Value == before && FocusNews.ChangedNumbers(node.Role, textBefore, node.Text) is { } number)
                {
                    // The item under a resting cursor changed its own number (a stack used, a gem levelled): that part alone.
                    this.output.Speak(number, true);
                    return;
                }

                var pieceCut = node.Socket.Length > 0 && Environment.TickCount64 - this.pieceSaidAt < LateValueMs;
                if (sameOwner && node.Text == textBefore && node.Socket != socketBefore && !pieceCut && (node.Socket.Length > 0 || node.Value.Length == 0))
                {
                    // Another socket of the same piece, or the piece without its sockets (the hand emptied over it): the
                    // piece was said as the cursor came to it. A socket read a moment after the piece (the cursor's frame
                    // lags it) goes with the piece again instead, or its name would be cut.
                    if (node.Socket.Length > 0)
                    {
                        this.SayMove(Announcements.Capitalised(node.Socket));
                    }

                    return;
                }

                // The cursor moved inside the grid: a new item and cell, not a value of the same control.
                this.MovedWithin(node, whole);
                return;
            }

            if (node.Role != UiRole.TextField && before.Length == 0 && node.Value.Length == 0)
            {
                // Only the label changed: the next NPC dialogue line. The screen narration leaves out texts the
                // focus already holds, so the line is said here; "empty" is the blank between two lines.
                if (node.Text.Length > 0 && node.Text != Announcements.Empty)
                {
                    var speaks = this.speaker.Speaking(this.SpeakerIn?.Invoke(this.lastFocusLayer) ?? string.Empty);
                    this.output.Speak(this.WithSpeaker(node, speaks, this.speaker.Say(speaks, DateTime.UtcNow), this.Focused(node)), true);
                }

                return;
            }

            if (node.Role == UiRole.ComboBox && node.IsExpanded != wasExpanded && node.Value == before)
            {
                // Opened or closed in place, the value unchanged: A on an in-game option, A again to keep it.
                this.output.Speak(node.IsExpanded
                    ? Announcements.ComboOpened(Announcements.ValueAt(node.Value, node.ValuePosition))
                    : Announcements.ComboClosed(node.Value), true);
                return;
            }

            // A number stepped by the d-pad (1 to 11 is +10, not a typed "1") is said whole.
            var edit = node.Role == UiRole.TextField && !TextEdit.BothNumbers(before, node.Value) ? TextEdit.Between(before, node.Value) : null;
            this.valueChangedAt = DateTime.UtcNow;
            this.output.Speak(edit is { } typed ? Announcements.Typed(typed.Added, typed.Removed) : Announcements.ValueAt(Announcements.ValueOrEmpty(node.Value), node.ValuePosition), true);
        }
    }
}
