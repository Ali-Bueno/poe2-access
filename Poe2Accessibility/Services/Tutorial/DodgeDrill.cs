namespace Poe2Accessibility.Services
{
    using System;

    public enum DrillVerdict
    {
        InTime,
        Early,
        Late,

        /// <summary>No roll came for the blow.</summary>
        Missed,
    }

    public enum DrillEventKind
    {
        None,

        /// <summary>Play the dodge warning now, on <see cref="DrillEvent.Left"/>'s side.</summary>
        Warn,

        /// <summary>A blow judged.</summary>
        Verdict,

        /// <summary>The round's last blow judged: <see cref="DrillEvent.Passed"/> says how it went.</summary>
        RoundOver,
    }

    public readonly record struct DrillEvent(DrillEventKind Kind, bool Left = false, DrillVerdict Verdict = DrillVerdict.Missed, int InTime = 0, bool Passed = false);

    /// <summary>
    ///     The safe dodge drill (docs/tutorial.md §5): the real warning at random moments and sides, each standing for a blow
    ///     <see cref="LeadMs"/> later, and the player's roll judged against that blow (docs/research/dodge-roll.md §2).
    /// </summary>
    public sealed class DodgeDrill
    {
        public const int Trials = 4;

        public const int PassAt = 3;

        /// <summary>The wait before a warning, from the last verdict: room for the verdict to be said, and no rhythm to guess.</summary>
        public const int MinGapMs = 2500;

        public const int MaxGapMs = 6000;

        /// <summary>Press-to-roll latency allowed below "in time" (dodge-roll.md §2: a guess of one to a few frames, LIKELY).</summary>
        public const int LatencyMs = 60;

        /// <summary>The roll avoids a hit in its first 528.5 ms (base_dodge_roll.atl ActiveDodge); 500 keeps a margin.</summary>
        public const int GuardMs = 500;

        /// <summary>A roll this long after the blow still answers it, as late.</summary>
        public const int LateGraceMs = 700;

        /// <summary>
        ///     A roll lasts 1.0 s (rolltrace, stage A 2026-12-01): a warning due while one runs waits for its end, so every blow
        ///     judged had its warning heard by a player free to roll.
        /// </summary>
        public const int RollMs = 1000;

        private readonly Random random;
        private long warnAt;
        private long blowAt;
        private bool left;
        private bool warned;
        private int trials;
        private int inTime;
        private long rolledAt = long.MinValue / 2;

        /// <param name="leadMs">How long the warning leads the blow: the game's warning's own lead (BossWatch.LeadMs).</param>
        public DodgeDrill(int leadMs, Random random)
        {
            this.LeadMs = leadMs;
            this.random = random;
        }

        public int LeadMs { get; }

        public bool Running { get; private set; }

        public void Start(long now)
        {
            this.Running = true;
            this.trials = 0;
            this.inTime = 0;
            this.Schedule(now);
        }

        public void Stop() => this.Running = false;

        /// <summary>Judges a press against the blow the drill stands for.</summary>
        public static DrillVerdict Judge(long pressAt, long blowAt)
        {
            var before = blowAt - pressAt;
            return before > GuardMs ? DrillVerdict.Early : before >= LatencyMs ? DrillVerdict.InTime : DrillVerdict.Late;
        }

        /// <summary>Per frame: the warning when due, a blow no roll answered once its grace is over.</summary>
        public DrillEvent Tick(long now)
        {
            if (!this.Running)
            {
                return default;
            }

            if (!this.warned && now >= this.warnAt)
            {
                if (now - this.rolledAt < RollMs)
                {
                    this.warnAt = this.rolledAt + RollMs; // still rolling: the warning waits for the roll's end
                    this.blowAt = this.warnAt + this.LeadMs;
                    return default;
                }

                this.warned = true;
                return new DrillEvent(DrillEventKind.Warn, this.left);
            }

            return this.warned && now >= this.blowAt + LateGraceMs ? this.Close(DrillVerdict.Missed, now) : default;
        }

        /// <summary>The player rolled (the roll seen, or the pad's B); one roll a blow, a roll before its warning is no answer to it.</summary>
        public DrillEvent Pressed(long at)
        {
            this.rolledAt = at;
            if (!this.Running || !this.warned)
            {
                return default;
            }

            if (at > this.blowAt + LateGraceMs)
            {
                return default;
            }

            return this.Close(Judge(at, this.blowAt), Math.Max(at, this.blowAt));
        }

        private DrillEvent Close(DrillVerdict verdict, long now)
        {
            this.trials++;
            this.inTime += verdict == DrillVerdict.InTime ? 1 : 0;
            if (this.trials >= Trials)
            {
                this.Running = false;
                return new DrillEvent(DrillEventKind.RoundOver, false, verdict, this.inTime, this.inTime >= PassAt);
            }

            this.Schedule(now);
            return new DrillEvent(DrillEventKind.Verdict, false, verdict, this.inTime);
        }

        private void Schedule(long now)
        {
            this.warned = false;
            this.warnAt = now + this.random.Next(MinGapMs, MaxGapMs + 1);
            this.blowAt = this.warnAt + this.LeadMs;
            // Sides alternate after a random first: rolling away from each warning then carries the player back and forth, not
            // off along the route (stage C: eight rolls, 220 cells past the chest and the checkpoint).
            this.left = this.trials == 0 ? this.random.Next(2) == 0 : !this.left;
        }
    }
}
