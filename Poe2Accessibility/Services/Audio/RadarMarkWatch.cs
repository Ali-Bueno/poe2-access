namespace Poe2Accessibility.Services
{
    using System.Numerics;

    /// <summary>The unexplored mark a radar cue ends in: none, one pip (a dead end a look shows whole), two pips (ground that goes on).</summary>
    public enum RadarMark
    {
        None,
        DeadEnd,
        GoesOn,

        /// <summary>Unexplored ground on the walk to an exit, a boss room or the objective: the exit's cue and two pips.</summary>
        TowardGoal,
    }

    /// <summary>
    ///     One ray's unexplored mark while its reading holds (docs/radar.md, "The mark looked at again"): a way heard as seen
    ///     floor that turns out to lead onto unseen ground sounds again, once the new mark has held over a walk.
    /// </summary>
    public sealed class RadarMarkWatch
    {
        private readonly float confirmCells;
        private readonly long repeatMs;

        /// <summary>The mark last heard on this ray; null until the first look after a reset, which is silent.</summary>
        private RadarMark? heard;
        private RadarMark candidate;
        private Vector2 candidateOrigin;
        private long lastRepeat = long.MinValue / 2;

        /// <param name="confirmCells">How far the player walks with a new mark before it counts.</param>
        /// <param name="repeatMs">The least time between two cues this watch asks for.</param>
        public RadarMarkWatch(float confirmCells, long repeatMs)
        {
            this.confirmCells = confirmCells;
            this.repeatMs = repeatMs;
        }

        public void Reset() => this.heard = null;

        /// <summary>The ray's cue played with this mark.</summary>
        public void Heard(RadarMark mark, Vector2 position)
        {
            this.heard = this.candidate = mark;
            this.candidateOrigin = position;
        }

        /// <summary>One look at the ray's mark, its reading unchanged; true when its cue should sound again with it.</summary>
        public bool Check(long now, Vector2 position, RadarMark mark)
        {
            if (this.heard is not { } last)
            {
                this.Heard(mark, position);
                return false;
            }

            if (mark != this.candidate)
            {
                this.candidate = mark;
                this.candidateOrigin = position;
                return false;
            }

            if (mark == last || Vector2.Distance(position, this.candidateOrigin) < this.confirmCells)
            {
                return false;
            }

            if (mark == RadarMark.None)
            {
                this.heard = RadarMark.None; // the ground ahead is seen now: news only if it changes again
                return false;
            }

            if (now - this.lastRepeat < this.repeatMs)
            {
                return false;
            }

            this.lastRepeat = now;
            this.heard = mark;
            return true;
        }
    }
}
