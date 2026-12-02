namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>The ways of <see cref="HazardZoneWatch"/>: where the player heads, a crossing on the guide's route, the glance ahead, the radar's rays.</summary>
    public sealed partial class HazardZoneWatch
    {
        /// <summary>The stick let go, the way it last pushed is kept this long (ms): the player stops at a trap's edge to wait for it.</summary>
        private const int HeadingKeptMs = 5000;

        private readonly HashSet<(string Name, int X, int Y)> crossingsSaid = new();
        private (Vector2 Way, long At)? lastStick;

        private void ResetWays()
        {
            this.crossingsSaid.Clear();
            this.lastStick = null;
        }

        /// <summary>The stick's world way scaled by its push; null below the push that counts, the way kept for <see cref="KeptStick"/>.</summary>
        private Vector2? Stick(Render player, Vector2 push, long now)
        {
            if (push.Length() < TrapAhead.MinPush)
            {
                return null;
            }

            var (alongX, alongY) = ScreenProjection.Axes(player.WorldPosition);
            if (StickDirection.WorldDirection(push, alongX, alongY) is not { } way)
            {
                return null;
            }

            this.lastStick = (way, now);
            return way * push.Length();
        }

        private Vector2? KeptStick(long now) => this.lastStick is { } kept && now - kept.At <= HeadingKeptMs ? kept.Way : null;

        /// <summary>The guide's route crosses harmful ground it could not keep off: said once, three steps before it.</summary>
        private void TellRouteCrossing(Vector2 here, IReadOnlyList<Vector2>? route, Func<Vector2, Vector2, bool> walkable)
        {
            if (route == null || HazardCrossing.Inside(this.Shapes, here, 0f) != null ||
                HazardCrossing.AlongRoute(here, route, this.Avoided.Concat(this.Shapes).ToList()) is not { } span ||
                span.Enter > TrapAhead.AheadWorld || span.Leave is not { } leave)
            {
                return;
            }

            var far = span.FarSide ?? here;
            if (this.crossingsSaid.Add((span.Name, (int)(far.X / StepWorld), (int)(far.Y / StepWorld))))
            {
                this.output.Speak(Announcements.RouteCrossing(span.Name, Math.Max(1, (int)Math.Round((leave - span.Enter) / StepWorld))));
            }
        }

        /// <summary>
        ///     Harmful ground of known shape the way the player heads (else the nearest within the reach): where it begins, how wide
        ///     it is and the side it is walked round; null when none is near. Said before the map's glance.
        /// </summary>
        public string? Glance()
        {
            if (!Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return null;
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            var shapes = this.Avoided.Concat(this.Shapes).Concat(this.marked).Distinct().ToList();
            var walkable = Walkable();
            var now = Environment.TickCount64;
            var heading = HazardCrossing.Heading(here, this.Route(), this.KeptStick(now), StepWorld * 2);
            int Octant(Vector2 offset) => ScreenProjection.Octant(player.WorldPosition, offset);
            int Steps(float world) => Math.Max(1, (int)Math.Round(world / StepWorld));
            if (heading is { } way && HazardCrossing.Along(here, way, shapes, walkable) is { } span)
            {
                int? width = span.Leave is { } leave ? Steps(leave - span.Enter) : null;
                int? round = span.Enter > 0f && HazardCrossing.Around(here, way, span, shapes, walkable) is { } turn ? Octant(turn - here) : null;
                return Announcements.HazardGlance(span.Name, Octant(way), span.Enter <= 0f ? 0 : Steps(span.Enter), width, round);
            }

            var nearest = shapes.Where(shape => shape.Gap(here) <= HazardCrossing.ReachWorld).OrderBy(shape => shape.Gap(here)).Select(shape => (HazardShape?)shape).FirstOrDefault();
            return nearest is { } found ? Announcements.HazardGlance(found.Name, Octant(found.Nearest(here) - here), found.Gap(here) <= 0f ? 0 : Steps(found.Gap(here)), null, null) : null;
        }

        /// <summary>Whether a radar ray from <paramref name="here"/> along <paramref name="way"/> (world) meets a trap's ground before <paramref name="reach"/>.</summary>
        public bool OnWay(Vector2 here, Vector2 way, float reach) =>
            HazardCrossing.Crosses(here, way, this.Avoided.Concat(this.Shapes).ToList(), reach);
    }
}
