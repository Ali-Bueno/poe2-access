namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Models;

    /// <summary>The value poll and focused-pointer reading of <see cref="FocusTracker"/>: what changed in the focused element and which element holds the focus.</summary>
    public sealed partial class FocusTracker
    {
        /// <summary>
        ///     The text field the focus left for none: the trade market's range takes the focus away while the d-pad and the
        ///     triggers step its number ("+1 [cruceta derecha]"), and gives it back to the field on A (user 2026-11-17: only
        ///     the number left was said, on coming back).
        /// </summary>
        private AccessibleUiNode? steppedField;

        private readonly System.Diagnostics.Stopwatch sinceSteppedPoll = System.Diagnostics.Stopwatch.StartNew();

        /// <summary>While nothing holds the focus, a number stepped in the field it left is that field's value change.</summary>
        private void PollSteppedField(IntPtr focused)
        {
            if (focused != IntPtr.Zero || this.steppedField is not { } field || this.sinceSteppedPoll.ElapsedMilliseconds < ValuePollMs)
            {
                return;
            }

            this.sinceSteppedPoll.Restart();
            var fresh = this.semantics.Describe(field.Address, false);
            if (fresh is not { IsVisible: true, Role: UiRole.TextField })
            {
                this.steppedField = null; // the field went with its window
                return;
            }

            // Only a number: a chat line cleared as it is sent is no step.
            if (fresh.Value == field.Value || !TextEdit.IsNumber(fresh.Value))
            {
                return;
            }

            this.steppedField = fresh;
            this.log.Info($"Value stepped -> 0x{fresh.Address.ToInt64():X} \"{fresh.Text}\" = \"{fresh.Value}\"");
            this.Raise(this.ValueChanged, fresh);
        }

        /// <summary>
        ///     Focused before the in-game layer container was known (plugin started on an open panel, or a state's first focus,
        ///     read before the frame's container): the layer is the container itself until placed again.
        /// </summary>
        private void PlaceAgain()
        {
            if (this.Current == null || this.layerFoundUnder == this.LayerContainer)
            {
                return;
            }

            var before = this.CurrentLayer;
            this.PanelIndexOf(this.Current.Address);
            if (before != IntPtr.Zero && this.CurrentLayer != before)
            {
                this.memoLayer = this.memoLayer == before ? this.CurrentLayer : this.memoLayer;
                this.focusLayer = this.focusLayer == before ? this.CurrentLayer : this.focusLayer;
                this.LayerPlaced?.Invoke(before, this.CurrentLayer);
            }
        }

        private void PollValue()
        {
            if (this.Current == null || (!this.Current.TooltipPending && this.sinceValuePoll.ElapsedMilliseconds < ValuePollMs))
            {
                return;
            }

            this.sinceValuePoll.Restart();
            this.PlaceAgain();

            var fresh = this.semantics.Describe(this.Current.Address, this.Current.IsHovered);
            if (fresh is { IsVisible: false })
            {
                // Its panel was switched away (Cosmetics → Quests keeps the pointer): no focus until it shows again.
                this.Current = null;
                this.CurrentLayer = IntPtr.Zero;
                this.pendingVisibility = true;
                this.sincePendingCheck.Restart();
                return;
            }

            if (fresh == null || (this.Current.InInspectCard && !fresh.InInspectCard))
            {
                return; // inspect mode closing: its link read as "vacío" before the focus went back to the item (2026-11-25)
            }

            // A list the game focuses as one element: another row is a move, even onto a row with the same text.
            var sameRow = !FocusNews.RowChanged(this.Current.Position, fresh.Position);
            if (sameRow && fresh.Value == this.Current.Value && fresh.Text == this.Current.Text && fresh.IsExpanded == this.Current.IsExpanded)
            {
                if (!fresh.Tooltip.SequenceEqual(this.Current.Tooltip))
                {
                    this.Current = fresh;
                    this.Raise(this.TooltipChanged, fresh);
                }

                return;
            }

            if (sameRow && fresh.Value == this.Current.Value && fresh.IsExpanded == this.Current.IsExpanded && FocusNews.IsTick(fresh.Role, this.Current.Text, fresh.Text))
            {
                // A clock in the focused row ticking (the Instance Manager's "11 minutes 45 seconds" left, 2026-11-08) is no
                // news, as on the screen (ScreenDiffer): the row was said once, with the time it showed then. A cell's
                // count or a gem's level is the item's own number and is news (FocusNews).
                this.Current = fresh;
                return;
            }

            if (fresh.IsEmptyCell && !this.Current.IsEmptyCell && this.emptiedValue != (fresh.Text, fresh.Value))
            {
                // A grid lets go of its item as the cursor leaves it for another grid, a moment before the focus follows:
                // "Mano principal, vacío" was said of a held weapon. An empty cell is believed on its second reading.
                this.emptiedValue = (fresh.Text, fresh.Value);
                return;
            }

            this.emptiedValue = default;
            this.log.Info($"Value -> 0x{fresh.Address.ToInt64():X} \"{fresh.Text}\" = \"{fresh.Value}\"");
            this.Current = fresh;
            this.Raise(this.ValueChanged, fresh);
        }

        /// <summary>The empty cell a grid read once on a value poll, not yet said.</summary>
        private (string Text, string Value) emptiedValue;

        /// <summary>Research mode: the manager's focus and hover slots as they change (set by the plugin; null otherwise).</summary>
        public Action<string>? SlotTrace { get; set; }

        private (IntPtr Current, IntPtr Hovered) tracedSlots;

        /// <summary>
        ///     Whether what the free cursor is on is told instead of the focused control (focused, hovered): a class's
        ///     preview on the Altar of Ascendancy, where the game keeps a button focused while the stick walks the tree.
        /// </summary>
        public Func<IntPtr, IntPtr, bool>? HoverOverFocus { get; set; }

        /// <summary>
        ///     The activation target: the element under the controller cursor, else the one under the free cursor
        ///     (passive tree). The previous-focus slot is not a fallback: after a panel closes it keeps the hidden
        ///     element, and reopening would then look unchanged.
        /// </summary>
        private (IntPtr Element, bool Hovered) ReadFocusedPointer(GameStateTypes state, IntPtr stateObject)
        {
            var manager = this.locator.Locate(state, stateObject);
            this.Manager = manager;
            this.locator.ObserveFocus(manager);
            if (manager == IntPtr.Zero)
            {
                this.semantics.HoveredAddress = IntPtr.Zero;
                this.CurrentRoot = IntPtr.Zero;
                return (IntPtr.Zero, false);
            }

            this.CurrentRoot = this.reader.TryRead<IntPtr>(manager + GameLayout.UiManager.RootOffset, out var root) ? root : IntPtr.Zero;
            var seat = (this.Seat - 1) * GameLayout.UiManager.PlayerStride;
            var current = this.ElementAt(manager + GameLayout.UiManager.CurrentOffset + seat);
            var hovered = this.ElementAt(manager + GameLayout.UiManager.HoveredOffset + seat);
            this.semantics.HoveredAddress = hovered;
            if (this.SlotTrace != null && (current, hovered) != this.tracedSlots)
            {
                this.tracedSlots = (current, hovered);
                this.SlotTrace($"Focus slots: current 0x{current.ToInt64():X}, hovered 0x{hovered.ToInt64():X}");
            }

            // Pre-game the whole screen; in game nothing focused is the usual case (playing) and the HUD is large, so only
            // a page that highlights its choice (the shop) is searched.
            var highlighted = current != IntPtr.Zero ? IntPtr.Zero
                : state != GameStateTypes.InGameState ? this.HighlightedControl(this.CurrentRoot)
                : this.HighlightedControl(this.InGameHighlightRoot?.Invoke() ?? IntPtr.Zero);
            this.TrackNewest(current, hovered, highlighted);
            if (current != IntPtr.Zero && hovered != IntPtr.Zero && this.HoverOverFocus?.Invoke(current, hovered) == true)
            {
                return (hovered, true);
            }

            if (current != IntPtr.Zero)
            {
                this.noFocusList.Reset();
                return (current, false);
            }

            if (hovered != IntPtr.Zero && (this.hoverIsNewest || highlighted == IntPtr.Zero))
            {
                return (hovered, true);
            }

            var disabledRow = this.DisabledOptionRow();
            var worldChoice = disabledRow == IntPtr.Zero && highlighted == IntPtr.Zero && state == GameStateTypes.InGameState
                ? this.WorldChoice?.Invoke() ?? IntPtr.Zero
                : IntPtr.Zero;
            return disabledRow != IntPtr.Zero ? (disabledRow, false)
                : highlighted != IntPtr.Zero ? (highlighted, false)
                : worldChoice != IntPtr.Zero ? (worldChoice, false)
                : (this.noFocusList.Row(this.focusLayer), false);
        }

        private IntPtr ElementAt(IntPtr slot) =>
            this.reader.TryRead<IntPtr>(slot, out var element) && this.elements.IsElement(element) ? element : IntPtr.Zero;

        /// <summary>
        ///     Notes whether the hovered element moved after the controller did: the creation screen keeps a class info
        ///     panel hovered while the stick highlights the name field, and the stale hover must not win.
        /// </summary>
        private void TrackNewest(IntPtr current, IntPtr hovered, IntPtr highlighted)
        {
            if (current != this.seenCurrent || highlighted != this.seenHighlighted)
            {
                this.hoverIsNewest = false;
            }

            if (hovered != this.seenHovered)
            {
                this.hoverIsNewest = true;
            }

            (this.seenCurrent, this.seenHovered, this.seenHighlighted) = (current, hovered, highlighted);
        }
    }
}
