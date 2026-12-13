namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     Says what a stash's or a merchant's search field lights ("Resaltar objetos"): the game dims the rest, which only
    ///     eyes can tell (docs/research/ui-layers.md, search highlight).
    /// </summary>
    public sealed class SearchHighlightWatch
    {
        private const long PollMs = 300;

        /// <summary>Grids kept in view at once: a stash page and the inventory beside it, with room for a merchant's.</summary>
        private const int MaxGrids = 4;

        /// <summary>How far a field's grid is looked for: up to the window that holds both, then down to the page shown.</summary>
        private const int MaxClimb = 6;
        private const int MaxDepth = 8;
        private const int MaxNodes = 2000;

        /// <summary>How far down a window its tabs' pages are looked for (LB/RB with the cursor in the inventory beside it).</summary>
        private const int MaxPagesDepth = 12;

        private readonly UiElementReader elements;
        private readonly InventoryReader inventory;
        private readonly Action<string> speak;
        private readonly SearchHighlightNews news = new();
        private readonly List<IntPtr> grids = new();

        /// <summary>The kept grids seen with a search on them: only one of these reading none is a search cleared.</summary>
        private readonly HashSet<IntPtr> searchedGrids = new();
        private IntPtr searchedFrom;
        private long lastPoll;

        public SearchHighlightWatch(UiElementReader elements, InventoryReader inventory, Action<string> speak)
        {
            this.elements = elements;
            this.inventory = inventory;
            this.speak = speak;
        }

        /// <summary>Per frame in game, with the focused control (null: none).</summary>
        public void Tick(AccessibleUiNode? focus)
        {
            var now = Environment.TickCount64;
            if (now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            if (focus is { Role: UiRole.GridCell })
            {
                this.Keep(new[] { focus.Address });
            }

            if (focus is { Role: UiRole.TextField } && focus.Address != this.searchedFrom)
            {
                // The cursor may never have been in the grid the field searches (it opens on the inventory's side).
                this.searchedFrom = focus.Address;
                this.Keep(this.GridsBeside(focus.Address));
            }

            // A page turned (another tab of the stash or the merchant): the grid shown in its place is the searched one now.
            var hidden = this.grids.Where(grid => !this.elements.TryReadElement(grid, out var info) || !this.elements.IsVisible(info)).ToList();
            this.grids.RemoveAll(hidden.Contains);
            foreach (var grid in hidden)
            {
                this.Keep(this.GridsBeside(grid));
            }

            this.searchedGrids.IntersectWith(this.grids);
            if (this.grids.Count == 0)
            {
                this.news.Forget();
                this.searchedFrom = IntPtr.Zero;
                return;
            }

            if (focus is { Role: UiRole.TextField })
            {
                return; // while the search is typed its echo is what is heard
            }


            var searching = false;
            var matches = new List<(string Name, int Column, int Row)>();
            foreach (var grid in this.grids)
            {
                foreach (var (item, column, row) in this.inventory.ItemsOf(grid))
                {
                    var highlight = this.inventory.HighlightOf(item);
                    if (highlight != ItemHighlight.None)
                    {
                        searching = true;
                        this.searchedGrids.Add(grid);
                    }

                    if (highlight == ItemHighlight.Match)
                    {
                        matches.Add((this.inventory.DescribeItem(item) ?? Announcements.UnknownItem, column, row));
                    }
                }
            }

            if (!searching && !this.grids.Any(this.searchedGrids.Contains))
            {
                // The searched panel closed and the inventory beside it is all that is left in view: its search was not
                // cleared (it is still in the field when the merchant is opened again), so nothing is said of it. Said
                // "Search cleared" on leaving two merchants with their searches typed (2026-12-13).
                this.news.Forget();
                return;
            }

            // Where the matches lie, by grid: a name filled in from the tooltip once the cursor passed over the item
            // ("Sanctuary Sword", then "Chilled Sanctuary Sword of the Lynx") is the same match, not news.
            var place = string.Join(",", this.grids.Select(grid => grid.ToInt64()).Order());
            if (this.news.Line(searching ? matches : null, place) is { } line)
            {
                this.speak(line);
            }
        }

        /// <summary>
        ///     How many items the search lights on the tab shown where <paramref name="from"/> is (a grid of its page, or the
        ///     window holding the pages), read now, and whether every item there was searched (Whole), so the count is the
        ///     tab's. The game searches a tab only once it is drawn, then keeps its verdict (a merchant's tab 2 lit its talisman
        ///     only when turned to, 2026-12-13), so this is asked of the page shown as its tab is named, never of what an
        ///     earlier poll saw. None lit where there are no tabs.
        /// </summary>
        public (int Lit, bool Whole) ShownPageLit(IntPtr from)
        {
            if (!this.elements.TryReadElement(from, out var start))
            {
                return (0, false);
            }

            var pages = this.elements.ReadAncestors(start, MaxClimb).FirstOrDefault(ancestor => ancestor.Name == GameLayout.TabButton.PagesContainerName);
            if (pages.Address == IntPtr.Zero && this.PagesUnder(start) is { } found)
            {
                pages = found;
            }

            if (pages.Address == IntPtr.Zero)
            {
                return (0, false);
            }

            var shown = new List<IntPtr>();
            var budget = MaxNodes;
            this.GridsUnder(pages, MaxDepth, ref budget, shown); // the pages not drawn are passed over
            var states = shown.SelectMany(grid => this.inventory.ItemsOf(grid)).Select(item => this.inventory.HighlightOf(item.Item)).ToList();
            var lit = states.Count(state => state == ItemHighlight.Match);
            var unsearched = states.Count(state => state == ItemHighlight.None);
            this.Log?.Invoke($"Shown tab read for its note from 0x{from:X}: {lit} lit, {states.Count(state => state == ItemHighlight.Dimmed)} dimmed, " +
                             $"{unsearched} unsearched");
            return (lit, unsearched == 0);
        }

        /// <summary>Where a tab's note is read (once per tab said, never per frame); null: nowhere.</summary>
        public Action<string>? Log { get; init; }

        /// <summary>The drawn pages container under a window, breadth first; null when it holds none.</summary>
        private UiElementReader.ElementInfo? PagesUnder(in UiElementReader.ElementInfo root)
        {
            var queue = new Queue<(UiElementReader.ElementInfo Node, int Depth)>();
            queue.Enqueue((root, 0));
            var budget = MaxNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (node, depth) = queue.Dequeue();
                if (node.Name == GameLayout.TabButton.PagesContainerName)
                {
                    return node;
                }

                if (depth >= MaxPagesDepth)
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

            return null;
        }

        private void Keep(IEnumerable<IntPtr> found)
        {
            foreach (var grid in found.Where(grid => !this.grids.Contains(grid)))
            {
                this.grids.Insert(0, grid);
            }

            if (this.grids.Count > MaxGrids)
            {
                this.grids.RemoveRange(MaxGrids, this.grids.Count - MaxGrids);
            }
        }

        /// <summary>The grids with items in the nearest part of the window that holds any, climbing from the search field.</summary>
        private List<IntPtr> GridsBeside(IntPtr field)
        {
            var found = new List<IntPtr>();
            var budget = MaxNodes;
            var at = field;
            for (var up = 0; up < MaxClimb && found.Count == 0 && this.elements.TryReadElement(at, out var info); up++)
            {
                this.GridsUnder(info, MaxDepth, ref budget, found);
                at = info.Raw.ParentPtr;
            }

            return found;
        }

        private void GridsUnder(in UiElementReader.ElementInfo info, int depth, ref int budget, List<IntPtr> found)
        {
            if (budget-- <= 0 || !info.IsVisibleFlag)
            {
                return;
            }

            if (this.inventory.ItemsOf(info.Address).Count > 0)
            {
                if (this.elements.IsVisible(info))
                {
                    found.Add(info.Address); // a page not shown keeps its own flag: only what is drawn counts
                }

                return;
            }

            if (depth == 0)
            {
                return;
            }

            foreach (var child in this.elements.ReadChildren(info))
            {
                if (this.elements.TryReadElement(child, out var childInfo))
                {
                    this.GridsUnder(childInfo, depth - 1, ref budget, found);
                }
            }
        }
    }
}
