namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Threading.Tasks;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Guide beacon (D2R docs/beacon.md): once the player locks a scanner entry, a short ping repeats, faster as the
    ///     walkable route shortens, panned toward where the route goes next — the farthest route point within reach in
    ///     a straight line, so it turns where the corridor turns and never points into a wall. No route: silence (never
    ///     a straight line through walls). Arriving names the target and releases the lock; so does an area change.
    ///     Routes are searched off the frame thread (A* over a whole area takes up to ~300 ms).
    /// </summary>
    public sealed class Beacon
    {
        /// <summary>D2R: silence after the lock so the spoken name is not stepped on.</summary>
        private const int LockDelayMs = 600;

        /// <summary>How often the target's place and the route are refreshed while the player walks.</summary>
        private const int RouteRefreshMs = 700;

        /// <summary>Route length the ping looks ahead along, in grid cells (~ 0.7 s of walking).</summary>
        private const float LookAheadGrid = 25f;

        /// <summary>Close enough to count as arrived: a step and a half.</summary>
        public const float ArrivalWorld = 150f;

        /// <summary>A chest or item that vanished while the player stood this close was opened or picked up: arrived.</summary>
        private const float GoneNearWorld = 600f;

        /// <summary>A note's tile and the game's mark in it are this near: the guide changes from one to the other without a word.</summary>
        private const float SameGoalWorld = 1000f;

        /// <summary>The target was not listed at the last refresh: its place is where it was last seen, not where it is.</summary>
        private bool targetGone;

        /// <summary>The scanner has listed the target since the lock: only then does its absence from the list say anything.</summary>
        private bool everListed;

        /// <summary>"No longer in sight" is said once per lock: a boss that burrows comes and goes all fight.</summary>
        private bool lostSaid;

        /// <summary>Beside an escort (<see cref="EntityCatalog.IsEscort"/>): quiet until it draws ahead; said once per lock.</summary>
        private bool beside;
        private bool besideSaid;

        /// <summary>An escort this far ahead is guided to again: three steps, so a few of hers do not start the ping at once.</summary>
        private const float EscortAheadWorld = 2 * ArrivalWorld;

        /// <summary>The category the scanner lists the target under; a target locked from the Quest category is a copy.</summary>
        private ScanCategory listedAs;

        /// <summary>The area instance the target was locked in: its id and place mean nothing in another.</summary>
        private (IntPtr Address, string Hash) lockedIn;


        /// <summary>Route prompts (D2R route-description.md): a turn is named when the player is this close to it.</summary>
        private const float TurnPromptWorld = 160f;

        /// <summary>A corner within this many grid cells of the last one named is the same corner (routes are re-planned).</summary>
        private const float SameCornerGrid = 6f;

        private const float CornerToleranceGrid = 3f;
        private const float MinLegGrid = 5f;

        /// <summary>Unseen ground farther than two looks from the last is another way, said; nearer it is the same way going on.</summary>
        private const float ApartCells = 2 * ExplorationMap.SeenRadiusCells;

        /// <summary>The guide goes on once this near the ground it led to (half a look): nearer legs turned at every step in open ground.</summary>
        private const float ExploreOnCells = ExplorationMap.SeenRadiusCells / 2;

        /// <summary>When the unexplored ground guided to was found seen; null while it is not.</summary>
        private long? goalSeenAt;

        /// <summary>One spoken step (EntityCatalog), and the probe used to read the camera's axes.</summary>
        private const float StepWorld = 100f;
        private const float ProbeOffset = 100f;

        private readonly AudioCueService audio;
        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        private readonly PluginLog log;
        private readonly float[] ping;
        private ScanEntry? target;
        private List<Vector2>? route;
        private byte[]? hazardGrid;
        private Task<(List<Vector2>? Route, bool Partial, bool Barrier, bool Spent)>? search;

        /// <summary>The last search started, even one a lock change let go: a new one waits for it (rapid re-locks stacked them).</summary>
        private Task? running;
        private int version;

        /// <summary>The player chose ground of the battlefield by its name, or the guide left the battlefield for this target: it is not left for the castle.</summary>
        private bool battlefieldSettled;
        private long lockedAt;
        private long lastPing;
        private long lastRefresh = long.MinValue / 2;
        private readonly RouteSearchNews news = new();

        /// <summary>The partial way in use is only as far as the last search got (<see cref="WayCut.Long"/>), not closed.</summary>
        private bool routeSpent;
        private Vector2? lastTurn;
        private int? lastTurnWay;
        private bool partialRoute;

        public Beacon(AudioCueService audio, EntityCatalog catalog, IAccessibilityOutputService output, PluginLog log)
        {
            this.audio = audio;
            this.catalog = catalog;
            this.output = output;
            this.log = log;
            this.ping = CueSynth.Ping(AudioCueService.SampleRate);
        }

        /// <summary>Beacon gain under the master volume (settings BeaconVolume).</summary>
        public float Gain { get; set; } = 1f;

        public ScanEntry? Target => this.target;

        /// <summary>Harmful ground (world units) a route keeps off where another way reaches the target (<see cref="HazardZoneWatch.Avoided"/>).</summary>
        public Func<IReadOnlyList<HazardShape>> Hazards { get; set; } = () => Array.Empty<HazardShape>();

        /// <summary>The route being led along, in world units; null while none leads.</summary>
        public IReadOnlyList<Vector2>? RouteWorld
        {
            get
            {
                var size = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
                return this.target == null || this.route is not { Count: > 1 } path || size <= 0 ? null : path.Select(cell => cell * size).ToList();
            }
        }

        /// <summary>
        ///     Locks <paramref name="entry"/> in place of any earlier target. <paramref name="asked"/>: the player chose it just
        ///     now, so the answer is their own move and a quest page being said does not hold it back.
        /// </summary>
        public void Lock(ScanEntry entry, bool asked = false)
        {
            if (this.catalog.DistanceTo(entry) <= ArrivalWorld && !this.catalog.IsEscort(entry.Id))
            {
                // Already there: locking would say the way and then the arrival at once. At a gate still shut, that it is.
                if (this.StillShut(entry))
                {
                    this.Answer(Announcements.StillClosed(this.catalog.BossOnPlayersGround()), asked);
                    this.catalog.TriedBarrier(entry.Id);
                    return;
                }

                this.Answer(this.Reached(entry, Announcements.Here(BossLifts.SpokenName(entry))), asked);
                return;
            }

            this.Aim(entry);
            this.battlefieldSettled = entry.Kind == ExplorationMap.BattlefieldKind;
            this.Answer(Announcements.BeaconLocked(this.catalog.Describe(entry, out var cut, out var longWay)), asked);
            this.news.Aim(cut, longWay);
        }

        private void Answer(string text, bool asked)
        {
            if (asked)
            {
                this.output.Moved(text);
            }
            else
            {
                this.output.Speak(text, true);
            }
        }

        /// <summary>
        ///     Guides to what the scanner just named (setting AutoGuide), in place of any earlier target, adding nothing to what
        ///     was said; <paramref name="cut"/> is whether that said the way stops short.
        /// </summary>
        public void Follow(ScanEntry entry, bool cut, bool longWay = false)
        {
            if (this.catalog.DistanceTo(entry) <= ArrivalWorld && !this.catalog.IsEscort(entry.Id))
            {
                this.Clear(false); // already there: nothing to guide to, and no ping left going to the last one
                return;
            }

            this.Aim(entry);
            this.battlefieldSettled = entry.Kind == ExplorationMap.BattlefieldKind;
            this.news.Aim(cut, longWay);
        }

        private void Aim(ScanEntry entry)
        {
            this.gateWait.Reset();
            this.cutByBarrier = false;
            this.battlefieldSettled = false;
            this.target = entry;
            this.route = null;
            this.search = null;
            this.version++;
            this.targetGone = false;
            this.everListed = false;
            this.lostSaid = false;
            this.beside = false;
            this.besideSaid = false;
            this.listedAs = entry.Category;
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            this.lockedIn = (area.Address, area.AreaHash ?? string.Empty);
            this.goalSeenAt = null;
            this.lastTurn = null;
            this.lastTurnWay = null;
            this.routeSpent = false;
            this.partialRoute = false;
            this.lockedAt = Environment.TickCount64;
            this.lastRefresh = long.MinValue / 2;
            this.log.Info($"Beacon locked on {entry.Name} ({entry.Category})");
        }

        /// <summary>Releases the lock (area change, arrival, second press).</summary>
        public void Clear(bool speak)
        {
            if (this.target == null)
            {
                return;
            }

            if (speak)
            {
                this.output.Speak(Announcements.BeaconOff, true);
            }

            this.log.Info($"Beacon released ({this.target.Name})");
            this.gateWait.Reset();
            this.target = null;
            this.route = null;
            this.search = null;
            this.partialRoute = false;
            this.routeSpent = false;
            this.version++;
        }

        /// <summary>Per frame. Silent (lock kept) while a panel, menu or dialogue is open.</summary>
        public void Tick(bool playing)
        {
            if (this.target is not { } goal || !playing)
            {
                return;
            }

            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            if (!BeaconMath.SameInstance(this.lockedIn.Address, this.lockedIn.Hash, area.Address, area.AreaHash ?? string.Empty))
            {
                this.Clear(false); // another instance, should the area handler not have released it
                return;
            }

            if (!Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            var now = Environment.TickCount64;
            var gridSize = area.WorldToGridConvertor;
            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            if (now - this.lastRefresh >= RouteRefreshMs)
            {
                this.lastRefresh = now;
                if (!this.Refresh(here))
                {
                    return;
                }

                if (this.TurnToGate() || this.LeaveBattlefield(gridSize))
                {
                    return; // the gate's entry was listed after the way was found cut; or the castle opened
                }

                goal = this.target!;
                if (!this.StartSearch(here / gridSize, new Vector2(goal.WorldX, goal.WorldY) / gridSize))
                {
                    this.lastRefresh = long.MinValue / 2; // a search the last lock left is still running: try again next frame
                }
            }

            if (this.ExploreOn(goal, here, gridSize, now))
            {
                return;
            }

            this.CollectSearch();
            var exploring = this.goalSeenAt != null; // the next ground is being worked out: no arrival yet
            var away = Vector2.Distance(here, new Vector2(goal.WorldX, goal.WorldY));
            var escort = this.catalog.IsEscort(goal.Id);
            if (escort && this.Beside(goal, away))
            {
                return;
            }

            if (away <= ArrivalWorld)
            {
                if (!exploring)
                {
                    this.Arrive(goal);
                }

                return;
            }

            if (this.route is not { Count: > 0 } path || now - this.lockedAt < LockDelayMs)
            {
                return;
            }

            var playerGrid = here / gridSize;
            var from = BeaconMath.NearestIndex(path, playerGrid);
            var remainingWorld = BeaconMath.Remaining(path, from, playerGrid) * gridSize;
            if (remainingWorld <= ArrivalWorld)
            {
                if (!this.partialRoute && !escort && !exploring)
                {
                    this.Arrive(goal);
                }
                else if (this.partialRoute && !this.routeSpent && !exploring)
                {
                    // Only a way that stops short is closed. An escort's whole way ends where it stood at the search: it walked
                    // on, and each new search allowed the line again, every 700 ms after Alva in the past (2026-11-20).
                    this.Say(this.news.Closest(), goal); // a way that only ran out of budget is not shut: the next search goes on from here
                }

                return; // at the end of a way that stops short: silent until the gate opens and the route goes on
            }

            if (this.TurnPrompts)
            {
                this.PromptTurn(path, from, playerGrid, gridSize, player.WorldPosition);
            }

            if (now - this.lastPing < BeaconMath.IntervalMs(remainingWorld) || !this.catalog.TryLiveGrid(out var grid, out var row))
            {
                return;
            }

            this.lastPing = now;
            var aim = BeaconMath.AimPoint(grid, row, path, from, playerGrid, LookAheadGrid) * gridSize;
            var screen = ScreenProjection.Direction(player.WorldPosition, aim - here);
            this.LastAim = (screen, remainingWorld);
            var (pan, pitch) = BeaconMath.Voice(screen);
            this.audio.Play(this.ping, pan, pitch, this.Gain, "beacon");
        }

        /// <summary>The guide to unexplored ground goes on to the next as it is seen (setting GuideExplores).</summary>
        public bool Explores { get; set; } = true;

        private bool Exploring => this.Explores && this.target is { Category: ScanCategory.Unexplored } goal && goal.Kind != ClosedDoors.Kind;

        /// <summary>
        ///     Exploring: the guide, near the ground it led to and that ground seen, takes the unseen ground beside it, the same
        ///     way going on, without a word; with none there, the nearest by the walk, said. True when the target changed.
        /// </summary>
        private bool ExploreOn(ScanEntry goal, Vector2 here, float gridSize, long now)
        {
            var at = new Vector2(goal.WorldX, goal.WorldY) / gridSize;
            if (this.StillShut(goal))
            {
                // A gate still shut ends in the arrival ("Still closed"); one that opened goes on as any ground seen.
                this.goalSeenAt = null;
                return false;
            }

            if (!this.Exploring ||
                Vector2.Distance(here / gridSize, at) > ExploreOnCells || !this.catalog.IsSeen(at))
            {
                this.goalSeenAt = null;
                return false;
            }

            if (this.goalSeenAt is not { } seenAt)
            {
                this.goalSeenAt = now;
                this.catalog.HurryUnexplored();
                return false;
            }

            var (known, next) = this.catalog.NextUnexplored(seenAt, at, ApartCells);
            if (!known)
            {
                return false;
            }

            if (next == null)
            {
                // Ground left behind a barrier found shut is named, so what is left is not taken for nothing (2026-11-26).
                this.output.Say(
                    SpeechKind.Arrivals,
                    this.catalog.NearestBarrierGround() is { } behind ? Announcements.Sentences(new[] { Announcements.ExploreDone, this.catalog.Describe(behind) }) : Announcements.ExploreDone);
                this.Clear(false);
                return true;
            }

            // Through the castle's gateway, either way, is another way however near.
            var apart = Vector2.Distance(at, new Vector2(next.WorldX, next.WorldY) / gridSize) > ApartCells ||
                        this.catalog.OnBattlefield(at) != (next.Kind == ExplorationMap.BattlefieldKind);
            var (locked, turnWay, turn) = (this.lockedAt, this.lastTurnWay, this.lastTurn);
            this.Aim(next);
            if (BarrierGround.SaysNext(apart, next.Kind))
            {
                this.output.Say(SpeechKind.Arrivals, Announcements.ExploreNext(this.catalog.Describe(next, out var cut, out var longWay)));
                this.news.Aim(cut, longWay);
            }
            else
            {
                (this.lockedAt, this.lastTurnWay, this.lastTurn) = (locked, turnWay, turn); // the ping goes on: only a spoken lock is followed by silence
                this.news.Aim(false, false);
            }

            return true;
        }

        /// <summary>Test aid (dev command "beacon"): target, route, search and ping state.</summary>
        public string Diagnose() =>
            $"target={this.target?.Name ?? "none"} at={this.target?.WorldX:F0},{this.target?.WorldY:F0} route={this.route?.Count ?? -1} partial={this.partialRoute} search={(this.search == null ? "none" : this.search.Status.ToString())} lastPing={Environment.TickCount64 - this.lastPing} ms ago";

        /// <summary>Test aid (dev command "beacon"): the screen direction of the last ping and the route left, world units.</summary>
        public (Vector2 Screen, float RemainingWorld)? LastAim { get; private set; }

        /// <summary>Speak "Now up right, 12" as the player reaches each turn of the route (setting RoutePrompts).</summary>
        public bool TurnPrompts { get; set; } = true;

        /// <summary>
        ///     The next real turn of the route (corners of the walked grid path), named once as the player comes within
        ///     <see cref="TurnPromptWorld"/> of it: the direction of the leg after it and how many steps it lasts.
        /// </summary>
        private void PromptTurn(List<Vector2> path, int from, Vector2 playerGrid, float gridSize, GameOffsets.Natives.StdTuple3D<float> origin)
        {
            var corners = RoutePlanner.Corners(path.GetRange(from, path.Count - from), CornerToleranceGrid);
            if (corners.Count < 3)
            {
                return; // a straight line to the end: nothing to turn at
            }

            var turn = corners[1];
            if (Vector2.Distance(playerGrid, turn) * gridSize > TurnPromptWorld ||
                (this.lastTurn is { } said && Vector2.Distance(said, turn) <= SameCornerGrid))
            {
                return;
            }

            var alongX = ScreenProjection.Direction(origin, new Vector2(ProbeOffset, 0));
            var alongY = ScreenProjection.Direction(origin, new Vector2(0, ProbeOffset));
            var legs = RoutePlanner.Legs(corners.GetRange(1, corners.Count - 1), delta => StickDirection.Octant(alongX, alongY, delta.X, delta.Y), MinLegGrid);
            if (legs.Count == 0)
            {
                return;
            }

            this.lastTurn = turn;
            if (this.Exploring && legs[0].Direction == this.lastTurnWay)
            {
                return; // each leg of the exploring guide is a new route: the same way on is no turn
            }

            this.lastTurnWay = legs[0].Direction;
            var steps = Math.Max(1, (int)Math.Round(legs[0].Length * gridSize / StepWorld));
            this.output.SpeakReading(Announcements.RouteTurn(Announcements.StickDirections[legs[0].Direction], steps));
        }

        /// <summary>The target's current place; false when it is gone (and the lock was released).</summary>
        private bool Refresh(Vector2 here)
        {
            var goal = this.target!;
            var entries = this.catalog.Entries();
            var current = entries.FirstOrDefault(entry => entry.Id == goal.Id);
            this.everListed |= current != null;
            this.targetGone = current == null && this.everListed;
            if (current != null)
            {
                this.listedAs = entries.FirstOrDefault(entry => entry.Id == goal.Id && entry.Category != ScanCategory.Quest)?.Category ?? current.Category;
                this.target = current with { Category = goal.Category };
                return true;
            }

            if (this.catalog.IsPlaceKnown(goal, entries, out var mark))
            {
                return this.PlaceKnown(goal, mark);
            }

            switch (BeaconMath.Gone(this.Listed(goal), EntityCatalog.IsEntity(goal), Vector2.Distance(here, new Vector2(goal.WorldX, goal.WorldY)), GoneNearWorld, this.everListed))
            {
                case GoneTarget.Reached:
                    // D2R: a target that vanishes on reaching it (chest opened, item picked up) counts as arrived.
                    this.Arrive(goal);
                    return false;
                case GoneTarget.LostFromView when !this.lostSaid:
                    // A boss that hid, burrowed or died, an NPC that left: said as gone, never as reached.
                    this.lostSaid = true;
                    this.output.Say(SpeechKind.Arrivals, Announcements.BeaconLost(goal.Name));
                    this.log.Info($"Beacon target lost from view: {goal.Name}");
                    break;
            }

            return true; // gone or out of the game's range: keep walking to where it was last seen
        }

        /// <summary>
        ///     The target gave way to the game's own mark of the place: the guide goes on to that, said anew when it is
        ///     somewhere else. Or the place is done (its boss dead, its gem taken): said so, and the guide lets go. False when it let go.
        /// </summary>
        private bool PlaceKnown(ScanEntry note, ScanEntry? mark)
        {
            if (mark == null)
            {
                this.output.Say(SpeechKind.Arrivals, Announcements.PlaceCompleted(note.Name));
                this.Clear(false);
                return false;
            }

            this.Aim(mark);
            if (Vector2.Distance(new Vector2(note.WorldX, note.WorldY), new Vector2(mark.WorldX, mark.WorldY)) > SameGoalWorld)
            {
                this.output.Say(SpeechKind.Arrivals, Announcements.BeaconLocked(this.catalog.Describe(mark, out var cut, out var longWay)));
                this.news.Aim(cut, longWay);
            }

            return true;
        }

        /// <summary>The target under the category the scanner lists it in: a quest's copy is judged as the thing it copies.</summary>
        private ScanEntry Listed(ScanEntry goal) => goal with { Category = this.listedAs };

        /// <summary>Starts a search; false only when one left by an earlier lock is still running.</summary>
        private bool StartSearch(Vector2 start, Vector2 end)
        {
            if (this.search is { IsCompleted: false } || this.running is { IsCompleted: false } || !this.catalog.TryLiveGrid(out var grid, out var row))
            {
                return this.search != null || this.running is not { IsCompleted: false };
            }

            var started = this.version;
            // Guiding to a barrier itself: it is the end of the way, not what cuts it.
            var barriers = this.target?.Kind == "barrier" ? Array.Empty<Vector2>() : this.catalog.ClosedBarriers();
            var toDoor = this.catalog.IsShutDoor(end); // the way ends beside it and is whole, as the scanner says it
            // The way being walked: a fresh search only replaces it when clearly shorter (RoutePlanner.Keep).
            var walking = this.partialRoute ? null : this.route;
            // Harmful ground the route keeps off where it can; not the stretch the player or the target stands in.
            var size = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            var hazards = size <= 0 ? new List<HazardShape>() : this.Hazards().Where(shape => shape.Gap(start * size) >= 0f && shape.Gap(end * size) >= 0f).ToList();
            var buffer = this.hazardGrid;
            // The result travels with the task: a search left running by a lock change must not touch the new one's state.
            this.search = Task.Run(() =>
            {
                if (started != this.version)
                {
                    return ((List<Vector2>?)null, false, false, false);
                }

                List<Vector2>? route = null;
                var reached = false;
                var spent = false;
                if (hazards.Count > 0)
                {
                    var kept = HazardGrid.Closed(grid, row, hazards, size, buffer);
                    this.hazardGrid = kept;
                    route = RoutePlanner.FindRoute(kept, row, start, end, true, out reached, out spent);
                    // A way walked across the ground it now keeps off is no way to keep.
                    var clearWalk = walking != null && walking.Any(cell => hazards.Any(shape => shape.Gap(cell * size) < 0f)) ? null : walking;
                    route = route != null && reached ? RoutePlanner.Keep(clearWalk, route, start, kept, row) : null;
                }

                if (route == null)
                {
                    route = RoutePlanner.FindRoute(grid, row, start, end, true, out reached, out spent);
                    if (route != null && reached)
                    {
                        route = RoutePlanner.Keep(walking, route, start, grid, row);
                    }
                }

                var barrier = route is { Count: > 0 } && EntityCatalog.BarrierBetween(barriers, route[^1], end);
                var cut = !reached && !(toDoor && route is { Count: > 0 } && ClosedDoors.Beside(route[^1], end));
                return (route, route != null && (cut || barrier), barrier, spent);
            });
            this.running = this.search;
            return true;
        }

        private void CollectSearch()
        {
            if (this.search is not { IsCompleted: true } done)
            {
                return;
            }

            this.search = null;
            if (done.IsFaulted)
            {
                this.log.Warn($"Guide: route search failed ({done.Exception?.GetBaseException().Message}); heard as no route");
            }

            var (found, partial, barrier, spent) = done.IsCompletedSuccessfully ? done.Result : (null, false, false, false);
            var verdict = this.news.Collect(found != null, partial, barrier, spent, this.target != null, this.route != null);
            switch (verdict.Way)
            {
                case SearchWay.Wait:
                    this.log.Info($"Guide: a route search {(done.IsFaulted ? "failed" : "found no way")}; searched again before it is said");
                    return;
                case SearchWay.Take:
                    (this.route, this.partialRoute, this.routeSpent) = (found, partial, verdict.Spent);
                    this.cutByBarrier = barrier;
                    break;
                case SearchWay.Drop:
                    this.route = null;
                    break;
            }

            if (this.target is { } goal && !(verdict.Line == SearchLine.BarrierWay && this.TurnToGate()) && !this.TurnToBossWay(found == null || partial))
            {
                this.Say(verdict.Line, goal);
            }
        }

        /// <summary>
        ///     The way to a boss room stops short where a way to the boss is known: one the radar table names (Holten Estate's
        ///     "Boss stairs", the arena reached from another floor) or the game's own lift down to it (<see cref="BossLifts"/>):
        ///     the guide goes on to that way, said. True when it turned.
        /// </summary>
        private bool TurnToBossWay(bool cut)
        {
            if (!cut || this.target is not { Kind: MinimapMarks.BossRoomKind } goal || this.catalog.BossWay() is not { } way ||
                this.catalog.DistanceTo(way) <= ArrivalWorld)
            {
                return false;
            }

            this.Aim(way);
            this.output.Say(SpeechKind.Arrivals, Announcements.BossWayFirst(goal.Name, this.catalog.Describe(way, out var wayCut, out var longWay)));
            this.news.Aim(wayCut, longWay);
            this.log.Info($"Beacon turned to {way.Name} on the way to {goal.Name}");
            return true;
        }

        /// <summary>
        ///     Exploring, the way to the ground cut by a shut gate: the guide goes on to that gate's entry, said as the next
        ///     ground, in place of waiting where the way stops (<see cref="BarrierGround.TurnsToGate"/>). True when it turned.
        /// </summary>
        private bool TurnToGate()
        {
            var gate = this.Exploring && this.cutByBarrier && this.target?.Kind != ExplorationMap.BarrierGroundKind ? this.catalog.GateToTry(this.route is { Count: > 0 } way ? way[^1] : null) : null;
            if (this.target is not { } goal || !BarrierGround.TurnsToGate(this.Exploring, this.cutByBarrier, goal.Kind, gate != null))
            {
                return false;
            }

            this.Aim(gate!);
            this.output.Say(SpeechKind.Arrivals, Announcements.ExploreNext(this.catalog.Describe(gate!, out var cut, out var longWay)));
            this.news.Aim(cut, longWay);
            this.log.Info($"Beacon turned to a closed barrier from {goal.Name}");
            return true;
        }

        /// <summary>
        ///     Exploring, led to the battlefield's ground when the castle opened: the guide goes on to the castle, said as the next
        ///     ground (<see cref="Battlefield.GuideLeaves"/>). It kept the target it had, and led the player back out through the
        ///     gateway from the first fight inside (the Crimson Cemetery, 2026-12-12). True when it turned.
        /// </summary>
        private bool LeaveBattlefield(float gridSize)
        {
            if (this.target is not { } goal || gridSize <= 0 || !this.catalog.OnBattlefield(new Vector2(goal.WorldX, goal.WorldY) / gridSize) ||
                this.catalog.PastBattlefield() is not { } next || !Battlefield.GuideLeaves(this.Exploring, this.battlefieldSettled, goal, true, next))
            {
                return false;
            }

            this.Aim(next);
            this.battlefieldSettled = true;
            this.output.Say(SpeechKind.Arrivals, Announcements.ExploreNext(this.catalog.Describe(next, out var cut, out var longWay)));
            this.news.Aim(cut, longWay);
            this.log.Info($"Beacon left the battlefield for {next.Name}");
            return true;
        }

        private void Say(SearchLine line, ScanEntry goal)
        {
            var text = line switch
            {
                SearchLine.LongWay => Announcements.BeaconLongWay,
                SearchLine.PartialWay => Announcements.BeaconPartialRoute(goal.Name),
                SearchLine.BarrierWay => Announcements.BeaconBarrierRoute(goal.Name),
                SearchLine.NoRoute => Announcements.BeaconNoRoute(goal.Name),
                SearchLine.AtClosest => Announcements.BeaconAtClosest(goal.Name),
                _ => null,
            };
            if (text != null)
            {
                this.output.Speak(text, false);
            }
        }

        /// <summary>
        ///     An escort is followed, never reached: beside it the ping is quiet, and it is guided to again once it draws
        ///     <see cref="EscortAheadWorld"/> ahead; the lock holds until released.
        /// </summary>
        private bool Beside(ScanEntry goal, float away)
        {
            if (away <= ArrivalWorld && !this.beside)
            {
                this.beside = true;
                if (!this.besideSaid)
                {
                    this.besideSaid = true;
                    this.output.Say(SpeechKind.Arrivals, Announcements.Here(goal.Name));
                }
            }
            else if (away > EscortAheadWorld)
            {
                this.beside = false;
            }

            return this.beside;
        }

        /// <summary>The moment at a shut gate before "Still closed" (<see cref="GateWait"/>).</summary>
        private readonly GateWait gateWait = new();

        /// <summary>The way in use stops at a shut gate (the last search's word).</summary>
        private bool cutByBarrier;

        /// <summary>The target is the ground behind a barrier whose gate the barrier memory still holds closed.</summary>
        private bool StillShut(ScanEntry goal)
        {
            var gridSize = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            return goal.Kind == ExplorationMap.BarrierGroundKind && gridSize > 0 && this.catalog.BarrierClosedNear(new Vector2(goal.WorldX, goal.WorldY) / gridSize);
        }

        private void Arrive(ScanEntry goal)
        {
            if (this.StillShut(goal))
            {
                if (this.gateWait.Verdict(true, Environment.TickCount64) is not true)
                {
                    return; // a gate may open as the player steps up to it (two steps, live): a moment before it is said shut
                }

                // At a gate still shut: said with what may keep it shut, and the guide goes off; the entry stays listed (user, 2026-11-26).
                this.output.Say(SpeechKind.Arrivals, Announcements.StillClosed(this.catalog.BossOnPlayersGround()));
                this.catalog.TriedBarrier(goal.Id);
                this.log.Info($"Beacon at a closed barrier: {goal.Name}");
                this.target = null;
                this.route = null;
                this.search = null;
                this.version++;
                return;
            }

            // At the place of a target that is no longer listed, the place is all that was reached.
            var lastSeen = this.targetGone && BeaconMath.Gone(this.Listed(goal), EntityCatalog.IsEntity(goal), 0f, GoneNearWorld) == GoneTarget.LostFromView;
            this.output.Say(SpeechKind.Arrivals, lastSeen ? Announcements.BeaconLastSeen(goal.Name) : this.Reached(goal, Announcements.BeaconArrived(BossLifts.SpokenName(goal))));
            this.log.Info(lastSeen ? $"Beacon arrived where {goal.Name} was last seen" : $"Beacon arrived at {goal.Name}");
            this.target = null;
            this.route = null;
            this.search = null;
            this.version++;
        }

        /// <summary>What reaching a goal says: at an object a companion works, who works it and where she is (<see cref="EscortWorks"/>).</summary>
        private string Reached(ScanEntry goal, string plain)
        {
            if (!this.catalog.IsEscortWork(goal))
            {
                return plain;
            }

            return this.catalog.EscortWorker() is not { } worker ? Announcements.EscortWorkAlone(goal.Name)
                : this.catalog.DistanceTo(worker) <= EscortWorks.NearWorld ? Announcements.EscortWorkWith(goal.Name, worker.Name)
                : Announcements.EscortWorkAway(goal.Name, this.catalog.Describe(worker));
        }

    }
}
