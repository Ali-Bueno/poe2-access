namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>What became of the player's Stealth.</summary>
    public enum StealthChange
    {
        /// <summary>The player is hidden.</summary>
        Entered,

        /// <summary>An enemy has begun to make the player out: out of its range at once, or Stealth breaks.</summary>
        BeingSeen,

        /// <summary>That enemy lost the player, who is still hidden.</summary>
        NoLongerSeen,

        /// <summary>Stealth ended, by an enemy or by the player's own skill.</summary>
        Ended,
    }

    /// <summary>
    ///     The Shadow's Stealth as news, from the two buffs the game puts on the player (1.0). An enemy takes 1.25 s to make the
    ///     player out (GameConstants StealthBaseDetectionTimeMs), so its beginning is told at the reading that has it, not
    ///     once it has settled as the other buffs are (<see cref="ResourceTracker"/>). Pure.
    /// </summary>
    public sealed class StealthNews
    {
        public const string StealthBuff = "stealth";

        /// <summary>"Impending Detection": "An enemy is about to detect you!".</summary>
        public const string DetectionBuff = "stealth_detection_visual";

        /// <summary>On a monster: it sees farther, after Stealth began or broke near it.</summary>
        public const string HighAlertBuff = "high_alert";

        /// <summary>On a monster: it hardly sees; Stealth has a state of its own beside the ailment.</summary>
        public static readonly string[] BlindedBuffs = { "blinded", "blinded_for_stealth_detection" };

        /// <summary>The detection must have been gone this long to be told as over: on the edge of an enemy's range it comes and goes.</summary>
        public const int ClearHoldMs = 500;

        private bool known;
        private bool hidden;
        private bool seen;
        private long seenAt;

        /// <summary>Whether the player is in Stealth at the last reading.</summary>
        public bool Hidden => this.hidden;

        /// <summary>The BuffDefinitions ids matched, for the data step's check that a patch kept them (<see cref="GameNames"/>).</summary>
        public static IEnumerable<string> IdsMatched => new[] { StealthBuff, DetectionBuff, HighAlertBuff }.Concat(BlindedBuffs);

        /// <summary>Whether a buff of the player's is told here and by nothing else.</summary>
        public static bool Tells(string buffId) => BuffIds.Base(buffId) is StealthBuff or DetectionBuff;

        /// <summary>A new area or character: what is held now is not news.</summary>
        public void Reset() => (this.known, this.hidden, this.seen) = (false, false, false);

        /// <summary>Takes one reading of the player's buffs; null when nothing changed.</summary>
        public StealthChange? Update(bool stealth, bool detection, long nowMs)
        {
            var (first, wasHidden) = (!this.known, this.hidden);
            (this.known, this.hidden) = (true, stealth);
            if (!stealth)
            {
                this.seen = false;
                return !first && wasHidden ? StealthChange.Ended : null;
            }

            if (detection)
            {
                var began = !this.seen;
                (this.seen, this.seenAt) = (true, nowMs);
                return began ? StealthChange.BeingSeen : null;
            }

            if (!wasHidden)
            {
                return first ? null : StealthChange.Entered;
            }

            if (this.seen && nowMs - this.seenAt >= ClearHoldMs)
            {
                this.seen = false;
                return StealthChange.NoLongerSeen;
            }

            return null;
        }
    }
}
