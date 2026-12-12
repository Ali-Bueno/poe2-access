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
        private (IntPtr Address, long At)? battlefieldSpot;

        /// <summary>The game's words for selecting a unit ("Seleccionar unidad"), learnt from an occupied position's bar (X).</summary>
        private string selectUnitWords = string.Empty;

        /// <summary>When a power text of the battlefield last changed; null once said.</summary>
        private long? fieldPowerChangedAt;

        private string fieldPowerSaid = string.Empty;

        /// <summary>What a battlefield text is (set by the plugin).</summary>
        public Func<IntPtr, BattlefieldReadout>? BattlefieldReadoutOf { get; set; }

        private void NoteBattlefieldSpot(AccessibleUiNode node) =>
            this.battlefieldSpot = node.IsBattlefieldPosition ? (node.Address, Environment.TickCount64) : null;

        /// <summary>A number change of the battle window: its power is said once it settles.</summary>
        private void NoteBattlefieldNumbers(ScreenChange change)
        {
            if (this.inGame && this.BattlefieldReadoutOf != null)
            {
                foreach (var text in change.Texts)
                {
                    this.IsBattlefieldReadout(text);
                }
            }
        }

        /// <summary>
        ///     After the position, from its hint bar: "con tropa" when it offers to remove one (Y); "libre" when A only selects a
        ///     unit, the action an occupied position offers on X; "del enemigo" when A does nothing there (the enemy's three
        ///     squads stand among the player's four places, 2026-12-12); else the game's own word for A, which with a troop held is
        ///     "Colocar" or "Reemplazar" (it said "libre" over "Reemplazar", and troops were swapped instead of added, 2026-12-12).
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
            if (legends.FirstOrDefault(text => text.Button == ControllerGlyphs.Left) is { } select)
            {
                this.selectUnitWords = select.Text;
            }

            var press = legends.FirstOrDefault(text => text.Button == ControllerGlyphs.Interact)?.Text ?? string.Empty;
            var said = legends.Any(text => text.Button == ControllerGlyphs.Top) ? Announcements.PositionTaken
                : press.Length > 0 && press == this.selectUnitWords ? Announcements.PositionFree
                : legends.Count > 0 && press.Length == 0 ? Announcements.PositionEnemy
                : press;
            if (said.Length > 0)
            {
                this.Speak("battlefield position", said, false);
            }
        }

        /// <summary>
        ///     The battlefield's power texts redrawn by a move, kept out of what is said with it: every pick-up and drop repeated
        ///     the whole refusal and the bars ("96, 18 poder de ejército", 2026-12-12). They are said once they settle.
        /// </summary>
        /// <param name="otherBars">Also the enemy's and the army's bars, which a number change alone may label elsewhere ("Tu poder: 42").</param>
        /// <param name="note">Whether a readout counts as a change to say once it settles.</param>
        private bool IsBattlefieldReadout(ScreenText text, bool otherBars = true, bool note = true)
        {
            if (this.BattlefieldReadoutOf?.Invoke(text.Address) is not { } kind || kind == BattlefieldReadout.None ||
                (kind == BattlefieldReadout.OtherPower && !otherBars))
            {
                return false;
            }

            this.fieldPowerChangedAt = note ? Environment.TickCount64 : this.fieldPowerChangedAt;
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
