namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Poe2Accessibility.Models;

    /// <summary>What a text of the world map's panel is.</summary>
    public enum MapTextKind
    {
        /// <summary>Anything else the map shows beside its canvas: the place under the cursor, the player's card, the resources.</summary>
        Other,
        Title,
        Act,

        /// <summary>Words drawn on the map itself as a decoration ("Ogham county, est. 1132ic…").</summary>
        Inscription,
    }

    /// <summary>Where the player is on the opened map, and what it draws there as left and as done.</summary>
    public sealed record MapHere(string Area, IReadOnlyList<string> Pending, IReadOnlyList<string> Completed)
    {
        /// <summary>The shown areas the player's own area connects to, said when the cursor starts on its pin.</summary>
        public IReadOnlyList<string> Connected { get; init; } = System.Array.Empty<string>();
    }

    /// <summary>
    ///     An act's map opening (the waypoint's, the quest map): its title and act are said at once and the rest in the mod's own
    ///     words once the map has settled (<see cref="Announcements.MapOpened"/>), in the order a player chose on 2026-12-12. Until
    ///     then this holds what the screen reading would say of it. It was about 90 words with the quests last, and a move of the
    ///     cursor cut them off.
    /// </summary>
    public sealed class MapOpening
    {
        /// <summary>The place under the cursor and the quest list are drawn by then (300 to 480 ms, live 2026-12-12).</summary>
        public const int SettleMs = 700;

        /// <summary>The map panel is looked up a few times a second: one not found this soon after its opening is not closed.</summary>
        private const int LookupLagMs = 500;

        /// <summary>Waiting longer than this, the line is not coming and nothing waits for it.</summary>
        private const int GiveUpMs = 3000;

        private readonly Func<IntPtr, MapTextKind> partOf;
        private readonly Func<bool> cursorElsewhere;
        private readonly Func<long> clock;
        private readonly HashSet<string> inscriptionsSaid = new(StringComparer.Ordinal);
        private readonly List<ScreenText> held = new();
        private bool open;
        private bool told;
        private long openedAt;
        private string inscription = string.Empty;

        /// <param name="partOf">What a text of the panel is, by its element.</param>
        /// <param name="cursorElsewhere">Whether the cursor started on another place than the player's (the missions' map): that place is read.</param>
        /// <param name="clock">Milliseconds, for the tests.</param>
        public MapOpening(Func<IntPtr, MapTextKind> partOf, Func<bool> cursorElsewhere, Func<long>? clock = null)
        {
            this.partOf = partOf;
            this.cursorElsewhere = cursorElsewhere;
            this.clock = clock ?? (() => Environment.TickCount64);
        }

        /// <summary>Where the opening's choices are logged (why a map said no opening line, 2026-12-19); none in the tests.</summary>
        public Action<string>? Log { get; set; }

        /// <summary>The player's gold, supplies and army power as the map shows them.</summary>
        public IReadOnlyList<(string Unit, string Amount)> Resources { get; private set; } = Array.Empty<(string, string)>();

        /// <summary>Whether an opened map's line is still to come.</summary>
        public bool Waiting => this.open && !this.told && this.clock() - this.openedAt < GiveUpMs;

        /// <summary>Whether that line can be said now.</summary>
        public bool Due => this.Waiting && this.clock() - this.openedAt >= SettleMs;

        /// <summary>The texts of the map's panel the screen reading says itself; the others wait for the map's line or are never said.</summary>
        public IReadOnlyList<ScreenText> Keep(IReadOnlyList<ScreenText> texts)
        {
            var parts = texts.Select(text => (Text: text, Part: this.partOf(text.Address))).ToList();
            if (!this.open)
            {
                if (!parts.Any(each => each.Part == MapTextKind.Act))
                {
                    return texts; // not an act's map: the Atlas, another panel
                }

                (this.open, this.told, this.openedAt, this.Resources) = (true, false, this.clock(), Array.Empty<(string, string)>());
                this.held.Clear();
                this.Log?.Invoke("Map opening: waiting for its line");
            }
            else if (!this.Waiting && parts.Any(each => each.Part == MapTextKind.Act))
            {
                this.Log?.Invoke($"Map opening: the act's texts came while the last opening is {(this.told ? "told" : "past its wait")}, so no line");
            }

            var kept = new List<ScreenText>(texts.Count);
            foreach (var (text, part) in parts)
            {
                if (part == MapTextKind.Inscription)
                {
                    this.inscription = text.Text;
                }
                else if (part != MapTextKind.Other || !this.Waiting)
                {
                    kept.Add(text);
                }
                else if (!this.IsResource(text.Text, texts))
                {
                    if (this.cursorElsewhere())
                    {
                        this.Log?.Invoke($"Map opening: cursor elsewhere, said as it comes: {text.Text}");
                        kept.Add(text);
                    }
                    else
                    {
                        this.held.Add(text);
                    }
                }
            }

            return kept;
        }

        /// <summary>Whether a text is the player's resources: the map's line of them, the one that names the gold, or one of it drawn again (the army's power).</summary>
        private bool IsResource(string text, IReadOnlyList<ScreenText> texts)
        {
            if (this.Resources.Count == 0)
            {
                this.Resources = texts.Select(each => Amounts(each.Text)).FirstOrDefault(amounts => amounts.Any(each => each.Unit == Announcements.Gold)) ?? this.Resources;
            }

            var own = Amounts(text);
            return own.Count > 0 && own.All(this.Resources.Contains);
        }

        /// <summary>
        ///     Whether the cursor moved on from <paramref name="from"/>, which drops the opening line: to another pin, unless both
        ///     stand for one place. The underground view puts its own pin under the cursor some 150 ms after the area's
        ///     (The Venom Crypts: G3_4, then G3_4_Underground, 2026-12-19), and that is no move.
        /// </summary>
        /// <param name="none">No pin under the cursor, which is no move either.</param>
        /// <param name="placeOf">The place a pin stands for, null for none (a thing within an area, a mission).</param>
        public static bool CursorMoved<T, TPlace>(T from, T to, T none, Func<T, TPlace?> placeOf)
            where T : IEquatable<T>
            where TPlace : struct
        {
            if (to.Equals(none) || to.Equals(from))
            {
                return false;
            }

            return !(placeOf(from) is { } was && placeOf(to) is { } now && was.Equals(now));
        }

        /// <summary>The line was said.</summary>
        public void Told()
        {
            this.told = true;
            this.held.Clear();
        }

        /// <summary>The cursor moved on before the line came: it would only trail behind.</summary>
        public void Drop() => this.Told();

        /// <summary>The map is none this line is for (the ship's, the caravan's): what was held for it, to be said as before.</summary>
        public string GiveBack()
        {
            var texts = ScreenNarrator.Describe(this.held);
            this.Told();
            return texts;
        }

        /// <summary>The map closed. False while it may only not have been found yet.</summary>
        public bool Closed()
        {
            if (this.open && !this.told && this.clock() - this.openedAt < LookupLagMs)
            {
                return false;
            }

            if (this.open)
            {
                this.Log?.Invoke("Map opening: closed");
            }

            this.open = false;
            return true;
        }

        /// <summary>The words drawn on the shown map, the first time in a session; empty after it or without any.</summary>
        public string TakeInscription() =>
            this.inscription.Length > 0 && this.inscriptionsSaid.Add(this.inscription) ? Announcements.MapInscription(this.inscription) : string.Empty;

        /// <summary>The gold, supplies and army power a text gives ("3,947 gold, 31 supplies, 223 army power"); empty for any other.</summary>
        public static IReadOnlyList<(string Unit, string Amount)> Amounts(string text)
        {
            if (text.Length == 0 || !char.IsDigit(text[0]))
            {
                return Array.Empty<(string, string)>();
            }

            var found = new List<(string, string)>();
            foreach (var unit in Announcements.PlayerResources)
            {
                var match = Regex.Match(text, $@"(?:^|, )(\d[\d.,\s]*?) {Regex.Escape(unit)}(?=$|, )", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (match.Success)
                {
                    found.Add((unit, match.Groups[1].Value));
                }
            }

            return found;
        }
    }
}
