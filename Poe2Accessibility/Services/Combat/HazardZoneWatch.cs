namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Harmful ground and the way out of it: a trap's ground or harmful ground ahead ticks (<see cref="TrapAhead"/>), stepping
    ///     in is said with the way out (<see cref="HazardNews"/>), and a heartbeat leads to the nearest safe ground
    ///     (<see cref="HazardExit"/>), out of a trap's known shape (<see cref="TrapShapes"/>) or back along the safe trail.
    /// </summary>
    public sealed class HazardZoneWatch
    {
        private const int PollMs = 100;

        /// <summary>One spoken step (world units), as the scanner counts them.</summary>
        private const float StepWorld = 100f;

        private readonly AudioCueService audio;
        private readonly IAccessibilityOutputService output;
        private readonly HazardGround hazards;
        private readonly HarmfulBuffs names;
        private readonly PluginLog log;
        private readonly float[] tick = CueSynth.TrapTick(AudioCueService.SampleRate);
        private readonly float[] beat = CueSynth.Heartbeat(AudioCueService.SampleRate);
        private readonly SafeTrail trail = new();
        private readonly HazardNews news = new();
        private readonly List<HazardShape> harmful = new();
        private readonly List<HazardShape> guiding = new();
        private readonly List<HazardShape> marked = new();
        private readonly PitSizes pits = new();
        private readonly FlameCross flames = new();
        private Vector2? exit;
        private long lastPoll;
        private long nextTick;
        private long lastBeat;

        public HazardZoneWatch(AudioCueService audio, IAccessibilityOutputService output, HazardGround hazards, HarmfulBuffs names, PluginLog log)
        {
            (this.audio, this.output, this.hazards, this.names, this.log) = (audio, output, hazards, names, log);
        }

        /// <summary>The key the ticks play under (and their volume in Sound).</summary>
        public const string TickSound = "trap_ahead";

        /// <summary>The key the way out's heartbeat plays under.</summary>
        public const string ExitSound = "hazard_exit";

        public float TickGain { get; set; } = 1f;

        public float ExitGain { get; set; } = 1f;

        /// <summary>Another guide leads now (a boss's shelter, its flood's dry ground): no word and no beat of the way out here.</summary>
        public Func<bool> Quiet { get; set; } = () => false;

        public void Reset()
        {
            this.trail.Reset();
            this.news.Reset();
            this.harmful.Clear();
            this.guiding.Clear();
            this.marked.Clear();
            this.pits.Reset();
            this.exit = null;
        }

        /// <summary>Per frame with the stick the game received (x right, y up); <paramref name="guide"/> says and leads the way out, <paramref name="ticks"/> sounds what lies ahead.</summary>
        public void Tick(bool playing, bool guide, bool ticks, float stickX, float stickY)
        {
            if (!playing || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                this.exit = null;
                return;
            }

            var now = Environment.TickCount64;
            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            if (now - this.lastPoll >= PollMs)
            {
                this.lastPoll = now;
                this.Poll(player, here, now, guide && !this.Quiet());
            }

            if (this.exit is { } way && guide && !this.Quiet())
            {
                this.Beat(player, way - here, now);
            }
            else if (ticks && this.exit == null)
            {
                this.TickAhead(player, here, new Vector2(stickX, -stickY), now);
            }
        }

        private void Poll(Render player, Vector2 here, long now, bool guide)
        {
            var buff = Seats.Followed.TryGetComponent<Buffs>(out var buffs) ? buffs.StatusEffects.Keys.ToList() : new List<string>();
            var hazard = buff.FirstOrDefault(this.hazards.IsHazard);
            this.Gather(here, hazard);
            var holding = Holding(this.harmful, here, 0f);
            var inside = holding != null || hazard != null;
            if (!inside)
            {
                this.trail.Safe(here, now);
            }
            else if (holding == null)
            {
                this.trail.Harmed(here);
            }

            this.exit = inside && guide ? HazardExit.Find(here, this.harmful.Concat(this.guiding).ToList(), this.trail.Points, Walkable()) : null;
            if (!guide)
            {
                return; // the news waits: a lead taken over is not "out"
            }

            // A guiding shape's size is not exact: harmed near one, the ground is most likely its.
            var name = holding?.Name ?? (hazard == null ? null : Holding(this.guiding, here, HazardExit.MarginWorld)?.Name ?? this.NameOf(hazard, buff));
            switch (this.news.Update(name, now))
            {
                case HazardNewsKind.Entered:
                    int? octant = this.exit is { } way ? ScreenProjection.Octant(player.WorldPosition, way - here) : null;
                    var steps = this.exit is { } at ? Math.Max(1, (int)Math.Round(Vector2.Distance(at, here) / StepWorld)) : 0;
                    this.log.Info($"Hazard zone: in {name} ({hazard ?? "a trap's shape"}), {(this.exit is { } to ? FormattableString.Invariant($"out at {to.X:0},{to.Y:0}") : "no way out found")}");
                    this.output.Urge(Announcements.HazardEntered(name!, octant, steps));
                    break;
                case HazardNewsKind.Left:
                    this.output.Speak(Announcements.HazardLeft);
                    break;
            }
        }

        /// <summary>The nearest of <paramref name="shapes"/> within <paramref name="margin"/> past its edge, null when none.</summary>
        private static HazardShape? Holding(IEnumerable<HazardShape> shapes, Vector2 here, float margin) =>
            shapes.Where(shape => shape.Gap(here) < margin).OrderBy(shape => shape.Gap(here)).Select(shape => (HazardShape?)shape).FirstOrDefault();

        /// <summary>
        ///     The Trials' traps in the area now by the part their shape plays (<see cref="TrapGround"/>); what the player's buffs
        ///     show of the nearest pit's size and of a flame turret's jets is learnt on the way.
        /// </summary>
        private void Gather(Vector2 here, string? hazard)
        {
            this.harmful.Clear();
            this.guiding.Clear();
            this.marked.Clear();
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
                }
            }

            var slowed = hazard?.StartsWith(PitSizes.SlowFamily, StringComparison.Ordinal) == true;
            if (pit is { } nearest && this.pits.Observe(nearest.Id, nearest.Distance, slowed))
            {
                this.log.Info($"Hazard zone: quicksand pit {nearest.Id} has radius {this.pits.Radius(nearest.Id):0} (player {nearest.Distance:0} from it, {(slowed ? "slowed" : "not slowed")})");
            }

            if (hazard != null && !slowed && flame is { } jet && Holding(this.harmful, here, 0f) == null)
            {
                var bearing = MathF.Atan2(here.Y - jet.At.Y, here.X - jet.At.X) - jet.Rotation;
                if (this.flames.Burnt(bearing))
                {
                    this.log.Info($"Hazard zone: flame turret jets turned {this.flames.Turn * 180f / MathF.PI:0} degrees from its facing ({hazard})");
                }
            }
        }

        /// <summary>The ground's game name: the harmful buff's own, else one of the player's named buffs of the same family ("quicksand_aura" with "quicksand_display_buff").</summary>
        private string NameOf(string hazard, IReadOnlyList<string> buffs)
        {
            var language = Localization.Language;
            var name = HazardNames.Pick(hazard, buffs, id => this.names.NameOf(id, language));
            return name.Length > 0 ? name : Announcements.HarmfulGround;
        }

        private void TickAhead(Render player, Vector2 here, Vector2 push, long now)
        {
            if (now < this.nextTick)
            {
                return;
            }

            var stick = Vector2.Zero;
            if (push.Length() >= TrapAhead.MinPush)
            {
                var (alongX, alongY) = ScreenProjection.Axes(player.WorldPosition);
                stick = StickDirection.WorldDirection(push, alongX, alongY) is { } way ? way * push.Length() : Vector2.Zero;
            }

            var ahead = this.harmful.Concat(this.guiding).Concat(this.marked)
                .Select(shape => (Toward: shape.Nearest(here) - here, Gap: shape.Gap(here)))
                .Where(found => TrapAhead.IsAhead(found.Toward, found.Gap, stick))
                .OrderBy(found => found.Gap)
                .Select(found => ((Vector2 Toward, float Gap)?)found)
                .FirstOrDefault();
            if (ahead is not { } nearest)
            {
                return;
            }

            this.nextTick = now + TrapAhead.IntervalMs(nearest.Gap);
            var (pan, pitch) = BeaconMath.Voice(ScreenProjection.Direction(player.WorldPosition, nearest.Toward));
            this.audio.Play(this.tick, pan, pitch, this.TickGain * TrapAhead.Gain(nearest.Gap), TickSound);
        }

        private void Beat(Render player, Vector2 offset, long now)
        {
            if (now - this.lastBeat < BeaconMath.IntervalMs(offset.Length()))
            {
                return;
            }

            this.lastBeat = now;
            var (pan, pitch) = BeaconMath.Voice(ScreenProjection.Direction(player.WorldPosition, offset));
            this.audio.Play(this.beat, pan, pitch, this.ExitGain, ExitSound);
        }

        private static Func<Vector2, Vector2, bool> Walkable()
        {
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            var (grid, row) = (area.GridWalkableData, area.TerrainMetadata.BytesPerRow);
            if (grid == null || grid.Length == 0 || row <= 0)
            {
                return (_, _) => true;
            }

            return (from, to) => BeaconMath.LineWalkable(grid, row, from / AttackAreas.WorldPerCell, to / AttackAreas.WorldPerCell);
        }
    }
}
