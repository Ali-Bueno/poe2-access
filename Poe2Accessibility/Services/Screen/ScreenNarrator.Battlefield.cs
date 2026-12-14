namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     The Conquerors' battlefield for <see cref="ScreenNarrator"/>: whether a troop stands on the focused position, which
    ///     only the hint bar tells, and the power placed once a move settles (docs/research/conquerors-league.md).
    /// </summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>The hint bar followed the focus 180 to 300 ms later (log of 2026-12-12): read it after this.</summary>
        private const int HintBarSettleMs = 450;

        /// <summary>The cards beside the field show what stands on the focused position about half a second after it (live 2026-12-13): waited for this long at most.</summary>
        private const int CardWaitMs = 1500;

        /// <summary>A pick-up and its drop redraw the power texts within a second: say them once they stay.</summary>
        private const int PowerSettleMs = 700;

        /// <summary>How often the open battlefield's power is read again with no change seen (<see cref="TickFieldPower"/>).</summary>
        private const int PowerPollMs = 1000;

        private long fieldPowerPolledAt;

        /// <summary>A's words on the battlefield with nothing held: a stale bar, never "free" or "replace", with a troop held.</summary>
        private readonly HashSet<string> battleBrowseWords = new(StringComparer.Ordinal);


        /// <summary>The battlefield position focused and when; null when the focus is elsewhere or it was said.</summary>
        private (IntPtr Address, long At)? battlefieldSpot;

        /// <summary>The battlefield position focused, while one is, and what was said of it after its name.</summary>
        private IntPtr? battlefieldFocus;

        private string battlefieldSaid = string.Empty;

        /// <summary>The hint bar's word for A on a troop with nothing held ("Recoger"): still shown a moment after the pick-up.</summary>
        private string? battlePickWord;

        /// <summary>The bar's words for A with a troop held, learned on positions known free or taken ("Colocar", "Reemplazar").</summary>
        private string? battlePlaceWord;

        private string? battleReplaceWord;

        /// <summary>The troop held last said ("Llevas Taumaturgo de hierro, 15"), so a new one is said once.</summary>
        private string? battleHeldTold;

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
        public Func<IntPtr, bool, (bool? Enemy, bool Held, bool? Taken, string? Carried, string? News)>? BattleSpotOf { get; set; }

        /// <summary>A battlefield position shown free: the troop remembered on it is gone (set by the plugin).</summary>
        public Action<IntPtr>? BattleSpotFreed { get; set; }

        /// <summary>The battlefield's power and start state, from the text of either power bar (set by the plugin).</summary>
        public Func<IntPtr, BattlePower?>? BattlePowerAt { get; set; }

        private void NoteBattlefieldSpot(AccessibleUiNode node)
        {
            this.battlefieldSpot = node.IsBattlefieldPosition ? (node.Address, Environment.TickCount64) : null;
            this.battlefieldFocus = node.IsBattlefieldPosition ? node.Address : null;
            this.battlefieldSaid = string.Empty;
        }

        /// <summary>
        ///     A card beside the field changed with the focus kept: A picked the troop on the focused position up, or put the one
        ///     held down (nothing was said of it, 2026-12-13). The position is read again; a line already said is not.
        /// </summary>
        private void RereadBattlefieldSpot()
        {
            if (this.battlefieldFocus is { } focused && this.battlefieldSpot is null)
            {
                this.battlefieldSpot = (focused, Environment.TickCount64);
            }
        }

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
        ///     What A does on a position with a troop held: "libre" where it puts the troop down, else the bar's own word
        ///     ("Reemplazar": the troop there goes where the one held came from). The two words are told apart by the positions
        ///     whose troop or emptiness is known, and until then by the game's word for putting a thing down ("Colocar",
        ///     ClientStrings HideoutLegendPlace, the same word as the battlefield's in Spanish and English).
        /// </summary>
        private string HeldPress(string press, bool? spotTaken)
        {
            if (press.Length == 0 || press == this.battlePickWord || this.battleBrowseWords.Any(word => word.StartsWith(press, StringComparison.Ordinal)))
            {
                // Or any word A has with nothing held: a troop just put down from the army keeps the army's "Seleccionar" and
                // was said "Seleccionar" when lifted again (2026-12-14).
                // The position it was just lifted from keeps the bar of the pick-up until the focus moves (2026-12-14).
                return spotTaken == false ? Announcements.PositionFree : string.Empty;
            }

            if (spotTaken == false)
            {
                (this.battlePlaceWord, this.battleReplaceWord) = (press, this.battleReplaceWord == press ? null : this.battleReplaceWord);
            }
            else if (spotTaken == true)
            {
                (this.battleReplaceWord, this.battlePlaceWord) = (press, this.battlePlaceWord == press ? null : this.battlePlaceWord);
            }

            // The game's own word for placing comes first: learnt from a position wrongly thought free, the word was another one
            // and a free position said the bar's "Colocar" (2026-12-14).
            var place = this.Trials.Text(TrialCatalog.HideoutPlaceLabel) is { Length: > 0 } put ? put : this.battlePlaceWord;
            var free = press == place || (place == null && this.battleReplaceWord != null && press != this.battleReplaceWord);
            return free ? Announcements.PositionFree : press;
        }

        /// <summary>
        ///     After the position, from its hint bar and the battle window's cards. With no troop held: the troop on it, from its
        ///     card, or "con tropa" when only the bar's Y (remove) tells; "libre" when A does something else (it said the game's
        ///     "Seleccionar unidad" until an occupied position had taught that word, 2026-12-13); the squad on one of the enemy's.
        ///     With a troop held: "libre" or the bar's word for A on a taken position ("Reemplazar"), then the lane's enemy squads,
        ///     the player's other troops there and what the troop gains or loses against the squads. The bar's legends are said
        ///     once per opening, so moving between two free or two taken positions said neither (the owner, 2026-12-14: "no dice
        ///     cuando puedo reemplazar o no… o cuando está libre"). The cards come later than the bar: they are waited for a moment.
        /// </summary>
        private void TickBattlefieldSpot()
        {
            if (this.battlefieldSpot is not { } spot || Environment.TickCount64 - spot.At < HintBarSettleMs)
            {
                return;
            }

            var legends = this.seenSnapshot?.Layers.Where(layer => layer.IsHintBar).SelectMany(layer => layer.Texts)
                .Where(text => text.Button.Length > 0).ToList() ?? new List<ScreenText>();
            var press = legends.FirstOrDefault(text => text.Button == ControllerGlyphs.Interact)?.Text ?? string.Empty;
            var taken = legends.Any(text => text.Button == ControllerGlyphs.Top);
            var final = Environment.TickCount64 - spot.At >= CardWaitMs;
            var (enemy, held, spotTaken, carried, news) = this.BattleSpotOf?.Invoke(spot.Address, final) ?? (null, false, null, null, string.Empty);
            if (news is null && (enemy == true || held || taken) && !final)
            {
                return; // its card is not shown yet
            }

            if (!held && taken && press.Length > 0)
            {
                this.battlePickWord = press; // "Recoger": the word for A on a troop with nothing held
            }

            // "Recoger", "Seleccionar unidad": A's words with nothing held. Not the held troop's words: a troop just put down
            // leaves "Colocar" on the bar until the focus moves (the siege weapon, 2026-12-14).
            if (!held && press.Length > 0 && press != this.Trials.Text(TrialCatalog.HideoutPlaceLabel) && press != this.battleReplaceWord)
            {
                this.battleBrowseWords.Add(press);
            }

            this.battlefieldSpot = null;
            this.log.Debug($"Battlefield position 0x{spot.Address.ToInt64():X}: enemy={enemy} held={held} taken={taken} press=\"{press}\" news=\"{news}\"");
            news ??= string.Empty;
            var said = enemy == true ? string.Empty
                : held ? this.HeldPress(press, spotTaken)
                : taken ? (news.Length > 0 ? string.Empty : Announcements.PositionTaken)
                : news.Length > 0 ? string.Empty // the siege weapon's position, which says itself whether the weapon is there
                : press.Length > 0 ? Announcements.PositionFree
                : legends.Count > 0 && enemy is null ? Announcements.PositionEnemy
                : string.Empty;
            if (said == Announcements.PositionFree)
            {
                this.BattleSpotFreed?.Invoke(spot.Address);
            }

            // The troop held first: read again without it, the line is part of the one said (TickFieldPower re-reads it).
            var carriedNews = held && carried is { } troop && troop != this.battleHeldTold ? Announcements.TroopHeld(troop) : string.Empty;
            this.battleHeldTold = held ? carried ?? this.battleHeldTold : enemy == true ? this.battleHeldTold : null;
            var line = Announcements.Sentences(new[] { carriedNews, Announcements.Capitalised(said), news });
            if (line.Length > 0 && !this.battlefieldSaid.Contains(line, StringComparison.Ordinal)) // read again after the pick-up, without its "Llevas"
            {
                this.battlefieldSaid = line;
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
                (kind == BattlefieldReadout.OtherPower && !otherBars))
            {
                return false;
            }

            this.fieldPowerChangedAt = note && kind != BattlefieldReadout.Card ? Environment.TickCount64 : this.fieldPowerChangedAt;
            if (note && kind == BattlefieldReadout.Card)
            {
                this.RereadBattlefieldSpot();
            }

            return true;
        }

        /// <summary>
        ///     Once the battlefield's power texts stayed unchanged a moment, when they changed: "Poder en el campo: 24 de 42" while
        ///     short, then whether the battle can start: the start button's other refusal ("Esta misión requiere un arma de asedio
        ///     …", never said before, 2026-12-13) or that it is ready. The enemy's power comes with the first.
        /// </summary>
        private void TickFieldPower()
        {
            var now = Environment.TickCount64;
            var polled = false;
            if (this.fieldPowerChangedAt is null && this.fieldPowerSaid.Length > 0 && now - this.fieldPowerPolledAt >= PowerPollMs)
            {
                // A refusal that goes away is no screen change (the siege weapon put down, 2026-12-14: the battle was ready and
                // nothing said so): while the battlefield is open its power is read again now and then, said only when changed.
                this.fieldPowerPolledAt = now;
                this.fieldPowerChangedAt = now - PowerSettleMs;
                polled = true;
            }

            if (this.fieldPowerChangedAt is not { } changed || now - changed < PowerSettleMs || this.seenSnapshot is not { } snapshot)
            {
                return;
            }

            this.fieldPowerChangedAt = null;
            var bar = snapshot.Layers.SelectMany(layer => layer.Texts)
                .FirstOrDefault(text => this.BattlefieldReadoutOf?.Invoke(text.Address) is BattlefieldReadout.FieldPower or BattlefieldReadout.EnemyPower);
            if (bar is null || this.BattlePowerAt?.Invoke(bar.Address) is not { } state)
            {
                (this.fieldPowerSaid, this.enemyPowerSaid) = (string.Empty, null);
                return;
            }

            var (power, enemy, required, refusal) = (state.Field, state.Enemy, state.Required, state.Refusal);
            if (!polled)
            {
                this.RereadBattlefieldSpot(); // a troop put down or swapped: what stands on the focused position now (it was not said, 2026-12-13)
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
        }
    }
}
