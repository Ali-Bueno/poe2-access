namespace Poe2Accessibility.Services
{
    /// <summary>What the tutorial's gate looks at in one frame.</summary>
    /// <param name="InWorld">In gameplay with nothing over the game: no panel, dialogue or the mod's menu.</param>
    /// <param name="EnemyNear">A fight is on or an enemy is within the enemy sounds' range.</param>
    /// <param name="Speaking">The reader is still saying something (the game's own objective line among it).</param>
    public readonly record struct CalmFacts(bool InWorld, bool EnemyNear, bool Speaking);

    public enum CalmGate
    {
        Wait,

        /// <summary>A calm window: a lesson page and its sound may come.</summary>
        Calm,

        /// <summary>The world is calm but the reader never fell silent: only a page's shortest form, queued, no sound.</summary>
        Impatient,
    }

    /// <summary>
    ///     When a lesson may speak (docs/tutorial.md §2; D2R's numbers): in the world, no enemy, some time after an arrival, and
    ///     the reader silent for a moment; an enemy or a panel closes the window at once.
    /// </summary>
    public sealed class CalmWindow
    {
        /// <summary>Silence the reader keeps before a page (D2R's tutorial gate).</summary>
        public const int QuietMs = 1500;

        /// <summary>How long a calm world waits for the reader's silence before the page's shortest form goes in its queue (D2R).</summary>
        public const int PatienceMs = 10000;

        /// <summary>An area's own lines come first after an arrival (D2R).</summary>
        public const int ArrivalMs = 3000;

        private long arrivedAt = long.MinValue / 2;
        private long? calmSince;
        private long? quietSince;

        /// <summary>A new area: nothing for a moment.</summary>
        public void Arrived(long now)
        {
            this.arrivedAt = now;
            this.calmSince = null;
            this.quietSince = null;
        }

        /// <summary>Whether the world holds no enemy and no panel now, whatever the reader does.</summary>
        public static bool WorldCalm(in CalmFacts facts) => facts.InWorld && !facts.EnemyNear;

        public CalmGate Check(in CalmFacts facts, long now)
        {
            if (!WorldCalm(facts) || now - this.arrivedAt < ArrivalMs)
            {
                this.calmSince = null;
                this.quietSince = null;
                return CalmGate.Wait;
            }

            this.calmSince ??= now;
            this.quietSince = facts.Speaking ? null : this.quietSince ?? now;
            if (this.quietSince is { } quiet && now - quiet >= QuietMs)
            {
                return CalmGate.Calm;
            }

            return now - this.calmSince >= PatienceMs ? CalmGate.Impatient : CalmGate.Wait;
        }

        /// <summary>A page was said: the next one waits for its own silence.</summary>
        public void Spoke(long now)
        {
            this.quietSince = null;
            this.calmSince = now;
        }
    }
}
