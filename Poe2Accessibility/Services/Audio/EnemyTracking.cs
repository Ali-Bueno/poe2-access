namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>How enemies sound (setting EnemyCueStyle): docs/enemy-sounds.md.</summary>
    public static class EnemyCueStyle
    {
        /// <summary>One calm pulse for the nearest unique or the nearest enemy; the others sound only when they attack.</summary>
        public const string Subtle = "subtle";

        /// <summary>Up to four streams, every enemy on screen, faster when nearer (the D2R design).</summary>
        public const string Classic = "classic";

        public static readonly string[] Modes = { Subtle, Classic };
    }

    /// <summary>
    ///     The subtle style's one tracked enemy (after Grace Kindred, docs/research/grace-kindred-study.md): the nearest
    ///     unique while one is in sight, else the nearest enemy, kept until another is clearly nearer, so a pack does not
    ///     hand the pulse around. Its pulse slows smoothly with distance, and waits while a warning has just sounded.
    /// </summary>
    public sealed class EnemyTracking
    {
        private const long Never = long.MinValue / 2;

        /// <summary>Between pulses at the screen's corner and at contact; Grace Kindred's 3000-680 ms, halved for PoE2's packs.</summary>
        public const long FarIntervalMs = 1500;
        public const long NearIntervalMs = 450;

        /// <summary>Nearness another enemy must gain over the tracked one to take its pulse (a tenth of the way to contact).</summary>
        public const float SwitchMargin = 0.1f;

        /// <summary>The pulse holds this long after a warning started, so the two are heard apart (one interval late at most).</summary>
        public const long AfterWarningMs = 350;

        private uint? tracked;
        private long lastStart = Never;

        /// <summary>The enemy tracked now, null when none is in sight.</summary>
        public uint? Tracked => this.tracked;

        /// <summary>Time between pulses: a smoothstep from <see cref="FarIntervalMs"/> (nearness 0) to <see cref="NearIntervalMs"/> (1).</summary>
        public static long IntervalMs(float nearness)
        {
            var t = Math.Clamp(nearness, 0f, 1f);
            var eased = t * t * (3f - (2f * t));
            return FarIntervalMs - (long)((FarIntervalMs - NearIntervalMs) * eased);
        }

        /// <summary>The enemy to track among <paramref name="enemies"/> (enemy layers only), keeping the current one while it holds.</summary>
        public CueTarget? Pick(IReadOnlyList<CueTarget> enemies)
        {
            CueTarget? nearest = null;
            CueTarget? nearestUnique = null;
            CueTarget? current = null;
            foreach (var enemy in enemies)
            {
                if (nearest == null || enemy.Nearness > nearest.Nearness)
                {
                    nearest = enemy;
                }

                if (enemy.Layer == CueSynth.Layer.Boss && (nearestUnique == null || enemy.Nearness > nearestUnique.Nearness))
                {
                    nearestUnique = enemy;
                }

                if (enemy.Id == this.tracked)
                {
                    current = enemy;
                }
            }

            var best = nearestUnique ?? nearest;
            var keep = current != null && best != null &&
                       (current.Layer == CueSynth.Layer.Boss || best.Layer != CueSynth.Layer.Boss) &&
                       best.Nearness < current.Nearness + SwitchMargin;
            var chosen = keep ? current : best;
            this.tracked = chosen?.Id;
            return chosen;
        }

        /// <summary>The tracked enemy when its pulse is due now, else null; <paramref name="lastWarningAt"/> is when a warning last started.</summary>
        public CueTarget? Next(long nowMs, IReadOnlyList<CueTarget> enemies, long lastWarningAt)
        {
            if (this.Pick(enemies) is not { } target)
            {
                return null;
            }

            // A pack attacking without pause must not hide a boss: the pulse waits one interval at most.
            var interval = IntervalMs(target.Nearness);
            var since = nowMs - this.lastStart;
            if (since < interval || (nowMs - lastWarningAt < AfterWarningMs && since < 2 * interval))
            {
                return null;
            }

            this.lastStart = nowMs;
            return target;
        }

        /// <summary>Silence: the next enemy seen pulses at once.</summary>
        public void Reset()
        {
            this.tracked = null;
            this.lastStart = Never;
        }
    }
}
