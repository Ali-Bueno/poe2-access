namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>The Conquerors' hire box and the mission map's tooltips for <see cref="UiSemantics"/> (docs/research/conquerors-league.md, "Recruiting and the map's pins").</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The hire box and its parts: control names read from the UI dump of 2026-12-13.</summary>
        private const string HireModalName = "conquerors_hire_mission_modal";

        private const string HireStackName = "main_stack";
        private const string HireFrameName = "unit_hiring_frame";

        /// <summary>
        ///     How far below the box its texts lie and how many elements one reading visits: the power and cost labels are
        ///     twelve levels down (modal, four frames, the troop's frame, `main_stack`, `root_container`, `stats_bounds_container`,
        ///     `stat_descriptions_stack`, the row, the label; dump 2026-12-14). Ten missed both, so the opening line had neither.
        /// </summary>
        private const int HireDepth = 14;

        private const int HireNodes = 200;

        /// <summary>How far above a control the box is looked for, and how deep it is looked for from a layer.</summary>
        private const int HireHops = 12;

        private const int HireSearchDepth = 6;

        /// <summary>At most this many shown elements are looked at for the hire box per poll.</summary>
        private const int HireSearchNodes = 400;

        private IntPtr hireModal;

        /// <summary>The hire box shown in a layer, read now; null when none is shown.</summary>
        public HireWindow? HireWindowIn(IntPtr layer)
        {
            if (!this.hireModal.Equals(IntPtr.Zero) && !(this.elements.TryReadElement(this.hireModal, out var known) && known.Name == HireModalName && known.IsVisibleFlag))
            {
                this.hireModal = IntPtr.Zero;
            }

            if (this.hireModal == IntPtr.Zero && this.VisibleNamed(layer, HireModalName, HireSearchDepth) is { } found)
            {
                this.hireModal = found;
            }

            return this.hireModal == IntPtr.Zero ? null : this.ReadHire(this.hireModal);
        }

        /// <summary>
        ///     A shown element of that name under a layer, breadth first through shown elements only and at most
        ///     <see cref="HireSearchNodes"/> of them: this runs every 300 ms on whatever panel is open, the passive tree's and the
        ///     stash's included.
        /// </summary>
        private IntPtr? VisibleNamed(IntPtr root, string name, int maxDepth)
        {
            var queue = new Queue<(IntPtr Address, int Depth)>();
            queue.Enqueue((root, 0));
            var budget = HireSearchNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (address, depth) = queue.Dequeue();
                if (!this.elements.TryReadElement(address, out var info) || !info.IsVisibleFlag)
                {
                    continue;
                }

                if (info.Name == name)
                {
                    return address;
                }

                if (depth < maxDepth)
                {
                    foreach (var child in this.elements.ReadChildren(info))
                    {
                        queue.Enqueue((child, depth + 1));
                    }
                }
            }

            return null;
        }

        private HireWindow? ReadHire(IntPtr modal)
        {
            if (!this.elements.TryReadElement(modal, out var root))
            {
                return null;
            }

            var texts = new List<HireText>();
            var pending = new Stack<(IntPtr Address, HirePart Part, bool Cost, int Depth)>();
            pending.Push((modal, HirePart.Title, false, 0));
            var visited = 0;
            while (pending.Count > 0 && visited++ < HireNodes)
            {
                var (address, part, cost, depth) = pending.Pop();
                if (!this.elements.TryReadElement(address, out var info) || !info.IsVisibleFlag)
                {
                    continue;
                }

                var (inPart, inCost) = (part, cost);
                if (info.Name == HireStackName)
                {
                    inPart = HirePart.Troop;
                }
                else if (info.Name == HireFrameName)
                {
                    // Both frames share the name and both may lie in the troop's stack (2026-12-14): the amount's holds the field.
                    (inPart, inCost) = this.HoldsTextInput(address, HireFieldHops) ? (HirePart.Amount, false) : (part, part == HirePart.Troop);
                }

                if (address != modal && this.elements.TryReadSpokenText(address, out var text) && text.Trim().Length > 0 &&
                    !(texts.Count > 0 && texts[^1].Text == text && texts[^1].Part == inPart))
                {
                    texts.Add(new HireText(text, inPart, inCost));
                }

                if (depth < HireDepth)
                {
                    var children = this.elements.ReadChildren(info);
                    for (var i = children.Length - 1; i >= 0; i--)
                    {
                        pending.Push((children[i], inPart, inCost, depth + 1));
                    }
                }
            }

            return HireWindow.From(texts);
        }

        /// <summary>The box's opening line as the panel's title of what lies in it, empty for a control outside it.</summary>
        /// <remarks>
        ///     The box found above the focus is kept for <see cref="HireWindowIn"/>: its search from the layer, bounded for the
        ///     big panels, ran out among the map's pins before reaching it, so the offer was never said (2026-12-14).
        /// </remarks>
        private string HireTitle(IEnumerable<UiElementReader.ElementInfo> chain)
        {
            if (chain.FirstOrDefault(ancestor => ancestor.Name == HireModalName) is not { Address: not 0 } modal || this.ReadHire(modal.Address) is not { } window)
            {
                return string.Empty;
            }

            this.hireModal = modal.Address;
            return window.Intro;
        }

        /// <summary>A button of the hire box by its place around the amount field, empty for any other control.</summary>
        private string HireButtonName(in UiElementReader.ElementInfo info)
        {
            if (!this.elements.TryReadElement(info.Raw.ParentPtr, out var frame) || frame.Name != HireFrameName)
            {
                return string.Empty;
            }

            var children = this.elements.ReadChildren(frame);
            var field = Array.FindIndex(children, child => this.HoldsTextInput(child, HireFieldHops));
            var here = Array.IndexOf(children, info.Address);
            return field < 0 || here < 0 ? string.Empty : Announcements.HireButton(here - field) ?? string.Empty;
        }

        /// <summary>
        ///     Whether a text field is the hire box's amount: the input lies two frames below `unit_hiring_frame` (the focus
        ///     was not the frame's child on 2026-12-14, so the field went unnamed).
        /// </summary>
        private bool IsHireField(in UiElementReader.ElementInfo info) =>
            info.Name == HireFrameName || this.elements.ReadAncestors(info, HireFieldHops).Any(ancestor => ancestor.Name == HireFrameName);

        private const int HireFieldHops = 3;

        /// <summary>Whether an element is or holds a text input within some levels: the amount's input lies two frames below its slot.</summary>
        private bool HoldsTextInput(IntPtr address, int depth)
        {
            if (!this.elements.TryReadElement(address, out var each))
            {
                return false;
            }

            return each.HasFlagBit(GameLayout.Element.TextInputFlagBit) || (depth > 0 && this.elements.ReadChildren(each).Any(child => this.HoldsTextInput(child, depth - 1)));
        }

        private const string ArmyStripName = "conquerors_unit_comp_w_manage_button";

        /// <summary>
        ///     The army strip's picture-less button, named by its frame: the general's tall card left of the troop counts, the
        ///     one the map's legend calls "Gestionar ejército" (it plays `CoWSquadButtonDown.ogg`; dump 2026-12-14). Empty for any
        ///     other control.
        /// </summary>
        private string ArmyStripButtonName(in UiElementReader.ElementInfo info) =>
            this.elements.TryReadElement(info.Raw.ParentPtr, out var frame) && frame.Name == ArmyStripName ? Announcements.ManageArmyButton : string.Empty;

        /// <summary>
        ///     The face each text of a map pin's tooltip is drawn in, empty when they are not on the world map: the title is the
        ///     one in a face of its own (<see cref="MissionPinLine.TitleByFont"/>).
        /// </summary>
        public IReadOnlyList<string> MapTooltipFonts(IReadOnlyList<ScreenText> texts)
        {
            if (texts.Count == 0 || !this.elements.TryReadElement(texts[0].Address, out var first) ||
                !this.elements.ReadAncestors(first, MapTextHops).Any(ancestor => ancestor.Name == WorldScreenName))
            {
                return Array.Empty<string>();
            }

            return texts.Select(text => this.elements.ReadWStringStructAt(text.Address + GameLayout.Element.FontOffset)?.Trim() ?? string.Empty).ToList();
        }
    }
}
