namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Linq;
    using GameReader.Plugin;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     A choice panel a world object opens on its own label (the Medallion's two bonuses): the game gives it no focus,
    ///     the checked box is the player's cursor, so that box stands in for the focus (docs/research/world-panels.md).
    /// </summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The layer of the objects' world labels (dump 2026-12-13: root child 15, the labels three levels under it).</summary>
        private const string WorldLabelsName = "world_ui_layer_parent";

        /// <summary>The layer is a child of the in-game layer container; one level more in case the container is the root above it.</summary>
        private const int WorldLabelsSearchDepth = 2;

        /// <summary>A world object's label is named by the object's file.</summary>
        private const string WorldLabelPrefix = "Metadata/";

        /// <summary>The caption of one legend entry under a panel ("Seleccionar" beside its glyph).</summary>
        private const string LegendLabelName = "entry_label";

        /// <summary>Layer → group → label holder → label (dump 2026-12-13).</summary>
        private const int WorldLabelDepth = 3;

        /// <summary>Label → panel frame → box, and how deep a legend entry's caption sits under the frame (4).</summary>
        private const int WorldPanelDepth = 4;

        private const int WorldScanNodes = 400;

        /// <summary>How often the labels are searched for a panel while nothing has the game's focus.</summary>
        private const int WorldScanMs = 300;

        /// <summary>A panel no reader takes, shown this long with nothing focused, is an interface fault.</summary>
        private const int UnreadPanelMs = 1500;

        private const int MinChoices = 2;

        private sealed record WorldPanel(IntPtr Label, IntPtr Frame, IntPtr[] Boxes, string[] Captions, string Context, string[] Legends);

        private WorldPanel? worldPanel;
        private long worldScanAt = long.MinValue / 2;
        private IntPtr worldLabels;
        private IntPtr worldLabelsUnder;
        private (string Label, long Since) unreadPanel;
        private string unreadSaid = string.Empty;

        /// <summary>The checked box of a world object's open choice panel, or zero; called while the game focuses nothing.</summary>
        public IntPtr WorldChoice()
        {
            if (!this.InGame)
            {
                return IntPtr.Zero;
            }

            if (this.worldPanel is { } shown && this.StillShown(shown))
            {
                return this.CheckedBox(shown);
            }

            this.worldPanel = null;
            var now = Environment.TickCount64;
            if (now - this.worldScanAt < WorldScanMs)
            {
                return IntPtr.Zero;
            }

            this.worldScanAt = now;
            this.worldPanel = this.FindWorldPanel(now);
            if (this.worldPanel is { } found)
            {
                this.ArtLog?.Invoke($"World choice panel: {found.Context}: {string.Join(" | ", found.Captions)}; legends {string.Join(", ", found.Legends)}");
                return this.CheckedBox(found);
            }

            return IntPtr.Zero;
        }

        /// <summary>The frame of the world object's choice panel shown now, or zero (the audit's panel when no other is open).</summary>
        public IntPtr ShownWorldPanel() => this.worldPanel is { } shown && this.StillShown(shown) ? shown.Frame : IntPtr.Zero;

        private AccessibleUiNode? DescribeWorldChoice(in UiElementReader.ElementInfo info)
        {
            if (this.worldPanel is not { } panel || Array.IndexOf(panel.Boxes, info.Address) is var at && at < 0)
            {
                return null;
            }

            return new AccessibleUiNode
            {
                Address = info.Address,
                Name = info.Name,
                Role = UiRole.ListItem,
                Text = panel.Captions[at].Length > 0 ? panel.Captions[at] : Announcements.ListPosition(at + 1, panel.Boxes.Length),
                Position = Announcements.ListPosition(at + 1, panel.Boxes.Length),
                ListItems = panel.Captions,
                Shortcuts = panel.Legends,
                IsVisible = this.elements.IsVisible(info),
                Context = panel.Context,
            };
        }

        private bool StillShown(WorldPanel panel) =>
            this.elements.TryReadElement(panel.Frame, out var frame) && this.elements.IsVisible(frame) && frame.Raw.ParentPtr == panel.Label;

        private IntPtr CheckedBox(WorldPanel panel) =>
            panel.Boxes.FirstOrDefault(box => this.elements.ReadCheckBoxState(box) == true) is var box && box != IntPtr.Zero ? box : panel.Boxes[0];

        private WorldPanel? FindWorldPanel(long now)
        {
            var unread = string.Empty;
            foreach (var label in this.WorldLabels())
            {
                foreach (var frameAddress in this.elements.ReadChildren(label))
                {
                    if (!this.elements.TryReadElement(frameAddress, out var frame) || !frame.IsVisibleFlag)
                    {
                        continue;
                    }

                    var (boxes, controls) = this.ChoiceBoxes(frame);
                    if (boxes.Count >= MinChoices)
                    {
                        this.unreadPanel = default;
                        return this.ReadWorldPanel(label, frame, boxes);
                    }

                    if (controls > 0 && unread.Length == 0)
                    {
                        unread = label.Name;
                        this.NoteUnreadPanel(label, frame, now);
                    }
                }
            }

            if (unread.Length == 0)
            {
                this.unreadPanel = default;
                this.unreadSaid = string.Empty;
            }

            return null;
        }

        /// <summary>The label roots under the world labels' layer, found by its name once per layer container.</summary>
        private List<UiElementReader.ElementInfo> WorldLabels()
        {
            var labels = new List<UiElementReader.ElementInfo>();
            if (this.worldLabelsUnder != this.LayerContainer)
            {
                this.worldLabelsUnder = this.LayerContainer;
                this.worldLabels = this.elements.FindNamed(this.LayerContainer, WorldLabelsName, WorldLabelsSearchDepth)?.Address ?? IntPtr.Zero;
            }

            if (!this.elements.TryReadElement(this.worldLabels, out var layer) || !layer.IsVisibleFlag || layer.Name != WorldLabelsName)
            {
                this.worldLabelsUnder = IntPtr.Zero; // rebuilt or gone: looked for again at the next scan
                return labels;
            }

            var queue = new Queue<(UiElementReader.ElementInfo Node, int Depth)>();
            queue.Enqueue((layer, 0));
            var budget = WorldScanNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (node, depth) = queue.Dequeue();
                if (node.Name.StartsWith(WorldLabelPrefix, StringComparison.Ordinal))
                {
                    labels.Add(node);
                    continue;
                }

                if (depth == WorldLabelDepth)
                {
                    continue;
                }

                foreach (var child in this.elements.ReadChildren(node))
                {
                    if (this.elements.TryReadElement(child, out var info) && info.IsVisibleFlag)
                    {
                        queue.Enqueue((info, depth + 1));
                    }
                }
            }

            return labels;
        }

        /// <summary>The panel's check boxes that share one parent (its choices), and how many controls of any kind it holds.</summary>
        private (List<UiElementReader.ElementInfo> Boxes, int Controls) ChoiceBoxes(in UiElementReader.ElementInfo frame)
        {
            var boxes = new List<UiElementReader.ElementInfo>();
            var controls = 0;
            foreach (var node in this.PanelNodes(frame))
            {
                var role = this.elements.DetectRoleBySound(node.Address);
                controls += role == UiRole.Unknown ? 0 : 1;
                if (role == UiRole.CheckBox)
                {
                    boxes.Add(node);
                }
            }

            var parent = boxes.GroupBy(box => box.Raw.ParentPtr).OrderByDescending(group => group.Count()).FirstOrDefault();
            return (parent?.ToList() ?? new List<UiElementReader.ElementInfo>(), controls);
        }

        private WorldPanel ReadWorldPanel(in UiElementReader.ElementInfo label, in UiElementReader.ElementInfo frame, List<UiElementReader.ElementInfo> found)
        {
            var boxAddresses = found.Select(box => box.Address).ToHashSet();
            var texts = new List<(IntPtr Address, string Text)>();
            var legends = new List<string>();
            foreach (var node in this.PanelNodes(frame, boxAddresses))
            {
                if (!this.elements.TryReadSpokenText(node.Address, out var text) || text.Length == 0)
                {
                    continue;
                }

                if (node.Name == LegendLabelName)
                {
                    legends.Add(Announcements.WithButton(text, this.LegendButton(node)));
                }
                else if (!this.IsUnderLegend(node, frame.Address))
                {
                    texts.Add((node.Address, text));
                }
            }

            var boxRects = found.Select(box => RectOf(box.Address)).ToList();
            var captions = WorldChoices.Captions(boxRects, texts.Select(text => RectOf(text.Address)).ToList());
            var order = WorldChoices.ReadingOrder(boxRects);
            var lines = WorldChoices.DifferenceFirst(order.Select(index => captions[index] >= 0 ? this.TextLines(texts[captions[index]].Address) : Array.Empty<string>()).ToList());
            var context = this.elements.TryReadSpokenText(label.Address, out var name) ? name : string.Empty;
            return new WorldPanel(
                label.Address,
                frame.Address,
                order.Select(index => found[index].Address).ToArray(),
                lines.Select(choice => Announcements.Flatten(string.Join('\n', choice))).ToArray(),
                context,
                legends.ToArray());
        }

        /// <summary>The panel's visible elements under its frame, breadth first, not entering <paramref name="skip"/> (the boxes' own art).</summary>
        private IEnumerable<UiElementReader.ElementInfo> PanelNodes(UiElementReader.ElementInfo frame, HashSet<IntPtr>? skip = null)
        {
            var queue = new Queue<(UiElementReader.ElementInfo Node, int Depth)>();
            queue.Enqueue((frame, 0));
            var budget = WorldScanNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (node, depth) = queue.Dequeue();
                if (depth > 0)
                {
                    yield return node;
                }

                if (depth == WorldPanelDepth || skip?.Contains(node.Address) == true)
                {
                    continue;
                }

                foreach (var child in this.elements.ReadChildren(node))
                {
                    if (this.elements.TryReadElement(child, out var info) && info.IsVisibleFlag)
                    {
                        queue.Enqueue((info, depth + 1));
                    }
                }
            }
        }

        /// <summary>A text block's lines as the game breaks them.</summary>
        private IReadOnlyList<string> TextLines(IntPtr address) =>
            this.elements.TryReadText(address, out var text) ? text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();

        /// <summary>The glyph drawn beside a legend's caption (its entry's icon).</summary>
        private string LegendButton(in UiElementReader.ElementInfo caption)
        {
            if (!this.elements.TryReadElement(caption.Raw.ParentPtr, out var entry))
            {
                return string.Empty;
            }

            foreach (var node in this.PanelNodes(entry))
            {
                if (this.GlyphOf(node) is { Length: > 0 } button)
                {
                    return button;
                }
            }

            return string.Empty;
        }

        /// <summary>Whether the text sits in a legend entry: a legend's caption's siblings are its glyph, not a choice's text.</summary>
        private bool IsUnderLegend(in UiElementReader.ElementInfo node, IntPtr frame)
        {
            foreach (var ancestor in this.elements.ReadAncestors(node, WorldPanelDepth))
            {
                if (ancestor.Address == frame)
                {
                    return false;
                }

                if (this.elements.ReadChildren(ancestor).Any(child => this.elements.TryReadElement(child, out var sibling) && sibling.Name == LegendLabelName))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A panel with controls on an object's label that no reader takes, kept once it stays shown with nothing focused.</summary>
        private void NoteUnreadPanel(in UiElementReader.ElementInfo label, in UiElementReader.ElementInfo frame, long now)
        {
            if (this.unreadPanel.Label != label.Name)
            {
                this.unreadPanel = (label.Name, now);
                return;
            }

            if (now - this.unreadPanel.Since < UnreadPanelMs)
            {
                return;
            }

            if (this.unreadSaid == label.Name && this.SpeakLabel != null)
            {
                return;
            }

            // The controls' frame is often only a currency row; the title and lines sit in a sibling frame under the label.
            var lines = this.PanelNodes(label).Where(node => this.elements.DetectRoleBySound(node.Address) == UiRole.Unknown)
                .Select(node => this.elements.TryReadSpokenText(node.Address, out var text) ? text : string.Empty).Where(text => text.Length > 0).ToList();
            var name = this.elements.TryReadSpokenText(label.Address, out var title) ? title : string.Empty;
            var line = WorldChoices.LabelLine(name, lines);
            if (line.Length > 0 && this.SpeakLabel != null)
            {
                this.unreadSaid = label.Name;
                this.SpeakLabel(line);
                return;
            }

            var labelAddress = label.Address;
            this.Findings?.Record(UnreadPanelKind, label.Name, string.Empty, string.Join(" | ", lines), () => this.Surroundings(labelAddress));
        }

        /// <summary>Said once when a world object's label panel (a strongbox's name and its guards) stays shown with nothing focused.</summary>
        public Action<string>? SpeakLabel { get; set; }

        /// <summary>The kind of a finding for a world object's panel nothing reads.</summary>
        public const string UnreadPanelKind = "UnreadObjectPanel";

        private static RectangleF RectOf(IntPtr address) =>
            PluginUiElementReflection.TryGetAbsoluteRect(address, out var position, out var size) ? new RectangleF(position.X, position.Y, size.X, size.Y) : RectangleF.Empty;
    }
}
