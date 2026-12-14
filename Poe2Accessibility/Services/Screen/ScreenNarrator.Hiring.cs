namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     The Conquerors' mission map for <see cref="ScreenNarrator"/>: what the hire box offers and what it hired, and a pin's
    ///     tooltip said name first (docs/research/conquerors-league.md, "Recruiting and the map's pins").
    /// </summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>How often the hire box is looked for and read.</summary>
        private const int HirePollMs = 300;

        /// <summary>The gold takes this long to go down after the box closes on a hire; past it nothing was hired.</summary>
        private const int HireGoldWaitMs = 3000;

        /// <summary>The hire box shown in a layer, read now (set by the plugin).</summary>
        public Func<IntPtr, HireWindow?>? HireWindowIn { get; set; }

        /// <summary>The face each text of a map tooltip is drawn in; empty when they are not the world map's (set by the plugin).</summary>
        public Func<IReadOnlyList<ScreenText>, IReadOnlyList<string>>? MapTooltipFonts { get; set; }

        /// <summary>What a pin's monster level text starts with (set by the plugin).</summary>
        public Func<string>? PinLevelStart { get; set; }

        private HireWindow? hireOpen;
        private string hireSaid = string.Empty;
        private string hireSeen = string.Empty;
        private long hirePolledAt;
        private string hireGold = string.Empty;
        private (HireWindow Window, string Gold, long At)? hireClosed;

        /// <summary>
        ///     The box opens with its offer, a changed amount or total is said once it holds, and a box that closed with the gold
        ///     down was a hire: the troops and the gold left.
        /// </summary>
        private void TickHiring()
        {
            var now = Environment.TickCount64;
            if (!this.inGame || this.HireWindowIn == null || now - this.hirePolledAt < HirePollMs)
            {
                return;
            }

            this.hirePolledAt = now;
            var layer = this.FocusLayer?.Invoke() ?? IntPtr.Zero;
            var window = layer == IntPtr.Zero ? null : this.HireWindowIn(layer);
            var gold = this.seenSnapshot == null ? string.Empty : GoldOnBar(this.seenSnapshot, null);
            if (window != null)
            {
                var offer = window.Offer;
                if (this.hireOpen == null)
                {
                    // Said at the next poll, after the box's focus line: said at once, that line cut it off (2026-12-14).
                    this.hireSaid = string.Empty;
                }
                else if (offer != this.hireSaid && offer == this.hireSeen)
                {
                    var first = this.hireSaid.Length == 0;
                    this.hireSaid = offer;
                    this.Speak(first ? "hire box" : "hire amount", first ? Announcements.Sentences(new[] { offer }.Concat(window.Notes)) : offer, !first);
                }

                this.hireSeen = offer;
                (this.hireOpen, this.hireGold) = (window, gold.Length > 0 ? gold : this.hireGold);
                return;
            }

            if (this.hireOpen is { } closed)
            {
                this.hireClosed = (closed, this.hireGold, now);
                this.hireOpen = null;

                // The map stays open under the box, so its opening line would stay "said": opened again it said only the
                // button (2026-12-14).
                if (this.lastContext == closed.Intro)
                {
                    this.lastContext = string.Empty;
                }
            }

            if (this.hireClosed is not { } done)
            {
                return;
            }

            var before = MissionPinLine.Digits(done.Gold);
            var after = MissionPinLine.Digits(gold);
            if (before != null && after != null && after < before && done.Window.Count > 0)
            {
                this.hireClosed = null;
                this.Speak("hired", Announcements.HireDone(done.Window.Count, done.Window.Troop, gold), false);
            }
            else if (now - done.At >= HireGoldWaitMs)
            {
                this.hireClosed = null;
            }
        }

        /// <summary>The gold the map's bar shows ("3.650"), the bar being the text that gives gold with supplies and power; empty when none shows.</summary>
        private static string GoldOnBar(ScreenSnapshot snapshot, ISet<IntPtr>? except) =>
            BarOf(snapshot, except).FirstOrDefault(each => each.Unit == Announcements.Gold).Amount ?? string.Empty;

        private static IReadOnlyList<(string Unit, string Amount)> BarOf(ScreenSnapshot snapshot, ISet<IntPtr>? except) =>
            snapshot.Layers.SelectMany(layer => layer.Texts).Where(text => except?.Contains(text.Address) != true)
                .Select(text => MapOpening.Amounts(text.Text)).FirstOrDefault(amounts => amounts.Any(each => each.Unit == Announcements.Gold) && amounts.Count > 1)
            ?? Array.Empty<(string, string)>();

        /// <summary>A pin's tooltip said name first with the verdict on its requirement; empty when the texts are not a pin's.</summary>
        private string MapPinLine(ScreenChange change, ScreenSnapshot snapshot)
        {
            if (this.MapTooltipFonts == null || change.Texts.Count < 2 || this.MapTooltipFonts(change.Texts) is not { Count: > 0 } faces)
            {
                return string.Empty;
            }

            var texts = change.Texts.Select(text => text.Text).ToList();
            var have = BarOf(snapshot, new HashSet<IntPtr>(change.Texts.Select(text => text.Address)))
                .Where(each => MissionPinLine.Digits(each.Amount) != null).ToDictionary(each => each.Unit, each => MissionPinLine.Digits(each.Amount)!.Value);
            this.log.Debug($"Map tooltip: faces [{string.Join("|", faces)}], bar [{string.Join(", ", have.Select(pair => $"{pair.Key} {pair.Value}"))}]");
            return MissionPinLine.Build(texts, MissionPinLine.TitleByFont(texts, faces), this.PinLevelStart?.Invoke() ?? string.Empty, have) ?? string.Empty;
        }
    }
}
