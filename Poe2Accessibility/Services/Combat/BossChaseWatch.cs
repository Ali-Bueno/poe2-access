namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Hints for a boss that runs off to the next ground of its arena (<see cref="BossChase"/>): the way it runs, as a
    ///     sighted player watches it go, then the way on to where it stopped, and the heartbeat of a hiding boss once the player
    ///     is about a screen from it (<see cref="WeakPointGuide.Hiding"/>). No scanner goal: finding it again stays the player's.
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

        /// <summary>Gets where the heartbeat leads: a boss that stopped after a run, while the player is near and has not found it yet.</summary>
        public (Vector2 At, float Radius)? Lead { get; private set; }

        /// <summary>A new area: no boss followed yet.</summary>
        public void Reset()
        {
            this.runs.Clear();
            this.Lead = null;
        }

        /// <summary>Per frame; <paramref name="playing"/> false while dead, paused, in a menu or with map hints off.</summary>
        public void Tick(bool playing)
        {
            var now = Environment.TickCount64;
            if (!playing || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                this.Lead = null;
                return;
            }

            if (now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            this.Lead = null;
            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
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
                var news = run.Update(won, at, now);
                if (run.Leads(Vector2.Distance(at, here)))
                {
                    this.Lead = (at, 0f);
                }

                if (news == null)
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
