namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     Which slot of the UI manager holds the focused element, judged by watching the slots around it while the player
    ///     moves through a menu. A slot counts a move when the element it left turns up in a previous-focus slot, shown by
    ///     either of two facts: the slot a fixed step after it takes it (a panel closing), or the hovered slot after it takes
    ///     the new element with it while any other slot takes the old one (1.0, every move of the pad). A free cursor fills
    ///     the hovered slot alone, so that one is never taken for the focus (docs/compatibility.md).
    /// </summary>
    public sealed class FocusSlotCheck
    {
        /// <summary>Moves of the focus that must be seen before a slot is judged.</summary>
        public const int MovesToJudge = 3;

        /// <summary>The slots of one move change within this many looks of each other.</summary>
        private const int MoveLooks = 3;

        /// <summary>How far from where it was measured a slot is believed with no move seen yet.</summary>
        private const int RestRadius = 0x100;

        private readonly int measured;
        private readonly int lag;
        private readonly int hover;
        private readonly Dictionary<int, Slot> slots = new();
        private readonly Dictionary<int, HashSet<long>> led = new();
        private readonly Dictionary<int, int> moves = new();
        private readonly HashSet<long> seen = new();
        private int looks;

        /// <summary>Initializes a new instance of the <see cref="FocusSlotCheck"/> class.</summary>
        /// <param name="measured">the focus slot as it reads now.</param>
        /// <param name="lag">how far after the focus the slot sits that keeps its element when it is cleared.</param>
        /// <param name="hover">how far after the focus the hovered slot sits.</param>
        public FocusSlotCheck(int measured, int lag, int hover)
        {
            this.measured = measured;
            this.lag = lag;
            this.hover = hover;
        }

        /// <summary>Gets the judged focus slot; null until the player moved enough.</summary>
        public int? Judged { get; private set; }

        /// <summary>
        ///     Gets the slot to read from until one is judged, while the measured one has held nothing: the one that counted a
        ///     move, else the one whose hovered slot holds the same element; null for none. Nothing is settled by it.
        /// </summary>
        public int? Likely { get; private set; }

        /// <summary>One look at the slots: each offset with the element of this manager it holds (zero for none); the judged slot once known.</summary>
        public int? See(IReadOnlyDictionary<int, long> held)
        {
            if (this.Judged != null)
            {
                return this.Judged;
            }

            this.looks++;
            var changed = new List<(int Offset, long Element)>();
            foreach (var (offset, element) in held)
            {
                var slot = this.slots.GetValueOrDefault(offset);
                if (element == 0 || element == slot.Element)
                {
                    continue;
                }

                // What the slots hold at the first look was not moved to: it only becomes known.
                this.slots[offset] = new Slot(element, slot.Element, this.looks, this.looks > 1, false);
                changed.Add((offset, element));
            }

            this.CountCleared(changed);
            this.CountMoves();

            // The measured slot keeps its place once it moved; another takes it only while the measured one never did.
            var atMeasured = this.moves.GetValueOrDefault(this.measured);
            this.Judged = atMeasured >= MovesToJudge ? this.measured
                : atMeasured > 0 ? null
                : this.Best(MovesToJudge);
            this.Likely = this.slots.GetValueOrDefault(this.measured).Element != 0 ? null : this.Best(1) ?? this.AtRest(held);
            return this.Judged;
        }

        /// <summary>A slot whose element, new to the menu, a step after it takes next: that slot's focus was cleared.</summary>
        private void CountCleared(List<(int Offset, long Element)> changed)
        {
            foreach (var (offset, element) in changed)
            {
                if (this.looks > 1 && !this.seen.Contains(element))
                {
                    if (!this.led.TryGetValue(offset, out var elements))
                    {
                        this.led[offset] = elements = new HashSet<long>();
                    }

                    elements.Add(element);
                }

                if (this.led.TryGetValue(offset - this.lag, out var before) && before.Remove(element))
                {
                    this.Count(offset - this.lag);
                }
            }

            this.seen.UnionWith(changed.Select(slot => slot.Element));
        }

        /// <summary>A slot that took an element together with its hovered slot, while another slot took the element it left.</summary>
        private void CountMoves()
        {
            foreach (var (offset, slot) in this.slots.ToList())
            {
                if (slot.Counted || !this.IsRecent(slot) || slot.Left == 0 ||
                    !this.slots.TryGetValue(offset + this.hover, out var mirror) || !this.IsRecent(mirror) || mirror.Element != slot.Element)
                {
                    continue;
                }

                if (this.slots.Any(other => other.Key != offset && other.Key != offset + this.hover && this.IsRecent(other.Value) && other.Value.Element == slot.Left))
                {
                    this.slots[offset] = slot with { Counted = true };
                    this.Count(offset);
                }
            }
        }

        private bool IsRecent(in Slot slot) => slot.Moved && this.looks - slot.TakenAt < MoveLooks;

        private void Count(int offset) => this.moves[offset] = this.moves.GetValueOrDefault(offset) + 1;

        private int? Best(int least) =>
            this.moves.Where(move => move.Value >= least).OrderByDescending(move => move.Value)
                .ThenBy(move => Math.Abs(move.Key - this.measured)).Select(move => (int?)move.Key).FirstOrDefault();

        /// <summary>With the pad at rest the focus and the hovered slot hold the same element.</summary>
        private int? AtRest(IReadOnlyDictionary<int, long> held) =>
            held.Where(slot => slot.Value != 0 && Math.Abs(slot.Key - this.measured) <= RestRadius && held.GetValueOrDefault(slot.Key + this.hover) == slot.Value)
                .OrderBy(slot => Math.Abs(slot.Key - this.measured)).Select(slot => (int?)slot.Key).FirstOrDefault();

        /// <summary>What a slot holds (its last element), what it held before, and when it took it.</summary>
        private readonly record struct Slot(long Element, long Left, int TakenAt, bool Moved, bool Counted);
    }
}
