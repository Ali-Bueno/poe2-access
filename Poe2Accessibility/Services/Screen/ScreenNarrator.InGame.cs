namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>In-game rules of <see cref="ScreenNarrator"/>: the focus layer, panels and popups, the objective box and new HUD texts.</summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>A panel that opened while its cursor's line still waited (<see cref="FocusPending"/>), kept this long for that line.</summary>
        private const int HeldPageMs = 1000;

        private (IntPtr Layer, IReadOnlyList<ScreenText> Texts, DateTime At)? heldPage;

        /// <summary>The focus tracker sees a grid's cursor whose line is not said yet.</summary>
        public Func<bool>? FocusPending { get; set; }

        /// <summary>
        ///     A tabbed page opening with the focus (a merchant's stock, a stash): the gamble when the game marks the stock
        ///     so, the tab, the focus, then the gold the inventory shows — after the item, never as the first line.
        /// </summary>
        private void SayPageWithFocus(IReadOnlyList<ScreenText> texts, AccessibleUiNode? focus, string pageTab, IntPtr layer)
        {
            var context = focus?.Context ?? string.Empty;
            var gamble = texts.FirstOrDefault(text => text.Name == GameLayout.InGameUi.GamblingStockLabelName) is { } stock ? Announcements.GambleStock(stock.Text) : string.Empty;
            var pageBeside = FocusDetails.PageBeside(context, pageTab, this.SidePanel?.Invoke() ?? string.Empty);
            this.Speak("page with focus", Announcements.Sentences(new[]
            {
                gamble, this.SaidContext(pageBeside, layer), this.SaidPlace(FocusDetails.PagePlace(context, pageTab), pageTab, layer), this.lastFocusSpeech,
            }), true);
            var counter = this.GoldCounter?.Invoke() ?? IntPtr.Zero;
            if (counter != IntPtr.Zero && texts.FirstOrDefault(text => text.Address == counter) is { } gold)
            {
                this.Speak("gold after page", gold.Text, false);
            }
        }

        /// <summary>The focus of a panel held for it is due: said as the page's opening when the page has a tab; false when it is no such page.</summary>
        private bool SayHeldPage(AccessibleUiNode focus)
        {
            var held = this.heldPage;
            this.heldPage = null;
            if (held is not { } page || page.Layer != (this.FocusLayer?.Invoke() ?? IntPtr.Zero) || (DateTime.UtcNow - page.At).TotalMilliseconds >= HeldPageMs ||
                this.selectedTab(page.Layer) is not { Length: > 0 } tab)
            {
                return false;
            }

            (this.tabbedLayer, this.tabbedTab) = (page.Layer, tab);
            this.SayPageWithFocus(page.Texts, focus, tab, page.Layer);
            return true;
        }

        /// <summary>In game: the focus layer speaks; panels, popups, the death screen and new texts follow the in-game rules.</summary>
        private void OnInGameChange(ScreenChange change, ScreenSnapshot snapshot, AccessibleUiNode? focus, IntPtr focusLayer, System.Collections.Generic.List<ScreenText> legends)
        {
            var partOfEngraving = this.EngravePartOf is { } partOf && change.Layer.Texts.Any(text => text.Name == EngraveCategoryName) ? partOf : null;
            var inShop = this.ShopShown?.Invoke() == true;
            if (inShop && this.InAnotherShopCard is { } inCard)
            {
                // The shop's cards are read as the cursor reaches them: a category opening read every card's name, without
                // prices, before its cursor showed (live 2026-11-10).
                var chosen = focus?.Address ?? IntPtr.Zero;
                change = change with { Texts = change.Texts.Where(text => !inCard(text.Address, chosen)).ToList() };
                if (change.Texts.Count == 0 && change.Kind != ScreenChangeKind.TopLayerChanged)
                {
                    return;
                }
            }

            if (this.HoldsFavours(change))
            {
                return;
            }

            if (focus?.InInspectCard != true && change.Kind == ScreenChangeKind.LayerOpened && this.Inspect?.Active == true && this.IsInspectLayer?.Invoke(change.Layer.Address) == true)
            {
                return; // nothing in its cards takes the cursor: the table's opening speaks for the layer
            }

            if (focus?.InInspectCard != true && change.Kind == ScreenChangeKind.LayerOpened && this.InspectOpening?.Invoke(change.Layer.Address) is { Length: > 0 } inspect)
            {
                this.Speak("inspect mode without focus", inspect, true);
                return;
            }

            if (this.WordedOpening != null && (focus == null || focus.IsHovered) && change.Layer.Address == snapshot.TopInteractive?.Address &&
                (focusLayer == IntPtr.Zero || focusLayer == change.Layer.Address))
            {
                // Before the tab is looked at: the waypoint's map is a panel of its own and the quest map a tab of the menu, which
                // opened with the old words for it (2026-12-12). The tab's title stays the tab's to say.
                var titles = change.Texts.Where(text => TabTitleNames.Contains(text.Name)).ToList();
                var shown = change.Texts.Where(text => !titles.Contains(text)).ToList();
                var worded = this.WordedOpening(shown);
                if (worded.Count < shown.Count)
                {
                    (change, legends) = (change with { Texts = titles.Concat(worded).ToList() }, new());
                    if (change.Texts.Count == 0)
                    {
                        return;
                    }
                }
            }

            var tabTitle = change.Texts.FirstOrDefault(text => TabTitleNames.Contains(text.Name));
            if (tabTitle == null && change.Kind == ScreenChangeKind.TopLayerChanged)
            {
                this.lastTabLayer = IntPtr.Zero; // another screen came on top: the panel's tab is news again
            }

            if (tabTitle != null && change.Kind == ScreenChangeKind.TopLayerChanged && change.Layer.Address == this.lastTabLayer &&
                this.lastContext == tabTitle.Text && !this.JustFocused())
            {
                return; // the same panel and tab reported again (an item's count on the cursor came and went)
            }

            if (tabTitle?.Name == EngraveCategoryName)
            {
                this.Engraving = (this.Engraving.Choice, tabTitle.Text);
            }

            if (tabTitle != null)
            {
                this.lastTabLayer = change.Layer.Address;
                // A tab switch rebuilds the whole panel: say only the tab, then where the focus is (D2R rule) — the
                // one that moved with it, or the one that stayed (the inventory beside Skills and Character).
                var withFocus = this.JustFocused();
                if (this.lastContext == tabTitle.Text && (DateTime.UtcNow - this.lastTabAt).TotalMilliseconds < RepeatedTabMs)
                {
                    return; // the same switch reported twice
                }

                // Already named: by the focus announcement (its panel title), or by the radial menu as it was chosen.
                var named = (withFocus && this.lastContext == tabTitle.Text) || this.JustChosen(tabTitle.Text);
                this.lastContext = tabTitle.Text;
                this.lastTabAt = DateTime.UtcNow;
                var freeCursor = (focus == null || focus.IsHovered) && change.Layer.Address == snapshot.TopInteractive?.Address &&
                                 (focusLayer == IntPtr.Zero || focusLayer == change.Layer.Address);
                if (freeCursor)
                {
                    // A page the free cursor browses (Challenges, the passive tree): no control holds what it shows,
                    // so its content follows the tab ("Skill points: 0", the attributes); a progress count ("0/8")
                    // stays, other bare numbers mean nothing alone. The page under an overlay page stays visible to
                    // the tree (Friends under Challenges): only the texts inside the panel the tab names.
                    // The stacks, gem tiers and gold of the inventory beside it are the cursor's and the gold command's.
                    // The engraving window's next category without choices keeps the last one's message drawn, which then
                    // never appears: it is said with this category too ("Escape Shot" alone after "Contagion. Selected
                    // Build Plan…", tester 2026-11-26).
                    var engraving = tabTitle.Name == EngraveCategoryName;
                    var source = engraving
                        ? change.Layer.Texts.Where(text => change.Texts.Contains(text) || this.engravePage.Contains((text.Address, text.Text))).ToList()
                        : change.Texts;
                    var pageChrome = this.Chrome(source);
                    var pageTexts = PairNumbers(source).Where(text => text != tabTitle && (!IsNumber(text.Text) || text.Text.Contains('/')) &&
                                                                      !IsTierNumeral(text.Text) && !pageChrome.Contains(text.Address)).ToList();
                    var inPage = this.InPanel == null ? pageTexts : pageTexts.Where(text => this.InPanel(text.Address, tabTitle.Text)).ToList();
                    var pageShown = inPage.Count > 0 ? inPage : pageTexts;
                    if (engraving)
                    {
                        this.engravePage.Clear();
                        this.engravePage.UnionWith(pageShown.Select(text => (text.Address, text.Text)));
                    }

                    var page = Describe(pageShown);
                    var pageSaid = new HashSet<string>(source.Select(text => text.Text));
                    this.lastPanel = (change.Layer.Address, page, DateTime.UtcNow);
                    if (focus != null && this.deferredFocus == null)
                    {
                        // The hovered element was already said: the page after it.
                        this.recentTexts = (pageSaid, DateTime.UtcNow);
                        this.Speak("page after focus", page, false);
                        return;
                    }

                    // A cursor may still land on the page (the passive tree's node): one utterance with it, else alone.
                    this.pendingPage = (named ? string.Empty : tabTitle.Text, page, pageShown.Count > SmallBoxTexts, pageSaid, DateTime.UtcNow);
                    return;
                }

                // A page of a few lines besides its controls (Guild: "You are not in a guild", what guilds are for) is
                // read after the focus; a page full of labels is left to the focus that browses it.
                var focusTexts = focus == null ? new HashSet<string>() : new HashSet<string>(focus.ListItems) { focus.Text, focus.Value, focus.Group };
                var focusSpeech = withFocus || named ? this.lastFocusSpeech : focus != null ? this.Focused(focus) : string.Empty;
                // A gem's tier numeral beside a choice is no line of the page ("Barrage. Cooldown Recovery I…. III", tester 2026-11-26).
                var lines = change.Texts.Where(text => text != tabTitle && !text.IsControl && !IsNumber(text.Text) && !IsTierNumeral(text.Text) &&
                                                       !text.Text.Split(", ").Any(focusTexts.Contains) &&
                                                       !focusSpeech.Contains(text.Text, StringComparison.Ordinal) && !this.JustNarrated(text.Text)).ToList();
                // The engraving window's choice reached by R1/L1: its description, as a D-pad move reads it (Barrage's Cooldown
                // Recovery came without one: more lines than a small page, tester 2026-11-26).
                // The uncut skill gem window has no support's description: its small page is read as before.
                // The description as drawn, not only what appeared: back on a category, the game leaves the last description of
                // its choice drawn and nothing of it appears again (Barrage after Frost Bomb, tester 2026-11-27).
                var described = partOfEngraving != null && tabTitle.Name == EngraveCategoryName && focus?.Name == EngraveChoiceName
                    ? change.Layer.Texts.Where(text => text != tabTitle && !text.IsControl && !IsNumber(text.Text) && !IsTierNumeral(text.Text) &&
                                                       !focusTexts.Contains(text.Text) && !focusSpeech.Contains(text.Text, StringComparison.Ordinal) &&
                                                       partOfEngraving(text.Address) == EngravePart.Description).ToList()
                    : new List<ScreenText>();
                var pageLines = described.Count > 0 ? Describe(described) : lines.Count <= SmallBoxTexts ? Describe(lines) : string.Empty;
                if (named)
                {
                    if (pageLines.Length > 0)
                    {
                        this.AfterFocus("page lines after focus", pageLines);
                    }

                    this.SayShopPageActions(inShop);
                    return;
                }

                // A tab may open beside the inventory after its cursor landed. The item still belongs to its own grid.
                if (focus is { Role: UiRole.GridCell or UiRole.ItemSlot, Context.Length: > 0 } &&
                    focusSpeech.Length > 0 && !InFocusContext(focus, tabTitle.Text))
                {
                    focusSpeech = Announcements.InContext(focus.Context, focusSpeech);
                }

                this.Speak("tab", Announcements.Sentences(new[]
                {
                    focusSpeech.Length > 0 ? Announcements.InContext(Announcements.TabTitle(tabTitle.Text), focusSpeech) : Announcements.TabTitle(tabTitle.Text),
                    pageLines,
                }.Where(part => part.Length > 0)), true);
                this.SayShopPageActions(inShop);
                return;
            }

            if (focusLayer == IntPtr.Zero && change.Layer.Address == snapshot.TopInteractive?.Address)
            {
                // A panel nothing focuses or hovers (world map): what its cursor shows is the content. Right
                // after the tab name it follows it.
                // A small box without focus (Engrave? Confirm A, Back B) is answered with its buttons: say them.
                // A bare number means nothing alone (a stash tab's title while the focus moves to the new tab).
                // Nor does a tier numeral (a gem's "I" in the tab being drawn, said alone on a stash tab switch).
                if (this.FocusPending?.Invoke() == true)
                {
                    // The cursor is on the panel already and its line waits for the item's tooltip: the panel opens with
                    // that line, as when the focus comes first (a merchant opened as "4.776 oro. Oro", live 2026-11-10).
                    this.heldPage = change.Kind == ScreenChangeKind.LayerOpened || this.heldPage == null ? (change.Layer.Address, change.Texts, DateTime.UtcNow) : this.heldPage;
                    return;
                }

                var goldChrome = this.Chrome(change.Texts);
                var content = change.Texts.Where(text => !IsNumber(text.Text) && !IsTierNumeral(text.Text) && !goldChrome.Contains(text.Address)).ToList();
                if (change.Kind == ScreenChangeKind.TextsAppeared && change.Layer.Texts.Any(text => text.Name == EngraveCategoryName))
                {
                    // The engraving window's message back without a category switch (Square from the recommended gems to the
                    // build's): the next category without choices keeps it drawn too ("Escape Shot" alone after it, tester
                    // 2026-11-26, the mod just restarted). Only what appeared: a whole layer still holds the last choice's tooltip.
                    this.engravePage.Clear();
                    this.engravePage.UnionWith(content.Select(text => (text.Address, text.Text)));
                }

                if (change.Kind == ScreenChangeKind.TextsAppeared && this.panelOpened.Layer == change.Layer.Address && this.lastPanel.Layer == change.Layer.Address &&
                    (DateTime.UtcNow - this.panelOpened.At).TotalMilliseconds < FocusTextMergeMs)
                {
                    // Rows redrawn a moment after the panel opened are no news: Challenges' counted categories were said twice (2026-12-03).
                    content = content.Where(text => !this.lastPanel.Text.Contains(text.Text, StringComparison.Ordinal)).ToList();
                }

                if (change.Kind == ScreenChangeKind.TextsAppeared && this.MapPinLine(change, snapshot) is { Length: > 0 } pin)
                {
                    this.Speak("map pin", pin, true);
                    return;
                }

                var shown = content.Count <= SmallBoxTexts && legends.Count > 0
                    ? Announcements.Sentences(new[] { Describe(content), Describe(legends) })
                    : Describe(content);
                var repeated = this.lastPanel.Layer == change.Layer.Address && this.lastPanel.Text == shown &&
                               (DateTime.UtcNow - this.lastPanel.At).TotalMilliseconds < RepeatedTabMs;
                // The waypoint map's hovered place arrives 300 ms after its title: it must not cut "Teletransporte,
                // acto 1" and the "Travel to town, Y" action off (2026-10-24).
                // Nor the panel's legends, waiting or just begun (the mission map's place came 780 ms in and cut them, 2026-12-11).
                var opening = change.Kind == ScreenChangeKind.TextsAppeared && this.panelOpened.Layer == change.Layer.Address &&
                              ((DateTime.UtcNow - this.panelOpened.At).TotalMilliseconds < FocusTextMergeMs ||
                               this.panelLegends.Text.Length > 0 || (DateTime.UtcNow - this.panelLegendsSaidAt).TotalMilliseconds < FocusTextMergeMs);
                if (change.Kind == ScreenChangeKind.LayerOpened)
                {
                    this.panelOpened = (change.Layer.Address, DateTime.UtcNow);
                }

                if (shown.Length > 0 && !repeated)
                {
                    this.lastPanel = (change.Layer.Address, shown, DateTime.UtcNow);
                    this.Speak("panel without focus", shown, !opening && (DateTime.UtcNow - this.lastTabAt).TotalMilliseconds >= FocusTextMergeMs);
                }

                return;
            }

            if (focusLayer == IntPtr.Zero && !change.Layer.IsBase && !change.Layer.HasControls && change.Texts.Count <= SmallBoxTexts &&
                change.Kind is ScreenChangeKind.LayerOpened or ScreenChangeKind.TextsAppeared)
            {
                // A small box showing one choice at a time with nothing focused: the radial menu (hold View) shows
                // only the option the stick points at.
                var choice = Describe(change.Texts);
                if (!(this.lastPanel.Layer == change.Layer.Address && this.lastPanel.Text == choice &&
                      (DateTime.UtcNow - this.lastPanel.At).TotalMilliseconds < RepeatedTabMs))
                {
                    this.lastPanel = (change.Layer.Address, choice, DateTime.UtcNow);
                    this.Speak("box without focus", choice, true);
                }

                return;
            }

            if (focus?.InInspectCard == true && change.Layer.Address == focusLayer && this.InInspectCard is { } inspected)
            {
                // Inspect mode: its cards are said by the focus that opened them and walked by its cursor; what comes beside
                // them (a link's definition, A) is news.
                var beside = change.Texts.Where(text => !inspected(text.Address)).ToList();
                if (change.Kind is ScreenChangeKind.LayerOpened or ScreenChangeKind.TopLayerChanged)
                {
                    this.inspectAdvanced = this.InspectAdvanced?.Invoke(focus.Address);
                    return;
                }

                if (beside.Count < change.Texts.Count && this.InspectAdvanced?.Invoke(focus.Address) is { } advanced && advanced != this.inspectAdvanced)
                {
                    this.inspectAdvanced = advanced;
                    this.Speak("advanced details", Announcements.AdvancedDetails(advanced), false);
                }

                if (beside.Count == 0)
                {
                    return;
                }

                change = change with { Texts = beside };
            }

            var justFocused = this.JustFocused();
            var focusIndex = snapshot.Layers.FirstOrDefault(layer => layer.Address == focusLayer)?.Index;
            if (change.Layer.Address != focusLayer && !justFocused && focusIndex < change.Layer.Index && !change.Layer.HasControls &&
                change.Kind is ScreenChangeKind.LayerOpened or ScreenChangeKind.TextsAppeared && change.Texts.Count <= MessageTexts)
            {
                // A line over the focused panel that no focus move brought: the game refusing the press ("Ya tienes una
                // gema de habilidad engarzada de este tipo." over Skills was silent, tried three times, 2026-10-24).
                var line = Describe(change.Texts.Where(text => text.Text != focus?.Text && !IsNumber(text.Text)));
                if (line.Length > 0 && this.AlertIsNews(line))
                {
                    this.Speak("message over panel", line, true, Hold.Message);
                }

                return;
            }

            if (change.Layer.Address != focusLayer && !justFocused)
            {
                return;
            }

            var own = focus == null ? new HashSet<string>() : new HashSet<string>(focus.ListItems.Concat(focus.Tooltip)) { focus.Text, focus.Value, focus.Group };
            var said = (DateTime.UtcNow - this.recentTexts.At).TotalMilliseconds < RecentTextsMs ? this.recentTexts.Texts : new HashSet<string>();
            var chrome = this.Chrome(change.Texts);
            var speaks = this.SpeakerIn?.Invoke(change.Layer.Address) ?? string.Empty;
            bool IsSpeaker(ScreenText text) => speaks.Length > 0 && text.Name == GameLayout.InGameUi.DialogueNameLabel && text.Text == speaks;
            var kept = PairNumbers(change.Texts).Where(text => !own.Contains(text.Text) && !IsNumber(text.Text) && !IsTierNumeral(text.Text) && !said.Contains(text.Text) &&
                                                              !chrome.Contains(text.Address) && text.Name != TierLabelName &&
                                                              !(IsSpeaker(text) && this.speaker.JustSaid(text.Text, DateTime.UtcNow)) &&
                                                              !(speaks.Length > 0 && change.Kind == ScreenChangeKind.TextsAppeared && this.JustNarrated(text.Text)) &&
                                                              !((text.Text.Length > ShortLabelChars || speaks.Length > 0) && !IsSpeaker(text) && focus != null &&
                                                                (focus.Text.Contains(text.Text, StringComparison.Ordinal) || focus.Value.Contains(text.Text, StringComparison.Ordinal))) &&
                                                              !FocusDetails.Names(text.Text, focus?.Text ?? string.Empty) &&
                                                              !InFocusContext(focus, text.Text)).ToList();
            var texts = Describe(kept);
            var pageTab = justFocused && this.pendingFocus == null && change.Texts.Count >= PageChangeTexts
                ? this.selectedTab(change.Layer.Address)
                : string.Empty;
            // A merchant's stock shows nothing to say but its tabs and the gold: its tab is still named before the focus
            // (Shambrin opened as "Inventario. Orbe de transmutación…" alone, live 2026-11-10).
            if (texts.Length == 0 && pageTab.Length == 0)
            {
                this.log.Debug($"Screen change with nothing to say: {change.Texts.Count} texts, no tab");
                return;
            }

            if (this.pendingFocus != null && justFocused && texts.Length > 0)
            {
                // The tooltip names what the id could not.
                this.pendingFocus = null;
                this.Speak("tooltip for unnamed focus", texts, true);
            }
            else if (pageTab.Length > 0)
            {
                // A tabbed page arrived with the focus (options opened from the game menu, an options tab switch):
                // the selected tab and the focus, as pre-game — never the page's labels. A focus outside the page (the
                // inventory beside the stash) is said in its own part.
                (this.tabbedLayer, this.tabbedTab) = (change.Layer.Address, pageTab);
                this.SayPageWithFocus(change.Texts, focus, pageTab, change.Layer.Address);
            }
            else if (change.Layer.Address != focusLayer)
            {
                // A tooltip beside the focused control (support gem slot): after the control.
                this.Speak("tooltip", texts, false);
            }
            else if (change.Kind == ScreenChangeKind.LayerOpened && justFocused && change.Texts.Count >= LargeLayerTexts)
            {
                // A whole panel opened on the focus (skill crafting: 24 skills and their levels): its labels are
                // what the focus moves through, so the focus alone, already said, stays.
            }
            else if (change.Kind == ScreenChangeKind.LayerOpened && justFocused && this.selectedTab(change.Layer.Address) is { Length: > 0 } openedTab)
            {
                // A tabbed panel (vendor stock): its tab, what it shows besides controls and stack counts (gold), the focus;
                // a focus outside the stock (the inventory) is said in its own part.
                var shown = Describe(change.Texts.Where(text => !text.IsControl && !IsNumber(text.Text) && !own.Contains(text.Text)));
                var place = FocusDetails.PagePlace(focus?.Context ?? string.Empty, openedTab);
                // A merchant opened with the cursor on the inventory: its first tab, then the inventory's item in its own part.
                var beside = FocusDetails.PageBeside(focus?.Context ?? string.Empty, openedTab, this.SidePanel?.Invoke() ?? string.Empty);
                (this.tabbedLayer, this.tabbedTab) = (change.Layer.Address, openedTab);
                this.lastContext = place == Announcements.TabTitle(openedTab) ? openedTab : place;
                this.Speak("tabbed panel with focus", Announcements.Sentences(new[]
                {
                    this.SaidContext(beside, change.Layer.Address), this.SaidPlace(place, openedTab, change.Layer.Address), shown, this.lastFocusSpeech,
                }), true);
            }
            else if (change.Kind == ScreenChangeKind.LayerOpened && justFocused)
            {
                // A box opened on the focus (NPC dialogue: speaker, then the line and Continue the focus holds). The
                // captions of other control groups beside it are read when the cursor goes there (skill bind screen:
                // "Choose the button to bind Chaos Bolt", the primary set, the slot — not the spirit panel).
                var near = focus == null || this.InOtherControlGroup is not { } other
                    ? texts
                    : Describe(kept.Where(text => !other(text.Address, focus.Address)));
                // A panel opened beside the inventory with the focus on an inventory item (salvage bench): the panel and
                // what it says first, or the item alone sounds like the inventory (user, 2026-11-01: "se lía con el
                // inventario").
                var side = focus == null || this.InOtherControlGroup is not { } group || this.SidePanel?.Invoke() is not { Length: > 0 } title
                    ? string.Empty
                    : kept.Where(text => group(text.Address, focus.Address)).ToList() is var beside && beside.Any(text => text.Text == title)
                        ? Describe(beside)
                        : string.Empty;
                this.log.Debug($"Opened with focus: side panel \"{this.SidePanel?.Invoke()}\", said first \"{side}\"");
                // The heading of the focus's group goes before what the panel shows beside it (the Conquerors' army: "Tu
                // ejército" before its power, not after, 2026-12-11).
                var headed = focus is { Group.Length: > 0 } && near.Length > 0 ? Announcements.Sentences(new[] { focus.Group, "-" })[..^1] : string.Empty;
                // The focus said a moment before the box opened left its heading out as unchanged since the last time the
                // box was open ("Hendidor ezomita…" then "42 poder de ejército. Hendidor ezomita…", 2026-12-11): the box is
                // new again, so its heading is said all the same.
                var (heading, body) = headed.Length == 0 ? (string.Empty, this.lastFocusSpeech)
                    : this.lastFocusSpeech.StartsWith(headed, StringComparison.Ordinal) ? (focus!.Group, this.lastFocusSpeech[headed.Length..])
                    : near.Contains(focus!.Group, StringComparison.Ordinal) ? (string.Empty, this.lastFocusSpeech)
                    : (focus.Group, this.lastFocusSpeech);
                this.Speak("opened with focus", Announcements.Sentences(new[] { side, heading, near, body }), true);
                if (heading.Length > 0)
                {
                    this.deferredFocus = null; // said whole, its heading moved ahead
                }
            }
            else if (change.Kind == ScreenChangeKind.LayerOpened)
            {
                this.Speak("opened with focus", texts, true);
            }
            else if (change.Kind == ScreenChangeKind.TopLayerChanged && justFocused && change.Layer.Address == focusLayer &&
                     kept.Where(text => !text.IsControl && !this.JustNarrated(text.Text)).ToList() is { Count: > 0 and <= SmallBoxTexts } lines)
            {
                // A panel back on top with its focus (the social panel from the game menu): the few lines its frame shows
                // besides controls (the account name and area over Friends), after the focus. A panel full of labels is
                // left to the focus that browses it.
                this.AfterFocus("panel lines after focus", Describe(lines));
            }
            else if (change.Kind == ScreenChangeKind.TextsAppeared && justFocused && focus != null &&
                     focus.PanelNotes.Any(note => change.Texts.Any(text => text.Text == note)))
            {
                // A box drawn with the focus inside it, its title among the new texts (the Conquerors' attack window over the
                // mission map): what it shows besides its controls and what its panel said already ("Tu poder: 42"), after the
                // focus. It was taken for rows scrolling under the focus and left unsaid (2026-12-11).
                var box = kept.Where(text => !text.IsControl && !IsSpeaker(text) && !this.JustNarrated(text.Text) &&
                                             !this.lastPanel.Text.Contains(text.Text, StringComparison.Ordinal) &&
                                             this.InSiblingRow?.Invoke(text.Address, focus.Address) != true).ToList();
                if (box.Count > 0)
                {
                    this.AfterFocus("box lines after focus", Describe(box));
                }
            }
            else if (change.Kind == ScreenChangeKind.TextsAppeared && justFocused && !FocusDetails.HeadedBy(change.Texts, focus?.Text ?? string.Empty, TierLabelName) &&
                     (change.Scrolled || this.selectedTab(change.Layer.Address).Length > 0))
            {
                // The list scrolled under the focus (the Game options page): rows coming into view, not news. On a
                // tabbed page the rows below stay drawn, clipped, so only the arrivals show; a control focused
                // there brings no text of its own (its description is its tooltip).
            }
            else if (change.Kind == ScreenChangeKind.TextsAppeared && justFocused)
            {
                // The text came with the focus move (a skill's details, an expanded definition): the focus again,
                // since this cuts it off, then the text — the name before a long description, never after it. Rows of
                // the same list coming into view (the next trade listings) are read when the cursor gets there.
                var name = kept.Any(IsSpeaker) ? speaks : string.Empty;
                var near = Describe(kept.Where(text => !IsSpeaker(text) && (focus == null || this.InSiblingRow?.Invoke(text.Address, focus.Address) != true)));
                if (name.Length == 0 && near.Length > 0 && focus != null && kept.All(text => this.InsideFocus?.Invoke(text.Address, focus.Address) == true))
                {
                    // The control's own text drawn after its line was said (a quest's step): it joins that line, which is not said again.
                    this.Speak("late text of focus", near, false);
                }
                else if (name.Length > 0 || near.Length > 0)
                {
                    // A definition is headed by its term, and the focus goes to a link of it.
                    var parts = focus?.Role == UiRole.Link ? new[] { name, near, this.lastFocusSpeech } : new[] { name, this.lastFocusSpeech, near };
                    this.Speak("appeared with focus", Announcements.Sentences(parts), true);
                }
            }
            else if (change.Kind == ScreenChangeKind.TextsAppeared && (DateTime.UtcNow - this.collapsedAt).TotalMilliseconds >= FocusTextMergeMs)
            {
                // Cards of the same list drawn a moment after a scroll (the shop's "¡NUEVO!" flags) are read when reached.
                // Rows of the Challenges list scrolled into view likewise.
                var news = focus == null ? texts : Describe(kept.Where(text =>
                    this.InAnotherShopCard?.Invoke(text.Address, focus.Address) != true && this.InUnmarkedRow?.Invoke(text.Address, focus.Address) != true));
                if (this.Inspect?.AdvancedInfoToggled(Environment.TickCount64) == true)
                {
                    // Advanced info toggled in Inspect Mode: the tooltips' new lines are the table's, which says the row under
                    // its cursor. Read here, every line of both items came before it (user, 2026-11-25).
                    this.log.Debug("Appeared in focus layer: Inspect Mode's lines, left to the table");
                }
                else if (news.Length > 0)
                {
                    this.Speak("appeared in focus layer", news, false);
                }
            }
        }
    }
}
