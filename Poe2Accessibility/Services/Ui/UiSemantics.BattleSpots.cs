namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameReader.Plugin;

    /// <summary>
    ///     The Conquerors battlefield's positions for <see cref="UiSemantics"/>: their row, lane and side (<see cref="BattleGrid"/>),
    ///     the troop the player placed on each, and the cards beside the field: the troop held and the enemy squads of the
    ///     focused position's lane (docs/research/conquerors-league.md "The battlefield's positions").
    /// </summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The element a troop card's content hangs from, under each card of the side panels (live 2026-12-13).</summary>
        private const string CardStackName = "main_stack";

        /// <summary>A card's texts and pictures lie at most this deep under it: title 3, count 4, property icons 5 (live 2026-12-13).</summary>
        private const int TroopCardDepth = 6;

        /// <summary>At most this many elements are read for one card.</summary>
        private const int TroopCardNodes = 96;

        /// <summary>How far above a card's text the battle window is looked for: the power's value lay 8 levels under it (live 2026-12-13).</summary>
        private const int CardTextDepth = 12;

        /// <summary>The siege weapon's item lies this deep under its branch of the army panel, its check one deeper (live 2026-12-13).</summary>
        private const int SiegeItemDepth = 4;

        /// <summary>A troop put down this soon after it was held over a position went there.</summary>
        private const int PlacementMs = 5000;

        /// <summary>The battle window the cells were read in; a new one forgets them.</summary>
        private IntPtr battleWindow;

        /// <summary>The start button's text that says why the battle cannot start, found by its power refusal.</summary>
        private IntPtr refusalText;

        private readonly Dictionary<IntPtr, BattleCell> battleCells = new();

        /// <summary>How many positions the cells were read from: the full view, with no troop held.</summary>
        private int battleBoxes;

        /// <summary>The player's positions not shown while a troop is held: the siege weapon's.</summary>
        private readonly HashSet<IntPtr> siegeOnly = new();

        /// <summary>The troop the player put on each position ("Hendidor ezomita, 30").</summary>
        private readonly Dictionary<IntPtr, string> occupants = new();

        /// <summary>The enemy squad on each of the enemy's positions, from its card (shown on focusing it, or with its lane's).</summary>
        private readonly Dictionary<IntPtr, TroopCard> enemyCards = new();

        /// <summary>The position a troop was last held over, the troop, and when.</summary>
        private (IntPtr Spot, string Troop, long At)? heldOverSpot;

        /// <summary>The troop A last offered to pick up: the army slot read last, or the troop on the position read last (From).</summary>
        private (string Troop, IntPtr From)? battlePicked;

        /// <summary>The troop held while the left panel shows cards, told among them by what was offered to pick up.</summary>
        private CarriedTroop? battleHeld;

        /// <summary>The player's positions last seen with nothing on them.</summary>
        private readonly HashSet<IntPtr> freeSpots = new();

        /// <summary>The place of a position in the battle window, once its layout is known: "Fila delantera, carril 1 de 4, Hendidor ezomita, 30".</summary>
        private string? BattleSpot(in UiElementReader.ElementInfo window, List<UiElementReader.ElementInfo> positions, List<UiElementReader.ElementInfo> boxes, IntPtr focused)
        {
            if (window.Address != this.battleWindow || boxes.Any(p => this.battleCells.Count > 0 && !this.battleCells.ContainsKey(p.Address)))
            {
                this.ForgetBattle(window.Address);
            }

            if (boxes.Count > this.battleBoxes || (this.battleCells.Count == 0 && boxes.Count > 0))
            {
                this.ReadBattleGrid(boxes);
            }

            if (this.battleCells.Count == 0 && positions.Count >= this.battleBoxes)
            {
                this.ReadBattleGrid(positions);
            }

            if (positions.Count > 1 && positions.Count < boxes.Count)
            {
                // A troop is held: only the player's positions it can go to are shown.
                foreach (var (address, cell) in this.battleCells.Where(pair => !pair.Value.Enemy))
                {
                    if (positions.All(p => p.Address != address))
                    {
                        this.siegeOnly.Add(address);
                    }
                }
            }
            else if (positions.Count == 1 && boxes.Count > 1 && this.battleCells.ContainsKey(positions[0].Address))
            {
                this.siegeOnly.Add(positions[0].Address); // the siege weapon is held: only its position is shown
            }

            if (!this.battleCells.TryGetValue(focused, out var place))
            {
                return null;
            }

            var parts = new List<string> { Announcements.BattlePlace(place.Front, place.Enemy, place.Lane, place.Lanes) };
            if (this.siegeOnly.Contains(focused))
            {
                parts.Add(Announcements.SiegeWeaponPlace);
            }

            // With nothing held the card of what stands there comes a moment later (TickBattlefieldSpot); with a troop held the
            // side panels show that troop (left) and the lane's enemies, so the one it would replace is said from memory. The
            // troop is held while the left panel shows a card: its portrait on the cursor lies in the window's own layer when it
            // was picked from the field (2026-12-13).
            if (!place.Enemy && this.BattleCards(window).Left is { Count: > 0 } lane)
            {
                this.CarriedCard(lane); // just picked up here: not said as what stands here
                if (this.occupants.TryGetValue(focused, out var troop) && this.battleHeld?.From != focused && troop != this.battleHeld?.Troop)
                {
                    parts.Add(troop);
                }

                if (this.battleHeld?.Troop is { } carried)
                {
                    this.heldOverSpot = (focused, TroopName(carried), Environment.TickCount64);
                }
            }

            return string.Join(", ", parts);
        }

        /// <summary>The positions' rows, lanes and sides from where they lie on screen; nothing when they do not fit the pattern.</summary>
        private void ReadBattleGrid(List<UiElementReader.ElementInfo> boxes)
        {
            var points = boxes.Select(p => this.LayoutRect(p.Address) is { } rect
                ? ((double)(rect.Position.X + (rect.Size.X / 2)), (double)(rect.Position.Y + (rect.Size.Y / 2)))
                : (0d, 0d)).ToList();
            if (BattleGrid.Read(points) is { } cells)
            {
                this.battleCells.Clear();
                for (var i = 0; i < boxes.Count; i++)
                {
                    this.battleCells[boxes[i].Address] = cells[i];
                }

                this.battleBoxes = boxes.Count;
            }
        }

        /// <summary>"Hendidor ezomita" of "Hendidor ezomita, 30".</summary>
        private static string TroopName(string label)
        {
            var comma = label.LastIndexOf(", ", StringComparison.Ordinal);
            return comma > 0 ? label[..comma] : label;
        }

        /// <summary>
        ///     The troop held among the left panel's cards, which show the lane as it would stand with it put down. Their order is
        ///     not the lane's: over back lane 4 the troop held came first once and last a moment later (the owner's play,
        ///     2026-12-14, "Llevas Serpiente hechizante" with the Winged Horror held). It is the troop A was pressed on (the army
        ///     slot or the position read last), or else the one card every lane visited has shown.
        /// </summary>
        private TroopCard? CarriedCard(List<TroopCard> left)
        {
            var labels = left.Select(card => card.Label).ToList();
            if (this.battleHeld is not { } held)
            {
                var picked = this.battlePicked is { } offer && labels.Contains(offer.Troop) ? offer : ((string Troop, IntPtr From)?)null;
                var alone = labels.Count == 1 ? labels[0] : null; // the lane has none of the player's other troops
                var troop = picked?.Troop ?? alone;
                var from = picked?.From is { } spot && spot != IntPtr.Zero ? spot
                    : this.occupants.FirstOrDefault(pair => troop != null && pair.Value == troop).Key; // zero: from the army
                held = this.battleHeld = new CarriedTroop(troop, from, new HashSet<string>(labels));
            }
            else
            {
                held.Seen.IntersectWith(labels);
                if (held.Troop == null && held.Seen.Count == 1)
                {
                    held.Troop = held.Seen.First();
                }
            }

            return left.FirstOrDefault(card => card.Label == held.Troop);
        }

        /// <summary>
        ///     Nothing is held any more and the focused position shows its troop: the troop held went there, and what stood there
        ///     went where it was lifted from ("Reemplazar" swaps them, 2026-12-13); put down on a free position, its old one is free.
        /// </summary>
        private void SettleHeld(IntPtr position, TroopCard shown)
        {
            if (this.battleHeld is { Troop: { } troop } held && shown.Label == troop && held.From != IntPtr.Zero && held.From != position)
            {
                if (this.occupants.TryGetValue(position, out var before) && before != troop)
                {
                    this.occupants[held.From] = before;
                    this.freeSpots.Remove(held.From);
                }
                else
                {
                    this.occupants.Remove(held.From);
                    this.freeSpots.Add(held.From);
                }
            }

            this.battleHeld = null;
        }

        /// <summary>
        ///     What the left panel tells of the lane's positions with a troop held over one (<see cref="LanePreview"/>): the troop
        ///     on the other one, or, when the troop held came from that one, the troop on this one, returned when it was not known
        ///     (the owner, 2026-12-14: "no tienes como arreglar de que tengo que tener la mano vacía para mirar?"). The siege
        ///     weapon's position has no card.
        /// </summary>
        private string? LearnLane(IntPtr position, BattleCell cell, List<string> mates)
        {
            var other = this.battleCells.FirstOrDefault(pair => !pair.Value.Enemy && pair.Value.Lane == cell.Lane && pair.Value.Front != cell.Front).Key;
            if (other == IntPtr.Zero || this.siegeOnly.Contains(other) || this.battleHeld is not { } held)
            {
                return null;
            }

            var (here, there) = LanePreview.Read(mates, other == held.From);
            if (there is not null)
            {
                this.NoteSpot(other, there);
            }

            if (here is null)
            {
                return null;
            }

            var told = this.occupants.ContainsKey(position);
            this.NoteSpot(position, here);
            return here.Length > 0 && !told ? here : null;
        }

        /// <summary>A player's position seen with this troop on it, or with nothing (empty).</summary>
        private void NoteSpot(IntPtr position, string troop)
        {
            if (troop.Length == 0)
            {
                this.occupants.Remove(position);
                this.freeSpots.Add(position);
            }
            else
            {
                this.occupants[position] = troop;
                this.freeSpots.Remove(position);
            }
        }

        /// <summary>Whether a player's position has a troop on it as far as is known, with a troop held over it (null: not known).</summary>
        private bool? SpotTaken(IntPtr position) =>
            this.battleHeld is { } held && (held.From == position || (this.occupants.TryGetValue(position, out var on) && on == held.Troop)) ? false
            : this.occupants.ContainsKey(position) ? true
            : this.freeSpots.Contains(position) ? false
            : null;

        private void ForgetBattle(IntPtr window)
        {
            this.battleWindow = window;
            this.battleCells.Clear();
            this.battleBoxes = 0;
            this.siegeOnly.Clear();
            this.occupants.Clear();
            this.enemyCards.Clear();
            this.heldOverSpot = null;
            // The troop last focused in the army is kept: it was focused before the window was known (the army strip has the
            // focus when a battlefield opens), and it is only taken for the troop held when the left panel shows it.
            this.battleHeld = null;
            this.freeSpots.Clear();
        }

        /// <summary>An army slot read in the battle window: a troop just held over a position and now shown on the field went there.</summary>
        private void NoteArmySlot(string label)
        {
            var troop = TroopName(label);
            if (this.heldOverSpot is { } over && over.Troop == troop && Environment.TickCount64 - over.At < PlacementMs)
            {
                foreach (var stale in this.occupants.Where(pair => pair.Value.StartsWith(troop, StringComparison.Ordinal)).Select(pair => pair.Key).ToList())
                {
                    this.occupants.Remove(stale);
                }

                this.occupants[over.Spot] = label;
                this.freeSpots.Remove(over.Spot);
                this.heldOverSpot = null;

                // Put down from the army, a troop sends the focus back to its army slot, not to its position, so it stayed
                // "held": the next troop picked was not said and the taken position it was over was said free (2026-12-14).
                // B with a troop held also sends the focus here, the troop still held ("Colocar [A]"): only a placement ends it.
                if (this.battleHeld?.Troop is { } carried && TroopName(carried) == troop)
                {
                    this.battleHeld = null;
                }
            }
        }

        /// <summary>An army slot read in the battle window: A there picks its troop up.</summary>
        private void NoteArmyFocus(string label) => this.battlePicked = (label, IntPtr.Zero);

        /// <summary>The position shows nothing on it (its hint bar offers to select a unit): the troop remembered there is gone.</summary>
        public void ForgetOccupant(IntPtr position)
        {
            this.occupants.Remove(position);
            this.freeSpots.Add(position);
            this.battlePicked = null;
        }

        /// <summary>
        ///     What the battle window's cards show for a position a moment after it is focused (live 2026-12-13): on one of the
        ///     enemy's, its squad (right); on one of the player's with nothing held, the troop on it (left) and what that troop gains
        ///     or loses against the lane's enemy squads met so far; with a troop held, the lane's enemy squads (right) and the held
        ///     troop's matchup against them. News is null while the cards expected are not shown yet; <paramref name="final"/> then
        ///     says what is remembered.
        /// </summary>
        public (bool? Enemy, bool Held, bool? Taken, string? Carried, string? News) BattleSpotNews(IntPtr position, bool final)
        {
            if (!this.elements.TryReadElement(this.battleWindow, out var window))
            {
                return (null, false, null, null, string.Empty);
            }

            if (!this.battleCells.TryGetValue(position, out var cell))
            {
                // The layout not read: a troop is still told held by the left panel's cards, and A's word by the position.
                var carried = this.BattleCards(window).Left;
                return carried.Count > 0 ? (null, true, this.SpotTaken(position), this.CarriedCard(carried)?.Label, string.Empty) : (null, false, null, null, string.Empty);
            }

            var hovered = new List<TroopCard>();
            var (left, right) = this.BattleCards(window, hovered);
            var held = !cell.Enemy && left.Count > 0;
            var heldCard = held ? this.CarriedCard(left) : null;
            if (cell.Enemy)
            {
                if (hovered.Count == 1)
                {
                    this.enemyCards[position] = hovered[0];
                    return (true, false, null, null, hovered[0].Said);
                }

                return (true, false, null, null, final && this.enemyCards.TryGetValue(position, out var known) ? known.Label : null);
            }

            if (held)
            {
                var learned = heldCard is null || right.Count == 0 ? null
                    : this.LearnLane(position, cell, left.Where(card => !ReferenceEquals(card, heldCard)).Select(card => card.Label).ToList());
                var taken = this.SpotTaken(position);
                if (right.Count == 0)
                {
                    return (false, true, taken, heldCard?.Label, final ? string.Empty : null);
                }

                // The cards list the lane's squads front first, as the game lists their positions.
                var squads = this.battleCells.Where(pair => pair.Value.Enemy && pair.Value.Lane == cell.Lane).OrderBy(pair => !pair.Value.Front).Select(pair => pair.Key).ToList();
                if (squads.Count == right.Count)
                {
                    for (var i = 0; i < squads.Count; i++)
                    {
                        this.enemyCards[squads[i]] = right[i];
                    }
                }

                // Not told yet which card is the troop held: the lane's squads only, rather than another troop's matchup.
                var mates = heldCard is null ? new List<string>() : left.Where(card => !ReferenceEquals(card, heldCard)).Select(card => card.Label).ToList();
                var facing = Announcements.Facing(right.Select(card => card.Label).ToList());
                return (false, true, taken, heldCard?.Label, Announcements.Sentences(new[]
                {
                    learned ?? string.Empty, facing, mates.Count > 0 ? Announcements.LaneMates(mates) : string.Empty,
                    heldCard is null ? string.Empty : TroopMatchup.Say(heldCard, right),
                }));
            }

            if (this.siegeOnly.Contains(position))
            {
                // Its hint bar offers to select a unit whether the weapon stands there or not (2026-12-13).
                this.battlePicked = null;
                return (false, false, null, null, this.SiegeWeaponPlaced(window) is { } placed ? (placed ? Announcements.SiegeWeaponOn : Announcements.SiegeWeaponOff) : string.Empty);
            }

            if (hovered.Count != 1)
            {
                if (!final)
                {
                    return (false, false, null, null, null);
                }

                this.battleHeld = null;
                if (this.occupants.TryGetValue(position, out var remembered))
                {
                    this.battlePicked = (remembered, position);
                    return (false, false, true, null, remembered);
                }

                return (false, false, null, null, string.Empty);
            }

            var troop = hovered[0];
            this.SettleHeld(position, troop);
            this.occupants[position] = troop.Label;
            this.freeSpots.Remove(position);
            this.battlePicked = (troop.Label, position);
            var enemies = this.battleCells.Where(pair => pair.Value.Enemy && pair.Value.Lane == cell.Lane && this.enemyCards.ContainsKey(pair.Key))
                .OrderBy(pair => !pair.Value.Front).Select(pair => this.enemyCards[pair.Key]).ToList();
            return (false, false, true, null, Announcements.Sentences(new[] { troop.Label, TroopMatchup.Say(troop, enemies) }));
        }

        /// <summary>
        ///     The troop cards of the battle window's side panels: the left one's (the player's) and the right one's (the enemy's).
        ///     With nothing held the focused position's own card is a tooltip of another of the window's children, which lists
        ///     no children (`[…,19,0,23]`, found by its text in memory, 2026-12-13); it comes in <paramref name="hovered"/>.
        /// </summary>
        private (List<TroopCard> Left, List<TroopCard> Right) BattleCards(in UiElementReader.ElementInfo window) => this.BattleCards(window, null);

        private (List<TroopCard> Left, List<TroopCard> Right) BattleCards(in UiElementReader.ElementInfo window, List<TroopCard>? hovered)
        {
            var (left, right) = (new List<TroopCard>(), new List<TroopCard>());
            var middle = this.LayoutRect(window.Address) is { } frame ? frame.Position.X + (frame.Size.X / 2) : 0;
            foreach (var address in this.elements.ReadChildren(window))
            {
                if (!this.elements.TryReadElement(address, out var panel) || !panel.IsVisibleFlag)
                {
                    continue;
                }

                if (hovered != null)
                {
                    foreach (var root in this.TooltipRoots(panel))
                    {
                        if (this.ReadCard(root) is { } card)
                        {
                            hovered.Add(card);
                        }
                    }
                }

                if (this.LayoutRect(address) is not { } rect)
                {
                    continue;
                }

                var cards = new List<TroopCard>();
                foreach (var cardAddress in this.elements.ReadChildren(panel))
                {
                    if (this.elements.TryReadElement(cardAddress, out var card) && card.IsVisibleFlag && this.IsCard(card) && this.ReadCard(card) is { } troop)
                    {
                        cards.Add(troop);
                    }
                }

                (rect.Position.X + (rect.Size.X / 2) < middle ? left : right).AddRange(cards);
            }

            return (left, right);
        }

        /// <summary>
        ///     A troop card: its first text is the name, its first bare number the count; its pictures' stems; and its lines as a
        ///     troop's tooltip reads them ("Humano. Ligero. Cuerpo a cuerpo. Débil ante el fuego. Poder: 5 (75). …").
        /// </summary>
        private TroopCard? ReadCard(in UiElementReader.ElementInfo card)
        {
            var (name, count) = (string.Empty, string.Empty);
            var pictures = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<(UiElementReader.ElementInfo Info, int Depth)>();
            queue.Enqueue((card, 0));
            var budget = TroopCardNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (info, depth) = queue.Dequeue();
                if (this.elements.ReadTextureKey(info) is { } key)
                {
                    pictures.Add(ArtWords.Stem(key));
                }

                if (this.elements.TryReadText(info, out var text, out _) && text.Trim() is { Length: > 0 } shown)
                {
                    name = name.Length == 0 ? shown : name;
                    count = count.Length == 0 && shown.All(char.IsDigit) ? shown : count;
                }

                if (depth < TroopCardDepth)
                {
                    foreach (var child in this.elements.ReadChildren(info))
                    {
                        if (this.elements.TryReadElement(child, out var next) && next.IsVisibleFlag)
                        {
                            queue.Enqueue((next, depth + 1));
                        }
                    }
                }
            }

            if (name.Length == 0)
            {
                return null;
            }

            // Not what the troop costs to hire, which tells nothing on the field ("Costo: 97 oro" of every enemy squad, 2026-12-13).
            var price = " " + Announcements.Gold;
            var lines = this.LinesOf(card).Where(line => line != name && line != count && !line.EndsWith(price, StringComparison.Ordinal)).ToList();
            return new TroopCard(name, count, pictures) { Lines = lines };
        }

        /// <summary>
        ///     Whether the siege weapon stands on the field: the army panel's branch beside its grid (`[…,21,1]`, live 2026-12-13)
        ///     carries the same check as a troop placed; null when the window has no such branch.
        /// </summary>
        private bool? SiegeWeaponPlaced(in UiElementReader.ElementInfo window)
        {
            foreach (var address in this.elements.ReadChildren(window))
            {
                if (!this.elements.TryReadElement(address, out var panel) || !panel.IsVisibleFlag || !this.ArtBelow(panel, ArmyPanelDepth - 1, stem => stem == ArmyGridArt))
                {
                    continue;
                }

                bool? placed = null;
                foreach (var branchAddress in this.elements.ReadChildren(panel))
                {
                    if (this.elements.TryReadElement(branchAddress, out var branch) && branch.IsVisibleFlag && !this.ArtBelow(branch, 1, stem => stem == ArmyGridArt))
                    {
                        placed = (placed ?? false) || this.ArtBelow(branch, SiegeItemDepth, stem => stem == TroopPlacedArt);
                    }
                }

                return placed;
            }

            return null;
        }

        /// <summary>True for the siege weapon's item beside the army panel's grid, or anything under it.</summary>
        private bool IsSiegeItem(in UiElementReader.ElementInfo item)
        {
            if (this.battleWindow == IntPtr.Zero)
            {
                return false;
            }

            var chain = this.elements.ReadAncestors(item, SiegeItemDepth + 2);
            var window = chain.FindIndex(ancestor => ancestor.Address == this.battleWindow);
            var branch = window >= 2 ? chain[window - 2] : window == 1 ? item : default;
            return window >= 1 && branch.Address != IntPtr.Zero && this.ArtBelow(chain[window - 1], ArmyPanelDepth - 1, stem => stem == ArmyGridArt) &&
                   !this.ArtBelow(branch, 1, stem => stem == ArmyGridArt);
        }

        /// <summary>True when a text lies in a troop card of the battle window: a child of a side panel, with a stack under it.</summary>
        private bool InBattleCard(in UiElementReader.ElementInfo text)
        {
            var chain = this.elements.ReadAncestors(text, CardTextDepth);
            var window = chain.FindIndex(ancestor => ancestor.Address == this.battleWindow);
            return window >= 2 && this.IsCard(chain[window - 2]);
        }

        private bool IsCard(in UiElementReader.ElementInfo card) =>
            this.elements.ReadChildren(card).Any(child => this.elements.TryReadElement(child, out var stack) && stack.Name == CardStackName);

        /// <summary>The troop held (null until told), the position it was lifted from (zero: the army) and the cards every lane visited showed.</summary>
        private sealed class CarriedTroop
        {
            public CarriedTroop(string? troop, IntPtr from, HashSet<string> seen) => (this.Troop, this.From, this.Seen) = (troop, from, seen);

            public string? Troop { get; set; }

            public IntPtr From { get; }

            public HashSet<string> Seen { get; }
        }
    }
}
