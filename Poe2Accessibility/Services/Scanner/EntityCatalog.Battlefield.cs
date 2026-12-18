namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using System.Numerics;
    using System.Threading.Tasks;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>The scanner's side of a Conquerors battlefield: its own ground learnt while the castle's force field is up, and left for last once it is down (<see cref="Battlefield"/>).</summary>
    public sealed partial class EntityCatalog
    {
        private readonly Battlefield battlefield = new();

        /// <summary>The battlefield's ground being worked out, with the instance it is of: a walk of the whole grid, off the frame thread.</summary>
        private (string Instance, Task<bool[]> Ground)? battlefieldWork;

        /// <summary>When the battlefield's ground was last taken in: unexplored places known before do not tell it apart.</summary>
        private long battlefieldAt;

        /// <summary>The castle's force field as the game holds it now (grid cells), asked while it is loaded.</summary>
        public void BattlefieldGate(Vector2 cell, bool closed)
        {
            if (closed)
            {
                // The grid for routes is up to a sample old: the ground is the battlefield's only once the gateway reads shut in it.
                if (Seats.Followed.TryGetComponent<Render>(out var player) && this.TryLiveGrid(out var grid, out var row) &&
                    cell.X >= 0 && cell.Y >= 0 && cell.X < row * 2 && cell.Y < grid.Length / row && !ExplorationMap.Walkable(grid, row, (int)cell.X, (int)cell.Y))
                {
                    this.battlefield.Shut(grid, row, new Vector2(player.GridPosition.X, player.GridPosition.Y));
                }

                return;
            }

            if (this.battlefield.Opened() is { } held)
            {
                this.battlefieldWork = (this.instance, Task.Run(() => ExplorationMap.GroundOf(held.Grid, held.BytesPerRow, held.From)));
            }
        }

        /// <summary>Whether a grid cell is on the battlefield's ground, the castle being open.</summary>
        public bool OnBattlefield(Vector2 cell) => this.explored.OnBattlefield(cell);

        /// <summary>The unexplored place to go on to now that the castle is open, the nearest by the walk of the best rank; null while that is not known.</summary>
        public ScanEntry? PastBattlefield() => this.NextUnexplored(this.battlefieldAt, Vector2.Zero, -1f, logHandover: false) is (true, { } next) ? next : null;

        /// <summary>Takes in the battlefield's ground once it is worked out: the unexplored places are made again with it.</summary>
        private void TakeBattlefield(long now)
        {
            if (this.battlefieldWork is not { Ground.IsCompleted: true } done)
            {
                return;
            }

            this.battlefieldWork = null;
            if (done.Instance != this.instance)
            {
                return;
            }

            if (done.Ground.IsFaulted)
            {
                this.log.Info($"Battlefield not told from the castle: {done.Ground.Exception?.GetBaseException().Message}");
                return;
            }

            if (this.explored.LeaveForLast(done.Ground.Result))
            {
                (this.battlefieldAt, this.unexploredAt, this.frontierFor) = (now, long.MinValue / 2, null);
                this.log.Info($"Battlefield: the castle is open, {done.Ground.Result.Count(block => block)} blocks before it left for last");
            }
        }
    }
}
