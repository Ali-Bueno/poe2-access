namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>Harmful ground met along a straight way: where it begins and ends (world units from the start), and the end's place.</summary>
    public readonly record struct HazardSpan(string Name, float Enter, float? Leave, Vector2? FarSide);

    /// <summary>
    ///     Harmful ground of known shape along the way the player heads (the stick, the route): where it begins and where it ends,
    ///     and whether it can be walked round, so the way on is chosen by the player, not only the nearest edge. Pure.
    /// </summary>
    public static class HazardCrossing
    {
        /// <summary>The way is sampled this often (world units, a quarter step).</summary>
        public const float SampleWorld = 25f;

        /// <summary>A crossing is looked along this far (world units, 12 steps: past the widest pit and a flame's jet).</summary>
        public const float ReachWorld = 1200f;

        /// <summary>
        ///     Along <paramref name="way"/> (a unit) from <paramref name="here"/>: the first shape met, where it begins (0 when
        ///     the player is in it) and where the ground is clear again by <see cref="HazardExit.MarginWorld"/>; Leave null when a
        ///     wall or the reach comes first. Null when no shape lies on the way before a wall.
        /// </summary>
        public static HazardSpan? Along(Vector2 here, Vector2 way, IReadOnlyList<HazardShape> shapes, Func<Vector2, Vector2, bool> walkable)
        {
            if (shapes.Count == 0 || way.LengthSquared() <= float.Epsilon)
            {
                return null;
            }

            way = Vector2.Normalize(way);
            var holding = Inside(shapes, here, 0f);
            var enter = holding != null ? 0f : (float?)null;
            var name = holding?.Name;
            for (var d = SampleWorld; d <= ReachWorld; d += SampleWorld)
            {
                var point = here + (way * d);
                if (!walkable(here, point))
                {
                    break;
                }

                if (enter == null)
                {
                    if (Inside(shapes, point, 0f) is { } met)
                    {
                        (enter, name) = (d, met.Name);
                    }
                }
                else if (Inside(shapes, point, HazardExit.MarginWorld) == null)
                {
                    return new HazardSpan(name!, enter.Value, d, point);
                }
            }

            return enter is { } start ? new HazardSpan(name!, start, null, null) : null;
        }

        /// <summary>
        ///     Where the crossing <paramref name="span"/> along <paramref name="way"/> is walked round: the turn point beside its
        ///     middle, of the shorter side, clear of every shape, reached and left in straight lines off the shapes and the walls;
        ///     null when neither side goes round.
        /// </summary>
        public static Vector2? Around(Vector2 here, Vector2 way, HazardSpan span, IReadOnlyList<HazardShape> shapes, Func<Vector2, Vector2, bool> walkable)
        {
            if (span.Leave is not { } leave)
            {
                return null;
            }

            way = Vector2.Normalize(way);
            var beyond = here + (way * (leave + HazardExit.MarginWorld));
            var middle = here + (way * ((span.Enter + leave) / 2f));
            var best = (Turn: (Vector2?)null, Length: float.MaxValue);
            foreach (var across in new[] { new Vector2(-way.Y, way.X), new Vector2(way.Y, -way.X) })
            {
                for (var d = SampleWorld; d <= ReachWorld; d += SampleWorld)
                {
                    var turn = middle + (across * d);
                    if (Inside(shapes, turn, HazardExit.MarginWorld) != null)
                    {
                        continue;
                    }

                    if (!walkable(middle, turn))
                    {
                        break; // a wall beside the ground: no way round on this side
                    }

                    if (Clear(here, turn, shapes, walkable) && Clear(turn, beyond, shapes, walkable))
                    {
                        var length = Vector2.Distance(here, turn) + Vector2.Distance(turn, beyond);
                        if (length < best.Length)
                        {
                            best = (turn, length);
                        }

                        break;
                    }
                }
            }

            return best.Turn;
        }

        /// <summary>
        ///     Along the guide's <paramref name="route"/> (world units) on from its point nearest the player: the first shape it
        ///     crosses, where (distances along the route) it begins and ends; null when it crosses none within the reach.
        /// </summary>
        public static HazardSpan? AlongRoute(Vector2 here, IReadOnlyList<Vector2> route, IReadOnlyList<HazardShape> shapes)
        {
            if (shapes.Count == 0 || route.Count < 2)
            {
                return null;
            }

            var from = 0;
            for (var k = 1; k < route.Count; k++)
            {
                if (Vector2.DistanceSquared(route[k], here) < Vector2.DistanceSquared(route[from], here))
                {
                    from = k;
                }
            }

            var walked = 0f;
            (float Enter, string Name)? met = null;
            var last = here;
            for (var k = from; k < route.Count && walked <= ReachWorld; k++)
            {
                var length = Vector2.Distance(last, route[k]);
                for (var d = SampleWorld; d <= length; d += SampleWorld)
                {
                    var point = Vector2.Lerp(last, route[k], d / length);
                    if (met == null && Inside(shapes, point, 0f) is { } shape)
                    {
                        met = (walked + d, shape.Name);
                    }
                    else if (met is { } entered && Inside(shapes, point, HazardExit.MarginWorld) == null)
                    {
                        return new HazardSpan(entered.Name, entered.Enter, walked + d, point);
                    }
                }

                walked += length;
                last = route[k];
            }

            return met is { } open ? new HazardSpan(open.Name, open.Enter, null, null) : null;
        }

        /// <summary>Whether a straight way from <paramref name="here"/> along <paramref name="way"/> meets a shape within <paramref name="reach"/>.</summary>
        public static bool Crosses(Vector2 here, Vector2 way, IReadOnlyList<HazardShape> shapes, float reach)
        {
            if (shapes.Count == 0 || way.LengthSquared() <= float.Epsilon)
            {
                return false;
            }

            way = Vector2.Normalize(way);
            for (var d = SampleWorld; d <= reach; d += SampleWorld)
            {
                if (Inside(shapes, here + (way * d), 0f) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     The way the player heads: the guide's route while it leads (the point <paramref name="lookAhead"/> on along it from
        ///     its point nearest the player), else the stick's; null when neither gives one.
        /// </summary>
        public static Vector2? Heading(Vector2 here, IReadOnlyList<Vector2>? route, Vector2? stick, float lookAhead)
        {
            if (route is { Count: > 1 })
            {
                var nearest = 0;
                for (var k = 1; k < route.Count; k++)
                {
                    if (Vector2.DistanceSquared(route[k], here) < Vector2.DistanceSquared(route[nearest], here))
                    {
                        nearest = k;
                    }
                }

                for (var k = nearest; k < route.Count; k++)
                {
                    if (Vector2.Distance(route[k], here) >= lookAhead || k == route.Count - 1)
                    {
                        var toward = route[k] - here;
                        if (toward.LengthSquared() > float.Epsilon)
                        {
                            return Vector2.Normalize(toward);
                        }
                    }
                }
            }

            return stick is { } pushed && pushed.LengthSquared() > float.Epsilon ? Vector2.Normalize(pushed) : null;
        }

        /// <summary>The nearest shape within <paramref name="margin"/> past its edge at the point, null when none.</summary>
        public static HazardShape? Inside(IEnumerable<HazardShape> shapes, Vector2 point, float margin) =>
            shapes.Where(shape => shape.Gap(point) < margin).OrderBy(shape => shape.Gap(point)).Select(shape => (HazardShape?)shape).FirstOrDefault();

        /// <summary>A straight walk from one place to another that meets no wall and no shape.</summary>
        private static bool Clear(Vector2 from, Vector2 to, IReadOnlyList<HazardShape> shapes, Func<Vector2, Vector2, bool> walkable)
        {
            if (!walkable(from, to))
            {
                return false;
            }

            var length = Vector2.Distance(from, to);
            for (var d = 0f; d <= length; d += SampleWorld)
            {
                if (Inside(shapes, Vector2.Lerp(from, to, length > 0f ? d / length : 0f), 0f) != null)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    ///     A trap that strikes now and then on the way the player heads (a flame turret, spikes once seen striking): "Wait" as it
    ///     strikes, "Now" once it stops, each said once per change. Pure.
    /// </summary>
    public sealed class TrapTiming
    {
        private readonly Dictionary<uint, bool> firing = new();
        private uint? ahead;

        public void Reset()
        {
            this.firing.Clear();
            this.ahead = null;
        }

        /// <summary>The timed trap on the way now (null when none) and whether it strikes; the word to say.</summary>
        public TrapTimingNews Update(uint? trap, bool strikes)
        {
            if (trap is not { } id)
            {
                this.ahead = null;
                return TrapTimingNews.None;
            }

            var known = this.firing.TryGetValue(id, out var was);
            var sameTrap = this.ahead == id;
            this.firing[id] = strikes;
            this.ahead = id;
            if (strikes && (!sameTrap || !known || !was))
            {
                return TrapTimingNews.Wait;
            }

            return !strikes && sameTrap && known && was ? TrapTimingNews.Now : TrapTimingNews.None;
        }
    }

    public enum TrapTimingNews
    {
        None,
        Wait,
        Now,
    }

    /// <summary>The walkable grid with the cells inside harmful ground closed, for a route that keeps off it where it can. Pure.</summary>
    public static class HazardGrid
    {
        /// <summary>
        ///     <paramref name="grid"/> (a nibble a cell, <paramref name="bytesPerRow"/> a row) copied into <paramref name="buffer"/>
        ///     (made anew when its size differs) with every cell whose centre lies in a shape closed; the copy.
        /// </summary>
        public static byte[] Closed(byte[] grid, int bytesPerRow, IReadOnlyList<HazardShape> shapes, float worldPerCell, byte[]? buffer)
        {
            var closed = buffer != null && buffer.Length == grid.Length ? buffer : new byte[grid.Length];
            Array.Copy(grid, closed, grid.Length);
            var rows = grid.Length / bytesPerRow;
            foreach (var shape in shapes)
            {
                var low = (Vector2.Min(shape.From, shape.To) - new Vector2(shape.Radius)) / worldPerCell;
                var high = (Vector2.Max(shape.From, shape.To) + new Vector2(shape.Radius)) / worldPerCell;
                for (var y = Math.Max(0, (int)low.Y); y <= Math.Min(rows - 1, (int)high.Y); y++)
                {
                    for (var x = Math.Max(0, (int)low.X); x <= Math.Min((bytesPerRow * 2) - 1, (int)high.X); x++)
                    {
                        if (shape.Gap(new Vector2(x + 0.5f, y + 0.5f) * worldPerCell) < 0f)
                        {
                            closed[(y * bytesPerRow) + (x / 2)] &= (byte)((x & 1) == 0 ? 0xF0 : 0x0F);
                        }
                    }
                }
            }

            return closed;
        }
    }
}
