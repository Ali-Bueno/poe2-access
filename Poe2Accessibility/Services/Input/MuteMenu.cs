namespace Poe2Accessibility.Services
{
    /// <summary>
    ///     The last net under every search of the layout: whatever an update breaks, a menu in which the directions move and
    ///     nothing is ever said is noticed. Told once, when <see cref="Presses"/> presses in a row, of opposite directions
    ///     among them (one way alone may be a list's end), found no control focused and nothing was said after any. Pure.
    /// </summary>
    public sealed class MuteMenu
    {
        /// <summary>Silent presses in a row that say the menus are not read.</summary>
        public const int Presses = 6;

        /// <summary>How long after a press something must be said.</summary>
        public const int AnswerMs = 900;

        private MuteDirections pending;
        private MuteDirections seen;
        private long pressedAt;
        private int silent;
        private bool told;

        /// <summary>
        ///     Per frame. <paramref name="pressed"/>: the directions pressed this frame; <paramref name="menu"/>: a menu is
        ///     up; <paramref name="read"/>: a control is focused or something was said since the last press. True once.
        /// </summary>
        public bool Tick(long now, MuteDirections pressed, bool menu, bool read)
        {
            if (this.told)
            {
                return false;
            }

            if (!menu || read)
            {
                (this.pending, this.seen, this.silent) = (MuteDirections.None, MuteDirections.None, 0);
                return false;
            }

            if (this.pending != MuteDirections.None && (pressed != MuteDirections.None || now - this.pressedAt >= AnswerMs))
            {
                this.seen |= this.pending;
                this.pending = MuteDirections.None;
                this.silent++;
                this.told = this.silent >= Presses &&
                    (this.seen.HasFlag(MuteDirections.Up | MuteDirections.Down) || this.seen.HasFlag(MuteDirections.Left | MuteDirections.Right));
                if (this.told)
                {
                    return true;
                }
            }

            if (pressed != MuteDirections.None)
            {
                (this.pending, this.pressedAt) = (pressed, now);
            }

            return false;
        }

        /// <summary>A new game process: it may be told again.</summary>
        public void Reset()
        {
            (this.pending, this.seen, this.silent, this.told) = (MuteDirections.None, MuteDirections.None, 0, false);
        }
    }

    /// <summary>Directions of the pad, for <see cref="MuteMenu"/>.</summary>
    [System.Flags]
    public enum MuteDirections
    {
        /// <summary>None.</summary>
        None = 0,

        /// <summary>Up.</summary>
        Up = 1,

        /// <summary>Down.</summary>
        Down = 2,

        /// <summary>Left.</summary>
        Left = 4,

        /// <summary>Right.</summary>
        Right = 8,
    }
}
