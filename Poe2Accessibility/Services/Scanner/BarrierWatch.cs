namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Barriers that open on their own (TriggerableBlockage, GameOffsets +0x30 IsBlocked): a sighted player sees
    ///     the red beam fade, a blind one only learns it from a route that suddenly goes on. Riverbank, 2026-10-24:
    ///     TutorialBlocker3 by the large chest opens once the gem from that chest is cast. Doors the player opens
    ///     (targetable) are not said: they asked for it. One that opened stays to be found (<see cref="OpenedWays"/>).
    /// </summary>
    public sealed class BarrierWatch
    {
        private const int PollMs = 300;

        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        private readonly PluginLog log;
        private readonly Dictionary<uint, bool> blocked = new();
        private long lastPoll;

        /// <summary>The ways that opened in this area and are still to be walked to.</summary>
        public OpenedWays Ways { get; } = new();

        /// <summary>A way opened just now, as its scanner entry: its sound (<see cref="ObjectSounds.WayOpened"/>).</summary>
        public Action<ScanEntry>? Opened { get; set; }

        private const string FightPaths = "Metadata/Monsters/";

        public BarrierWatch(EntityCatalog catalog, IAccessibilityOutputService output, PluginLog log)
        {
            this.catalog = catalog;
            this.output = output;
            this.log = log;
        }

        /// <summary>A new area: its barriers are learnt again without a word.</summary>
        public void Reset()
        {
            this.blocked.Clear();
            this.Ways.Clear();
        }

        /// <summary>Per frame in game.</summary>
        public void Tick(bool enabled)
        {
            var now = Environment.TickCount64;
            if (now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            foreach (var entity in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values)
            {
                // A fight's own walls (Benedictus's 28 rocks, each a route of 20 ms as it shattered) are its mechanics', not ways of the area.
                if (!entity.IsValid || entity.Path.StartsWith(FightPaths, StringComparison.Ordinal) || !entity.TryGetComponent<TriggerableBlockage>(out var blockage))
                {
                    continue;
                }

                if (entity.TryGetComponent<Targetable>(out _))
                {
                    this.Ways.Remove(entity.Id);
                    this.blocked.Remove(entity.Id); // a door the player opens: its state while untargetable is stale
                    continue;
                }

                var closed = blockage.IsBlocked;
                if (Battlefield.IsGate(entity.Path) && entity.TryGetComponent<Render>(out var gate))
                {
                    this.catalog.BattlefieldGate(new Vector2(gate.GridPosition.X, gate.GridPosition.Y), closed);
                }

                if (this.blocked.TryGetValue(entity.Id, out var was) && was && !closed && entity.TryGetComponent<Render>(out var render))
                {
                    this.log.Info($"Barrier opened: {entity.Path}");
                    this.catalog.BarrierOpened();
                    var at = render.WorldPosition;
                    var way = new ScanEntry(entity.Id, ScanCategory.Objects, Announcements.OpenedWay, at.X, at.Y, at.Z, OpenedWays.Kind);
                    this.Ways.Add(way, now);
                    this.Opened?.Invoke(way);
                    if (enabled)
                    {
                        this.Ways.Unsaid(way.Id);
                    }
                }
                else if (closed)
                {
                    this.Ways.Remove(entity.Id); // an arena's gate that shut again
                }

                this.blocked[entity.Id] = closed;
            }

            if (SpeechPriority.SkippedNow(SpeechKind.Places))
            {
                return; // said once the fight is over, from where the player stands then
            }

            foreach (var way in this.Ways.TakeUnsaid())
            {
                this.output.Say(SpeechKind.Places, this.catalog.Describe(way with { Name = Announcements.BarrierOpened, Kind = "barrier" }));
            }
        }
    }
}
