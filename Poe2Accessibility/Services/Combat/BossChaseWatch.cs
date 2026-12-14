namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Hints for a boss that runs off to the next ground of its arena (<see cref="BossChase"/>): the way it runs, as a
    ///     sighted player watches it go, then the way on to where it stopped. No scanner goal: finding it again stays the player's.
    /// </summary>
    public sealed class BossChaseWatch
    {
        private const int PollMs = 200;

        private readonly EntityCatalog catalog;
        private readonly UiElementReader elements;
        private readonly IAccessibilityOutputService output;
        private readonly PluginLog log;
        private readonly Dictionary<uint, BossRun> runs = new();
        private long lastPoll;

        public BossChaseWatch(EntityCatalog catalog, UiElementReader elements, IAccessibilityOutputService output, PluginLog log)
        {
            this.catalog = catalog;
            this.elements = elements;
            this.output = output;
            this.log = log;
        }

        /// <summary>A new area: no boss followed yet.</summary>
        public void Reset() => this.runs.Clear();

        /// <summary>Per frame; <paramref name="playing"/> false while dead, paused, in a menu or with map hints off.</summary>
        public void Tick(bool playing)
        {
            var now = Environment.TickCount64;
            if (!playing || now - this.lastPoll < PollMs || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            this.lastPoll = now;
            foreach (var entity in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values)
            {
                if (!entity.IsValid || !BossChase.Runs(entity.Path ?? string.Empty) ||
                    !entity.TryGetComponent<Life>(out var life) || !life.IsAlive ||
                    !entity.TryGetComponent<StateMachine>(out var machine) || !entity.TryGetComponent<Render>(out var render))
                {
                    continue;
                }

                var won = BossChase.GroundsWon(System.Linq.Enumerable.Select(machine.States, state => (state.Name, state.Value)));
                if (!this.runs.TryGetValue(entity.Id, out var run))
                {
                    run = new BossRun();
                    this.runs[entity.Id] = run;
                }

                var at = new Vector2(render.WorldPosition.X, render.WorldPosition.Y);
                if (run.Update(won, at, now) is not { } news)
                {
                    continue;
                }

                var name = this.elements.ReadWStringStructAt(render.Address + GameLayout.RenderComponent.NameOffset) ?? string.Empty;
                var text = news == BossChaseNews.RanOff
                    ? Announcements.BossRunsOff(name, Announcements.HintSides[ScreenProjection.Octant(player.WorldPosition, run.Way)])
                    : Announcements.BossStopped(name, this.catalog.SideToward(new ScanEntry(entity.Id, ScanCategory.Enemies, name, render.WorldPosition.X, render.WorldPosition.Y, render.WorldPosition.Z)));
                this.log.Info($"Boss chase: {entity.Path} {news} after ground {won}, at {at.X:0},{at.Y:0} -> {text}");
                this.output.Say(SpeechKind.BossLife, text);
            }
        }
    }
}
