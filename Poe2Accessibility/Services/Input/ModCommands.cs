namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     What the mod button does. In menus (something has the focus): tap reads the next line of the focused
    ///     element (its announcement, then each tooltip line), double tap the previous one, hold the whole tooltip.
    ///     In gameplay: tap says where the scanner's choice is (or repeats), double tap reads life and mana, hold
    ///     reads the screen and the button hints; holding it and flicking the right stick is the scanner (up/down
    ///     category, left/right entry), holding it and pressing the right stick locks the guide beacon. The game
    ///     sees the same presses (L3 does nothing in gameplay or the inventory; on the world map it toggles the
    ///     legend; in a hideout it is the game's editor toggle, and there, with its switch on and in gameplay, the
    ///     left trigger is fed as the mod button instead, Poe2AccessibilityCore's pad reading; a legend binding the
    ///     button in use takes it: <see cref="L3Gestures.GamesButton"/>).
    /// </summary>
    public sealed class ModCommands
    {
        /// <summary>The game moves its HUD cursor this soon after the chord's R3 (65 ms seen live).</summary>
        private const int ChordFocusMs = 1000;

        private readonly IAccessibilityOutputService output;
        private readonly FocusTracker focus;
        private readonly UiSemantics semantics;
        private readonly ScreenNarrator narrator;
        private readonly Func<ScreenSnapshot> screen;
        private readonly PluginLog log;
        private readonly EntityCatalog catalog;
        private readonly ScanBrowser browser = new();
        private readonly Beacon? beacon;
        private readonly Func<string?> vitals;
        private SettingsMenu settingsMenu = new();
        private IntPtr lineOwner;
        private int lineIndex = -1;

        public ModCommands(IAccessibilityOutputService output, FocusTracker focus, UiSemantics semantics, ScreenNarrator narrator, Func<ScreenSnapshot> screen, EntityCatalog catalog, Beacon? beacon, Func<string?> vitals, PluginLog log)
        {
            this.beacon = beacon;
            this.vitals = vitals;
            this.output = output;
            this.focus = focus;
            this.semantics = semantics;
            this.narrator = narrator;
            this.screen = screen;
            this.catalog = catalog;
            this.log = log;
        }

        /// <summary>Adds the sound glossary as the settings menu's last group.</summary>
        public void UseGlossary(SoundGlossary glossary) => this.settingsMenu = new SettingsMenu(glossary) { Actions = this.settingsMenu.Actions };

        /// <summary>What the menu's action entries (the tutorial's) do.</summary>
        public IMenuActions? MenuActions
        {
            get => this.settingsMenu.Actions;
            set => this.settingsMenu.Actions = value;
        }

        /// <summary>The map glance was asked for (LT + R3): the tutorial's camp lesson waits for it.</summary>
        public Action? MapGlanced { get; set; }

        /// <summary>The live settings, and what to do when the settings menu changed them (apply and save).</summary>
        public Func<AccessibilitySettings>? Settings { get; set; }

        public Action<AccessibilitySettings>? SettingsChanged { get; set; }

        /// <summary>What each skill bar button fires, read after the screen on the gameplay hold; null when unknown.</summary>
        public Func<string?>? SkillBar { get; set; }

        /// <summary>
        ///     The gameplay hold next to a ground item the game targets: its tooltip, said in place of the screen
        ///     (<see cref="EntityCatalog.TargetTooltipSpeech"/>, setting <c>GroundItemTooltipOnHold</c>); null or empty: the screen.
        /// </summary>
        public Func<ScreenSnapshot, string?>? GroundItemTooltip { get; set; }

        /// <summary>Harmful ground ahead, said before the map's glance (<see cref="HazardZoneWatch.Glance"/>); null or empty: none.</summary>
        public Func<string?>? HazardGlance { get; set; }

        /// <summary>The HUD's map objectives and content lines ("Mapa completado", rituals left), said first by the map glance.</summary>
        public Func<string?>? MapObjectives { get; set; }

        /// <summary>Gets or sets when the mod button last went down (<see cref="L3Gestures.PressedAt"/>).</summary>
        public Func<long>? PressedAt { get; set; }

        /// <summary>
        ///     The glyph file of the button the gestures arriving were fed from, null for L3 (a hideout with its switch
        ///     on: the secondary skill set's button, the core's pad reading): the legend is then read for that glyph,
        ///     not L3's - an L3 binding does not take a press the editor toggle never sees, and a binding of the
        ///     button in use takes its.
        /// </summary>
        public string? FedGlyph { get; set; }

        /// <summary>The settings menu is open (its flicks need no L3).</summary>
        public bool InSettingsMenu => this.settingsMenu.IsOpen;

        /// <summary>Gets or sets Inspect Mode's comparison table; null without one.</summary>
        public InspectTableWatch? Inspect { get; set; }

        /// <summary>The table is on in item Inspect Mode: the right stick's flicks are its, with no need to hold L3.</summary>
        public bool InInspectTable => this.Inspect is { Active: true } table && table.TakesFlicks(this.semantics.InspectLayerShown);

        /// <summary>A panel opened over the settings menu: close it quietly (saved).</summary>
        public void CloseSettingsMenu()
        {
            if (this.settingsMenu.IsOpen && this.Settings?.Invoke() is { } settings)
            {
                this.settingsMenu.Close();
                this.SettingsChanged?.Invoke(settings);
            }
        }

        public void OnGesture(PadGesture gesture)
        {
            this.log.Debug($"Mod button: {gesture}");
            if (this.settingsMenu.IsOpen)
            {
                this.InSettings(gesture);
                return;
            }

            if (this.InInspectTable && gesture is PadGesture.FlickUp or PadGesture.FlickDown or PadGesture.FlickLeft or PadGesture.FlickRight)
            {
                // Item Inspect Mode: the right stick walks the item and the worn one, one line of one item a flick.
                this.output.Speak(this.Inspect!.Flick(gesture), true);
                return;
            }

            var current = this.focus.Current;
            if (gesture != PadGesture.TriggerClick)
            {
                var (hinted, holdHinted) = this.LegendBindsButton();
                if (L3Gestures.GamesButton(gesture, current != null, hinted, holdHinted))
                {
                    this.log.Info($"Mod button: {gesture} left to the game (its legend binds the button here)");
                    return;
                }
            }

            if (L3Gestures.GamesPress(gesture, current != null, this.PressedAt?.Invoke(), this.focus.CurrentSince))
            {
                return; // the press was the game's (the stash's search field): its new focus was read, not its name again
            }

            if (current != null)
            {
                this.InMenu(gesture, current);
            }
            else
            {
                this.InGameplay(gesture);
            }
        }

        /// <summary>
        ///     Whether the game's own legend (hint bar) binds the button in use on this screen, as a press or as a
        ///     hold: where it does, the press is the game's and the mod's reading over it hid what it did (a stash's
        ///     held "Clear search"). The button in use is L3, or the hideout's button where it stands in
        ///     (<see cref="FedGlyph"/>).
        /// </summary>
        private (bool Hinted, bool HoldHinted) LegendBindsButton()
        {
            var glyph = this.FedGlyph ?? ModButtonGlyph;
            var names = new[] { false, true }.Select(playStation => Announcements.ButtonName(glyph, playStation)).ToList();
            var buttons = this.screen().Layers.Where(layer => layer.IsHintBar).SelectMany(layer => layer.Texts).Select(text => text.Button);
            return L3Gestures.LegendBinds(buttons, names, names.Select(Announcements.HoldButton));
        }

        /// <summary>The glyph file of the mod button, the left stick's click (<see cref="Announcements.ButtonName"/>).</summary>
        private const string ModButtonGlyph = "LeftStickButton2";


        private void InMenu(PadGesture gesture, AccessibleUiNode current)
        {
            var fresh = this.semantics.Describe(current.Address, current.IsHovered) ?? current;
            switch (gesture)
            {
                case PadGesture.Tap:
                    this.SpeakLine(fresh, 1);
                    break;
                case PadGesture.DoubleTap:
                    this.SpeakLine(fresh, -1);
                    break;
                case PadGesture.Hold:
                    this.output.Speak(Announcements.Details(fresh), true);
                    break;
                case PadGesture.StickClick:
                    // L3 held and R3: Path of Building on the focused item or passive, else the character's numbers.
                    this.focus.IgnoreNextFocus(ChordFocusMs);
                    this.PathOfBuilding?.Invoke(current.Address);
                    break;
            }
        }

        /// <summary>Path of Building on the focused element (an item or passive node: what it would change; else the character).</summary>
        public Action<IntPtr>? PathOfBuilding { get; set; }

        /// <summary>A new area or a new instance of it: the scanner's choice was of the one left. Called by the area handler.</summary>
        public void OnAreaChanged() => this.browser.Reset();

        /// <summary>Tells the scanner which instance its entries are of, should the area handler not have run yet.</summary>
        private void SeeArea()
        {
            var area = GameReader.Core.States.InGameStateObject.CurrentAreaInstance;
            this.browser.InArea(area.Address.ToInt64(), area.AreaHash ?? string.Empty);
        }

        private void InGameplay(PadGesture gesture)
        {
            this.SeeArea();
            switch (gesture)
            {
                case PadGesture.Tap:
                    // Where the scanner's choice is now (distance and turn refreshed); nothing chosen: say it again.
                    if (this.browser.Current(this.catalog.Entries(), Environment.TickCount64) is { } target)
                    {
                        this.output.Moved(this.catalog.Describe(target));
                    }
                    else
                    {
                        this.output.Repeat();
                    }

                    break;
                case PadGesture.DoubleTap:
                    if (this.vitals() is { } reading)
                    {
                        this.output.Moved(reading);
                    }

                    break;
                case PadGesture.Hold:
                    // Next to a ground item, its tooltip: what a sighted player reads there to decide on a pickup
                    // (the contributor, 2026-12-18).
                    var shown = this.screen();
                    if (this.GroundItemTooltip?.Invoke(shown) is { Length: > 0 } tooltip)
                    {
                        this.output.Speak(tooltip, true);
                        break;
                    }

                    this.narrator.SpeakScreen(shown, IntPtr.Zero, true);
                    if (this.SkillBar?.Invoke() is { Length: > 0 } bar)
                    {
                        this.output.Speak(bar, false);
                    }

                    break;
                case PadGesture.StickClick:
                    this.focus.IgnoreNextFocus(ChordFocusMs);
                    this.ToggleBeacon();
                    break;
                case PadGesture.TriggerClick:
                    // R3 puts the game's HUD cursor on the screen, as in the guide's chord.
                    this.focus.IgnoreNextFocus(ChordFocusMs);
                    var hazard = this.HazardGlance?.Invoke();
                    var map = this.catalog.MapGlance();
                    var left = map == null ? null : this.catalog.MapLeft();
                    var glance = string.Join(". ", new[] { hazard, map == null || this.catalog.InTown() ? null : this.MapObjectives?.Invoke(), left, map }.Where(line => !string.IsNullOrEmpty(line)));
                    if (glance.Length > 0)
                    {
                        this.output.Moved(glance);
                    }

                    this.MapGlanced?.Invoke();

                    break;
                case PadGesture.LongHold:
                    if (this.Settings?.Invoke() is { } settings)
                    {
                        this.output.Speak(this.settingsMenu.Open(settings), true);
                    }

                    break;
                default:
                    this.Scan(gesture);
                    break;
            }
        }

        /// <summary>
        ///     The scanner's answers are the player's own move (<see cref="IAccessibilityOutputService.Moved"/>): the quest
        ///     page said on entering an area held them back for its whole length, each flick taking the place of the last
        ///     (user 2026-11-11). A lesson still holds them.
        /// </summary>
        private void Scan(PadGesture flick)
        {
            var entries = this.catalog.Entries();
            var now = Environment.TickCount64;
            var answer = flick switch
            {
                PadGesture.FlickUp => this.browser.ChangeCategory(entries, -1, now),
                PadGesture.FlickDown => this.browser.ChangeCategory(entries, 1, now),
                PadGesture.FlickLeft => this.browser.ChangeEntry(entries, -1, now),
                _ => this.browser.ChangeEntry(entries, 1, now),
            };
            if (answer.Entry == null)
            {
                this.output.Moved(Announcements.NothingFound);
                return;
            }

            var spoken = this.catalog.Describe(answer.Entry, out var cut, out var longWay);
            this.output.Moved(answer.CategoryChanged ? Announcements.InContext(Announcements.ScanCategoryName(answer.Entry.Category), spoken) : spoken);
            if (this.Settings?.Invoke().AutoGuide == true)
            {
                this.beacon?.Follow(answer.Entry, cut, longWay);
            }
        }

        /// <summary>
        ///     Locks the guide on the scanner's choice (D2R: what was spoken last), else on the first thing the quest
        ///     names; while one is locked, the chord releases it whatever is chosen (user 2026-10-26: a co-op friend
        ///     found first or dead left the route on, and the press locked something else instead).
        /// </summary>
        private void ToggleBeacon()
        {
            if (this.beacon == null)
            {
                return;
            }

            if (this.beacon.Target != null)
            {
                this.beacon.Clear(true);
                return;
            }

            var entries = this.catalog.Entries();
            var choice = this.browser.Current(entries, Environment.TickCount64) ??
                         entries.FirstOrDefault(entry => entry.Category == ScanCategory.Quest);
            if (choice == null)
            {
                this.output.Speak(Announcements.BeaconNeedsChoice, true);
                return;
            }

            this.beacon.Lock(choice, asked: true);
        }

        /// <summary>A node of the tree in front while the D-pad is the finder's with the cursor on none (the Altar of Ascendancy's preview); zero otherwise.</summary>
        public Func<IntPtr>? TreeAnchor { get; set; }

        /// <summary>A D-pad press on a passive or Atlas tree node: up and down change the finder's list, left and right its entry; false when it was not the finder's.</summary>
        public bool OnTreeDirection(int listStep, int entryStep)
        {
            if (this.focus.Current is { IsAtlasTreeNode: true } atlasNode)
            {
                if (this.semantics.AtlasTreeFinderMove(atlasNode.Address, listStep, entryStep) is not { } atlasSaid)
                {
                    return false;
                }

                this.output.Speak(atlasSaid, true);
                return true;
            }

            var node = this.focus.Current is { IsPassiveNode: true } on ? on.Address : this.TreeAnchor?.Invoke() ?? IntPtr.Zero;
            if (node == IntPtr.Zero || this.semantics.PassiveFinderMove(node, listStep, entryStep) is not { } said)
            {
                return false;
            }

            this.output.Speak(said, true);
            return true;
        }

        /// <summary>Settings menu: up/down move, left/right open a group or change the value, a tap goes back or closes and saves.</summary>
        private void InSettings(PadGesture gesture)
        {
            if (this.Settings?.Invoke() is not { } settings)
            {
                return;
            }

            switch (gesture)
            {
                case PadGesture.FlickUp:
                    this.output.Speak(this.settingsMenu.Move(settings, -1), true);
                    break;
                case PadGesture.FlickDown:
                    this.output.Speak(this.settingsMenu.Move(settings, 1), true);
                    break;
                case PadGesture.FlickLeft:
                case PadGesture.FlickRight:
                    if (this.settingsMenu.OnSubmenu)
                    {
                        this.output.Speak(this.settingsMenu.Enter(settings), true);
                        break;
                    }

                    var changed = this.settingsMenu.Change(settings, gesture == PadGesture.FlickRight ? 1 : -1);
                    if (changed.Length > 0)
                    {
                        this.output.Speak(changed, true);
                        this.SettingsChanged?.Invoke(settings);
                    }

                    this.settingsMenu.PlaySound(settings);
                    break;
                case PadGesture.Tap:
                case PadGesture.DoubleTap:
                    if (gesture == PadGesture.Tap && this.settingsMenu.InGroup)
                    {
                        this.output.Speak(this.settingsMenu.Back(settings), true);
                        break;
                    }

                    this.output.Speak(this.settingsMenu.Close(), true);
                    this.SettingsChanged?.Invoke(settings);
                    break;
            }
        }

        /// <summary>Line by line through the focused element; a new focus starts again from its first line.</summary>
        private void SpeakLine(AccessibleUiNode node, int step)
        {
            var lines = new List<string> { Announcements.Focused(node) };
            lines.AddRange(node.ReviewLines);
            if (node.Address != this.lineOwner)
            {
                (this.lineOwner, this.lineIndex) = (node.Address, -1);
            }

            this.lineIndex = Math.Clamp(this.lineIndex + step, 0, lines.Count - 1);
            this.output.Speak(lines[this.lineIndex], true);
        }
    }
}
