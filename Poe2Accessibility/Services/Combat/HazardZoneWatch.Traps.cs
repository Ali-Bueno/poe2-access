namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>The Trials' traps of <see cref="HazardZoneWatch"/>: their shapes now, what is learnt of them, and when a timed one lets the player pass.</summary>
    public sealed partial class HazardZoneWatch
    {
        private readonly List<HazardShape> harmful = new();
        private readonly List<HazardShape> guiding = new();
        private readonly List<HazardShape> marked = new();
        private readonly List<HazardShape> avoided = new();
        private readonly List<(uint Id, bool Firing, List<HazardShape> Reach)> timed = new();
        private readonly HashSet<uint> spikesStruck = new();
        private readonly PitSizes pits = new();
        private readonly FlameCross flames = new();
        private readonly TrapTiming timing = new();

        /// <summary>The ground that harms now, by shape or by the buff it puts on the player.</summary>
        public IReadOnlyList<HazardShape> Shapes => this.harmful.Concat(this.guiding).ToList();

        /// <summary>The ground a route keeps off where it can: the pits, and a flame turret's jets once their turn is known, firing or not.</summary>
        public IReadOnlyList<HazardShape> Avoided => this.avoided;

        private void ResetTraps()
        {
            this.harmful.Clear();
            this.guiding.Clear();
            this.marked.Clear();
            this.avoided.Clear();
            this.timed.Clear();
            this.spikesStruck.Clear();
            this.pits.Reset();
            this.timing.Reset();
        }

        /// <summary>
        ///     The Trials' traps in the area now by the part their shape plays (<see cref="TrapGround"/>), and the reach of the
        ///     timed ones; what the player's buffs show of the nearest pit's size and of a flame turret's jets is learnt on the way.
        /// </summary>
        private void Gather(Vector2 here, string? hazard)
        {
            this.harmful.Clear();
            this.guiding.Clear();
            this.marked.Clear();
            this.avoided.Clear();
            this.timed.Clear();
            (uint Id, float Distance)? pit = null;
            (Vector2 At, float Rotation)? flame = null;
            foreach (var entity in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values)
            {
                var path = entity.Path ?? string.Empty;
                if (!entity.IsValid || TrialTraps.KindOf(path) is not { } kind || !entity.TryGetComponent<Render>(out var render))
                {
                    continue;
                }

                var states = entity.TryGetComponent<StateMachine>(out var machine)
                    ? machine.States.Select(state => (state.Name, state.Value)).ToList()
                    : new List<(string Name, long Value)>();
                var at = new Vector2(render.WorldPosition.X, render.WorldPosition.Y);
                var firing = TrialTraps.IsFiring(path, states);
                var distance = Vector2.Distance(at, here);
                if (kind == TrialTrap.Quicksand && (pit == null || distance < pit.Value.Distance))
                {
                    pit = (entity.Id, distance);
                }
                else if (kind == TrialTrap.Laser && firing && !float.IsNaN(render.Rotation) && distance <= TrapShapes.FlameLength &&
                         (flame == null || distance < Vector2.Distance(flame.Value.At, here)))
                {
                    flame = (at, render.Rotation);
                }

                foreach (var (shape, role) in TrapShapes.Of(kind, at, render.Rotation, firing, this.pits.Radius(entity.Id), this.flames.Turn))
                {
                    (role switch { TrapGround.Harms => this.harmful, TrapGround.Guides => this.guiding, _ => this.marked }).Add(shape);
                    if (kind == TrialTrap.Quicksand)
                    {
                        this.avoided.Add(shape);
                    }
                }

                this.Timed(entity.Id, kind, at, render.Rotation, firing);
            }

            this.Learn(here, hazard, pit, flame);
        }

        /// <summary>A trap that strikes now and then, with the ground it reaches when it does; spikes only once seen striking, as a sighted player knows them.</summary>
        private void Timed(uint id, TrialTrap kind, Vector2 at, float rotation, bool firing)
        {
            if (kind == TrialTrap.Spikes && firing)
            {
                this.spikesStruck.Add(id);
            }

            if (kind is not (TrialTrap.Laser or TrialTrap.Spikes) || (kind == TrialTrap.Spikes && !this.spikesStruck.Contains(id)))
            {
                return;
            }

            var reach = TrapShapes.Of(kind, at, rotation, true, 0f, this.flames.Turn).Select(found => found.Shape).ToList();
            if (reach.Count == 0)
            {
                // A flame whose jets' turn is not known yet: anywhere they could reach.
                reach.Add(HazardShape.Circle(Announcements.TrapGround(kind), at, TrapShapes.FlameLength));
            }
            else if (kind == TrialTrap.Laser)
            {
                this.avoided.AddRange(reach);
            }

            this.timed.Add((id, firing, reach));
        }

        private void Learn(Vector2 here, string? hazard, (uint Id, float Distance)? pit, (Vector2 At, float Rotation)? flame)
        {
            var slowed = hazard?.StartsWith(PitSizes.SlowFamily, StringComparison.Ordinal) == true;
            if (pit is { } nearest && this.pits.Observe(nearest.Id, nearest.Distance, slowed))
            {
                this.log.Info($"Hazard zone: quicksand pit {nearest.Id} has radius {this.pits.Radius(nearest.Id):0} (player {nearest.Distance:0} from it, {(slowed ? "slowed" : "not slowed")})");
            }

            if (hazard != null && !slowed && flame is { } jet && HazardCrossing.Inside(this.harmful, here, 0f) == null)
            {
                var bearing = MathF.Atan2(here.Y - jet.At.Y, here.X - jet.At.X) - jet.Rotation;
                if (this.flames.Burnt(bearing))
                {
                    this.log.Info($"Hazard zone: flame turret jets turned {this.flames.Turn * 180f / MathF.PI:0} degrees from its facing ({hazard})");
                }
            }
        }

        /// <summary>The timed trap nearest on the way the player heads, within the ticks' reach: "Wait" while it strikes, "Now" once it stops.</summary>
        private void TellTiming(Vector2 here, Vector2? heading, Func<Vector2, Vector2, bool> walkable)
        {
            (uint Id, bool Firing, float Enter)? ahead = null;
            if (heading is { } way)
            {
                foreach (var (id, firing, reach) in this.timed)
                {
                    if (HazardCrossing.Along(here, way, reach, walkable) is { } span && span.Enter <= TrapAhead.AheadWorld &&
                        (ahead == null || span.Enter < ahead.Value.Enter))
                    {
                        ahead = (id, firing, span.Enter);
                    }
                }
            }

            switch (this.timing.Update(ahead?.Id, ahead?.Firing ?? false))
            {
                case TrapTimingNews.Wait:
                    this.output.Urge(Announcements.TrapWait);
                    break;
                case TrapTimingNews.Now:
                    this.output.Urge(Announcements.TrapNow);
                    break;
            }
        }
    }
}
