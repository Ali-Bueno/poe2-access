namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>Harmful ground of known shape (world units): a circle, or a band of <see cref="Radius"/> on each side of a segment. Pure.</summary>
    public readonly record struct HazardShape(string Name, Vector2 From, Vector2 To, float Radius)
    {
        public static HazardShape Circle(string name, Vector2 centre, float radius) => new(name, centre, centre, radius);

        /// <summary>How far the point is from the shape's edge; negative inside.</summary>
        public float Gap(Vector2 point) => Vector2.Distance(point, this.Nearest(point)) - this.Radius;

        /// <summary>The point of the shape's spine (its centre or segment) nearest to <paramref name="point"/>.</summary>
        public Vector2 Nearest(Vector2 point)
        {
            var along = this.To - this.From;
            var length = along.LengthSquared();
            return length <= float.Epsilon ? this.From : this.From + (along * Math.Clamp(Vector2.Dot(point - this.From, along) / length, 0f, 1f));
        }
    }

    /// <summary>
    ///     Where the player last walked on safe ground, newest last: the way back out of harmful ground whose shape is not known
    ///     (only the buff on the player tells it). A point the player stands on while still harmed lay inside and is dropped. Pure.
    /// </summary>
    public sealed class SafeTrail
    {
        /// <summary>A new point once the player is this far from the last (world units, a quarter step).</summary>
        public const float SpacingWorld = 25f;

        /// <summary>Points older than this (ms) are forgotten: the way out is the one just walked.</summary>
        public const int KeptMs = 20000;

        private readonly List<(Vector2 At, long Time)> points = new();

        public IEnumerable<Vector2> Points => this.points.Select(point => point.At);

        public void Reset() => this.points.Clear();

        /// <summary>The player stands on safe ground.</summary>
        public void Safe(Vector2 at, long now)
        {
            this.points.RemoveAll(point => now - point.Time > KeptMs);
            if (this.points.Count == 0 || Vector2.Distance(this.points[^1].At, at) >= SpacingWorld)
            {
                this.points.Add((at, now));
            }
        }

        /// <summary>The player is harmed here: the points under the player were not safe after all.</summary>
        public void Harmed(Vector2 at) => this.points.RemoveAll(point => Vector2.Distance(point.At, at) < SpacingWorld);
    }

    /// <summary>The way out of harmful ground: the nearest safe place walked to in a straight line. Pure.</summary>
    public static class HazardExit
    {
        /// <summary>Safe ground keeps this far from a known shape's edge (world units, half a step).</summary>
        public const float MarginWorld = 50f;

        /// <summary>Safe ground is looked for in rings this far apart…</summary>
        public const float RingStepWorld = 25f;

        /// <summary>…out to this far (10 steps, past the widest pit or beam band)…</summary>
        public const float ReachWorld = 1000f;

        /// <summary>…at this many directions, the stick's eight and those between.</summary>
        public const int Directions = 16;

        /// <summary>
        ///     Out of the known shapes that hold the player, the nearest ring point clear of all of them; harmed with no known
        ///     shape around, the nearest trail point clear of every shape; null when none is reached in a straight line.
        /// </summary>
        public static Vector2? Find(Vector2 here, IReadOnlyList<HazardShape> shapes, IEnumerable<Vector2> trail, Func<Vector2, Vector2, bool> walkable)
        {
            bool Clear(Vector2 point) => shapes.All(shape => shape.Gap(point) >= MarginWorld);
            if (shapes.Any(shape => shape.Gap(here) < 0f))
            {
                return FloodGeometry.NearestDry(here, Clear, walkable, RingStepWorld, ReachWorld, Directions);
            }

            foreach (var point in trail.OrderBy(point => Vector2.DistanceSquared(point, here)))
            {
                if (Clear(point) && walkable(here, point))
                {
                    return point;
                }
            }

            return null;
        }
    }

    /// <summary>The game's name for the harmful ground under the player, from the buffs it puts on the player. Pure.</summary>
    public static class HazardNames
    {
        /// <summary>
        ///     The hazard buff's own name, else that of another of the player's buffs of its family, the id up to its first "_"
        ///     (the game names "quicksand_display_buff", not the "quicksand_aura" that harms); empty when none is named.
        /// </summary>
        public static string Pick(string hazard, IEnumerable<string> buffs, Func<string, string> nameOf)
        {
            var name = nameOf(hazard);
            if (name.Length > 0)
            {
                return name;
            }

            var cut = hazard.IndexOf('_');
            if (cut <= 0)
            {
                return string.Empty;
            }

            var family = hazard[..(cut + 1)];
            return buffs.Where(buff => buff != hazard && buff.StartsWith(family, StringComparison.Ordinal)).Select(nameOf).FirstOrDefault(found => found.Length > 0) ?? string.Empty;
        }
    }

    /// <summary>What to say about harmful ground underfoot: its name once the player is in it, and when the player is out. Pure.</summary>
    public sealed class HazardNews
    {
        /// <summary>In it this long (ms) before it is said: an edge brushed in passing is left to the alarm.</summary>
        public const int SettleMs = 250;

        /// <summary>The same ground stepped into again within this (ms) is not said again: the alarm and the beat tell it.</summary>
        public const int RepeatMs = 8000;

        private readonly Dictionary<string, long> saidAt = new(StringComparer.Ordinal);
        private string? current;
        private long since;
        private bool said;

        public void Reset()
        {
            this.saidAt.Clear();
            (this.current, this.said) = (null, false);
        }

        /// <summary>The ground underfoot by name (null on safe ground); the news to say now.</summary>
        public HazardNewsKind Update(string? name, long now)
        {
            if (name == null)
            {
                var left = this.current != null && this.said;
                (this.current, this.said) = (null, false);
                return left ? HazardNewsKind.Left : HazardNewsKind.None;
            }

            if (this.current == null)
            {
                (this.current, this.since, this.said) = (name, now, false);
            }

            if (this.said || now - this.since < SettleMs)
            {
                return HazardNewsKind.None;
            }

            var recent = this.saidAt.TryGetValue(this.current, out var at) && now - at < RepeatMs;
            this.saidAt[this.current] = now;
            if (recent)
            {
                this.since = long.MaxValue / 2; // kept quiet until the player leaves
                return HazardNewsKind.None;
            }

            this.said = true;
            return HazardNewsKind.Entered;
        }

        /// <summary>The name of the ground last stepped into, while in it.</summary>
        public string? Current => this.current;
    }

    public enum HazardNewsKind
    {
        None,
        Entered,
        Left,
    }
}
