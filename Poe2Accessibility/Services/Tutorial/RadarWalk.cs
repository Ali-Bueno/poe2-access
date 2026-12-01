namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;

    /// <summary>The radar sounds the guided walk teaches, in the order it asks for them.</summary>
    public enum RadarKind
    {
        Wall,
        Open,
        Exit,
    }

    /// <summary>
    ///     The radar learnt by walking (the owner, 2026-12-01: "camina hasta oír una pared, luego una salida"): each kind is
    ///     named the first time the radar plays it, whatever the order; a wall, open floor and a way out are asked for,
    ///     each at most twice, then left to the ear (a way out asked every 25 s through three steps, the live run of
    ///     2026-12-01); a way out the radar does not have is pointed to instead. Pure: the service says the words (docs/tutorial.md §3).
    /// </summary>
    public sealed class RadarWalk
    {
        /// <summary>An instruction not followed by its sound is given again, with the way as it stands then.</summary>
        public const int NudgeMs = 25000;

        /// <summary>How often one kind is asked for before the walk leaves it to the ear.</summary>
        public const int MaxNudges = 2;

        /// <summary>
        ///     The way out last: the walk ended on open floor behind while the way on was to the right, never named (the owner,
        ///     2026-12-01). Asked for where the radar has one; otherwise the service points the way on and skips it.
        /// </summary>
        private static readonly RadarKind[] Order = { RadarKind.Wall, RadarKind.Open, RadarKind.Exit };

        private readonly HashSet<RadarKind> heard = new();
        private long nudgedAt;
        private int nudges;

        public bool Running { get; private set; }

        /// <summary>Whether the pips of unexplored ground were named already.</summary>
        public bool PipsNamed { get; private set; }

        /// <summary>The kind to ask for next; null once all are heard.</summary>
        public RadarKind? Next
        {
            get
            {
                foreach (var kind in Order)
                {
                    if (!this.heard.Contains(kind))
                    {
                        return kind;
                    }
                }

                return null;
            }
        }

        public bool Done => this.Running && this.Next == null;

        /// <summary>The kind a radar reading is; none for an unknown one.</summary>
        public static RadarKind? KindOf(RadarReading reading) => reading switch
        {
            RadarReading.Wall => RadarKind.Wall,
            RadarReading.Open => RadarKind.Open,
            RadarReading.Exit => RadarKind.Exit,
            _ => null,
        };

        public void Start(long now)
        {
            this.heard.Clear();
            this.nudges = 0;
            this.PipsNamed = false;
            this.Running = true;
            this.nudgedAt = now - NudgeMs;
        }

        public void Stop() => this.Running = false;

        /// <summary>A radar cue of this kind played; true the first time, to name it. The next instruction is due once it is named.</summary>
        public bool Heard(RadarKind kind, long now)
        {
            if (!this.Running || !this.heard.Add(kind))
            {
                return false;
            }

            this.nudgedAt = now - NudgeMs;
            this.nudges = 0;
            return true;
        }

        /// <summary>Pips heard: true the first time, to name them with the sound they ended.</summary>
        public bool PipsHeard()
        {
            if (!this.Running || this.PipsNamed)
            {
                return false;
            }

            this.PipsNamed = true;
            return true;
        }

        /// <summary>A kind taken as done without its sound: pointed to instead of asked for.</summary>
        public void Skip(RadarKind kind)
        {
            if (this.heard.Add(kind))
            {
                this.nudges = 0;
            }
        }

        /// <summary>The kind asked for twice and still not heard a while after: left to the ear, the walk goes on. True when it did.</summary>
        public bool Expire(long now)
        {
            if (!this.Running || this.Next is not { } kind || this.nudges < MaxNudges || now - this.nudgedAt < NudgeMs)
            {
                return false;
            }

            this.Skip(kind);
            this.nudgedAt = now - NudgeMs;
            return true;
        }

        public bool NudgeDue(long now) => this.Running && this.Next != null && this.nudges < MaxNudges && now - this.nudgedAt >= NudgeMs;

        public void Nudged(long now)
        {
            this.nudgedAt = now;
            this.nudges++;
        }
    }
}
