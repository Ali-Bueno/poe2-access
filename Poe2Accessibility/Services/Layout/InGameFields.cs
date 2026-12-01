namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The in-game screen parts the plugin reaches through the layer container's fields (GameLayout.InGameUi).</summary>
    public enum InGameField
    {
        Hud,
        MapOverlay,
        DeathScreen,
        InventoryPanel,
        Chat,
        Tutorial,
        Tip,
        SkillBar,
        BindDisplay,
    }

    /// <summary>
    ///     Finds each <see cref="InGameField"/> in the layer container (docs/compatibility.md): where it was measured
    ///     if the element there is what it must be — its name ("HUD", "death_screen"), or its shape (the inventory holds
    ///     "panels_parent", the chat a text field and a scroll bar) — else the nearest field that holds such an element.
    ///     The tutorial box has neither, so it follows the shift of the nearest field that was found. Layers are direct
    ///     children of the container; the child order changes between sessions, so it is never used.
    /// </summary>
    public sealed class InGameFields
    {
        /// <summary>How far from where it was measured a field is looked for, and the container bytes read to do it.</summary>
        private const int Radius = 0x800;

        private const int Step = 8;

        /// <summary>
        ///     Bytes of the container read when a field is not near where it was measured (<see cref="LayerSlots"/>): twice as
        ///     far as the farthest field measured (the objective box, 0xDD8) and more.
        /// </summary>
        private const int WideBytes = 0x2000;

        /// <summary>Elements of the container's tree looked at for the one a field must hold, and how deep (a field that is no child sits one level down).</summary>
        private const int MaxMarkedWalk = 600;

        /// <summary>A field not found is looked for again after this long (it may not exist yet).</summary>
        private const int RetryMs = 5000;

        /// <summary>A layer the game creates only while it shows (the tip) is looked for again this soon: it must be read when it appears.</summary>
        private const int TransientRetryMs = 400;

        /// <summary>Misses in a row before a field counts as lost (fields are empty for a moment while an area loads).</summary>
        private const int MissesToReport = 3;

        /// <summary>
        ///     A field found is trusted this long before its slot is read and its element checked again: the layers are asked
        ///     for every frame and the chat's check walks its children, which cost more than the frame's own work.
        /// </summary>
        private const int HoldsFreshMs = 100;

        private static readonly Dictionary<InGameField, Spec> Specs = new()
        {
            [InGameField.Hud] = new(GameLayout.InGameUi.HudLayerOffset, true, Named("HUD")),
            [InGameField.MapOverlay] = new(GameLayout.InGameUi.MapOverlayOffset, true, Named("map_overlay")),
            [InGameField.DeathScreen] = new(GameLayout.InGameUi.DeathScreenOffset, true, Named("death_screen")),
            [InGameField.InventoryPanel] = new(GameLayout.InGameUi.InventoryPanelOffset, true, (fields, info) => fields.HasChild(info, 1, GameLayout.InGameUi.PanelsParentName)),
            [InGameField.Chat] = new(GameLayout.InGameUi.ChatLayerOffset, true, (fields, info) => fields.HasChild(info, 2, "textField") && fields.HasChild(info, 2, "scrollbar")),
            [InGameField.Tutorial] = new(GameLayout.InGameUi.TutorialLayerOffset, true, null),
            [InGameField.Tip] = new(GameLayout.InGameUi.TipLayerOffset, true, null, true),
            [InGameField.SkillBar] = new(GameLayout.InGameUi.SkillBarOffset, false, Named(GameLayout.InGameUi.SkillBarName)),
            [InGameField.BindDisplay] = new(GameLayout.InGameUi.BindDisplayOffset, false, Named(GameLayout.InGameUi.BindDisplayName)),
        };

        private readonly HostMemoryReader reader;
        private readonly UiElementReader elements;
        private readonly CompatibilityReport report;
        private readonly Dictionary<InGameField, int> offsets = new();
        private readonly Dictionary<InGameField, long> missedAt = new();
        private readonly Dictionary<InGameField, int> misses = new();
        private readonly Dictionary<InGameField, (long At, IntPtr Element)> held = new();
        private readonly Dictionary<InGameField, LossWitnesses> absent = new();

        /// <summary>Whether the last search saw, in the element tree, the element its field must hold.</summary>
        private bool elementSeen;
        private IntPtr container;
        private (IntPtr Address, string Hash) heldArea;

        public InGameFields(HostMemoryReader reader, UiElementReader elements, CompatibilityReport report)
        {
            this.reader = reader;
            this.elements = elements;
            this.report = report;
        }

        /// <summary>The element of <paramref name="field"/> in <paramref name="layerContainer"/>, or zero when it cannot be found.</summary>
        public IntPtr Find(IntPtr layerContainer, InGameField field)
        {
            if (layerContainer == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            if (layerContainer != this.container)
            {
                // The offsets found stay: they belong to the game's code, not to this container. Misses count only
                // in a row: one empty read per area load added up to "inventory not found" on the third trip
                // through the camp's exit (2026-10-24).
                this.container = layerContainer;
                this.missedAt.Clear();
                this.misses.Clear();
                this.held.Clear();
            }

            // A new area can rebuild the container in place: what was held may be freed children.
            var area = GameReader.Core.States.InGameStateObject.CurrentAreaInstance;
            if (area.Address != this.heldArea.Address || area.AreaHash != this.heldArea.Hash)
            {
                this.heldArea = (area.Address, area.AreaHash);
                this.held.Clear();
            }

            var now = Environment.TickCount64;
            if (this.held.TryGetValue(field, out var fresh) && now - fresh.At < HoldsFreshMs)
            {
                return fresh.Element;
            }

            var spec = Specs[field];
            if (this.offsets.TryGetValue(field, out var known) && this.Holds(known, spec) is var element && element != IntPtr.Zero)
            {
                this.misses.Remove(field); // found again: a miss while an area loaded does not count toward a loss
                this.held[field] = (now, element);
                return element;
            }

            if (this.missedAt.TryGetValue(field, out var missed) && now - missed < (spec.Transient ? TransientRetryMs : RetryMs))
            {
                return IntPtr.Zero;
            }

            if (this.Locate(spec) is { } offset)
            {
                this.offsets[field] = offset;
                this.missedAt.Remove(field);
                this.misses.Remove(field);
                this.Absent(field).Clear();
                if (offset == spec.Expected)
                {
                    this.report.Found(Part(field));
                }
                else
                {
                    this.report.Moved(Part(field), spec.Expected, offset);
                }

                return this.Holds(offset, spec);
            }

            // Lost when the tree shows the element and no slot of the container holds it. With no such element under the
            // container the layer may only not exist now (the bind screen's display exists only once it was opened; it is
            // never said): then two areas must miss it, three times in a row each.
            this.missedAt[field] = now;
            this.misses[field] = this.misses.GetValueOrDefault(field) + 1;
            if (PartLoss.AfterMisses(field == InGameField.BindDisplay || spec.Transient, this.misses[field], MissesToReport, this.elementSeen,
                    () => this.heldArea.Hash.Length > 0 && this.Absent(field).Against(LossWitnesses.AreaKey(this.heldArea.Address.ToInt64(), this.heldArea.Hash))))
            {
                this.report.Missing(Part(field));
            }

            return IntPtr.Zero;
        }

        /// <summary>Player 2's skill bar in local co-op: at its measured distance from player 1's, named the same, another element.</summary>
        public IntPtr PartnerSkillBar(IntPtr layerContainer)
        {
            var first = this.Find(layerContainer, InGameField.SkillBar);
            if (first == IntPtr.Zero || !this.offsets.TryGetValue(InGameField.SkillBar, out var offset))
            {
                return IntPtr.Zero;
            }

            var partner = this.Holds(offset + GameLayout.InGameUi.PartnerSkillBarShift, Specs[InGameField.SkillBar]);
            return partner != first ? partner : IntPtr.Zero;
        }

        /// <summary>
        ///     Research (dev command "layout"): each field with a name or shape is looked for from a wrong place
        ///     (<see cref="LayoutProbe.SelfTestShift"/> away) and must be found where it is now.
        /// </summary>
        public string SelfTest(IntPtr layerContainer)
        {
            this.container = layerContainer;
            var lines = new List<string>();
            foreach (var (field, spec) in Specs)
            {
                if (spec.Mark == null || this.Locate(spec) is not { } now)
                {
                    continue;
                }

                // Another field holding the same element is as good: it is the element that is read.
                var found = this.Locate(spec with { Expected = now + LayoutProbe.SelfTestShift });
                var same = found is { } at && this.Holds(at, spec) == this.Holds(now, spec);
                lines.Add(LayoutProbe.SelfTestLine(Part(field), now, same ? now : found));
            }

            return string.Join("; ", lines);
        }

        /// <summary>A new game process (perhaps a patched one): every field is looked for again.</summary>
        public void Reset()
        {
            this.offsets.Clear();
            this.missedAt.Clear();
            this.misses.Clear();
            this.held.Clear();
            this.absent.Clear();
            this.container = IntPtr.Zero;
        }

        private static Func<InGameFields, UiElementReader.ElementInfo, bool> Named(string name) => (_, info) => info.Name == name;

        private static string Part(InGameField field) => field switch
        {
            InGameField.Hud => "HUD",
            InGameField.MapOverlay => "map overlay",
            InGameField.DeathScreen => "death screen",
            InGameField.InventoryPanel => "inventory panel",
            InGameField.Chat => "chat",
            InGameField.Tutorial => "objective box",
            InGameField.Tip => "tip box",
            InGameField.SkillBar => "skill bar",
            _ => "bind screen",
        };

        private LossWitnesses Absent(InGameField field)
        {
            if (!this.absent.TryGetValue(field, out var areas))
            {
                this.absent[field] = areas = new LossWitnesses();
            }

            return areas;
        }

        private int? Locate(Spec spec)
        {
            this.elementSeen = false;
            if (this.Holds(spec.Expected, spec) != IntPtr.Zero)
            {
                return spec.Expected;
            }

            if (spec.Mark == null)
            {
                // No name or shape to recognise it by: it moved with the nearest field that was found, or it is lost.
                var anchor = this.offsets.Where(pair => Specs[pair.Key].Mark != null)
                    .OrderBy(pair => Math.Abs(Specs[pair.Key].Expected - spec.Expected))
                    .Select(pair => (int?)(pair.Value - Specs[pair.Key].Expected))
                    .FirstOrDefault();
                return anchor is { } shift and not 0 && this.Holds(spec.Expected + shift, spec) != IntPtr.Zero ? spec.Expected + shift : null;
            }

            var start = Math.Max(0, spec.Expected - Radius);
            var slots = this.reader.ReadArray<IntPtr>(this.container + start, (2 * Radius) / IntPtr.Size);
            return OffsetSearch.First(spec.Expected, Radius, Step, offset =>
                (offset - start) / IntPtr.Size is var index && index < slots.Length && this.Fits(slots[index], spec), Step) ?? this.LocateFar(spec);
        }

        /// <summary>The field anywhere in the container: the slot that holds the element the tree shows to be the one it must hold.</summary>
        private int? LocateFar(Spec spec)
        {
            var marked = this.Marked(spec);
            this.elementSeen = marked.Count > 0;
            if (marked.Count == 0)
            {
                return null; // no such element under the container now: nothing says where its field is
            }

            for (var size = WideBytes; size >= 2 * Radius; size /= 2)
            {
                // Host reads are all or nothing: a container near the end of its page reads shorter.
                if (this.reader.ReadArray<long>(this.container, size / sizeof(long)) is { Length: > 0 } slots)
                {
                    return LayerSlots.Find(slots, marked, spec.Expected);
                }
            }

            return null;
        }

        /// <summary>The elements under the container that are what the field must hold: its children, and theirs for a field that is no child.</summary>
        private HashSet<long> Marked(Spec spec)
        {
            var marked = new HashSet<long>();
            if (!this.elements.TryReadElement(this.container, out var info))
            {
                return marked;
            }

            var walked = 0;
            foreach (var child in this.elements.ReadChildren(info))
            {
                if (++walked > MaxMarkedWalk)
                {
                    break;
                }

                if (this.Fits(child, spec))
                {
                    marked.Add(child.ToInt64());
                }

                if (spec.Child || !this.elements.TryReadElement(child, out var childInfo))
                {
                    continue;
                }

                foreach (var grandchild in this.elements.ReadChildren(childInfo))
                {
                    if (++walked > MaxMarkedWalk)
                    {
                        break;
                    }

                    if (this.Fits(grandchild, spec))
                    {
                        marked.Add(grandchild.ToInt64());
                    }
                }
            }

            return marked;
        }

        /// <summary>The element at <paramref name="offset"/> of the container when it is what the field must hold.</summary>
        private IntPtr Holds(int offset, Spec spec) =>
            this.reader.TryRead<IntPtr>(this.container + offset, out var element) && this.Fits(element, spec) ? element : IntPtr.Zero;

        private bool Fits(IntPtr element, Spec spec) =>
            element != IntPtr.Zero && this.reader.IsValidAddress(element) && this.elements.TryReadElement(element, out var info) &&
            (!spec.Child || info.Raw.ParentPtr == this.container) && (spec.Mark == null || spec.Mark(this, info));

        /// <summary>An element named <paramref name="name"/> within <paramref name="depth"/> levels under <paramref name="info"/>.</summary>
        private bool HasChild(UiElementReader.ElementInfo info, int depth, string name)
        {
            foreach (var child in this.elements.ReadChildren(info))
            {
                if (this.elements.TryReadElement(child, out var childInfo) &&
                    (childInfo.Name == name || (depth > 1 && this.HasChild(childInfo, depth - 1, name))))
                {
                    return true;
                }
            }

            return false;
        }

        private sealed record Spec(int Expected, bool Child, Func<InGameFields, UiElementReader.ElementInfo, bool>? Mark, bool Transient = false);
    }
}
