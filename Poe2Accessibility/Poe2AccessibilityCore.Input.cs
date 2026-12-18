namespace Poe2Accessibility
{
    using System;
    using System.Linq;
    using GameReader;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Models;
    using Poe2Accessibility.Services;

    /// <summary>The pad as <see cref="Poe2AccessibilityCore"/> reads it each frame: the mod button's gestures, confirm and direction times, and the repeat commands.</summary>
    public sealed partial class Poe2AccessibilityCore
    {
        private uint lastPadButtons;

        /// <summary>Whether a hideout's button stood in for the mod button last frame (<see cref="fedGlyph"/>).</summary>
        private bool triggerStoodIn;

        /// <summary>The glyph file of the button standing in for L3 last frame, null for L3: a change forgets the press in flight.</summary>
        private string? fedGlyph;

        /// <summary>The last pad buttons the Atlas shoulder controls saw; unprimed after a controller seat change.</summary>
        private uint lastAtlasButtons;

        private bool atlasButtonsPrimed;

        /// <summary>A stick pushed this far counts as a direction (our threshold: well past rest, before a full push).</summary>
        private const float DirectionDeflection = 0.5f;

        /// <summary>The focus of the previous frame, to notice a text field closing (pre-game focus goes to nothing).</summary>
        private AccessibleUiNode? previousFocus;

        /// <summary>When A (the confirm button) last went down, from the game's own pad state.</summary>
        private long lastConfirmAt = long.MinValue / 2;

        /// <summary>When A was last pressed with the world in front: what it opens is that press's answer (<see cref="IAccessibilityOutputService.Answer"/>).</summary>
        private DateTime? lastWorldPressAt;

        /// <summary>When a direction (d-pad or a stick) was last held, from the game's own pad state.</summary>
        private long lastDirectionAt = long.MinValue / 2;

        private bool confirmDown;

        /// <summary>When A, X, Y or a shoulder last went down: a window's number that changed soon after is the press's answer.</summary>
        private long lastActionAt = long.MinValue / 2;

        private bool actionDown;

        /// <summary>Whether the pad is driving the game behind another window (<see cref="NarrateScreenChanges"/>).</summary>
        private readonly PadActivity padActivity = new();

        /// <summary>When the game's window last went behind another (Environment.TickCount64), and whether it was in front last frame.</summary>
        private long behindSince;

        private bool wasForeground;

        private readonly BlockedMove blockedMove = new();

        private uint lastDPad;

        /// <summary>When the D-pad press <see cref="blockedMove"/> waits on went down, for what was said since.</summary>
        private DateTime blockedPressAt;

        /// <summary>The keyboard as a virtual pad (<see cref="KeyboardInput"/>), while the setting is on.</summary>
        private KeyboardInput? keyboard;

        /// <summary>The virtual pad could not start: not tried again until the setting is turned off and on.</summary>
        private bool keyboardFaulted;

        /// <summary>Per frame: starts or stops the keyboard pad with its setting, tells it where the game is, and runs what its keys asked for.</summary>
        private void TickKeyboard()
        {
            if (!this.Settings.KeyboardPad)
            {
                this.keyboard?.Dispose();
                this.keyboard = null;
                this.keyboardFaulted = false;
                return;
            }

            if (this.keyboard == null)
            {
                if (this.keyboardFaulted)
                {
                    return;
                }

                var problems = new System.Collections.Generic.List<string>();
                var input = new KeyboardInput(KeyboardLayout.Build(this.Settings.KeyboardKeys, problems), line => this.log?.Info(line));
                foreach (var problem in problems)
                {
                    this.log?.Info($"Keyboard pad: {problem}");
                }

                if (!input.Start(out var fault))
                {
                    this.keyboardFaulted = true;
                    this.log?.Info($"Keyboard pad could not start: {fault}");
                    this.output.Speak(Announcements.KeyboardPadMissing, false);
                    return;
                }

                this.keyboard = input;
            }

            var inFront = this.gameState is { IsAttached: true } && Core.Process.Foreground;
            var typing = this.focus?.Current is { Role: UiRole.TextField };
            if (inFront != this.keyboard.GameInFront || typing != this.keyboard.TextInput)
            {
                this.log?.Info($"Keyboard pad: game in front {inFront}, text field {typing}");
            }

            this.keyboard.GameInFront = inFront;
            this.keyboard.TextInput = typing;
            while (this.keyboard.TryTake(out var press))
            {
                if (press.SwitchedTo is { } on)
                {
                    this.log?.Info($"Keyboard pad: switched {(on ? "on" : "off")}");
                    this.output.Speak(Announcements.KeyboardPad(on), true);
                }
                else if (press.Gesture is { } gesture && this.Settings.ControllerCommands && this.commands != null)
                {
                    this.log?.Info($"Keyboard pad: gesture {gesture}");
                    this.commands.OnGesture(gesture);
                }
            }
        }

        /// <summary>Per frame: the mod button's gestures from the pad state the game received.</summary>
        private void ReadModButton()
        {
            this.padState = default;
            if (this.pad == null || this.focus == null)
            {
                return;
            }

            if (this.focus.Manager != this.padManager)
            {
                this.padManager = this.focus.Manager;
                this.inputSeat.Baseline();
            }

            GamepadReader.PadState? first = this.pad.TryRead(this.focus.Manager, out var one) ? one : null;
            GamepadReader.PadState? second = this.Settings.ReadPlayer2 && this.pad.TryRead(this.focus.Manager, out var two, 2) ? two : null;
            var seat = this.inputSeat.Update(this.Settings.ReadPlayer1, this.Settings.ReadPlayer2,
                first is { } a ? (a.Buttons, a.Deflection) : null, second is { } b ? (b.Buttons, b.Deflection) : null);
            if (seat != Seats.Input)
            {
                this.log?.Info($"Local co-op: reading player {seat}'s controller and cursor");
                Seats.Input = seat;
                this.focus.Seat = seat;
                this.gestures = new L3Gestures(); // a hold on the other controller is not this one's tap
                this.atlasButtonsPrimed = false;
            }

            if ((seat == 2 ? second : first) is not { } state)
            {
                return;
            }

            this.padState = state;
            var radialButton = state.IsDown(GameLayout.PadButtons.Back) || state.IsDown(GameLayout.PadButtons.Start);
            this.viewDownSince = radialButton ? (this.viewDownSince == 0 ? Environment.TickCount64 : this.viewDownSince) : 0;
            this.padActivity.Observe(state.Buttons, IsDirection(state), Environment.TickCount64);
            this.TracePad(state);
            var stickDown = state.IsDown(GameLayout.PadButtons.RightStick);
            if (stickDown && !this.rightStickDown)
            {
                this.rightStickPressedAt = Environment.TickCount64; // R3: Inspect Mode opens on the item under the cursor
            }

            this.rightStickDown = stickDown;
            // In the passive tree the triggers zoom and Y centres the view.
            var viewMoved = state.IsDown(GameLayout.PadButtons.LeftTrigger | GameLayout.PadButtons.RightTrigger | GameLayout.PadButtons.Y);
            this.semantics?.ObserveStick(state.LeftX, state.LeftY, state.RightX, state.RightY, viewMoved, Environment.TickCount64);
            // The gesture machine below must advance every frame: a part that throws is isolated, not fatal to it.
            this.Isolated("pad buttons", state, static (core, state) => core.CheckPadButtons(state));
            this.Isolated("blocked move", state, static (core, state) => core.WatchBlockedMove(state));
            this.Isolated("mute menu", state, static (core, state) => core.WatchMuteMenu(state));
            if (IsDirection(state))
            {
                this.lastDirectionAt = Environment.TickCount64;
            }

            // On the Atlas map itself the shoulders belong to its destination finder (below), not to a tab switch.
            var atlasButtons = GameLayout.PadButtons.LeftShoulder | GameLayout.PadButtons.RightShoulder |
                               GameLayout.PadButtons.LeftTrigger | GameLayout.PadButtons.RightStick;
            var atlasScreen = this.Settings.ControllerCommands && this.Settings.AtlasFinder && state.IsDown(atlasButtons)
                ? this.Isolated("atlas screen", 0, static (core, _) => core.AtlasMapScreen(), IntPtr.Zero)
                : IntPtr.Zero;

            // A opens screens and popups, LB/RB switch tabs: a focus that follows them waits for the new page.
            var confirm = state.IsDown(GameLayout.PadButtons.A) || state.IsDown(GameLayout.PadButtons.LeftShoulder) ||
                          state.IsDown(GameLayout.PadButtons.RightShoulder);
            if (confirm && !this.confirmDown)
            {
                this.lastConfirmAt = Environment.TickCount64;
                if (state.IsDown(GameLayout.PadButtons.A) && this.InGame && this.entities != null && this.WorldInFront())
                {
                    // What the press reached, so a report of "A did nothing" shows it (issue #16).
                    this.lastWorldPressAt = DateTime.UtcNow;
                    this.log?.Info($"A pressed on: {this.entities.TargetTrace()}");
                }

                if (!state.IsDown(GameLayout.PadButtons.A) && atlasScreen == IntPtr.Zero)
                {
                    this.narrator?.OnTabKey();
                }
            }

            this.confirmDown = confirm;
            // Y moves a Conquerors troop at once ("Mover rápido"), with no A: its power's change is its only answer (2026-12-12).
            var action = confirm || state.IsDown(GameLayout.PadButtons.X) || state.IsDown(GameLayout.PadButtons.Y);
            this.lastActionAt = action && !this.actionDown ? Environment.TickCount64 : this.lastActionAt;
            this.actionDown = action;
            if (!this.Settings.ControllerCommands || this.commands == null)
            {
                return;
            }

            this.Isolated("tree finder", state, static (core, state) => core.FindOnTree(state));
            var atlasInput = this.Isolated("atlas finder", (state, atlasScreen), static (core, args) => core.FindOnAtlas(args.state, args.atlasScreen), false);
            this.gestures.FlicksWithoutL3 = this.commands.InSettingsMenu || this.commands.InInspectTable;
            this.commands.PressedAt ??= () => this.gestures.PressedAt;
            if (this.commands.InSettingsMenu && this.focus?.Current != null)
            {
                this.commands.CloseSettingsMenu();
            }

            // In a hideout L3 is the game's editor toggle, fired on release however long it was held (the whoosh,
            // then editor movement; log 2026-11-21: every scan on L3 toggled the editor). With the switch on the
            // secondary skill set's button (LT by default; issue #20) is the mod button there instead - every gesture
            // of L3's, fed as L3 - and its R3 chord locks the beacon rather than glancing at the map. Gameplay only:
            // in menus L3 keeps its readings. The button is looked for each time it begins to stand in (arriving, a
            // menu closed: the bind screen is a menu). A change of the fed button forgets the press in flight (a hold
            // begun on one is not the other's tap or hold), and the commands read the legend for the button in use.
            var triggerButton = L3Gestures.TriggerStandsIn(this.Settings.TriggerModButtonInHideout, this.IsHideout(), this.focus?.Current != null || atlasScreen != IntPtr.Zero,
                this.gameState != null && GameStateService.IsInGame(this.gameState.CurrentState));
            if (triggerButton && !this.triggerStoodIn)
            {
                this.Isolated("hideout mod button", 0, static (core, _) => core.ChooseHideoutModButton(true));
            }

            var fedGlyph = triggerButton ? this.hideoutModButton.Glyph : null;
            var modButton = fedGlyph != null ? state.IsDown(HideoutModButton.PadBit(fedGlyph)) : state.IsDown(GameLayout.PadButtons.LeftStick);
            if (fedGlyph != this.fedGlyph)
            {
                this.triggerStoodIn = triggerButton;
                this.fedGlyph = fedGlyph;
                this.gestures.ForgetPress(modButton);
            }

            this.commands.FedGlyph = fedGlyph;
            this.gestures.HoldOnRelease = this.focus?.Current == null && !this.commands.InSettingsMenu;
            foreach (var gesture in this.gestures.Update(Environment.TickCount64, modButton, state.RightX, state.RightY, state.IsDown(GameLayout.PadButtons.RightStick), !triggerButton && !atlasInput && state.IsDown(GameLayout.PadButtons.LeftTrigger)))
            {
                this.commands.OnGesture(gesture);
            }
        }

        /// <summary>A stick this far off its centre is traced: under what moves a cursor, so a light push shows too.</summary>
        private const float TraceDeflection = 0.2f;

        private (uint Buttons, int X, int Y, int RightX, int RightY) tracedPad;

        /// <summary>Whether the right stick was pressed in at the last pad reading, and when it last went down (R3).</summary>
        private bool rightStickDown;

        private long rightStickPressedAt = long.MinValue / 2;

        /// <summary>
        ///     When View or Menu was pressed and is still held (0 when up): held, each opens a radial menu (View: the panels;
        ///     Menu: the game menu, friends, party and the like, the owner, 2026-12-11).
        /// </summary>
        private long viewDownSince;

        /// <summary>How long the button is held before a radial menu counts as open (a tap is not the menu).</summary>
        private const int RadialHoldMs = 200;

        /// <summary>
        ///     A radial menu is open: View or Menu held in game. Its box has no control and takes no focus, so nothing else said
        ///     it covered the world, and the cues went on under it (the owner, 2026-12-11).
        /// </summary>
        private bool RadialMenuOpen() => this.InGame && this.viewDownSince != 0 && Environment.TickCount64 - this.viewDownSince >= RadialHoldMs;

        /// <summary>Research mode: the buttons and the left stick's side as they change, to set a focus the game moved against its press.</summary>
        private void TracePad(GamepadReader.PadState state)
        {
            if (!this.Settings.ResearchMode)
            {
                return;
            }

            static int Side(float axis) => MathF.Abs(axis) >= TraceDeflection ? Math.Sign(axis) : 0;
            var now = (state.Buttons, Side(state.LeftX), Side(state.LeftY), Side(state.RightX), Side(state.RightY));
            if (now != this.tracedPad)
            {
                this.tracedPad = now;
                this.log?.Info($"Pad: buttons 0x{now.Buttons:X}, left stick {now.Item2},{now.Item3}, right stick {now.Item4},{now.Item5}");
            }
        }

        /// <summary>A D-pad press, which does nothing in the passive tree, goes to the tree's finder.</summary>
        private void FindOnTree(GamepadReader.PadState state)
        {
            var pressed = state.Buttons & ~this.lastPadButtons;
            this.lastPadButtons = state.Buttons;
            var (list, entry) = (pressed & GameLayout.PadButtons.DPadDown) != 0 ? (1, 0)
                : (pressed & GameLayout.PadButtons.DPadUp) != 0 ? (-1, 0)
                : (pressed & GameLayout.PadButtons.DPadRight) != 0 ? (0, 1)
                : (pressed & GameLayout.PadButtons.DPadLeft) != 0 ? (0, -1)
                : (0, 0);
            if ((list != 0 || entry != 0) && this.commands?.OnTreeDirection(list, entry) == true)
            {
                this.lastFinderAt = Environment.TickCount64;
            }
        }

        /// <summary>The Atlas map while its own cursor, not a panel control, has the pad; zero elsewhere.</summary>
        private IntPtr AtlasMapScreen()
        {
            var screen = this.InGame ? this.WorldScreen() : IntPtr.Zero;
            return screen != IntPtr.Zero && this.focus?.Current == null && this.semantics?.SelectedAtlasNode(screen) != null
                ? screen
                : IntPtr.Zero;
        }

        /// <summary>
        ///     The Atlas destination finder on the shoulders: LB/RB walk a list's entries, and with L2 held
        ///     they walk the lists instead; L2 + R3 drops the destination. Buttons, not a stick: the game takes
        ///     the right stick on this map whether L2 is held or not (live 2026-11-25, no finder press landed).
        ///     The D-pad and left stick remain the game's node movement, and L3 remains its search.
        /// </summary>
        /// <returns>Whether this L2 hold belongs to the Atlas finder, so its R3 is not also the map glance.</returns>
        private bool FindOnAtlas(GamepadReader.PadState state, IntPtr screen)
        {
            var pressed = this.atlasButtonsPrimed ? state.Buttons & ~this.lastAtlasButtons : 0;
            this.lastAtlasButtons = state.Buttons;
            this.atlasButtonsPrimed = true;
            var trigger = state.IsDown(GameLayout.PadButtons.LeftTrigger);
            if (screen == IntPtr.Zero)
            {
                return false;
            }


            var left = (pressed & GameLayout.PadButtons.LeftShoulder) != 0;
            var right = (pressed & GameLayout.PadButtons.RightShoulder) != 0;
            var said = trigger && (pressed & GameLayout.PadButtons.RightStick) != 0
                ? this.atlasNodes?.DropDestination()
                : left == right
                    ? null
                    : trigger
                        ? this.atlasNodes?.DestinationMove(screen, left ? -1 : 1, 0)
                        : this.atlasNodes?.DestinationMove(screen, 0, left ? -1 : 1);
            if (said is { Length: > 0 })
            {
                this.output?.Speak(said, true);
            }

            return trigger;
        }

        /// <summary>
        ///     The game answers a D-pad press in a frame or two; a focus within this long of one the finder answered is
        ///     the press's doing (the Altar of Ascendancy's preview: the planner's button, 16 ms after, log 2026-11-14).
        /// </summary>
        private const long FinderFocusMs = 500;

        private long lastFinderAt = long.MinValue / 2;

        /// <summary>The last passive node the cursor was on.</summary>
        private IntPtr lastTreeNode;

        /// <summary>The control the game focused as a finder press went out on a class's preview: the D-pad stays the finder's while the focus rests there.</summary>
        private IntPtr finderFocus;

        /// <summary>The tree of the class opened on the Altar of Ascendancy; zero when none is.</summary>
        private IntPtr PreviewTree => this.ascendancy?.OpenedTree ?? IntPtr.Zero;

        /// <summary>The finder has the D-pad although a control has the focus (<see cref="finderFocus"/>).</summary>
        private bool FinderHoldsPad => this.finderFocus != IntPtr.Zero && this.focus?.Current?.Address == this.finderFocus;

        /// <summary>
        ///     On a class's preview the D-pad is the finder's, as in the passive tree, but the game may send the focus to a
        ///     control of its own with the press: that focus is said after the finder's answer. Any other focus ends it: a
        ///     control the stick or A reached has the D-pad for the game's own menu.
        /// </summary>
        private bool FocusOfFinderPress(AccessibleUiNode node)
        {
            var follows = !node.IsPassiveNode && this.PreviewTree != IntPtr.Zero && Environment.TickCount64 - this.lastFinderAt < FinderFocusMs;
            this.finderFocus = follows ? node.Address : IntPtr.Zero;
            return follows;
        }

        /// <summary>Where the finder starts on a class's preview with the cursor on no node; zero while a control of the game's has the D-pad.</summary>
        private IntPtr PreviewAnchor() =>
            this.PreviewTree is var tree && tree != IntPtr.Zero && (this.focus?.Current == null || this.FinderHoldsPad)
                ? this.semantics?.FinderAnchor(tree, this.lastTreeNode) ?? IntPtr.Zero
                : IntPtr.Zero;

        /// <summary>
        ///     A D-pad press that leaves the cursor where it was says its control again (<see cref="BlockedMove"/>). Not the
        ///     sticks, which also scroll and turn previews; not a free cursor, nor the passive tree, whose D-pad is the finder's.
        ///     Not while something is still being said either: a press against the grid's edge said the item's name again
        ///     over its own tooltip, which was lost (user 2026-11-11); speech going on is no silence to break.
        /// </summary>
        private void WatchBlockedMove(GamepadReader.PadState state)
        {
            var dpad = state.Buttons & (GameLayout.PadButtons.DPadUp | GameLayout.PadButtons.DPadDown | GameLayout.PadButtons.DPadLeft | GameLayout.PadButtons.DPadRight);
            var pressed = (dpad & ~this.lastDPad) != 0;
            this.lastDPad = dpad;
            if (!pressed && !this.blockedMove.Waiting)
            {
                return;
            }

            var resting = this.Settings.RepeatOnBlockedMove && !state.IsDown(GameLayout.PadButtons.LeftStick) && !this.FinderHoldsPad &&
                          this.focus?.Current is { IsHovered: false, IsPassiveNode: false } current ? current : null;
            var line = resting == null ? string.Empty : Announcements.Focused(resting);
            var now = Environment.TickCount64;
            if (pressed)
            {
                this.blockedMove.Pressed(resting?.Address ?? IntPtr.Zero, line, now);
                this.blockedPressAt = DateTime.UtcNow;
            }
            else if (this.blockedMove.Due(resting?.Address ?? IntPtr.Zero, line, this.output.SaidSince(string.Empty, this.blockedPressAt) || this.output.Speaking, now))
            {
                this.log?.Info("A direction moved nothing: the focus again");
                this.output.Moved(line);
            }
        }

        private readonly MuteMenu muteMenu = new();
        private MuteDirections lastDirections;
        private DateTime mutePressAt;

        /// <summary>A control was focused in this game process: the focus is read, so a screen without one is not a broken one.</summary>
        private bool focusEverRead;

        /// <summary>
        ///     A menu the player moves in and hears nothing of (<see cref="MuteMenu"/>): kept in the log, and said, with the
        ///     interface written out, when no control was ever read in this game process: an update did that, not the screen.
        /// </summary>
        private void WatchMuteMenu(GamepadReader.PadState state)
        {
            var directions = (state.IsDown(GameLayout.PadButtons.DPadUp) || state.LeftY >= DirectionDeflection ? MuteDirections.Up : MuteDirections.None) |
                             (state.IsDown(GameLayout.PadButtons.DPadDown) || state.LeftY <= -DirectionDeflection ? MuteDirections.Down : MuteDirections.None) |
                             (state.IsDown(GameLayout.PadButtons.DPadLeft) || state.LeftX <= -DirectionDeflection ? MuteDirections.Left : MuteDirections.None) |
                             (state.IsDown(GameLayout.PadButtons.DPadRight) || state.LeftX >= DirectionDeflection ? MuteDirections.Right : MuteDirections.None);
            var pressed = directions & ~this.lastDirections;
            this.lastDirections = directions;
            this.focusEverRead |= this.focus?.Current is { IsHovered: false };
            // The world map is no menu: its cursor moves over bare ground in silence and speaks at a pin (2026-12-14, "Misiones").
            var menu = this.InGame ? this.PanelOverGame() != null && this.WorldScreen() == IntPtr.Zero : this.gameState?.CurrentState is GameStateTypes.LoginState or GameStateTypes.SelectCharacterState;
            var read = this.focus?.Current != null || this.FinderHoldsPad || this.output.SaidSince(string.Empty, this.mutePressAt);
            var mute = this.muteMenu.Tick(Environment.TickCount64, pressed, menu && GameReader.Core.Process.Foreground, read);
            if (pressed != MuteDirections.None)
            {
                this.mutePressAt = DateTime.UtcNow;
            }

            if (!mute)
            {
                return;
            }

            this.log?.Warn($"Mute menu: {MuteMenu.Presses} directions in {this.gameState?.CurrentState} focused nothing and nothing was said; {(this.focusEverRead ? "controls were read before" : "no control read yet")}");
            var panel = this.InGame ? this.PanelOverGame() : this.screen?.Current.TopInteractive;
            if (this.semantics != null && panel != null)
            {
                var semantics = this.semantics;
                var shown = string.Join(" | ", panel.Texts.Take(3).Select(text => text.Text));
                semantics.Findings?.Record(
                    UnnamedFocus.MuteMenuKind,
                    $"{this.gameState?.CurrentState}|{panel.Name}|{panel.Texts.FirstOrDefault()?.Text}",
                    string.Empty,
                    $"layer=\"{panel.Name}\" texts=[{shown}]",
                    () => semantics.Surroundings(panel.Address, 0, UnnamedFocus.MaxPanelDepth, UnnamedFocus.MaxPanelLines));
            }
            if (!this.focusEverRead)
            {
                this.DumpUiTree(false);
                this.compatibility?.Missing("UI focus");
            }
        }

        /// <summary>A d-pad direction or a pushed stick: what moves the cursor in a panel.</summary>
        private static bool IsDirection(GamepadReader.PadState state) =>
            state.IsDown(GameLayout.PadButtons.DPadUp | GameLayout.PadButtons.DPadDown | GameLayout.PadButtons.DPadLeft | GameLayout.PadButtons.DPadRight) ||
            MathF.Max(MathF.Max(MathF.Abs(state.LeftX), MathF.Abs(state.LeftY)), MathF.Max(MathF.Abs(state.RightX), MathF.Abs(state.RightY))) >= DirectionDeflection;

        /// <summary>
        ///     A text field gave the focus up (pre-game the controller cursor then rests on nothing, D2R "B ends editing"):
        ///     say what it holds and that editing ended, since nothing else changes on screen for the player.
        /// </summary>
        private void WatchTextFieldClosing()
        {
            var current = this.focus?.Current;
            if (current == null && this.previousFocus is { Role: UiRole.TextField } field &&
                this.gameState?.CurrentState != GameStateTypes.InGameState)
            {
                this.output.Speak(Announcements.EditFinished(field.Value), true);
            }

            this.previousFocus = current;
        }

        private void RepeatFocus()
        {
            if (this.focus?.Current != null)
            {
                this.output.Speak(Announcements.Focused(this.focus.Current, this.Settings.ReadTooltipsOnFocus), true);
            }
        }

        /// <summary>
        ///     A long text closed: the focus under it again, unless closing it moved the focus, which was said with the move
        ///     (B on the terms of use: "Servidor, Sao Paulo (BR)" twice in 70 ms, 2026-12-11).
        /// </summary>
        private void FocusAfterLongText()
        {
            if (this.narrator?.FocusMovedWithin(LongTextFocusMs) != true)
            {
                this.RepeatFocus();
            }
        }

        /// <summary>A focus move this close to a long text closing came with the closing.</summary>
        private const int LongTextFocusMs = 1000;

        private void RepeatLast()
        {
            if (this.focus?.Current != null)
            {
                this.RepeatFocus();
            }
            else
            {
                this.output.Repeat();
            }
        }
    }
}
