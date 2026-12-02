namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Harmful ground and the way through or out of it (docs/research/harmful-ground-way-out.md): stepping in is said with both
    ///     ways (<see cref="HazardNews"/>), a heartbeat leads on where the player heads or else to the nearest edge
    ///     (<see cref="HazardExit"/>, <see cref="HazardCrossing"/>), traps ahead tick (<see cref="TrapAhead"/>), a timed trap on
    ///     the way says when to pass (<see cref="TrapTiming"/>), and the radar, the guide and a glance learn of the shapes.
    /// </summary>
    public sealed partial class HazardZoneWatch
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

        /// <summary>The guide's route (world units) while it leads, null otherwise: the way the player heads.</summary>
        public Func<IReadOnlyList<Vector2>?> Route { get; set; } = () => null;

        public void Reset()
        {
            this.trail.Reset();
            this.news.Reset();
            this.ResetTraps();
            this.ResetWays();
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
            var stick = this.Stick(player, new Vector2(stickX, -stickY), now);
            if (now - this.lastPoll >= PollMs)
            {
                this.lastPoll = now;
                this.Poll(player, here, stick, now, guide && !this.Quiet());
            }

            if (this.exit is { } way && guide && !this.Quiet())
            {
                this.Beat(player, way - here, now);
            }
            else if (ticks && this.exit == null)
            {
                this.TickAhead(player, here, stick ?? Vector2.Zero, now);
            }
        }

        private void Poll(Render player, Vector2 here, Vector2? stick, long now, bool guide)
        {
            var buff = Seats.Followed.TryGetComponent<Buffs>(out var buffs) ? buffs.StatusEffects.Keys.ToList() : new List<string>();
            var hazard = buff.FirstOrDefault(this.hazards.IsHazard);
            this.Gather(here, hazard);
            var holding = HazardCrossing.Inside(this.harmful, here, 0f);
            var inside = holding != null || hazard != null;
            if (!inside)
            {
                this.trail.Safe(here, now);
            }
            else if (holding == null)
            {
                this.trail.Harmed(here);
            }

            if (!guide)
            {
                this.exit = null;
                return; // the news waits: a lead taken over is not "out"
            }

            var walkable = Walkable();
            var route = this.Route();
            var heading = HazardCrossing.Heading(here, route, stick ?? this.KeptStick(now), StepWorld * 2);
            var shapes = this.Shapes;
            var nearest = inside ? HazardExit.Find(here, shapes, this.trail.Points, walkable) : null;
            var across = inside && heading is { } way ? HazardCrossing.Along(here, way, shapes, walkable) : null;

            // Pushing on, or led by the guide, the beat leads across; standing or turning back, to the nearest edge.
            this.exit = (route != null || stick != null) && across?.FarSide is { } far ? far : nearest;

            // A guiding shape's size is not exact: harmed near one, the ground is most likely its.
            var name = holding?.Name ?? (hazard == null ? null : HazardCrossing.Inside(this.guiding, here, HazardExit.MarginWorld)?.Name ?? this.NameOf(hazard, buff));
            switch (this.news.Update(name, now))
            {
                case HazardNewsKind.Entered:
                    this.log.Info($"Hazard zone: in {name} ({hazard ?? "a trap's shape"}), {(nearest is { } to ? FormattableString.Invariant($"out at {to.X:0},{to.Y:0}") : "no way out found")}" +
                                  (across?.FarSide is { } side ? FormattableString.Invariant($", across at {side.X:0},{side.Y:0}") : string.Empty));
                    this.output.Urge(this.EnteredLine(player, here, name!, nearest, across?.FarSide));
                    break;
                case HazardNewsKind.Left:
                    this.output.Speak(Announcements.HazardLeft);
                    break;
            }

            this.TellTiming(here, heading, walkable);
            this.TellRouteCrossing(here, route, walkable);
        }

        /// <summary>"Quicksand, across up 4 steps, out down 1 step": the far side only when it is another way than the nearest edge.</summary>
        private string EnteredLine(Render player, Vector2 here, string name, Vector2? nearest, Vector2? far)
        {
            int Octant(Vector2 at) => ScreenProjection.Octant(player.WorldPosition, at - here);
            int Steps(Vector2 at) => Math.Max(1, (int)Math.Round(Vector2.Distance(at, here) / StepWorld));
            return (nearest, far) switch
            {
                ({ } near, { } across) when Octant(across) != Octant(near) => Announcements.HazardEnteredBoth(name, Octant(across), Steps(across), Octant(near), Steps(near)),
                ({ } near, _) => Announcements.HazardEntered(name, Octant(near), Steps(near)),
                (null, { } across) => Announcements.HazardEntered(name, Octant(across), Steps(across)),
                _ => Announcements.HazardEntered(name, null, 0),
            };
        }

        /// <summary>The ground's game name: the harmful buff's own, else one of the player's named buffs of the same family ("quicksand_aura" with "quicksand_display_buff").</summary>
        private string NameOf(string hazard, IReadOnlyList<string> buffs)
        {
            var language = Localization.Language;
            var name = HazardNames.Pick(hazard, buffs, id => this.names.NameOf(id, language));
            return name.Length > 0 ? name : Announcements.HarmfulGround;
        }

        private void TickAhead(Render player, Vector2 here, Vector2 stick, long now)
        {
            if (now < this.nextTick)
            {
                return;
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
