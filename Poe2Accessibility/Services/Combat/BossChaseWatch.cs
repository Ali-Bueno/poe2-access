namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     The boss that ran off to the next ground of its arena (<see cref="BossChase"/>), for the quest scanner: the place a
    ///     sighted player watches it run to, followed live so the beacon leads the chase.
    /// </summary>
    public sealed class BossChaseWatch
    {
        private readonly UiElementReader elements;
        private readonly PluginLog log;
        private readonly HashSet<uint> logged = new();

        public BossChaseWatch(UiElementReader elements, PluginLog log)
        {
            this.elements = elements;
            this.log = log;
        }

        /// <summary>A new area: no boss chased yet.</summary>
        public void Reset() => this.logged.Clear();

        /// <summary>The bosses alive that have run off, where they stand now: one quest entry each, under the entity's own id.</summary>
        public IEnumerable<ScanEntry> Entries()
        {
            var found = new List<ScanEntry>();
            foreach (var entity in Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values)
            {
                if (!entity.IsValid || !BossChase.Runs(entity.Path ?? string.Empty) ||
                    !entity.TryGetComponent<Life>(out var life) || !life.IsAlive ||
                    !entity.TryGetComponent<StateMachine>(out var machine) ||
                    !BossChase.HasFled(machine.States.Select(state => (state.Name, state.Value))) ||
                    !entity.TryGetComponent<Render>(out var render))
                {
                    continue;
                }

                var name = this.elements.ReadWStringStructAt(render.Address + GameLayout.RenderComponent.NameOffset) ?? string.Empty;
                if (this.logged.Add(entity.Id))
                {
                    this.log.Info($"Boss chase: {entity.Path} ({name}) ran off, listed for the quest scanner");
                }

                var at = render.WorldPosition;
                found.Add(new ScanEntry(entity.Id, ScanCategory.Quest, Announcements.BossRanOff(name), at.X, at.Y, at.Z));
            }

            return found;
        }
    }
}
