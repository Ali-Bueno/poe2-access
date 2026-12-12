namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Models;

    /// <summary>Highlight markers and option rows of <see cref="FocusTracker"/>: finding the highlighted control, the disabled option row and the markers that show the cursor.</summary>
    public sealed partial class FocusTracker
    {
        /// <summary>The holder of the options sections <paramref name="element"/> sits in (row → list → page → section → holder), or zero.</summary>
        private IntPtr OptionSectionsOf(IntPtr element)
        {
            if (!this.elements.TryReadElement(element, out var info))
            {
                return IntPtr.Zero;
            }

            var chain = this.elements.ReadAncestors(info, OptionRowHops + 4);
            chain.Insert(0, info);
            for (var hop = 0; hop <= OptionRowHops && hop + 4 < chain.Count; hop++)
            {
                var rows = this.elements.ReadChildren(chain[hop + 1]);
                var row = Array.IndexOf(rows, chain[hop].Address);
                if (rows.Length >= MinOptionRows && row >= 0)
                {
                    // The first list on the way up is the options list or none.
                    return this.elements.IsSectionRow(chain[hop + 3].Address, row) ? chain[hop + 4].Address : IntPtr.Zero;
                }
            }

            return IntPtr.Zero;
        }

        /// <summary>
        ///     The control of the options row the active section highlights when the game focuses nothing, if that control is
        ///     disabled ("Resolución de la ventana" while the mode is windowed full screen); zero otherwise.
        /// </summary>
        private IntPtr DisabledOptionRow()
        {
            if (this.optionSections == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            if (!this.elements.TryReadElement(this.optionSections, out var holder) || !this.elements.IsVisible(holder))
            {
                this.optionSections = IntPtr.Zero; // the options page closed or another tab shows
                return IntPtr.Zero;
            }

            foreach (var section in this.elements.ReadChildren(holder))
            {
                if (this.elements.ReadSectionRow(section) is { } row && this.elements.TryReadElement(section, out var sectionInfo))
                {
                    var rows = this.SectionRows(sectionInfo);
                    return row < rows.Length ? this.DisabledControlIn(rows[row]) : IntPtr.Zero;
                }
            }

            return IntPtr.Zero;
        }

        /// <summary>A section's rows: its grandchild with the most children (heading and list sit in a page).</summary>
        private IntPtr[] SectionRows(in UiElementReader.ElementInfo section)
        {
            var rows = Array.Empty<IntPtr>();
            foreach (var page in this.elements.ReadChildren(section))
            {
                if (!this.elements.TryReadElement(page, out var pageInfo))
                {
                    continue;
                }

                foreach (var list in this.elements.ReadChildren(pageInfo))
                {
                    if (this.elements.TryReadElement(list, out var listInfo) && this.elements.ReadChildren(listInfo) is { } children && children.Length > rows.Length)
                    {
                        rows = children;
                    }
                }
            }

            return rows;
        }

        /// <summary>The row's control (its first interactive descendant) when the game has it disabled, else zero.</summary>
        private IntPtr DisabledControlIn(IntPtr row)
        {
            var queue = new System.Collections.Generic.Queue<(IntPtr Address, int Depth)>();
            queue.Enqueue((row, 0));
            while (queue.Count > 0)
            {
                var (address, depth) = queue.Dequeue();
                if (!this.elements.TryReadElement(address, out var info))
                {
                    continue;
                }

                if (info.HasFlagBit(GameLayout.Element.InteractiveFlagBit))
                {
                    return FlagBits.EnabledTrusted && !info.HasFlagBit(GameLayout.Element.EnabledFlagBit) ? address : IntPtr.Zero;
                }

                if (depth < OptionRowHops)
                {
                    foreach (var child in this.elements.ReadChildren(info))
                    {
                        queue.Enqueue((child, depth + 1));
                    }
                }
            }

            return IntPtr.Zero;
        }

        /// <summary>
        ///     The parent of a visible highlight marker under <paramref name="root"/>, or zero. The markers are searched again
        ///     when none shows (a screen still building, a shop page whose entries are made as it scrolls).
        /// </summary>
        private IntPtr HighlightedControl(IntPtr root)
        {
            if (root == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            if (this.markersRoot != root)
            {
                this.markersRoot = root;
                this.markers = this.FindMarkers(root);
                this.sinceMarkerScan.Restart();
                this.inGameRescanMs = InGameMarkerRescanMs;
            }

            // A pre-game screen is searched again only while it has no marker at all; the shop whenever none shows, since
            // it rebuilds its entries.
            var found = this.VisibleMarkerParent();
            var stale = root == this.CurrentRoot ? this.markers.Count == 0 : found == IntPtr.Zero;
            if (stale && this.sinceMarkerScan.ElapsedMilliseconds >= this.RescanMs(root))
            {
                this.markers = this.FindMarkers(root);
                this.sinceMarkerScan.Restart();
                found = this.VisibleMarkerParent();
                this.inGameRescanMs = found == IntPtr.Zero ? Math.Min(this.inGameRescanMs * 2, InGameMarkerRescanMaxMs) : InGameMarkerRescanMs;
            }

            return found;
        }

        /// <summary>Pre-game screens rarely change; an in-game page rebuilds its entries as it scrolls and switches tabs.</summary>
        private long RescanMs(IntPtr root) => root == this.CurrentRoot ? MarkerRescanMs : this.inGameRescanMs;

        /// <summary>
        ///     The first shown marker's control; while two show (an opened pack series fades the old pack's hover out as the new
        ///     one's comes in, which kept the old pack for 600 ms and said it again, 2026-12-12), the focus's sibling that is not
        ///     the focus. A marker shown elsewhere at the same time (a tab bar's) never takes the focus from the list.
        /// </summary>
        private IntPtr VisibleMarkerParent()
        {
            var (first, list) = (IntPtr.Zero, IntPtr.Zero);
            for (var index = 0; index < this.markers.Count; index++)
            {
                var (marker, frame) = this.markers[index];
                if (!this.elements.TryReadElement(marker, out var info))
                {
                    this.markers.RemoveAt(index--); // gone with its screen
                    continue;
                }

                if (info.IsVisibleFlag && info.Raw.ParentPtr != IntPtr.Zero &&
                    this.elements.TryReadElement(info.Raw.ParentPtr, out var parent) && this.elements.IsVisible(parent))
                {
                    if (this.IsMarker(marker, info, frame))
                    {
                        if (first == IntPtr.Zero)
                        {
                            first = info.Raw.ParentPtr;
                            list = first == this.lastFocused ? parent.Raw.ParentPtr : IntPtr.Zero;
                            if (list == IntPtr.Zero)
                            {
                                return first; // not the focus: taken as before
                            }
                        }
                        else if (info.Raw.ParentPtr != first && parent.Raw.ParentPtr == list)
                        {
                            return info.Raw.ParentPtr; // the focus's marker still fading out beside the new one
                        }

                        continue;
                    }

                    // An address is a marker only while the element there still is one: a rebuilt screen gives it to another.
                    this.markers.RemoveAt(index--);
                }
            }

            return first;
        }

        /// <summary>Whether the element is still what it was found as: a highlight child by its name, or a shop card's frame (unnamed, its card's last child).</summary>
        private bool IsMarker(IntPtr address, in UiElementReader.ElementInfo info, bool frame) =>
            !frame ? this.IsNamedMarker(info)
            : info.Name.Length == 0 && this.elements.TryReadElement(info.Raw.ParentPtr, out var card) && this.elements.ReadChildren(card) is { Length: > 1 } children && children[^1] == address;

        /// <summary>
        ///     The frame of a card whose caption is <paramref name="caption"/> ("name_label"): the card's last child, unnamed
        ///     (UI dump 2026-10-29); zero for another card.
        /// </summary>
        private IntPtr CardFrame(in UiElementReader.ElementInfo caption)
        {
            if (caption.Raw.ParentPtr == IntPtr.Zero || !this.elements.TryReadElement(caption.Raw.ParentPtr, out var card))
            {
                return IntPtr.Zero;
            }

            var children = this.elements.ReadChildren(card);
            return children.Length > 1 && this.elements.TryReadElement(children[^1], out var last) && last.Name.Length == 0 ? children[^1] : IntPtr.Zero;
        }

        /// <summary>
        ///     A highlight child by its name, or the guild tab's "select" beside its "hover": both are shown on the chosen tile
        ///     only (UI dumps 2026-12-12), so a lone "select" elsewhere is not taken for a cursor.
        /// </summary>
        private bool IsNamedMarker(in UiElementReader.ElementInfo info)
        {
            if (Array.IndexOf(HighlightMarkers, info.Name) >= 0 || info.Name == GameLayout.InGameUi.ShopPackHoverMarker)
            {
                return true; // the packs of an opened series show their hover picture on the chosen pack only
            }

            if (info.Name != GameLayout.InGameUi.ShopTileSelectMarker || !this.elements.TryReadElement(info.Raw.ParentPtr, out var tile))
            {
                return false;
            }

            foreach (var sibling in this.elements.ReadChildren(tile))
            {
                if (this.elements.TryReadElement(sibling, out var other) && other.Name == GameLayout.InGameUi.ShopTileHoverMarker)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     The shop's Points tab: its list (the page's child with the most children) holds unnamed cards whose last child,
        ///     unnamed, is the frame shown on the chosen card only (UI dump 2026-12-12).
        /// </summary>
        private void AddPointsCardFrames(in UiElementReader.ElementInfo page, System.Collections.Generic.List<(IntPtr Address, bool Frame)> found)
        {
            var cards = Array.Empty<IntPtr>();
            foreach (var child in this.elements.ReadChildren(page))
            {
                if (this.elements.TryReadElement(child, out var list) && this.elements.ReadChildren(list) is { } children && children.Length > cards.Length)
                {
                    cards = children;
                }
            }

            foreach (var card in cards)
            {
                if (this.elements.TryReadElement(card, out var cardInfo) && this.elements.ReadChildren(cardInfo) is { Length: > 1 } parts &&
                    this.elements.TryReadElement(parts[^1], out var frame) && frame.Name.Length == 0 && !found.Contains((parts[^1], true)))
                {
                    found.Add((parts[^1], true));
                }
            }
        }

        private System.Collections.Generic.List<(IntPtr Address, bool Frame)> FindMarkers(IntPtr root)
        {
            var found = new System.Collections.Generic.List<(IntPtr Address, bool Frame)>();
            var queue = new System.Collections.Generic.Queue<IntPtr>();
            var seen = new System.Collections.Generic.HashSet<IntPtr>();
            queue.Enqueue(root);
            while (queue.Count > 0 && seen.Count < MaxMarkerScan)
            {
                var address = queue.Dequeue();
                if (!seen.Add(address) || !this.elements.TryReadElement(address, out var info))
                {
                    continue;
                }

                if (this.IsNamedMarker(info))
                {
                    found.Add((address, false));
                }

                if (root != this.CurrentRoot && info.Name == GameLayout.InGameUi.ShopPointsPageName)
                {
                    this.AddPointsCardFrames(info, found);
                }

                if (root != this.CurrentRoot && info.Name == GameLayout.InGameUi.ShopEntryNameLabel && this.CardFrame(info) is var frame &&
                    frame != IntPtr.Zero && !found.Contains((frame, true)))
                {
                    found.Add((frame, true)); // the shop's offer cards: an unnamed frame, last, shown on the chosen one
                }

                foreach (var child in this.elements.ReadChildren(info))
                {
                    queue.Enqueue(child);
                }
            }

            return found;
        }
    }
}
