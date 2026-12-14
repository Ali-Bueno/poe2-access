namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using GameOffsets.Natives;

    /// <summary>Tooltips: each owner keeps its tooltip element outside its children (GameLayout.Element.TooltipsOffset).</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>A rich tooltip (skill gem: title, tags, level, cost, damage, description) stays under this many nodes.</summary>
        private const int MaxTooltipNodes = 200;

        /// <summary>The English name a localised client prints under a tooltip's title ("Escudo de energía", "(Energy Shield)").</summary>
        private static readonly Regex EnglishName = new(@"^\([A-Za-z' -]+\)$", RegexOptions.Compiled);

        private const int TooltipRadius = 0x80;

        /// <summary>More tooltips than an element is seen to own (a passive node: two) are taken for a misread vector.</summary>
        private const int MaxTooltips = 4;

        /// <summary>Pointers an entry of the tooltips' vector may hold, whatever the game update (3 before 1.0, 4 from it).</summary>
        private const int MaxTooltipEntryPointers = 8;

        /// <summary>A text that is nothing but a number ("513", "46%").</summary>
        private static readonly Regex BareNumber = new(@"^[-+]?\d[\d.,]*%?$", RegexOptions.Compiled);

        /// <summary>Controls that must show no tooltip where one was due, with none read yet, before the tooltips are said lost.</summary>
        private const int MaxTooltipSilences = 20;

        private readonly HashSet<IntPtr> tooltipSilences = new();
        private bool tooltipsRead;

        /// <summary>Told that controls with a tooltip keep showing none.</summary>
        public Action? TooltipsLost { get; set; }

        /// <summary>Told where the tooltips moved, from and to.</summary>
        public Action<int, int>? TooltipsMoved { get; set; }

        /// <summary>Reads a stat of the player the panels belong to, by its name in the game.</summary>
        public Func<string, int?>? PlayerStat { get; set; }

        private static string ShownText(Match link) => link.Groups[2].Success ? link.Groups[2].Value : link.Groups[1].Value;

        /// <summary>
        ///     The root of the element's tooltip. The field follows the element names' shift, but it can move alone, and every item,
        ///     skill and passive would fall silent with nothing said: until a tooltip has been read, the bytes around it are searched.
        /// </summary>
        private UiElementReader.ElementInfo? TooltipRoot(in UiElementReader.ElementInfo owner)
        {
            if (this.TooltipRootAt(owner, GameLayout.Element.TooltipsOffset) is { } root)
            {
                this.tooltipsRead = true;
                return root;
            }

            if (this.tooltipsRead)
            {
                return null;
            }

            var element = owner;
            if (OffsetSearch.First(GameLayout.Element.TooltipsOffset, TooltipRadius, IntPtr.Size, at => this.TooltipRootAt(element, at) != null) is not { } found)
            {
                // The owner does hold entries there, but none is read as a tooltip: their shape changed.
                if (this.reader.TryRead<StdVector>(owner.Address + GameLayout.Element.TooltipsOffset, out var entries) &&
                    entries.First != IntPtr.Zero && entries.Last.ToInt64() - entries.First.ToInt64() is > 0 and <= MaxTooltips * MaxTooltipEntryPointers * 8)
                {
                    this.NoteTooltipSilence(owner.Address);
                }

                return null;
            }

            this.TooltipsMoved?.Invoke(GameLayout.Element.TooltipsOffset, found);
            GameLayout.Element.TooltipsOffset = found;
            this.tooltipsRead = true;
            return this.TooltipRootAt(owner, found);
        }

        /// <summary>A vector of tooltip entries at this offset: the first one's element has the owner as parent, yet is not its child.</summary>
        private UiElementReader.ElementInfo? TooltipRootAt(in UiElementReader.ElementInfo owner, int offset)
        {
            if (!this.reader.TryRead<StdVector>(owner.Address + offset, out var tooltips))
            {
                return null;
            }

            var bytes = tooltips.Last.ToInt64() - tooltips.First.ToInt64();
            if (bytes < IntPtr.Size || bytes % IntPtr.Size != 0 ||
                !this.reader.TryRead<IntPtr>(tooltips.First, out var root) ||
                !this.elements.TryReadElement(root, out var rootInfo) ||
                rootInfo.Raw.ParentPtr != owner.Address ||
                this.elements.ReadChildren(owner).Contains(root))
            {
                return null;
            }

            return rootInfo;
        }

        /// <summary>A control where a tooltip was due showed none: twenty of them, with none read yet, is an update that broke them all.</summary>
        private void NoteTooltipSilence(IntPtr owner)
        {
            if (!this.tooltipsRead && this.tooltipSilences.Count < MaxTooltipSilences && this.tooltipSilences.Add(owner) && this.tooltipSilences.Count == MaxTooltipSilences)
            {
                this.TooltipsLost?.Invoke();
            }
        }

        /// <summary>A new game process: the tooltips are judged again.</summary>
        public void ResetTooltips()
        {
            this.tooltipsRead = false;
            this.tooltipSilences.Clear();
        }

        /// <summary>What a widget is made of, for research (dev command focusinfo): its art and its tooltip's markup.</summary>
        public string RawInfo(IntPtr address)
        {
            if (!this.elements.TryReadElement(address, out var info))
            {
                return "unreadable";
            }

            var own = this.elements.TryReadText(address, out _, out var tagged) ? tagged : "(no text)";
            var inner = new List<string>();
            this.CollectArt(info, ArtSearchDepth, inner);
            var root = this.TooltipRoot(info) is { } tooltipRoot ? $"0x{tooltipRoot.Address.ToInt64():X}" : "none";
            return $"art={this.elements.ReadTextureKey(info)} inner art={string.Join(", ", inner)} bookmark symbol={this.MapPinRowSymbol(info)} text={own} tooltip root={root} tooltip={this.TooltipMarkup(info)}";
        }

        /// <summary>The tagged text of the element's tooltip, its keyword keys in English whatever the language.</summary>
        private string TooltipMarkup(in UiElementReader.ElementInfo owner)
        {
            var parts = new List<string>();
            var stack = new Stack<UiElementReader.ElementInfo>();
            if (this.TooltipRoot(owner) is { } root)
            {
                stack.Push(root);
            }

            for (var budget = MaxTooltipNodes; stack.Count > 0 && budget > 0; budget--)
            {
                var node = stack.Pop();
                if (this.elements.TryReadText(node.Address, out var text, out var tagged) && text.Length > 0)
                {
                    parts.Add(tagged);
                }

                foreach (var child in this.elements.ReadChildren(node))
                {
                    if (this.elements.TryReadElement(child, out var element))
                    {
                        stack.Push(element);
                    }
                }
            }

            return string.Join('\n', parts);
        }

        /// <summary>A child caption the game keeps but hides ("Life" over "513" in a 5:4 window), empty for none.</summary>
        private string HiddenCaption(in UiElementReader.ElementInfo info)
        {
            foreach (var childAddress in this.elements.ReadChildren(info))
            {
                if (this.elements.TryReadElement(childAddress, out var child) && !child.IsVisibleFlag &&
                    this.elements.TryReadText(childAddress, out var text) && text.Length > 0 && !BareNumber.IsMatch(text))
                {
                    return text;
                }
            }

            return string.Empty;
        }

        /// <summary>A character sheet widget's number, from the player's stats; null for any other widget.</summary>
        private (string Value, BuildNotes.Attribute? Attribute)? SheetValue(in UiElementReader.ElementInfo info)
        {
            if (this.PlayerStat == null || SheetStats.FromMarkup(this.TooltipMarkup(info)) is not { } sheet || this.PlayerStat(sheet.Stat) is not { } number)
            {
                return null;
            }

            return sheet.Uncapped == null
                ? (number.ToString(System.Globalization.CultureInfo.InvariantCulture), sheet.Attribute)
                : (Announcements.Resistance(number, this.PlayerStat(sheet.Uncapped) ?? number), null);
        }

        /// <summary>
        ///     Lines of the tooltip the game shows for this element, in reading order; a text's own children (keyword
        ///     link boxes) are skipped and hidden lines ("Account-bound") left out.
        /// </summary>
        private List<string> TooltipLines(in UiElementReader.ElementInfo owner) =>
            this.TooltipRoot(owner) is { } root ? this.LinesOf(root) : new List<string>();

        /// <summary>
        ///     The tooltip of the first visible descendant that owns one, at most <paramref name="depth"/> levels down: a frame whose
        ///     picture holds it (a Conquerors troop slot: the portrait names the troop, the frame only shows its count).
        /// </summary>
        private List<string> DescendantTooltipLines(in UiElementReader.ElementInfo owner, int depth)
        {
            foreach (var address in this.elements.ReadChildren(owner))
            {
                if (!this.elements.TryReadElement(address, out var child) || !child.IsVisibleFlag)
                {
                    continue;
                }

                if (this.TooltipRootAt(child, GameLayout.Element.TooltipsOffset) is { } root)
                {
                    return this.LinesOf(root);
                }

                if (depth > 1 && this.DescendantTooltipLines(child, depth - 1) is { Count: > 0 } lines)
                {
                    return lines;
                }
            }

            return new List<string>();
        }

        /// <summary>
        ///     The lines of each tooltip the element owns: a passive node with a Build Planner note keeps the note in a tooltip of
        ///     its own, before the node's (2026-11-07).
        /// </summary>
        /// <param name="owner">The element.</param>
        /// <param name="asides">When given, gets the button hints and the red notices without numbers instead of the lines.</param>
        private List<List<string>> TooltipEntries(in UiElementReader.ElementInfo owner, List<string>? asides = null)
        {
            var entries = new List<List<string>>();
            if (this.TooltipRoot(owner) == null || !this.reader.TryRead<StdVector>(owner.Address + GameLayout.Element.TooltipsOffset, out var tooltips))
            {
                return entries;
            }

            // An entry's size moves with the game (0x18 bytes, 0x20 from 1.0), so each pointer of the vector is tried: only a
            // tooltip's root points back at its owner.
            var pointers = Math.Min((tooltips.Last.ToInt64() - tooltips.First.ToInt64()) / IntPtr.Size, MaxTooltips * MaxTooltipEntryPointers);
            var seen = new HashSet<IntPtr>();
            for (var index = 0; index < pointers && entries.Count < MaxTooltips; index++)
            {
                if (this.reader.TryRead<IntPtr>(tooltips.First + (index * IntPtr.Size), out var root) && seen.Add(root) &&
                    this.elements.TryReadElement(root, out var rootInfo) && rootInfo.Raw.ParentPtr == owner.Address)
                {
                    entries.Add(this.LinesOf(rootInfo, asides));
                }
            }

            return entries;
        }

        /// <summary>The roots of the tooltips an element owns, which point back at it without being among its children.</summary>
        private List<UiElementReader.ElementInfo> TooltipRoots(in UiElementReader.ElementInfo owner)
        {
            var roots = new List<UiElementReader.ElementInfo>();
            if (!this.reader.TryRead<StdVector>(owner.Address + GameLayout.Element.TooltipsOffset, out var tooltips) || tooltips.First == IntPtr.Zero ||
                tooltips.Last.ToInt64() < tooltips.First.ToInt64())
            {
                return roots;
            }

            var pointers = Math.Min((tooltips.Last.ToInt64() - tooltips.First.ToInt64()) / IntPtr.Size, MaxTooltips * MaxTooltipEntryPointers);
            var seen = new HashSet<IntPtr>();
            for (var index = 0; index < pointers && roots.Count < MaxTooltips; index++)
            {
                if (this.reader.TryRead<IntPtr>(tooltips.First + (index * IntPtr.Size), out var root) && root != IntPtr.Zero && seen.Add(root) &&
                    this.elements.TryReadElement(root, out var rootInfo) && rootInfo.Raw.ParentPtr == owner.Address && rootInfo.IsVisibleFlag)
                {
                    roots.Add(rootInfo);
                }
            }

            return roots;
        }

        private List<string> LinesOf(in UiElementReader.ElementInfo rootInfo, List<string>? asides = null)
        {
            var lines = new List<string>();
            var stack = new Stack<UiElementReader.ElementInfo>();
            stack.Push(rootInfo);
            var budget = MaxTooltipNodes;
            var glyph = string.Empty;
            var currency = string.Empty;
            var priced = false;
            var pricedRow = -1;
            var unmet = new List<string>();
            while (stack.Count > 0 && budget-- > 0)
            {
                var node = stack.Pop();
                var key = this.elements.ReadTextureKey(node);
                if (key != null && ControllerGlyphs.FromTextureKey(key) is { Length: > 0 } button)
                {
                    glyph = button; // an action line's button image ("Unequip" beside its glyph): spoken with the next line
                    continue;
                }

                if (key != null && (CurrencyIcons.FromTextureKey(key) ?? InlineIcons.PriceUnit(key)) is { } unit)
                {
                    currency = unit; // a price: the coin icon, then the amount
                    continue;
                }

                if (key != null && TroopIcons.Word(key) is { } word)
                {
                    // A Conquerors troop's tags and weakness, pictures with no text: "Humano, Cuerpo a cuerpo, débil a fuego".
                    if (!lines.Contains(word))
                    {
                        lines.Add(word);
                    }

                    continue;
                }

                if (this.elements.TryReadText(node.Address, out var text, out var tagged) && text.Length > 0)
                {
                    if (currency.Length > 0 && pricedRow < 0 && !text.Any(char.IsDigit) && text.TrimEnd().EndsWith(':'))
                    {
                        // The coin before its row's label ("Costo:" then "113", a Conquerors troop): the amount ends that row.
                        lines.Add(text.Trim());
                        pricedRow = lines.Count - 1;
                        continue;
                    }

                    if (currency.Length > 0 && pricedRow >= 0)
                    {
                        lines[pricedRow] = $"{lines[pricedRow]} {Announcements.Amount(text, currency, this.elements.IsTextRed(node.Address))}";
                        (currency, pricedRow) = (string.Empty, -1);
                        continue;
                    }

                    if (currency.Length > 0)
                    {
                        // Said right after the item's name: what it costs matters before its stats.
                        lines.Insert(Math.Min(1, lines.Count), Announcements.Amount(text, currency, this.elements.IsTextRed(node.Address)));
                        currency = string.Empty;
                        priced = true;
                        continue;
                    }

                    var hinted = ControllerGlyphs.HasGlyphs(tagged);
                    if (hinted)
                    {
                        // "<<xbox_button_a>> to use": the stripped copy drops the button; speak it in place, line by line.
                        text = string.Join('\n', tagged.Split('\n').Select(line => KeywordLink.Replace(ControllerGlyphs.Render(line), ShownText)));
                    }

                    // Tooltip texts carry the layout's line wrapping; a one-text tooltip starts with its title line.
                    var wrapped = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                    if (lines.Count == 0 && wrapped.Length > 1)
                    {
                        lines.Add(wrapped[0]);
                        wrapped = wrapped[1..];
                    }

                    var line = Announcements.WithButton(Announcements.Flatten(string.Join('\n', wrapped)), glyph);
                    // Only the unmet value is coloured inside the line: the line stays where it is, what is unmet goes first.
                    var marked = UnmetRequirements.Of(tagged);
                    unmet.AddRange(marked.Where(requirement => !unmet.Contains(requirement)));
                    if (marked.Count == 0 && line.Any(char.IsDigit) && line.Any(char.IsLetter) && this.elements.IsTextRed(node.Address))
                    {
                        // A requirement drawn in red is one the character does not meet (D2R "cannot equip" reasons):
                        // gathered and said right after the name (and price); red lines without numbers (Corrupted,
                        // Unidentified) are states, not requirements, and a red bare number is a count (a Conquerors troop
                        // slot whose stack is on the cursor, "No puedes usarlo: 0", 2026-12-12).
                        glyph = string.Empty;
                        if (!unmet.Contains(line))
                        {
                            unmet.Add(line);
                        }

                        continue;
                    }

                    if (asides != null && line.Length > 0 && (hinted || glyph.Length > 0 || this.elements.IsTextRed(node.Address)))
                    {
                        // "Seleccionar, A", "Mantén presionado A para…", "No cumples los requisitos": the caller says them apart, or not.
                        glyph = string.Empty;
                        asides.Add(line);
                        continue;
                    }

                    glyph = string.Empty;
                    if (line.Length > 0 && !lines.Contains(line))
                    {
                        lines.Add(line);
                    }

                    continue;
                }

                var children = this.elements.ReadChildren(node);
                for (var i = children.Length - 1; i >= 0; i--)
                {
                    if (this.elements.TryReadElement(children[i], out var child) && child.IsVisibleFlag)
                    {
                        stack.Push(child);
                    }
                }
            }

            if (glyph.Length > 0 && lines.Count > 0)
            {
                lines[^1] = Announcements.WithButton(lines[^1], glyph);
            }

            if (unmet.Count > 0)
            {
                lines.Insert(Math.Min(priced ? 2 : 1, lines.Count), Announcements.Unmet(string.Join(", ", unmet)));
            }

            if (lines.Count > 1 && EnglishName.IsMatch(lines[1]))
            {
                lines.RemoveAt(1);
            }

            return lines;
        }
    }
}
