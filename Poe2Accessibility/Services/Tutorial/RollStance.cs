namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     The player's dodge roll from its animation's name (Character.act binds DodgeRoll, DodgeRollBack, ...MoveCancel,
    ///     ...Sprint, their Float and Cannon forms: docs/research/dodge-roll.md §1); a roll starts when the name turns to one.
    /// </summary>
    public sealed class RollStance
    {
        /// <summary>The starts of every roll's Animation Id, checked in the game's files (catalog/game-names.txt).</summary>
        public static readonly string[] Prefixes = { "DodgeRoll", "FloatDodgeRoll", "CannonDodgeRoll" };

        private bool rolling;

        public static bool IsRoll(string? animation) =>
            animation != null && Array.Exists(Prefixes, prefix => animation.StartsWith(prefix, StringComparison.Ordinal));

        /// <summary>True on the frame a roll begins; a roll chained into the next shows as one.</summary>
        public bool Update(string? animation)
        {
            var was = this.rolling;
            this.rolling = IsRoll(animation);
            return this.rolling && !was;
        }

        public void Reset() => this.rolling = false;
    }
}
