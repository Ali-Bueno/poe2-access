namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Row reading of <see cref="UiSemantics"/>: a focused row's cells said in drawing order.</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>An interactive control with this many texts under it is a row of cells, not a button and its caption.</summary>
        private const int MinButtonCells = 3;

        private const int RowCellDepth = 2;

        /// <summary>An achievement's goal lies five levels under its card (card > stack > frame > flow > text), its search depth 4.</summary>
        private const int DeepCardDepth = 4;

        /// <summary>The caption of a control, or every cell of a focused table row ("Maximum Life, 42").</summary>
        private string RowText(in UiElementReader.ElementInfo info) => this.RowText(info, out _, out _);

        /// <summary>
        ///     Same, with the length of its longest cell (a row of short cells is no paragraph, however long together) and
        ///     whether it is an interactive row of several cells.
        /// </summary>
        private string RowText(in UiElementReader.ElementInfo info, out int longestCell, out bool cellRow)
        {
            cellRow = false;
            if (info.HasFlagBit(GameLayout.Element.InteractiveFlagBit))
            {
                var caption = this.FindDescendantText(info, CaptionSearchDepth, null);
                if (this.InGame && caption.Length == 0)
                {
                    // A card whose texts sit one level deeper than a caption: the Sekhemas merchant's offers (picture | title and
                    // what it does | price) were said by their picture's file name ("Merchant Healing Flask", 2026-11-16).
                    var deeper = new RowWalk();
                    this.CollectTexts(info, 0, RowCellDepth, deeper);
                    if (deeper.Texts.Count is > 0 and <= MaxRowCells)
                    {
                        cellRow = deeper.Texts.Count > 1;
                        longestCell = deeper.Texts.Max(text => text.Text.Length);
                        return Announcements.Cells(deeper.Texts.Select(text => text.Text));
                    }
                }

                if (this.InGame && IsValueText(caption) && this.DeepCardText(info) is { Length: > 0 } deepCard)
                {
                    // A card whose nearest text is its counter: the achievements read "0/1" alone while the title and the goal lie
                    // four and five levels down ("El lobo rabioso | 0/1 | Completa el acto 1.", UI dump 2026-12-12).
                    cellRow = true;
                    longestCell = deepCard.Length;
                    return deepCard;
                }

                if (this.InGame && caption.Length > 0)
                {
                    // A choice drawn as a row of cells: the Instance Manager's "Enter the instance | Sao Paulo (BR) | Created:
                    // 12:28:45 | 18 minutes 34 seconds" said only its tooltip's "No players" (2026-11-08); all its texts, in screen order.
                    var rowCells = new RowWalk();
                    this.CollectTexts(info, 0, RowCellDepth, rowCells);
                    if (rowCells.Texts.Count is >= MinButtonCells and <= MaxRowCells)
                    {
                        cellRow = true;
                        longestCell = rowCells.Texts.Max(text => text.Text.Length);
                        // Under shown column headings the cells carry them, as a row the cursor does not act on does.
                        return this.HeadedCells(info, rowCells.TextAddresses, rowCells.Texts.Select(text => text.Text).ToList()) is { } headedRow
                            ? Announcements.Cells(headedRow)
                            : this.ScreenOrderText(info);
                    }
                }

                longestCell = caption.Length;
                return caption;
            }

            var walk = new RowWalk();
            this.CollectTexts(info, 0, RowCellDepth, walk);
            var sets = walk.Icons.Count > 0 ? WeaponSetRows.Pair(walk.Parents, walk.Indices, walk.Icons, walk.Texts.Select(text => text.Node)) : null;
            var cells = walk.Texts.Select(text => sets != null && sets.TryGetValue(text.Node, out var set) ? Announcements.WeaponSetValue(set, text.Text) : text.Text).ToList();
            if (this.InGame && cells.Count is > 1 and <= MaxHeadedRowCells && this.HeadedCells(info, walk.TextAddresses, cells) is { } headed)
            {
                longestCell = headed.Max(cell => cell.Length);
                return Announcements.Cells(headed); // a table row under shown column headings ("Players: 3, Time Left: 9 minutes")
            }

            if (cells.Count is > 0 and <= MaxRowCells)
            {
                longestCell = cells.Max(cell => cell.Length);
                return Announcements.Cells(cells);
            }

            var text = this.FindDescendantText(info, CaptionSearchDepth, null);
            longestCell = text.Length;
            return text;
        }

        /// <summary>
        ///     Every text of a card down to <see cref="DeepCardDepth"/> levels, top to bottom then left to right, when there are
        ///     two to <see cref="MaxRowCells"/> of them; empty otherwise.
        /// </summary>
        private string DeepCardText(in UiElementReader.ElementInfo card, int minTexts = 2)
        {
            var cells = new List<(float Y, float X, string Text)>();
            this.CollectPositionedTexts(card, 0, 0, DeepCardDepth, cells);
            var texts = cells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).Select(cell => cell.Text).Distinct().ToList();
            return texts.Count >= minTexts && texts.Count <= MaxRowCells ? Announcements.Cells(texts) : string.Empty;
        }

        private void CollectTexts(in UiElementReader.ElementInfo node, int nodeId, int depth, RowWalk walk)
        {
            if (depth < 0 || walk.Texts.Count > MaxHeadedRowCells)
            {
                return;
            }

            var children = this.elements.ReadChildren(node);
            for (var index = 0; index < children.Length; index++)
            {
                if (!this.elements.TryReadElement(children[index], out var child) || !child.IsVisibleFlag)
                {
                    continue;
                }

                var id = walk.Add(nodeId, index);
                if (this.elements.TryReadSpokenText(children[index], out var text) && text.Length > 0)
                {
                    walk.Texts.Add((id, this.WithUnitPicture(child, text)));
                    walk.TextAddresses.Add(children[index]);
                }
                else if (this.elements.ReadTextureKey(child) is { } key && WeaponSetRows.FromTextureKey(key) is { } set)
                {
                    walk.Icons.Add((id, set));
                }

                this.CollectTexts(child, id, depth - 1, walk);
            }
        }

        /// <summary>A number with a unit picture as its child ("30" and the spirit icon) said with the unit (<see cref="InlineIcons.WithPicture"/>).</summary>
        private string WithUnitPicture(in UiElementReader.ElementInfo holder, string text)
        {
            var pictures = this.elements.ReadChildren(holder);
            if (pictures.Length == 0 && this.InGame && BareNumber.IsMatch(text) && this.TrialCounterKind(holder.Address) == 0 &&
                this.WaterLabel?.Invoke() is { Length: > 0 } water)
            {
                // The water icon drawn before the number, its sibling: the Sekhemas merchant's price ("200 de Agua sagrada").
                return Announcements.AmountOf(text.Trim(), water);
            }

            if (pictures.Length is 0 or > 2)
            {
                return text;
            }

            foreach (var address in pictures)
            {
                if (this.elements.TryReadElement(address, out var picture) && picture.IsVisibleFlag && this.elements.ReadTextureKey(picture) is { } art &&
                    InlineIcons.WithPicture(text, art) is var said && said != text)
                {
                    return said;
                }
            }

            return text;
        }

        /// <summary>
        ///     The one number among a control's children said with the unit picture drawn beside it, a sibling or a sibling's child
        ///     ("10 suministros" for a Conquerors mission's requirement); empty for any other control.
        /// </summary>
        private string AmountBesideUnitPicture(in UiElementReader.ElementInfo control)
        {
            var (number, unit) = (string.Empty, string.Empty);
            foreach (var address in this.elements.ReadChildren(control))
            {
                if (!this.elements.TryReadElement(address, out var child) || !child.IsVisibleFlag)
                {
                    continue;
                }

                if (this.elements.TryReadText(address, out var text) && text.Trim().Length > 0)
                {
                    if (number.Length > 0 || !BareNumber.IsMatch(text.Trim()))
                    {
                        return string.Empty;
                    }

                    number = text.Trim();
                    continue;
                }

                var arts = new List<string>();
                this.CollectArt(child, 1, arts);
                if (arts.Select(InlineIcons.UnitWord).FirstOrDefault(word => word != null) is { } named)
                {
                    unit = named;
                }
            }

            return number.Length > 0 && unit.Length > 0 ? $"{number} {unit}" : string.Empty;
        }

        /// <summary>The one caption of the button an element without children is part of, its sibling; empty for any other element.</summary>
        private string ButtonCaptionBeside(in UiElementReader.ElementInfo part)
        {
            if (this.elements.ReadChildren(part).Length > 0 || !this.elements.TryReadElement(part.Raw.ParentPtr, out var button) ||
                !button.HasFlagBit(GameLayout.Element.InteractiveFlagBit))
            {
                return string.Empty;
            }

            var self = part.Address;
            var captions = this.elements.ReadChildren(button)
                .Where(address => address != self && this.elements.TryReadElement(address, out var sibling) && sibling.IsVisibleFlag)
                .Select(address => this.elements.TryReadSpokenText(address, out var text) ? text.Trim() : string.Empty)
                .Where(text => text.Length > 0)
                .ToList();
            return captions.Count == 1 ? captions[0] : string.Empty;
        }

        /// <summary>Whether another child of the element's parent shows any text (a count, a caption).</summary>
        private bool SiblingShowsText(in UiElementReader.ElementInfo info, bool interactiveOnly = false)
        {
            var self = info.Address;
            return this.elements.TryReadElement(info.Raw.ParentPtr, out var parent) &&
                   this.elements.ReadChildren(parent).Any(address => address != self && this.elements.TryReadElement(address, out var sibling) &&
                                                                     sibling.IsVisibleFlag && (!interactiveOnly || sibling.HasFlagBit(GameLayout.Element.InteractiveFlagBit)) &&
                                                                     this.RowText(sibling).Length > 0);
        }

        /// <summary>The Trial's sacred water in the client's language (the scanner's table), for a price drawn with its icon.</summary>
        public Func<string>? WaterLabel { get; set; }

        /// <summary>A row's texts in drawing order and the weapon-set icons among them, as a tree for <see cref="WeaponSetRows" />.</summary>
        private sealed class RowWalk
        {
            public List<int> Parents { get; } = new() { -1 };

            public List<int> Indices { get; } = new() { 0 };

            public List<(int Node, int Set)> Icons { get; } = new();

            public List<(int Node, string Text)> Texts { get; } = new();

            /// <summary>The element of each of <see cref="Texts"/>, in the same order (where it is drawn, for column headings).</summary>
            public List<IntPtr> TextAddresses { get; } = new();

            public int Add(int parent, int index)
            {
                this.Parents.Add(parent);
                this.Indices.Add(index);
                return this.Parents.Count - 1;
            }
        }
    }
}
