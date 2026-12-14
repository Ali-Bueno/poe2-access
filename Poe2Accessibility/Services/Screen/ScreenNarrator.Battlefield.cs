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

        /// <summary>The power the battle needs, from the start button's refusal: it is gone once the power is there.</summary>
        private int? powerRequired;

        /// <summary>The enemy's power last said, so it comes once per battle.</summary>
        private int? enemyPowerSaid;

        /// <summary>When a power text of the battlefield last changed; null once said.</summary>
        private long? fieldPowerChangedAt;

        private string fieldPowerSaid = string.Empty;

        /// <summary>What a battlefield text is (set by the plugin).</summary>
        public Func<IntPtr, BattlefieldReadout>? BattlefieldReadoutOf { get; set; }

        /// <summary>
        ///     A battlefield position's side (null while the layout is unknown), whether a troop is held, and what the window shows
        ///     beside it: the lane's enemy squads and the held troop's matchup (set by the plugin).
        /// </summary>
        public Func<IntPtr, (bool? Enemy, bool Held, string News)>? BattleSpotOf { get; set; }

        /// <summary>A battlefield position shown free: the troop remembered on it is gone (set by the plugin).</summary>
        public Action<IntPtr>? BattleSpotFreed { get; set; }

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
        ///     After the position, from its hint bar and the battle window's cards. With no troop held: "con tropa" when it offers
        ///     to remove one (Y), "libre" when A does something else (it said the game's "Seleccionar unidad" until an occupied
        ///     position had taught that word, 2026-12-13), nothing more on the enemy's, whose place already says so. With a troop
        ///     held: the game's word for A ("Colocar", "Reemplazar"), the enemy squads of the lane and what the troop gains or loses
        ///     against them (the right panel shows the lane's squads only then, 2026-12-13).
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
            var press = legends.FirstOrDefault(text => text.Button == ControllerGlyphs.Interact)?.Text ?? string.Empty;
            var (enemy, held, news) = this.BattleSpotOf?.Invoke(spot.Address) ?? (null, false, string.Empty);
            var said = enemy == true ? string.Empty
                : held ? press
                : legends.Any(text => text.Button == ControllerGlyphs.Top) ? Announcements.PositionTaken
                : press.Length > 0 ? Announcements.PositionFree
                : legends.Count > 0 && enemy is null ? Announcements.PositionEnemy
                : string.Empty;
            if (said == Announcements.PositionFree)
            {
                this.BattleSpotFreed?.Invoke(spot.Address);
            }

            var line = Announcements.Sentences(new[] { said, news });
            if (line.Length > 0)
            {
                this.Speak("battlefield position", line, false);
            }
        }

        /// <summary>
        ///     The battlefield's texts redrawn by a move, kept out of what is said with it: every pick-up and drop repeated the
        ///     whole refusal and the bars ("96, 18 poder de ejército", 2026-12-12; "409 poder del enemigo, 180 poder en el campo"
        ///     as the held troop's layer closed, 2026-12-13), and the cards' "Poder: 5 (50)". The power is said once it settles.
        /// </summary>
        /// <param name="otherBars">Also the enemy's and the army's bars, which a number change alone may label elsewhere ("Tu poder: 42").</param>
        /// <param name="note">Whether a readout counts as a change to say once it settles.</param>
        private bool IsBattlefieldReadout(ScreenText text, bool otherBars = true, bool note = true)
        {
            if (this.BattlefieldReadoutOf?.Invoke(text.Address) is not { } kind || kind == BattlefieldReadout.None ||
                (kind is BattlefieldReadout.OtherPower or BattlefieldReadout.EnemyPower && !otherBars))
            {
                return false;
            }

            this.fieldPowerChangedAt = note && kind != BattlefieldReadout.Card ? Environment.TickCount64 : this.fieldPowerChangedAt;
            return true;
        }

        /// <summary>
        ///     Once the battlefield's power texts stayed unchanged a moment, when they changed: "Poder en el campo: 24 de 42" while
        ///     short, then whether the battle can start: the start button's other refusal ("Esta misión requiere un arma de asedio
        ///     …", never said before, 2026-12-13) or that it is ready. The enemy's power comes with the first.
        /// </summary>
        private void TickFieldPower()
        {
            if (this.fieldPowerChangedAt is not { } changed || Environment.TickCount64 - changed < PowerSettleMs || this.seenSnapshot is not { } snapshot)
            {
                return;
            }

            this.fieldPowerChangedAt = null;
            int? placed = null, required = null, enemy = null;
            string? refusal = null;
            foreach (var text in snapshot.Layers.SelectMany(layer => layer.Texts))
            {
                switch (this.BattlefieldReadoutOf?.Invoke(text.Address))
                {
                    case BattlefieldReadout.FieldPower:
                        placed = FirstInteger(text.Text);
                        break;
                    case BattlefieldReadout.EnemyPower:
                        enemy = FirstInteger(text.Text);
                        break;
                    case BattlefieldReadout.Requirement:
                        // Its last number is the power required ("Actual: 24", then "Requerido: 42").
                        required = Integer.Matches(text.Text) is { Count: > 0 } numbers ? int.Parse(numbers[^1].Value) : null;
                        break;
                    case BattlefieldReadout.Refusal when text.Text.Trim().Length > 0:
                        refusal = text.Text.Trim();
                        break;
                }
            }

            if (placed is not { } power)
            {
                (this.fieldPowerSaid, this.enemyPowerSaid) = (string.Empty, null);
                return;
            }

            this.powerRequired = required ?? this.powerRequired;
            var line = required is { } needed ? Announcements.FieldPower(power, needed) : Announcements.FieldPowerEnough(power, this.powerRequired, refusal);
            if (line == this.fieldPowerSaid)
            {
                return;
            }

            this.fieldPowerSaid = line;
            if (enemy is { } theirs && theirs != this.enemyPowerSaid)
            {
                this.enemyPowerSaid = theirs;
                line = Announcements.Sentences(new[] { line, Announcements.EnemyPower(theirs) });
            }

            this.Speak("battlefield power", line, false);

            static int? FirstInteger(string text) => Integer.Match(text) is { Success: true } number ? int.Parse(number.Value) : null;
        }
    }
}
