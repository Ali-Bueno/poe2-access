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

        /// <summary>The enemy squad on each of the enemy's positions, learnt from the cards of its lane.</summary>
        private readonly Dictionary<IntPtr, string> enemySquads = new();

        /// <summary>The position a troop was last held over, the troop, and when.</summary>
        private (IntPtr Spot, string Troop, long At)? heldOverSpot;

        /// <summary>The place of a position in the battle window, once its layout is known: "Fila delantera, carril 1 de 4, Hendidor ezomita, 30".</summary>
        private string? BattleSpot(in UiElementReader.ElementInfo window, List<UiElementReader.ElementInfo> positions, IntPtr focused)
        {
            if (window.Address != this.battleWindow || positions.Any(p => this.battleCells.Count > 0 && !this.battleCells.ContainsKey(p.Address)))
            {
                this.ForgetBattle(window.Address);
            }

            if (positions.Count >= this.battleBoxes)
            {
                var points = positions.Select(p => this.LayoutRect(p.Address) is { } rect
                    ? ((double)(rect.Position.X + (rect.Size.X / 2)), (double)(rect.Position.Y + (rect.Size.Y / 2)))
                    : (0d, 0d)).ToList();
                if (BattleGrid.Read(points) is { } cells)
                {
                    this.battleCells.Clear();
                    for (var i = 0; i < positions.Count; i++)
                    {
                        this.battleCells[positions[i].Address] = cells[i];
                    }

                    this.battleBoxes = positions.Count;
                }
            }
            else if (positions.Count > 1)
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

            if (!this.battleCells.TryGetValue(focused, out var place))
            {
                return null;
            }

            var parts = new List<string> { Announcements.BattlePlace(place.Front, place.Enemy, place.Lane, place.Lanes) };
            if (this.siegeOnly.Contains(focused))
            {
                parts.Add(Announcements.SiegeWeaponPlace);
            }

            if ((place.Enemy ? this.enemySquads : this.occupants).TryGetValue(focused, out var troop))
            {
                parts.Add(troop);
            }

            if (!place.Enemy && this.BattleCards(window).Held is { } held)
            {
                this.heldOverSpot = (focused, held.Name, Environment.TickCount64);
            }

            return string.Join(", ", parts);
        }

        private void ForgetBattle(IntPtr window)
        {
            this.battleWindow = window;
            this.battleCells.Clear();
            this.battleBoxes = 0;
            this.siegeOnly.Clear();
            this.occupants.Clear();
            this.enemySquads.Clear();
            this.heldOverSpot = null;
        }

        /// <summary>An army slot read in the battle window: a troop just held over a position and now shown on the field went there.</summary>
        private void NoteArmySlot(string label)
        {
            var comma = label.LastIndexOf(", ", StringComparison.Ordinal);
            var troop = comma > 0 ? label[..comma] : label;
            if (this.heldOverSpot is { } over && over.Troop == troop && Environment.TickCount64 - over.At < PlacementMs)
            {
                foreach (var stale in this.occupants.Where(pair => pair.Value.StartsWith(troop, StringComparison.Ordinal)).Select(pair => pair.Key).ToList())
                {
                    this.occupants.Remove(stale);
                }

                this.occupants[over.Spot] = label;
                this.heldOverSpot = null;
            }
        }

        /// <summary>The position shows nothing on it (its hint bar offers to select a unit): the troop remembered there is gone.</summary>
        public void ForgetOccupant(IntPtr position) => this.occupants.Remove(position);

        /// <summary>
        ///     A position's side (null while the layout is unknown), whether a troop is held, and what the battle window shows beside
        ///     a position of the player's: the enemy squads of its lane and, with a troop held, what that troop gains or loses
        ///     against them ("Frente a Lancera faridun, 15 y …. Desventaja: …").
        /// </summary>
        public (bool? Enemy, bool Held, string News) BattleSpotNews(IntPtr position)
        {
            if (!this.battleCells.TryGetValue(position, out var cell) || !this.elements.TryReadElement(this.battleWindow, out var window))
            {
                return (null, false, string.Empty);
            }

            var (held, lane) = cell.Enemy ? (null, new List<TroopCard>()) : this.BattleCards(window);
            if (lane.Count == 0)
            {
                return (cell.Enemy, held is not null, string.Empty);
            }

            // The cards list the lane's squads front first, as the game lists their positions.
            var squads = this.battleCells.Where(pair => pair.Value.Enemy && pair.Value.Lane == cell.Lane).OrderBy(pair => !pair.Value.Front).Select(pair => pair.Key).ToList();
            if (squads.Count == lane.Count)
            {
                for (var i = 0; i < squads.Count; i++)
                {
                    this.enemySquads[squads[i]] = lane[i].Label;
                }
            }

            var facing = Announcements.Capitalised(Announcements.Facing(lane.Select(card => card.Label).ToList()));
            return (false, held is not null, held is null ? facing : Announcements.Sentences(new[] { facing, TroopMatchup.Say(held, lane) }));
        }

        /// <summary>The troop cards of the battle window's side panels: the one held (left) and the lane's enemy squads (right).</summary>
        private (TroopCard? Held, List<TroopCard> Lane) BattleCards(in UiElementReader.ElementInfo window)
        {
            TroopCard? held = null;
            var lane = new List<TroopCard>();
            var middle = this.LayoutRect(window.Address) is { } frame ? frame.Position.X + (frame.Size.X / 2) : 0;
            foreach (var address in this.elements.ReadChildren(window))
            {
                if (!this.elements.TryReadElement(address, out var panel) || !panel.IsVisibleFlag || this.LayoutRect(address) is not { } rect)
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

                if (cards.Count == 0)
                {
                    continue;
                }

                if (rect.Position.X + (rect.Size.X / 2) < middle)
                {
                    held = cards[0];
                }
                else
                {
                    lane = cards;
                }
            }

            return (held, lane);
        }

        /// <summary>A troop card: its first text is the name, its first bare number the count, and its pictures' stems.</summary>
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

            return name.Length > 0 ? new TroopCard(name, count, pictures) : null;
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
    }
}
