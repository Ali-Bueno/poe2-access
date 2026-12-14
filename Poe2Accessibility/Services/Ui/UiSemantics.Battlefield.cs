namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameReader.Plugin;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     The Conquerors' battlefield for <see cref="UiSemantics"/>: its troop positions, the troops of the army panel already
    ///     placed, and its power readouts (docs/research/conquerors-league.md, "The battlefield, deploying").
    /// </summary>
    public sealed partial class UiSemantics
    {
        /// <summary>The check the army panel draws on a troop placed on the battlefield (`BuildSideLabelCheck.dds`, live 2026-12-12).</summary>
        private const string TroopPlacedArt = "buildsidelabelcheck";

        /// <summary>How deep the check sits under its troop slot: the slot, its label box, the check.</summary>
        private const int TroopPlacedDepth = 2;

        /// <summary>How deep under the battle window the army panel's grid is: the window, the panel, its frame, the grid.</summary>
        private const int ArmyPanelDepth = 3;

        /// <summary>The power bars' backgrounds (`PowerBgEnemyRightShort.dds`, `PowerBgPlayerLeftShort.dds`).</summary>
        private const string PowerBarArtPrefix = "powerbg";

        /// <summary>The bar of the power placed on the field, left of the enemy's (`PowerBgPlayerLeftShort.dds`).</summary>
        private const string FieldPowerBarArtPrefix = "powerbgplayerleft";

        /// <summary>The enemy's power bar (`PowerBgEnemyRightShort.dds`).</summary>
        private const string EnemyPowerBarArtPrefix = "powerbgenemy";

        /// <summary>The battle's start button (`StartBattleButton*.dds`), three levels under the bars' parent (live 2026-12-13).</summary>
        private const string StartButtonArtPrefix = "startbattlebutton";

        private const int StartButtonDepth = 4;

        /// <summary>The army power picture the start button's refusal draws inline ("…poder<<conquerors_army_power>> para…").</summary>
        private const string ArmyPowerArt = "iconpower";

        /// <summary>At most this many elements are looked at for one question, so a large window costs little.</summary>
        private const int BattlefieldNodes = 96;

        /// <summary>
        ///     The start button lies three levels below the window, after the sixteen positions and the troop strip: 96 elements
        ///     ran out before it on the Serpent Clan's fortress, so with no troop placed the battle was said ready (2026-12-14).
        ///     Looked for once the power settles, not every frame.
        /// </summary>
        private const int StartButtonNodes = 600;

        /// <summary>What a text of the battlefield is, for the narrator to say it once it settles; None for any other text.</summary>
        public BattlefieldReadout BattlefieldReadoutOf(IntPtr address)
        {
            if (!this.elements.TryReadElement(address, out var text))
            {
                return BattlefieldReadout.None;
            }

            if (this.elements.TryReadElement(text.Raw.ParentPtr, out var bar) && this.elements.ReadTextureKey(bar) is { } art &&
                ArtWords.Stem(art) is var stem && stem.StartsWith(PowerBarArtPrefix, StringComparison.Ordinal))
            {
                return stem.StartsWith(FieldPowerBarArtPrefix, StringComparison.Ordinal) ? BattlefieldReadout.FieldPower
                    : stem.StartsWith(EnemyPowerBarArtPrefix, StringComparison.Ordinal) ? BattlefieldReadout.EnemyPower
                    : BattlefieldReadout.OtherPower;
            }

            if (this.elements.TryReadText(text, out _, out var tagged) &&
                InlineIcons.Tokens(tagged).Any(token => InlineIcons.ArtOf(token) is { } icon && ArtWords.Stem(icon) == ArmyPowerArt) &&
                this.BattleWindowOf(text) is { } window)
            {
                // The start button's refusal: the same text says the other reasons once the power is there (2026-12-13).
                (this.battleWindow, this.refusalText) = (window, address);
                return BattlefieldReadout.Requirement;
            }

            if (address == this.refusalText)
            {
                return BattlefieldReadout.Refusal;
            }

            return this.battleWindow != IntPtr.Zero && this.InBattleCard(text) ? BattlefieldReadout.Card : BattlefieldReadout.None;
        }

        /// <summary>
        ///     The battlefield's power and whether the battle can start, read from the bars and the start button themselves: the
        ///     screen joins the two bars into one text ("409 poder del enemigo, 852 poder en el campo", 2026-12-13), so the field's
        ///     number was never found in it. <paramref name="barText"/> is the text of either bar; null when it is no bar's.
        /// </summary>
        public BattlePower? BattlePowerAt(IntPtr barText)
        {
            if (!this.elements.TryReadElement(barText, out var text) || !this.elements.TryReadElement(text.Raw.ParentPtr, out var bar) ||
                !this.elements.TryReadElement(bar.Raw.ParentPtr, out var bars))
            {
                return null;
            }

            int? field = null, enemy = null;
            foreach (var address in this.elements.ReadChildren(bars))
            {
                if (this.elements.TryReadElement(address, out var each) && each.IsVisibleFlag && this.elements.ReadTextureKey(each) is { } art &&
                    ArtWords.Stem(art) is var stem && stem.StartsWith(PowerBarArtPrefix, StringComparison.Ordinal) &&
                    FirstNumber(this.FindDescendantText(each, 1, null)) is { } value)
                {
                    field = stem.StartsWith(FieldPowerBarArtPrefix, StringComparison.Ordinal) ? value : field;
                    enemy = stem.StartsWith(EnemyPowerBarArtPrefix, StringComparison.Ordinal) ? value : enemy;
                }
            }

            if (field is null)
            {
                return null;
            }

            // The start button stands beside the bars: its caption, its glyph and, while the battle cannot start, the reason.
            int? required = null;
            string? refusal = string.Empty; // not found: never "ready" on a button not read
            if (this.elements.TryReadElement(bars.Raw.ParentPtr, out var screen) && this.StartButton(screen, StartButtonDepth) is { } button)
            {
                refusal = null;
                var caption = true;
                foreach (var address in this.ButtonLines(button))
                {
                    if (!this.elements.TryReadElement(address, out var line) || !line.IsVisibleFlag || !this.elements.TryReadText(line, out var shown, out var tagged) ||
                        !shown.Any(char.IsLetter))
                    {
                        continue;
                    }

                    if (caption)
                    {
                        caption = false;
                        continue;
                    }

                    if (InlineIcons.Tokens(tagged).Any(token => InlineIcons.ArtOf(token) is { } icon && ArtWords.Stem(icon) == ArmyPowerArt))
                    {
                        required = LastNumber(shown); // "Actual: 24", then "Requerido: 42"
                    }
                    else
                    {
                        refusal = shown.Trim();
                    }
                }
            }

            return new BattlePower(field.Value, enemy, required, refusal);

            static int? FirstNumber(string shown) => System.Text.RegularExpressions.Regex.Match(shown, @"\d+") is { Success: true } number ? int.Parse(number.Value) : null;
            static int? LastNumber(string shown) => System.Text.RegularExpressions.Regex.Matches(shown, @"\d+") is { Count: > 0 } numbers ? int.Parse(numbers[^1].Value) : null;
        }

        /// <summary>
        ///     The elements under the start button in tree order, two levels down: the picture may be the button's frame, its caption
        ///     and refusal one level further (the Serpent Clan's fortress, 2026-12-14: read one level down, the refusal went unseen
        ///     and the battle was said ready with no troop placed).
        /// </summary>
        private IEnumerable<IntPtr> ButtonLines(UiElementReader.ElementInfo button)
        {
            foreach (var address in this.elements.ReadChildren(button))
            {
                yield return address;
                if (this.elements.TryReadElement(address, out var child) && child.IsVisibleFlag)
                {
                    foreach (var below in this.elements.ReadChildren(child))
                    {
                        yield return below;
                    }
                }
            }
        }

        /// <summary>The start button under an element (`StartBattleButton*.dds`), at most <paramref name="depth"/> levels down.</summary>
        private UiElementReader.ElementInfo? StartButton(in UiElementReader.ElementInfo root, int depth)
        {
            var queue = new Queue<(UiElementReader.ElementInfo Info, int Depth)>();
            queue.Enqueue((root, 0));
            var budget = StartButtonNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (info, level) = queue.Dequeue();
                if (this.elements.ReadTextureKey(info) is { } art && ArtWords.Stem(art).StartsWith(StartButtonArtPrefix, StringComparison.Ordinal))
                {
                    return info;
                }

                if (level < depth)
                {
                    foreach (var address in this.elements.ReadChildren(info))
                    {
                        if (this.elements.TryReadElement(address, out var child) && child.IsVisibleFlag)
                        {
                            queue.Enqueue((child, level + 1));
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>True when a text of the battlefield is no news to say with its change: power, refusal or a troop's card.</summary>
        public bool IsBattlefieldText(IntPtr address) => this.BattlefieldReadoutOf(address) != BattlefieldReadout.None;

        /// <summary>True when a troop slot of the army panel carries the check of a troop placed on the battlefield.</summary>
        private bool TroopPlaced(in UiElementReader.ElementInfo slot) =>
            this.ArtBelow(slot, TroopPlacedDepth, stem => stem == TroopPlacedArt);

        /// <summary>
        ///     A battlefield position's focus line and place: by its row and lane once the window's layout is known ("Fila
        ///     delantera, carril 1 de 4"), else by its place among the others ("Posición", "3 de 7"); null for any other element.
        ///     The positions are small boxes of the battle window with no text, art nor child: what stands on one is drawn in the
        ///     world, and only the hint bar tells it (ScreenNarrator).
        /// </summary>
        private (string Label, string Position)? BattlefieldPlace(in UiElementReader.ElementInfo position)
        {
            if (!IsBareBox(this.elements, position) || !this.elements.TryReadElement(position.Raw.ParentPtr, out var window) ||
                !this.ArtBelow(window, ArmyPanelDepth, stem => stem == ArmyGridArt) || this.LayoutRect(position.Address) is not { } own)
            {
                return null;
            }

            // The hidden ones too: with a troop held only the player's positions it can go to are shown, and the layout is read
            // from them all (picked from the army first, the field read "Posición, 1 de 7", 2026-12-14).
            var (positions, boxes) = (new List<UiElementReader.ElementInfo>(), new List<UiElementReader.ElementInfo>());
            foreach (var address in this.elements.ReadChildren(window))
            {
                if (this.elements.TryReadElement(address, out var child) && child.Raw.Vtable == position.Raw.Vtable &&
                    IsBareBox(this.elements, child) && this.LayoutRect(address) is { } rect && rect.Size == own.Size)
                {
                    boxes.Add(child);
                    if (child.IsVisibleFlag)
                    {
                        positions.Add(child);
                    }
                }
            }

            if (this.BattleSpot(window, positions, boxes, position.Address) is { } spot)
            {
                return (spot, string.Empty);
            }

            var address0 = position.Address;
            var index = this.InReadingOrder(positions).FindIndex(item => item.Address == address0);
            return index < 0 ? null : (Announcements.BattlefieldPosition, Announcements.ListPosition(index + 1, positions.Count));

            static bool IsBareBox(UiElementReader elements, in UiElementReader.ElementInfo box) =>
                elements.ReadTextureKey(box) is null && elements.ReadChildren(box).Length == 0;
        }

        /// <summary>The battle window holding the element: the ancestor whose grid shows the army panel; null outside it.</summary>
        private IntPtr? BattleWindowOf(in UiElementReader.ElementInfo element)
        {
            foreach (var ancestor in this.elements.ReadAncestors(element, ArmyPanelDepth + 1))
            {
                if (ancestor.Address == this.battleWindow || this.ArtBelow(ancestor, ArmyPanelDepth, stem => stem == ArmyGridArt))
                {
                    return ancestor.Address;
                }
            }

            return null;
        }

        /// <summary>True when a visible element at most <paramref name="depth"/> levels under the root draws art the test accepts.</summary>
        private bool ArtBelow(in UiElementReader.ElementInfo root, int depth, Func<string, bool> accepts)
        {
            var queue = new Queue<(UiElementReader.ElementInfo Info, int Depth)>();
            queue.Enqueue((root, 0));
            var budget = BattlefieldNodes;
            while (queue.Count > 0 && budget-- > 0)
            {
                var (info, level) = queue.Dequeue();
                if (level > 0 && this.elements.ReadTextureKey(info) is { } key && accepts(ArtWords.Stem(key)))
                {
                    return true;
                }

                if (level >= depth)
                {
                    continue;
                }

                foreach (var address in this.elements.ReadChildren(info))
                {
                    if (this.elements.TryReadElement(address, out var child) && child.IsVisibleFlag)
                    {
                        queue.Enqueue((child, level + 1));
                    }
                }
            }

            return false;
        }
    }
}
