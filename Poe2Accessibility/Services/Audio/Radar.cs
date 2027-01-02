namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     Navigation radar (D2R design, docs/radar.md): four rays along the screen's up, left, right and down, each
    ///     reading open floor, wall or exit from the walkable grid. A ray sounds only when its reading changes and is
    ///     confirmed; cues play one at a time, walls first. One radar per local player, sharing a <see cref="Turn"/>.
    /// </summary>
    public sealed class Radar
    {
        private const int PollMs = 50;

        /// <summary>A longer gap between polls (a hitch, a menu) starts again from a silent baseline.</summary>
        private const int MaxPollGapMs = 250;

        private const int ExitRefreshMs = 1000;
        private const int CueGapMs = 50;
        private const float PanStrength = 0.9f;

        /// <summary>
        ///     World units, scaled from D2R's cells by walking speed (PoE2 walks ~400 units a second): a wall within
        ///     half a second of walking, open beyond ~0.6 s, the corridor proved to twice that.
        /// </summary>
        public const float OpenWorld = 250f;
        private const float CloseWorld = 200f;

        /// <summary>A wall the tutorial points to is at least this far past the closing distance: a step to walk (60 left the start room with none, 2026-12-01).</summary>
        private const float WallLeadWorld = 20f;
        private const float ConfirmWorld = 30f;
        private const float JumpWorld = 800f;

        /// <summary>The walking speed the distances above were scaled by (world units a second); faster toward a ray stretches them.</summary>
        private const float WalkWorldPerSecond = 400f;

        /// <summary>The most the distances stretch, which bounds how far a ray scans.</summary>
        private const float MaxPace = 2.5f;

        /// <summary>The player's speed is taken over this long: a few polls, steadier than one.</summary>
        private const long SpeedWindowMs = 300;

        /// <summary>How often a ray whose reading holds has its unexplored mark looked at again.</summary>
        private const long MarkPollMs = 250;

        /// <summary>A ray sounds again for its mark at most this often, so an open field crossed does not chatter.</summary>
        private const long MarkRepeatMs = 3000;

        /// <summary>How far an exit is heard, in opening depths: the ray's reach and one more.</summary>
        private const float ExitReachOpenings = 3f;

        /// <summary>A doorway's widest gap: two steps, a tin every 12-15 s on real outdoor maps (docs/radar.md; D2R's two tiles scaled, every 5 s on one).</summary>
        private const float DoorwayWidthWorld = 200f;

        /// <summary>D2R: a tile of wall either side of the gap.</summary>
        private const float DoorwayFlankWorld = 125f;

        /// <summary>D2R: the ground past a gap reaches two cells beyond each of its edges.</summary>
        private const float DoorwayWidensWorld = 50f;

        /// <summary>This near a doorway's middle the player is walking through it.</summary>
        private const float DoorwayPassedWorld = 90f;

        /// <summary>The lane either side of a ray, in cells: the staircase of a diagonal line plus a body's width.</summary>
        private const float LaneCells = 2f;

        private const long StillMs = 200;
        private const long StillConfirmMs = 100;
        private const long OpeningIntervalMs = 500;

        /// <summary>Widest blocked group still a small obstacle, in cells (D2R: 5×5 subtiles).</summary>
        private const int SmallObstacleCells = 5;

        private static readonly RadarSynth.Direction[] Directions = Enum.GetValues<RadarSynth.Direction>();

        /// <summary>How often the map is asked which way its ways run around the player.</summary>
        private const int LayoutPollMs = 1000;

        /// <summary>The rays sounding now: the screen's axes, or its diagonals where the map's ways run along them.</summary>
        private RadarSynth.Direction[] active = RadarSynth.Straight;

        /// <summary>What the map said last of its ways (true diagonal); a change is taken once said twice running.</summary>
        private bool? layoutSeen;
        private long lastLayoutPoll = long.MinValue / 2;

        private readonly AudioCueService audio;
        private readonly Func<Entity?> subject;
        private readonly Turn turn;
        private readonly string label;

        /// <summary>The glossary keys' start: "radar" for the followed player, "radar2" for the partner.</summary>
        private readonly string soundPrefix;
        private readonly Func<string> areaId;
        private readonly PluginLog log;
        private readonly Dictionary<RadarSynth.Direction, RadarSensor> sensors = new();
        private readonly Dictionary<RadarSynth.Direction, RadarReading> pending = new();
        private readonly Dictionary<(RadarReading, RadarSynth.Direction), float[]> sounds = new();
        private readonly Dictionary<RadarSynth.Direction, float[]> obstacleSounds = new();

        /// <summary>Open and exit cues ending in D2R's unexplored mark (two pips).</summary>
        private readonly Dictionary<(RadarReading, RadarSynth.Direction), float[]> markedSounds = new();

        /// <summary>Each unexplored cue followed by the exit's: the ground that is the way to an exit (<see cref="RadarMark.TowardGoal"/>).</summary>
        private readonly Dictionary<(RadarReading, RadarSynth.Direction), float[]> goalSounds = new();

        /// <summary>The same with one pip: unexplored ground in a dead end a look shows whole (<see cref="LeadsToDeadEnd"/>).</summary>
        private readonly Dictionary<(RadarReading, RadarSynth.Direction), float[]> smallMarkedSounds = new();

        /// <summary>The key of the one-pip mark's volume and glossary line.</summary>
        public const string SmallMarkKey = "radar_unexplored_small";

        /// <summary>The key of the mark on unexplored ground that leads to an exit, a boss room or the objective (the exit's cue, two pips).</summary>
        public const string GoalMarkKey = "radar_unexplored_goal";

        /// <summary>A narrow passage this many openings off sounds as a doorway on the ray whose quarter holds it.</summary>
        private const float NarrowReachOpenings = 1.5f;

        /// <summary>Each ray's grid axis at the last poll.</summary>
        private readonly Dictionary<RadarSynth.Direction, Vector2> axes = new();
        private readonly Dictionary<RadarSynth.Direction, (float DepthWorld, bool LeadsOut, bool ExitInQuarter, bool Solid)> scans = new();
        private readonly Dictionary<float[], float[]> withTrapTick = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        ///     The fan cast either side of a ray to tell a wall from the edge of a gap: "a wall on the left" was a doorway once
        ///     walked to, twice (the owner, 2026-12-01; the Riverbank's start room is generated anew each time).
        /// </summary>
        private static readonly float[] FanDegrees = { -35f, -25f, -15f, 15f, 25f, 35f };

        /// <summary>
        ///     An exit anywhere in a ray's quarter this many openings away keeps the tutorial from calling it a wall: "a wall on
        ///     the right" was an exit once walked to (the owner, 2026-12-01).
        /// </summary>
        private const float WallClearOpenings = 8f;

        private readonly Dictionary<RadarSynth.Direction, RadarMarkWatch> marks = new();

        /// <summary>The player's velocity in cells a second, over the last <see cref="SpeedWindowMs"/>.</summary>
        private Vector2 velocity;
        private Vector2 speedFrom;
        private long speedFromAt = long.MinValue / 2;
        private long lastMarkPoll = long.MinValue / 2;

        /// <summary>Directions whose confirmed wall is a small obstacle the player can step round.</summary>
        private readonly HashSet<RadarSynth.Direction> smallObstacles = new();
        private List<Vector2> exits = new();
        private IReadOnlyList<Vector2> narrows = Array.Empty<Vector2>();
        private PassageScan.DoorwayLimits doorway;

        /// <summary>The doorway last walked through: it is behind the player, not news (D2R `Sensor::wayBack`).</summary>
        private Vector2? passedDoorway;
        private float scale;
        private string area = string.Empty;
        private Vector2 lastPosition;
        private long lastPoll = long.MinValue / 2;
        private long lastExitRefresh = long.MinValue / 2;
        private int rotation;
        private bool silent = true;

        /// <param name="subject">The local player the rays start from; null while there is none.</param>
        public Radar(AudioCueService audio, Func<Entity?> subject, RadarSynth.Voice voice, Turn turn, Func<string> areaId, PluginLog log)
        {
            this.audio = audio;
            this.subject = subject;
            this.turn = turn;
            this.label = voice == RadarSynth.Voice.First ? "Radar" : "Radar P2";
            this.soundPrefix = voice == RadarSynth.Voice.First ? "radar" : "radar2";
            this.areaId = areaId;
            this.log = log;
            foreach (var direction in Directions)
            {
                foreach (var reading in new[] { RadarReading.Open, RadarReading.Exit, RadarReading.Wall })
                {
                    this.sounds[(reading, direction)] = RadarSynth.Cue(reading, direction, AudioCueService.SampleRate, voice);
                    if (reading != RadarReading.Wall)
                    {
                        this.markedSounds[(reading, direction)] = RadarSynth.WithUnexploredTail(this.sounds[(reading, direction)], direction, AudioCueService.SampleRate);
                        this.smallMarkedSounds[(reading, direction)] = RadarSynth.WithUnexploredTail(this.sounds[(reading, direction)], direction, AudioCueService.SampleRate, pips: 1);
                    }
                }

                foreach (var reading in new[] { RadarReading.Open, RadarReading.Exit })
                {
                    this.goalSounds[(reading, direction)] = RadarSynth.TowardExit(this.markedSounds[(reading, direction)], this.sounds[(RadarReading.Exit, direction)], AudioCueService.SampleRate);
                }

                this.obstacleSounds[direction] = RadarSynth.Obstacle(direction, AudioCueService.SampleRate, voice);
            }
        }

        /// <summary>Cue volume, a fraction of the synthesized level.</summary>
        public float Gain { get; set; } = 1f;

        /// <summary>What the line from a cell along an axis soon leaves the seen ground onto (<see cref="ExplorationMap.UnseenAlong"/>), for the unexplored mark; null: no mark.</summary>
        public Func<Vector2, Vector2, UnseenSize?>? LeadsToUnseen { get; set; }

        /// <summary>
        ///     Whether the way from a cell along an axis leads into a dead end a look shows whole, by the map's shape
        ///     (<see cref="EntityCatalog.DeadEndToward(Vector2, Vector2)"/>): its unexplored mark is one pip, not two.
        /// </summary>
        public Func<Vector2, Vector2, bool>? LeadsToDeadEnd { get; set; }

        /// <summary>
        ///     Whether the unseen ground the way from a cell along an axis meets lies on the walk to an exit, a boss room or the
        ///     objective (<see cref="EntityCatalog.UnseenTowardGoal"/>): its mark is the exit's cue with two pips, not floor's. The
        ///     owner took a bridge's way to unexplored ground that only ended, beside the bridge that led on (Clearfell, 2026-12-15).
        /// </summary>
        public Func<Vector2, Vector2, bool>? LeadsToGoal { get; set; }

        /// <summary>
        ///     The map's narrow passages between two parts (grid cells, <see cref="EntityCatalog.NarrowPlaces"/>): one near the
        ///     player sounds as a doorway on the ray whose quarter holds it, so a small way out off a ray's line is heard ("me
        ///     atasco en diagonales o sitios con salidas pequeñas", the owner, 2026-12-15).
        /// </summary>
        public Func<IReadOnlyList<Vector2>>? Narrows { get; set; }

        /// <summary>
        ///     Whether the map's ways around a cell run along the screen's diagonals (true), its axes (false), or neither
        ///     clearly (null: the rays stay as they are). Null property: the rays never turn.
        /// </summary>
        public Func<Vector2, bool?>? WaysRunDiagonal { get; set; }

        /// <summary>
        ///     Whether the way from a cell along an axis meets a trap's harmful ground within so many world units
        ///     (<see cref="HazardZoneWatch.OnWay"/>): the ray's cue then starts with the trap tick and goes on to what lies beyond.
        /// </summary>
        public Func<Vector2, Vector2, float, bool>? HazardOnWay { get; set; }

        /// <summary>A wall that is a rock, tree or pillar standing alone knocks hollow instead (D2R small obstacles).</summary>
        public bool SmallObstacles { get; set; } = true;

        /// <summary>A doorway on a ray sounds as an exit: the way leads to another space, it is not only floor.</summary>
        public bool Rooms { get; set; } = true;

        /// <summary>Walls are told sooner the faster the player moves toward them: the same half second at any speed.</summary>
        public bool FollowsSpeed { get; set; } = true;

        /// <summary>A way whose reading holds sounds again when it turns out to lead onto unexplored ground.</summary>
        public bool Remark { get; set; } = true;

        /// <summary>Semitones the cues above are raised by and those below lowered by (<see cref="RadarSynth.HeightPitch"/>).</summary>
        public int UpSemitones { get; set; }

        public int DownSemitones { get; set; }

        /// <summary>An exit's sound was played: the place it was heard from and the ray's axis, both in cells (the tutorial's first step).</summary>
        public Action<Vector2, Vector2>? ExitSounded { get; set; }

        /// <summary>A cue was played: its reading, its ray, and whether it ended in the unexplored pips (the tutorial names each).</summary>
        public Action<RadarReading, RadarSynth.Direction, bool>? Sounded { get; set; }

        /// <summary>
        ///     The ray along which walking on makes a wall sound soonest: open now, its wall ahead past the closing distance
        ///     and within the scan; null when there is none (the tutorial's "walk this way: a wall").
        /// </summary>
        public RadarSynth.Direction? WallAhead()
        {
            var found = this.active.Where(direction => this.sensors[direction].Confirmed == RadarReading.Open &&
                                                       this.scans.TryGetValue(direction, out var scan) && !scan.LeadsOut && !scan.ExitInQuarter && scan.Solid &&
                                                       !Beside(direction).Any(next => this.scans.TryGetValue(next, out var side) && side.LeadsOut) &&
                                                       scan.DepthWorld > CloseWorld + WallLeadWorld && scan.DepthWorld < 2 * OpenWorld - 1f)
                .OrderBy(direction => this.scans[direction].DepthWorld)
                .Where(direction => !this.DoorwayNearRay(direction)).ToList();
            return found.Count > 0 ? found[0] : null;
        }


        /// <summary>
        ///     Whether the ground ends in one wall across the ray: no ray of the fan either side goes on past where a flat wall
        ///     at <paramref name="depthCells"/> would stop it, by more than half an opening (a gap beside the wall's end).
        /// </summary>
        internal static bool SolidWall(byte[] grid, int row, Vector2 position, Vector2 axis, float depthCells, float openCells)
        {
            foreach (var degrees in FanDegrees)
            {
                var angle = degrees * MathF.PI / 180f;
                var (sin, cos) = MathF.SinCos(angle);
                var ray = new Vector2((axis.X * cos) - (axis.Y * sin), (axis.X * sin) + (axis.Y * cos));
                var flat = depthCells / cos;
                var reach = flat + (openCells / 2f);
                if (RayDepth(grid, row, position, ray, reach + 1f) > reach)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Walkable cells along a ray from the player before the first blocked one, up to <paramref name="max"/>.</summary>
        private static float RayDepth(byte[] grid, int row, Vector2 from, Vector2 ray, float max)
        {
            for (var along = 1f; along <= max; along += 1f)
            {
                var cell = from + (ray * along);
                if (cell.X < 0 || cell.Y < 0 || !RoutePlanner.IsWalkable(grid, row, (int)cell.X, (int)cell.Y))
                {
                    return along;
                }
            }

            return max + 1f;
        }

        /// <summary>
        ///     A doorway the radar would call an exit on a ray parallel to this one, within an opening either side and an opening
        ///     past its wall: asked only for the tutorial's wall, from the last poll's grid.
        /// </summary>
        private bool DoorwayNearRay(RadarSynth.Direction direction)
        {
            if (this.polledGrid is not { Length: > 0 } grid || !this.axes.TryGetValue(direction, out var axis) || this.scale <= 0)
            {
                return false;
            }

            var open = OpenWorld / this.scale;
            return PassageScan.DoorwayBeside(grid, this.polledRow, this.lastPosition, axis, (this.scans[direction].DepthWorld / this.scale) + open, open, this.doorway);
        }

        /// <summary>The walkable grid and its row length at the last poll, for <see cref="DoorwayNearRay"/>.</summary>
        private byte[]? polledGrid;

        private int polledRow;

        /// <summary>The nearest ray that leads out (a doorway or an area's exit on it): the tutorial's "walk this way: a way out".</summary>
        public RadarSynth.Direction? ExitAhead()
        {
            var found = this.active.Where(direction => this.scans.TryGetValue(direction, out var scan) && scan.LeadsOut)
                .OrderBy(direction => this.scans[direction].DepthWorld).ToList();
            return found.Count > 0 ? found[0] : null;
        }

        /// <summary>The two rays 45 degrees either side: a doorway beside the wall asked for was heard as an exit walking there.</summary>
        internal static RadarSynth.Direction[] Beside(RadarSynth.Direction direction) => direction switch
        {
            RadarSynth.Direction.Up => new[] { RadarSynth.Direction.UpLeft, RadarSynth.Direction.UpRight },
            RadarSynth.Direction.Down => new[] { RadarSynth.Direction.DownLeft, RadarSynth.Direction.DownRight },
            RadarSynth.Direction.Left => new[] { RadarSynth.Direction.UpLeft, RadarSynth.Direction.DownLeft },
            RadarSynth.Direction.Right => new[] { RadarSynth.Direction.UpRight, RadarSynth.Direction.DownRight },
            RadarSynth.Direction.UpLeft => new[] { RadarSynth.Direction.Up, RadarSynth.Direction.Left },
            RadarSynth.Direction.UpRight => new[] { RadarSynth.Direction.Up, RadarSynth.Direction.Right },
            RadarSynth.Direction.DownLeft => new[] { RadarSynth.Direction.Down, RadarSynth.Direction.Left },
            _ => new[] { RadarSynth.Direction.Down, RadarSynth.Direction.Right },
        };

        /// <summary>Per frame; <paramref name="active"/> false silences and forgets every reading.</summary>
        public void Tick(bool active)
        {
            if (!active)
            {
                if (!this.silent)
                {
                    this.Rebase();
                    this.silent = true;
                }

                return;
            }

            this.silent = false;
            var now = Environment.TickCount64;
            if (now - this.lastPoll >= PollMs)
            {
                this.Poll(now);
            }

            this.PlayNext(now);
        }

        private void Poll(long now)
        {
            var gap = now - this.lastPoll;
            this.lastPoll = now;
            var areaInstance = Core.States.InGameStateObject.CurrentAreaInstance;
            var world = Core.States.InGameStateObject.CurrentWorldInstance;
            var cellSize = areaInstance.WorldToGridConvertor;
            var grid = areaInstance.GridWalkableData;
            var row = areaInstance.TerrainMetadata.BytesPerRow;
            if (cellSize <= 0 || grid.Length == 0 || this.subject() is not { } subject || !subject.TryGetComponent<Render>(out var player))
            {
                return;
            }

            var origin = player.WorldPosition;
            var position = new Vector2(origin.X, origin.Y) / cellSize;
            var currentArea = this.areaId();
            if (currentArea != this.area || gap > MaxPollGapMs || cellSize != this.scale ||
                Vector2.Distance(position, this.lastPosition) * cellSize >= JumpWorld)
            {
                this.Rebase();
                this.area = currentArea;
                this.ApplyScale(cellSize);
            }

            this.TrackSpeed(now, position);
            this.lastPosition = position;
            this.polledGrid = grid;
            this.polledRow = row;
            if (now - this.lastExitRefresh >= ExitRefreshMs)
            {
                this.exits = Transitions(cellSize);
                this.narrows = this.Narrows?.Invoke() ?? Array.Empty<Vector2>();
                this.lastExitRefresh = now;
            }

            this.FollowLayout(now, position);
            var (alongX, alongY) = ScreenProjection.Axes(origin);
            var open = OpenWorld / cellSize;
            foreach (var direction in this.active)
            {
                if (GridAxis(direction, alongX, alongY) is not { } axis)
                {
                    continue;
                }

                this.axes[direction] = axis;
                var pace = this.Pace(axis, cellSize);
                var scan = PassageScan.Scan(grid, row, position, axis, LaneCells, 2 * open * pace, open * pace);
                var leadsOut = this.exits.Any(exit => PassageScan.ExitToward(grid, row, position, axis, exit, ExitReachOpenings * open, open)) ||
                               this.DoorwayAhead(grid, row, position, axis, scan.Depth) ||
                               this.NarrowAhead(grid, row, position, axis, open);
                var exitInQuarter = leadsOut || ExplorationMap.AnyToward(position, axis, this.exits, WallClearOpenings * open);
                this.scans[direction] = (scan.Depth * cellSize, leadsOut, exitInQuarter, SolidWall(grid, row, position, axis, scan.Depth, open));
                if (this.sensors[direction].Update(now, position, axis, scan, leadsOut, pace) is { } reading)
                {
                    this.pending[direction] = reading;
                    if (reading == RadarReading.Wall && this.SmallObstacles &&
                        PassageScan.IsSmallObstacle(grid, row, position, axis, scan.Depth, SmallObstacleCells))
                    {
                        this.smallObstacles.Add(direction);
                    }
                    else
                    {
                        this.smallObstacles.Remove(direction);
                    }

                    this.log.Debug($"{this.label} {direction}: {reading} (depth {scan.Depth * cellSize:0} units, pace {pace:0.00}, at {position.X:0.00},{position.Y:0.00}, axis {axis.X:0.000},{axis.Y:0.000})");
                }
            }

            this.LookAtMarks(now, position);
        }

        /// <summary>The player's velocity over a short window, from where the poll finds them.</summary>
        private void TrackSpeed(long now, Vector2 position)
        {
            var span = now - this.speedFromAt;
            if (span > MaxPollGapMs)
            {
                this.velocity = Vector2.Zero;
                this.speedFrom = position;
                this.speedFromAt = now;
            }
            else if (span >= SpeedWindowMs)
            {
                this.velocity = (position - this.speedFrom) * (1000f / span);
                this.speedFrom = position;
                this.speedFromAt = now;
            }
        }

        /// <summary>How much faster than walking the player moves along a ray, at least 1 (D2R's distances at walking speed).</summary>
        private float Pace(Vector2 axis, float cellSize)
        {
            if (!this.FollowsSpeed || axis.LengthSquared() <= 0)
            {
                return 1f;
            }

            var toward = Vector2.Dot(this.velocity, Vector2.Normalize(axis)) * cellSize;
            return Math.Clamp(toward / WalkWorldPerSecond, 1f, MaxPace);
        }

        /// <summary>A ray still open or an exit whose way turned out to lead onto unseen ground sounds again with its mark.</summary>
        private void LookAtMarks(long now, Vector2 position)
        {
            if (!this.Remark || this.LeadsToUnseen == null || now - this.lastMarkPoll < MarkPollMs)
            {
                return;
            }

            this.lastMarkPoll = now;
            foreach (var direction in this.active)
            {
                var reading = this.sensors[direction].Confirmed;
                if ((reading != RadarReading.Open && reading != RadarReading.Exit) || this.pending.ContainsKey(direction) ||
                    !this.axes.TryGetValue(direction, out var axis))
                {
                    continue;
                }

                var mark = this.MarkToward(position, axis);
                if (this.marks[direction].Check(now, position, mark))
                {
                    this.pending[direction] = reading;
                    this.log.Debug($"{this.label} {direction}: {reading} again, {mark} (at {position.X:0.00},{position.Y:0.00})");
                }
            }
        }

        /// <summary>The unexplored mark of the way from a cell along a ray.</summary>
        private RadarMark MarkToward(Vector2 position, Vector2 axis) =>
            this.LeadsToUnseen?.Invoke(position, axis) == null ? RadarMark.None
            : this.LeadsToGoal?.Invoke(position, axis) == true ? RadarMark.TowardGoal
            : this.LeadsToDeadEnd?.Invoke(position, axis) == true ? RadarMark.DeadEnd
            : RadarMark.GoesOn;

        /// <summary>A narrow passage in the ray's quarter, near and in the open's reach, not the one just walked through.</summary>
        private bool NarrowAhead(byte[] grid, int row, Vector2 position, Vector2 axis, float open)
        {
            if (!this.Rooms || this.narrows.Count == 0)
            {
                return false;
            }

            foreach (var narrow in this.narrows)
            {
                if (Vector2.Distance(narrow, position) * this.scale <= DoorwayPassedWorld)
                {
                    this.passedDoorway = narrow;
                }
            }

            return this.narrows.Any(narrow =>
                (this.passedDoorway is not { } passed || Vector2.Distance(passed, narrow) * this.scale > OpenWorld) &&
                PassageScan.ExitToward(grid, row, position, axis, narrow, NarrowReachOpenings * open, 2f));
        }

        /// <summary>A doorway on the ray, not the one just walked through.</summary>
        private bool DoorwayAhead(byte[] grid, int row, Vector2 position, Vector2 axis, float depth)
        {
            if (!this.Rooms || PassageScan.Doorway(grid, row, position, axis, depth, this.doorway) is not { } gap)
            {
                return false;
            }

            if (Vector2.Distance(gap, position) * this.scale <= DoorwayPassedWorld)
            {
                this.passedDoorway = gap;
            }

            return this.passedDoorway is not { } passed || Vector2.Distance(passed, gap) * this.scale > OpenWorld;
        }

        /// <summary>The most urgent cue still true (walls, then exits, then floor; equals take turns), one at a time.</summary>
        private void PlayNext(long now)
        {
            if (now < this.turn.BusyUntil || this.pending.Count == 0)
            {
                return;
            }

            foreach (var stale in this.pending.Where(cue => this.sensors[cue.Key].Confirmed != cue.Value).Select(cue => cue.Key).ToList())
            {
                this.pending.Remove(stale);
            }

            if (this.pending.Count == 0)
            {
                return;
            }

            var urgency = this.pending.Values.Max();
            var due = this.active.Where(direction => this.pending.TryGetValue(direction, out var reading) && reading == urgency).ToList();
            var direction = due[this.rotation++ % due.Count];
            this.pending.Remove(direction);
            // D2R: a way that leads onto ground never seen ends in two pips (docs/radar.md); in one when it is a dead end a look
            // shows whole, by the map's shape, so walking tells a dead end from the way on as the map does (user 2026-11-12).
            // The size of the unseen ground alone said "soon ends" of rooms whose way on was a narrow gap (owner, 2026-11-16).
            var axis = this.axes.TryGetValue(direction, out var found) ? found : (Vector2?)null;
            var mark = urgency != RadarReading.Wall && axis is { } along ? this.MarkToward(this.lastPosition, along) : RadarMark.None;
            if (urgency != RadarReading.Wall)
            {
                this.marks[direction].Heard(mark, this.lastPosition);
            }

            var (sound, key) = urgency == RadarReading.Wall && this.smallObstacles.Contains(direction) ? (this.obstacleSounds[direction], $"{this.soundPrefix}_obstacle")
                : mark == RadarMark.TowardGoal ? (this.goalSounds[(urgency, direction)], GoalMarkKey)
                : mark == RadarMark.DeadEnd ? (this.smallMarkedSounds[(urgency, direction)], SmallMarkKey)
                : mark == RadarMark.GoesOn ? (this.markedSounds[(urgency, direction)], "radar_unexplored")
                : (this.sounds[(urgency, direction)], $"{this.soundPrefix}_{urgency.ToString().ToLowerInvariant()}");
            if (axis is { } way && this.scans.TryGetValue(direction, out var scanned) &&
                this.HazardOnWay?.Invoke(this.lastPosition, way, MathF.Min(scanned.DepthWorld, HazardCrossing.ReachWorld)) == true)
            {
                sound = this.WithTrapTick(sound);
            }

            this.audio.Play(sound, RadarSynth.Pan(direction) * PanStrength, RadarSynth.HeightPitch(direction, this.UpSemitones, this.DownSemitones), this.Gain, key);
            this.log.Debug($"{this.label} {direction} plays {key}");
            this.Sounded?.Invoke(urgency, direction, mark != RadarMark.None);
            if (urgency == RadarReading.Exit && axis is { } exitAxis)
            {
                this.ExitSounded?.Invoke(this.lastPosition, exitAxis);
            }

            this.turn.BusyUntil = now + (sound.Length * 1000L / AudioCueService.SampleRate) + CueGapMs;
        }

        /// <summary>The cue after the trap tick (<see cref="CueSynth.TrapTick"/>) and a short gap, made once per cue.</summary>
        private float[] WithTrapTick(float[] sound)
        {
            if (!this.withTrapTick.TryGetValue(sound, out var ticked))
            {
                var tick = CueSynth.TrapTick(AudioCueService.SampleRate);
                var gap = CueGapMs * AudioCueService.SampleRate / 1000;
                ticked = new float[tick.Length + gap + sound.Length];
                Array.Copy(tick, ticked, tick.Length);
                Array.Copy(sound, 0, ticked, tick.Length + gap, sound.Length);
                this.withTrapTick[sound] = ticked;
            }

            return ticked;
        }

        private void Rebase()
        {
            foreach (var sensor in this.sensors.Values)
            {
                sensor.Reset();
            }

            foreach (var mark in this.marks.Values)
            {
                mark.Reset();
            }

            this.pending.Clear();
            this.scans.Clear();
            this.passedDoorway = null;
        }

        /// <summary>Cell sizes differ per area, so the thresholds in cells follow the area's grid.</summary>
        private void ApplyScale(float cellSize)
        {
            this.scale = cellSize;
            this.doorway = new PassageScan.DoorwayLimits(DoorwayWidthWorld / cellSize, DoorwayFlankWorld / cellSize, DoorwayWidensWorld / cellSize, OpenWorld / cellSize);
            var limits = new RadarThresholds(OpenWorld / cellSize, CloseWorld / cellSize, ConfirmWorld / cellSize, StillMs, StillConfirmMs, OpeningIntervalMs);
            foreach (var direction in Directions)
            {
                this.sensors[direction] = new RadarSensor(limits);
                this.marks[direction] = new RadarMarkWatch(OpenWorld / cellSize, MarkRepeatMs);
            }
        }

        /// <summary>
        ///     The rays turn to the screen's diagonals where the map's ways run only along them, and back where ways run
        ///     straight (the owner, 2026-11-16: "si tiene más salidas en diagonales, que suene en diagonal"; and an opening
        ///     beside a corridor walked toward must not turn them). A turn starts the readings afresh, as a jump does.
        /// </summary>
        private void FollowLayout(long now, Vector2 position)
        {
            if (this.WaysRunDiagonal == null)
            {
                if (this.active != RadarSynth.Straight)
                {
                    this.active = RadarSynth.Straight;
                    this.Rebase();
                }

                return;
            }

            if (now - this.lastLayoutPoll < LayoutPollMs)
            {
                return;
            }

            this.lastLayoutPoll = now;
            var said = this.WaysRunDiagonal(position);
            var held = said != null && said == this.layoutSeen;
            this.layoutSeen = said;
            var wanted = said == true ? RadarSynth.Diagonal : RadarSynth.Straight;
            if (held && wanted != this.active)
            {
                this.active = wanted;
                this.Rebase();
                this.log.Info($"{this.label}: rays turned {(said == true ? "diagonal" : "straight")} at {position.X:0},{position.Y:0}");
            }
        }

        /// <summary>The grid direction that the camera draws as this screen direction.</summary>
        internal static Vector2? GridAxis(RadarSynth.Direction direction, Vector2 alongX, Vector2 alongY) =>
            StickDirection.WorldDirection(
                direction switch
                {
                    RadarSynth.Direction.Up => new Vector2(0, -1),
                    RadarSynth.Direction.Left => new Vector2(-1, 0),
                    RadarSynth.Direction.Right => new Vector2(1, 0),
                    RadarSynth.Direction.UpLeft => new Vector2(-1, -1),
                    RadarSynth.Direction.UpRight => new Vector2(1, -1),
                    RadarSynth.Direction.DownLeft => new Vector2(-1, 1),
                    RadarSynth.Direction.DownRight => new Vector2(1, 1),
                    _ => new Vector2(0, 1),
                },
                alongX,
                alongY);

        private static List<Vector2> Transitions(float cellSize)
        {
            var found = new List<Vector2>();
            foreach (var entity in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values)
            {
                if (entity.IsValid && ExitEntities.IsExit(entity, entity.Path ?? string.Empty) &&
                    entity.TryGetComponent<Render>(out var render))
                {
                    found.Add(new Vector2(render.WorldPosition.X, render.WorldPosition.Y) / cellSize);
                }
            }

            return found;
        }

        /// <summary>When the radars' next cue may start: one cue at a time across all of them.</summary>
        public sealed class Turn
        {
            public long BusyUntil { get; set; }
        }
    }
}
