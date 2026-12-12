namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     The Conquerors' battlefield for <see cref="ScreenNarrator"/>: whether a troop stands on the focused position, which
    ///     only the hint bar tells, and the power placed once a move settles (docs/research/conquerors-league.md).
    /// </summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>The hint bar followed the focus 180 to 300 ms later (log of 2026-12-12): read it after this.</summary>
        private const int HintBarSettleMs = 450;

        /// <summary>A pick-up and its drop redraw the power texts within a second: say them once they stay.</summary>
        private const int PowerSettleMs = 700;

        private static readonly Regex Integer = new(@"\d+", RegexOptions.Compiled);

        /// <summary>The battlefield position focused and when; null when the focus is elsewhere or it was said.</summary>
        private (IntPtr Address, bool Held, long At)? battlefieldSpot;

        /// <summary>When a power text of the battlefield last changed; null once said.</summary>
        private long? fieldPowerChangedAt;

        private string fieldPowerSaid = string.Empty;

        /// <summary>What a battlefield text is (set by the plugin).</summary>
        public Func<IntPtr, BattlefieldReadout>? BattlefieldReadoutOf { get; set; }

        private void NoteBattlefieldSpot(AccessibleUiNode node) =>
            this.battlefieldSpot = node.Battlefield == BattlefieldSpot.None
                ? null
                : (node.Address, node.Battlefield == BattlefieldSpot.PositionWithTroopHeld, Environment.TickCount64);

        /// <summary>
        ///     After the position: "con tropa" when the bar offers to remove one (Y), else "libre"; with a troop held, the game's
        ///     own word for A ("Colocar", "Reemplazar"), since both bars then offer A and B only.
        /// </summary>
        private void TickBattlefieldSpot()
        {
            if (this.battlefieldSpot is not { } spot || Environment.TickCount64 - spot.At < HintBarSettleMs)
            {
                return;
            }

            this.battlefieldSpot = null;
            var legends = this.seenSnapshot?.Layers.Where(layer => layer.IsHintBar).SelectMany(layer => layer.Texts)
                .Where(text => text.Button.Length > 0).ToList() ?? new List<ScreenText>();
            var said = spot.Held
                ? legends.FirstOrDefault(text => text.Button == ControllerGlyphs.Interact)?.Text
                : legends.Count == 0 ? null : legends.Any(text => text.Button == ControllerGlyphs.Top) ? Announcements.PositionTaken : Announcements.PositionFree;
            if (said is { Length: > 0 })
            {
                this.Speak("battlefield position", said, false);
            }
        }

        /// <summary>
        ///     The battlefield's power texts redrawn by a move, kept out of what is said with it: every pick-up and drop repeated
        ///     the whole refusal and the bars ("96, 18 poder de ejército", 2026-12-12). They are said once they settle.
        /// </summary>
        /// <param name="otherBars">Also the enemy's and the army's bars, which a number change alone may label elsewhere ("Tu poder: 42").</param>
        private bool IsBattlefieldReadout(ScreenText text, bool otherBars = true)
        {
            if (this.BattlefieldReadoutOf?.Invoke(text.Address) is not { } kind || kind == BattlefieldReadout.None ||
                (kind == BattlefieldReadout.OtherPower && !otherBars))
            {
                return false;
            }

            this.fieldPowerChangedAt = Environment.TickCount64;
            return true;
        }

        /// <summary>"Poder en el campo: 24 de 42" once the battlefield's power texts stayed unchanged a moment, when it changed.</summary>
        private void TickFieldPower()
        {
            if (this.fieldPowerChangedAt is not { } changed || Environment.TickCount64 - changed < PowerSettleMs || this.seenSnapshot is not { } snapshot)
            {
                return;
            }

            this.fieldPowerChangedAt = null;
            int? placed = null, required = null;
            foreach (var text in snapshot.Layers.SelectMany(layer => layer.Texts))
            {
                switch (this.BattlefieldReadoutOf?.Invoke(text.Address))
                {
                    case BattlefieldReadout.FieldPower:
                        placed = FirstInteger(text.Text);
                        break;
                    case BattlefieldReadout.Requirement:
                        // Its last number is the power required ("Actual: 24", then "Requerido: 42").
                        required = Integer.Matches(text.Text) is { Count: > 0 } numbers ? int.Parse(numbers[^1].Value) : null;
                        break;
                }
            }

            var line = placed is { } power ? Announcements.FieldPower(power, required) : string.Empty;
            if (line.Length > 0 && line != this.fieldPowerSaid)
            {
                this.fieldPowerSaid = line;
                this.Speak("battlefield power", line, false);
            }

            static int? FirstInteger(string text) => Integer.Match(text) is { Success: true } number ? int.Parse(number.Value) : null;
        }
    }
}
