namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The HUD skill bar read on request (D2R skill bar readout) for <see cref="UiSemantics"/>.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The bind screen nests its bars a few levels deep; its glyph sits within a slot's grandparent.</summary>
        private const int BindSearchDepth = 12;

        private const int MaxBindNodes = 4000;

        private const int MaxGlyphNodes = 64;

        /// <summary>Binding index → spoken button and glyph file, and set index → set title, from the hidden bind screen.</summary>
        private (IntPtr Display, Dictionary<int, string> Buttons, Dictionary<int, string> Glyphs, string[] Titles)? bindTable;

        private bool skillBarLayoutLogged;

        /// <summary>One set of the bar in screen order: its title and each binding's button and what it fires ("" = empty).</summary>
        public sealed record SkillSet(string Title, IReadOnlyList<(string Button, string Bound)> Bindings);

        /// <summary>The bar's primary and secondary sets (player 2's in local co-op); empty when the in-game bar is not found.</summary>
        public List<SkillSet> ReadSkillBar(IntPtr layerContainer, bool partner = false)
        {
            var sets = new List<SkillSet>();
            if (this.SkillBarBindings(layerContainer, partner) is not var (bindings, table))
            {
                return sets;
            }

            for (var set = 0; set < 2; set++)
            {
                var inSet = bindings.Where(binding => binding.Index / GameLayout.SkillSlot.ButtonsPerSet == set)
                    .Select(binding => (table.Buttons[binding.Index], binding.Bound)).ToList();
                if (inSet.Count > 0)
                {
                    var title = table.Titles[set] is { Length: > 0 } shown ? shown : Announcements.SkillSetTitle(set);
                    sets.Add(new SkillSet(title, inSet));
                }
            }

            return sets;
        }

        /// <summary>
        ///     The player's own bar as bindings (index, glyph file, what it fires, whether a skill) and the bind screen's
        ///     secondary set title: what <see cref="HideoutModButton"/> finds the secondary set's button on. Null when the
        ///     bar is not read.
        /// </summary>
        public (IReadOnlyList<HideoutModButton.Binding> Bindings, string SecondaryTitle)? ModButtonBindings(IntPtr layerContainer) =>
            this.SkillBarBindings(layerContainer, false) is var (bindings, table)
                ? (bindings, table.Titles[1] ?? string.Empty)
                : null;

        /// <summary>Every binding with a known button in screen order, and the bind table that named them; null when the bar is not read.</summary>
        private (List<HideoutModButton.Binding> Bindings, (IntPtr Display, Dictionary<int, string> Buttons, Dictionary<int, string> Glyphs, string[] Titles) Table)? SkillBarBindings(
            IntPtr layerContainer, bool partner)
        {
            if (!(partner ? this.PartnerSkillBar(layerContainer, out var bar) : this.InGameElement(layerContainer, InGameField.SkillBar, out bar)))
            {
                return null;
            }

            if (this.SlotElements(bar) is not var (slotElements, slotClass))
            {
                // A patch that changes the frame layout empties the readout; say it once, not every press.
                if (!this.skillBarLayoutLogged)
                {
                    this.skillBarLayoutLogged = true;
                    this.TreeFields.Log?.Invoke("Skill bar: its frames are not laid out as expected (twelve frames of two same-class slots); the readout is empty");
                }

                return null;
            }

            var bindingAt = this.BindingOffset(slotElements);
            this.SkillDetailsShift(slotElements.SelectMany(slot => this.elements.TryReadElement(slot, out var info) ? this.elements.ReadChildren(info) : Array.Empty<IntPtr>()).ToList());
            var table = this.BindTable(layerContainer, slotClass, false);
            var bindings = new List<HideoutModButton.Binding>();
            foreach (var slotAddress in slotElements)
            {
                if (!this.elements.TryReadElement(slotAddress, out var slot) ||
                    !this.reader.TryRead<int>(slotAddress + bindingAt, out var index) ||
                    index < 0 || index >= 2 * GameLayout.SkillSlot.ButtonsPerSet)
                {
                    continue;
                }

                if (table != null && !table.Value.Buttons.ContainsKey(index))
                {
                    table = this.BindTable(layerContainer, slotClass, true); // rebuilt once (pad family changed)
                }

                if (table?.Buttons.GetValueOrDefault(index) is { Length: > 0 })
                {
                    var bound = this.BoundName(slot, out var skill);
                    bindings.Add(new HideoutModButton.Binding(index, table.Value.Glyphs.GetValueOrDefault(index) ?? string.Empty, bound, skill));
                }
            }

            return table is { } named ? (bindings, named) : null;
        }

        /// <summary>
        ///     The bar's slots and their class (a vtable, taken at run time): one slot per set in each of the twelve frames.
        ///     Alone the frames are children 1..12 of the bar; in local co-op each player's bar nests them in its first
        ///     child, a background before each frame's two slots (docs/research/local-coop.md).
        /// </summary>
        private (List<IntPtr> Slots, IntPtr SlotClass)? SlotElements(UiElementReader.ElementInfo bar)
        {
            var children = this.elements.ReadChildren(bar);
            var layouts = new List<IEnumerable<IntPtr>> { children.Skip(1) };
            if (children.Length > 0 && this.elements.TryReadElement(children[0], out var nested))
            {
                layouts.Add(this.elements.ReadChildren(nested));
            }

            foreach (var frames in layouts)
            {
                var slots = frames.Take(GameLayout.SkillSlot.ButtonsPerSet)
                    .SelectMany(frame => this.elements.TryReadElement(frame, out var info) ? this.elements.ReadChildren(info) : Array.Empty<IntPtr>())
                    .GroupBy(slot => this.reader.TryRead<IntPtr>(slot, out var type) ? type : IntPtr.Zero)
                    .FirstOrDefault(group => group.Key != IntPtr.Zero && group.Count() == 2 * GameLayout.SkillSlot.ButtonsPerSet);
                if (slots != null)
                {
                    return (slots.ToList(), slots.Key);
                }
            }

            return null;
        }

        /// <summary>What a slot fires: the skill's name, else the action's tooltip title, else its icon's name; "" when empty.</summary>
        private string BoundName(in UiElementReader.ElementInfo slot, out bool isSkill)
        {
            isSkill = false;
            if (this.SkillName(slot) is { Length: > 0 } skill)
            {
                isSkill = true;
                return skill;
            }

            // Actions (dodge, flasks, interact) carry no skill; their tooltip is built without a hover.
            if (this.TooltipLines(slot) is { Count: > 0 } tooltip)
            {
                return tooltip[0];
            }

            return this.elements.ReadTextureKey(slot) is { } key && key.Contains(SkillIconFolder, StringComparison.Ordinal)
                ? IconName(key)
                : string.Empty;
        }

        /// <summary>
        ///     The localized name of the skill on a slot, from its icon's ActiveSkillDetails through three dat rows,
        ///     each trusted only when its key names the expected table (skill tooltips stay empty until hovered).
        /// </summary>
        private string SkillName(in UiElementReader.ElementInfo slot)
        {
            var children = this.elements.ReadChildren(slot);
            var shift = this.SkillDetailsShift(children);
            foreach (var child in children)
            {
                if (child != IntPtr.Zero && this.SkillLevelRow(child, shift) is { } level &&
                    PlayerSkills.DisplayedName(this.reader, this.elements, level) is { Length: > 0 } text)
                {
                    return text;
                }
            }

            return string.Empty;
        }

        /// <summary>The binding index field, judged on the skill bar's slots: both sets' indices, each once.</summary>
        private int BindingOffset(IReadOnlyList<IntPtr> slots)
        {
            bool Distinct(int shift)
            {
                var seen = new HashSet<int>();
                return slots.All(slot => this.reader.TryRead<int>(slot + GameLayout.SkillSlot.BindingIndexOffset + shift, out var index) &&
                    index >= 0 && index < 2 * GameLayout.SkillSlot.ButtonsPerSet && seen.Add(index));
            }

            var shift = slots.Count >= GameLayout.SkillSlot.ButtonsPerSet
                ? this.elements.Controls?.Shift(ControlGroup.SkillBinding, slots[0], Distinct)
                : this.elements.Controls?.Current(ControlGroup.SkillBinding);
            return GameLayout.SkillSlot.BindingIndexOffset + (shift ?? 0);
        }

        /// <summary>
        ///     The skill details field of the slots' icons, judged on all of them at once (the whole bar when it is read):
        ///     it holds where one of them leads to a skill level row; empty slots and their other children prove nothing.
        /// </summary>
        private int SkillDetailsShift(IReadOnlyList<IntPtr> icons) => icons.Count == 0
            ? this.elements.Controls?.Current(ControlGroup.SkillDetails) ?? 0
            : this.elements.Controls?.Shift(ControlGroup.SkillDetails, icons[0], shift => icons.Any(icon => icon != IntPtr.Zero && this.SkillLevelRow(icon, shift) != null)) ?? 0;

        private IntPtr? SkillLevelRow(IntPtr icon, int shift) =>
            this.reader.TryRead<IntPtr>(icon + GameLayout.SkillSlot.SkillDetailsOffset + shift, out var details) && details != IntPtr.Zero
                ? this.DatRow(details + GameLayout.SkillSlot.LevelKeyOffset, GameLayout.SkillSlot.LevelTable)
                : null;

        /// <summary>The row of a dat foreign key (row, file), only when the file is the expected table.</summary>
        private IntPtr? DatRow(IntPtr key, string table) => DatKey.Row(this.reader, this.elements, key, table);

        /// <summary>
        ///     Each binding's button from the hidden bind screen: a slot element there (same class, same index) has its
        ///     button glyph within its grandparent, and its bar's first child holds the set's title. Cached per screen.
        /// </summary>
        private (IntPtr Display, Dictionary<int, string> Buttons, Dictionary<int, string> Glyphs, string[] Titles)? BindTable(IntPtr layerContainer, IntPtr slotClass, bool rebuild)
        {
            if (!this.InGameElement(layerContainer, InGameField.BindDisplay, out var display))
            {
                return null;
            }

            if (!rebuild && this.bindTable is { } cached && cached.Display == display.Address)
            {
                return cached;
            }

            var buttons = new Dictionary<int, string>();
            var glyphs = new Dictionary<int, string>();
            var titles = new string[2];
            var queue = new Queue<(UiElementReader.ElementInfo Node, int Depth)>();
            queue.Enqueue((display, 0));
            var budget = MaxBindNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (node, depth) = queue.Dequeue();
                foreach (var childAddress in this.elements.ReadChildren(node))
                {
                    if (!this.elements.TryReadElement(childAddress, out var child))
                    {
                        continue;
                    }

                    if (this.reader.TryRead<IntPtr>(childAddress, out var type) && type == slotClass)
                    {
                        this.ReadBindSlot(child, buttons, glyphs, titles);
                    }
                    else if (depth < BindSearchDepth)
                    {
                        queue.Enqueue((child, depth + 1));
                    }
                }
            }

            this.bindTable = (display.Address, buttons, glyphs, titles);
            return this.bindTable;
        }

        private void ReadBindSlot(in UiElementReader.ElementInfo slot, Dictionary<int, string> buttons, Dictionary<int, string> glyphs, string[] titles)
        {
            if (!this.reader.TryRead<int>(slot.Address + GameLayout.SkillSlot.BindingIndexOffset + (this.elements.Controls?.Current(ControlGroup.SkillBinding) ?? 0), out var index) ||
                index < 0 || index >= 2 * GameLayout.SkillSlot.ButtonsPerSet ||
                !this.elements.TryReadElement(slot.Raw.ParentPtr, out var parent) ||
                !this.elements.TryReadElement(parent.Raw.ParentPtr, out var frame))
            {
                return;
            }

            var stack = new Stack<UiElementReader.ElementInfo>();
            stack.Push(frame);
            var budget = MaxGlyphNodes;
            while (stack.Count > 0 && budget-- > 0)
            {
                var node = stack.Pop();
                if (this.elements.ReadTextureKey(node) is { } key && ControllerGlyphs.FromTextureKey(key) is { Length: > 0 } glyph)
                {
                    buttons[index] = glyph;
                    glyphs[index] = ControllerGlyphs.GlyphFile(key) ?? string.Empty;
                    break;
                }

                foreach (var childAddress in this.elements.ReadChildren(node))
                {
                    if (this.elements.TryReadElement(childAddress, out var child))
                    {
                        stack.Push(child);
                    }
                }
            }

            var set = index / GameLayout.SkillSlot.ButtonsPerSet;
            if (string.IsNullOrEmpty(titles[set]) && this.elements.TryReadElement(frame.Raw.ParentPtr, out var bar) &&
                this.elements.ReadChildren(bar).FirstOrDefault() is var titleAddress && titleAddress != IntPtr.Zero &&
                this.elements.TryReadElement(titleAddress, out var title))
            {
                titles[set] = this.FindDescendantText(title, CaptionSearchDepth, null);
            }
        }

        /// <summary>An in-game element the layer container points to by field, trusted only by its control name.</summary>
        /// <summary>The in-game layers by what they hold (set by the plugin).</summary>
        public InGameFields? Fields { get; set; }

        private bool PartnerSkillBar(IntPtr layerContainer, out UiElementReader.ElementInfo info)
        {
            info = default;
            return this.Fields?.PartnerSkillBar(layerContainer) is { } address && address != IntPtr.Zero && this.elements.TryReadElement(address, out info);
        }

        private bool InGameElement(IntPtr layerContainer, InGameField field, out UiElementReader.ElementInfo info)
        {
            info = default;
            return this.Fields?.Find(layerContainer, field) is { } address && address != IntPtr.Zero && this.elements.TryReadElement(address, out info);
        }
    }
}
