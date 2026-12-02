namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteEnums.Entity;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The Riverbank's tutorial entities read into <see cref="TutorialFacts"/> (docs/research/tutorial-steps.md §4): the wounded
    ///     man's states, the tutorial chests (Chest +0x168), the barriers (TriggerableBlockage +0x30), the Miller, the kills; the
    ///     states are kept once seen, the events last one poll. No field the host does not already read.
    /// </summary>
    public sealed class TutorialWorld
    {
        public const string ManPath = "Metadata/Terrain/Gallows/Act1/1_1/Objects/TutorialNPCZombie";

        /// <summary>TutorialBlocker1 to 4, in route order; the digit after it is the barrier's number.</summary>
        public const string BlockerPath = "Metadata/Terrain/Gallows/Act1/1_1/Objects/TutorialBlocker";

        /// <summary>GallowsTutorialChest1 and 2, the Riverbank's two Large Chests.</summary>
        public const string ChestPath = "Metadata/Chests/GallowsTutorialChest";

        public const string MillerPath = "Metadata/Monsters/SwollenMiller/SwollenMillerBoss";

        /// <summary>The man's StateMachine states (TutorialNPCZombie.ot: shared states disabled, active).</summary>
        private const string Disabled = "disabled";

        private const string Active = "active";

        private const int PollMs = 250;

        /// <summary>The barrier that closes the start room, and the arena's (opens once the passive point is spent).</summary>
        private const int StartBlocker = 1;

        private const int ArenaBlocker = 4;

        /// <summary>From this barrier on the chests' rooms are behind the player.</summary>
        private const int FirstLateBlocker = 3;

        private readonly Dictionary<uint, bool> blockers = new();
        private readonly HashSet<uint> aliveMonsters = new();
        private long lastPoll;
        private Vector2? exitHeard;
        private Vector2 exitAxis;
        private float bestDistance = float.MaxValue;
        private TutorialFacts states;

        /// <summary>The world as last seen, for the arrival's cap.</summary>
        public (bool Blocker1Closed, bool ChestClosed, bool MillerAlive) Seen { get; private set; }

        /// <summary>A panel or dialogue covers the game (the man's talk counts while he can be talked to).</summary>
        public Func<bool>? Dialogue { get; set; }

        /// <summary>The cell of the thing the current find-it step looks for, when it is known.</summary>
        public Vector2? Target { get; private set; }

        /// <summary>The target's side from the player, in words ("arriba a la izquierda"); null without one.</summary>
        public string? TargetSide { get; private set; }

        /// <summary>The step's target is within its sound's reach: "that sound you hear" is true (the chest's page).</summary>
        public bool TargetHeard { get; private set; }

        /// <summary>The wounded man's side, whatever the step: his page is said the moment he wakes (no side, live 2026-12-01).</summary>
        public string? ManSide { get; private set; }

        /// <summary>The player's world position at the last poll; null before one.</summary>
        public Vector2? PlayerWorld { get; private set; }

        /// <summary>A barrier past the start one stands closed within <see cref="BarrierNearWorld"/>: the barrier's page belongs there.</summary>
        public bool ClosedBarrierNear { get; private set; }

        /// <summary>A closed barrier is near while its sound is heard: the page says "it sounds like this" (none ahead, 2026-12-01).</summary>
        public const float BarrierNearWorld = ObjectSounds.RangeWorld;

        /// <summary>The arena rooms' plain checkpoint (`checkpoint1`, docs/research/tutorial-steps.md §1); the gem room's is CheckpointTutorial.</summary>
        public const string ArenaCheckpointPath = "Metadata/MiscellaneousObjects/Checkpoint";

        /// <summary>The camp's quest giver who gives the first skill gem: the guide's lesson aims at him (the owner, 2026-12-02).</summary>
        public const string RenlyPath = "Metadata/NPC/Four_Act1/Renly";

        /// <summary>The spiked ladder at the Riverbank's end, lowered after the Miller: Mortimer then says "Por favor, pasa" (log 2026-12-02 10:21:40).</summary>
        public const string CampGatePath = "Metadata/Terrain/Gallows/Act1/1_1/Objects/EncampmentSpikeLadder";

        /// <summary>The camp's gate (the spiked ladder) was seen open in this visit.</summary>
        public bool CampGateOpen { get; private set; }

        /// <summary>Renly's entity in the camp, once seen; null elsewhere.</summary>
        public uint? RenlyId { get; private set; }

        /// <summary>Standing this close to it counts as at it: the checkpoint's own activation reach and a step (world units).</summary>
        public const float CheckpointNearWorld = 500f;

        /// <summary>
        ///     The player stood at the arena's checkpoint in this visit: the boss lessons are said there, before the Miller can
        ///     attack (the owner, 2026-12-01: "en el punto de control del molinero, no al verlo").
        /// </summary>
        public bool ArenaCheckpointReached { get; private set; }

        public void Reset()
        {
            this.blockers.Clear();
            this.aliveMonsters.Clear();
            this.exitHeard = null;
            this.bestDistance = float.MaxValue;
            this.Seen = default;
            this.Target = null;
            this.TargetHeard = false;
            this.ArenaCheckpointReached = false;
        }

        /// <summary>Forgets every state seen, for another character.</summary>
        public void Forget()
        {
            this.Reset();
            this.states = default;
        }

        /// <summary>The radar played an exit's sound from <paramref name="cell"/> along <paramref name="axis"/>.</summary>
        public void ExitSounded(Vector2 cell, Vector2 axis)
        {
            if (axis.LengthSquared() > 0)
            {
                this.exitHeard = cell;
                this.exitAxis = Vector2.Normalize(axis);
            }
        }

        /// <summary>The player came nearer the target than ever this step (by a step of <see cref="ProgressWorld"/>).</summary>
        public bool NearerTarget { get; private set; }

        /// <summary>A spoken step: how much nearer counts as progress.</summary>
        public const float ProgressWorld = 100f;

        /// <summary>A new step: the target's distance is measured afresh.</summary>
        public void NewStep() => this.bestDistance = float.MaxValue;

        /// <summary>Polls the entities; <paramref name="step"/> picks the target; the events are those since the last poll.</summary>
        public TutorialFacts Poll(TutorialStep step, string areaId, bool rolled, bool guideSet, long now)
        {
            if (now - this.lastPoll < PollMs || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return this.states with { Rolled = rolled && this.states.MillerSeen && !this.states.MillerDead, GuideUsed = guideSet };
            }

            this.lastPoll = now;
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            var cellSize = area.WorldToGridConvertor;
            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            var (barrierOpened, lateOpened, kill, crossed) = (false, false, false, false);
            var target = (Vector2?)null;
            var manCell = (Vector2?)null;
            var barrierNear = false;
            var seen = (Blocker1Closed: false, ChestClosed: false, MillerAlive: false);
            var states = this.states with
            {
                ReachedTown = this.states.ReachedTown || areaId == TutorialRules.Encampment,
                LeftTown = this.states.LeftTown || (areaId.Length > 0 && areaId != TutorialRules.Riverbank && areaId != TutorialRules.Encampment),
            };
            if (areaId == TutorialRules.Riverbank)
            {
                foreach (var entity in area.AwakeEntities.Values)
                {
                    if (!entity.IsValid || entity.Path is not { Length: > 0 } path)
                    {
                        continue;
                    }

                    if (path.StartsWith(ManPath, StringComparison.Ordinal))
                    {
                        var targetable = entity.TryGetComponent<Targetable>(out var aim) && aim.IsTargetable;
                        var machine = entity.TryGetComponent<StateMachine>(out var found) ? found.States : Array.Empty<StateMachineState>();
                        var awake = targetable || machine.Any(state => state.Name == Disabled && state.Value == 0);
                        var talked = machine.Any(state => state.Name == Active && state.Value != 0) || (targetable && this.Dialogue?.Invoke() == true);
                        states = states with { ManAwake = states.ManAwake || awake, ManTalked = states.ManTalked || talked };
                        manCell = CellOf(entity);
                        target = step == TutorialStep.WoundedMan ? manCell : target;
                    }
                    else if (path.StartsWith(ChestPath, StringComparison.Ordinal) && entity.TryGetComponent<Chest>(out var chest))
                    {
                        states = states with { ChestOpened = states.ChestOpened || chest.IsOpened };
                        seen.ChestClosed |= !chest.IsOpened;
                        target = step == TutorialStep.Chest && !chest.IsOpened && CellOf(entity) is { } at && (target == null || Vector2.Distance(here, at) < Vector2.Distance(here, target.Value)) ? at : target;
                    }
                    else if (path.StartsWith(BlockerPath, StringComparison.Ordinal) && entity.TryGetComponent<TriggerableBlockage>(out var blockage))
                    {
                        var number = path.Length > BlockerPath.Length && char.IsDigit(path[BlockerPath.Length]) ? path[BlockerPath.Length] - '0' : 0;
                        var closed = blockage.IsBlocked;
                        barrierNear |= closed && number >= FirstLateBlocker && cellSize > 0 && CellOf(entity) is { } wall &&
                                       Vector2.Distance(here, wall) * cellSize <= BarrierNearWorld;
                        var opened = this.blockers.TryGetValue(entity.Id, out var was) && was && !closed;
                        this.blockers[entity.Id] = closed;
                        barrierOpened |= opened;
                        lateOpened |= opened && number >= FirstLateBlocker;
                        seen.Blocker1Closed |= number == StartBlocker && closed;
                        states = states with
                        {
                            AnyBarrierOpen = states.AnyBarrierOpen || (!closed && number >= FirstLateBlocker),
                            StartBarrierOpen = states.StartBarrierOpen || (!closed && number == StartBlocker),
                            LateBarrierOpen = states.LateBarrierOpen || (number >= FirstLateBlocker && !closed),
                            PointSpent = states.PointSpent || (number == ArenaBlocker && opened && states.MillerDead),
                        };
                    }
                    else if (path == ArenaCheckpointPath && cellSize > 0 && CellOf(entity) is { } checkpoint &&
                             Vector2.Distance(here, checkpoint) * cellSize <= CheckpointNearWorld)
                    {
                        this.ArenaCheckpointReached = true;
                    }
                    else if (path.StartsWith(MillerPath, StringComparison.Ordinal) && entity.TryGetComponent<Life>(out var miller))
                    {
                        seen.MillerAlive |= miller.IsAlive;
                        states = states with { MillerSeen = true, MillerDead = states.MillerDead || !miller.IsAlive };
                    }
                    else if (path.StartsWith(CampGatePath, StringComparison.Ordinal) && entity.TryGetComponent<TriggerableBlockage>(out var gate))
                    {
                        this.CampGateOpen |= !gate.IsBlocked;
                    }
                    else if (step >= TutorialStep.PassivePoint && ExitEntities.IsExit(entity, path) && CellOf(entity) is { } way &&
                             (target == null || Vector2.Distance(here, way) < Vector2.Distance(here, target.Value)))
                    {
                        target = way; // the way into the camp, once the Miller fell and the point is spent
                    }

                    kill |= this.Died(entity);
                }
            }
            else if (areaId == TutorialRules.Encampment && this.RenlyId == null)
            {
                this.RenlyId = area.AwakeEntities.Values.FirstOrDefault(entity => entity.IsValid && entity.Path is { } path && path.StartsWith(RenlyPath, StringComparison.Ordinal))?.Id;
            }

            if (areaId != TutorialRules.Encampment)
            {
                this.RenlyId = null;
            }

            if (areaId != TutorialRules.Riverbank)
            {
                this.CampGateOpen = false;
            }

            // Anywhere: the radar practice from the menu asks for the same crossing.
            if (this.exitHeard is { } heard && cellSize > 0 && Vector2.Dot(here - heard, this.exitAxis) * cellSize >= Radar.OpenWorld)
            {
                crossed = true;
                this.exitHeard = null;
            }

            this.states = states;
            this.Seen = seen;
            this.Target = target;
            this.TargetSide = target is { } toward && cellSize > 0 ? Announcements.HintSides[ScreenProjection.Octant(player.WorldPosition, (toward - here) * cellSize)] : null;
            this.TargetHeard = target is { } heardAt && cellSize > 0 && Vector2.Distance(here, heardAt) * cellSize <= ObjectSounds.RangeWorld;
            this.PlayerWorld = cellSize > 0 ? here * cellSize : null;
            this.ManSide = manCell is { } man && cellSize > 0 ? Announcements.HintSides[ScreenProjection.Octant(player.WorldPosition, (man - here) * cellSize)] : null;
            this.ClosedBarrierNear = barrierNear;
            this.NearerTarget = target is { } goal && cellSize > 0 && this.Nearer(Vector2.Distance(here, goal) * cellSize);
            return states with
            {
                BarrierOpened = barrierOpened,
                LateBarrierOpened = lateOpened,
                Kill = kill,
                ExitCrossed = crossed,
                Rolled = rolled && states.MillerSeen && !states.MillerDead,
                GuideUsed = guideSet,
            };
        }

        /// <summary>The states seen so far, events aside.</summary>
        public TutorialFacts States => this.states;

        /// <summary>A drill or another source closed the dodge drill's step.</summary>
        public void DrillOver() => this.states = this.states with { DrillOver = true };

        public void BarrierTaught() => this.states = this.states with { BarrierTaught = true };

        private bool Nearer(float distance)
        {
            if (distance > this.bestDistance - ProgressWorld)
            {
                return false;
            }

            var first = this.bestDistance == float.MaxValue;
            this.bestDistance = distance;
            return !first;
        }

        /// <summary>A monster seen alive that is now dead; the dead are forgotten.</summary>
        private bool Died(Entity entity)
        {
            if (entity.EntityType != EntityTypes.Monster)
            {
                return false;
            }

            if (EntityCatalog.IsAliveEnemy(entity))
            {
                this.aliveMonsters.Add(entity.Id);
                return false;
            }

            return entity.TryGetComponent<Life>(out var life) && !life.IsAlive && this.aliveMonsters.Remove(entity.Id);
        }

        private static Vector2? CellOf(Entity entity) =>
            entity.TryGetComponent<Render>(out var render) ? new Vector2(render.GridPosition.X, render.GridPosition.Y) : null;
    }
}
