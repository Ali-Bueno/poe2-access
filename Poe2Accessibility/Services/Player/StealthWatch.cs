namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteEnums.Entity;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The Shadow's Stealth (<see cref="StealthNews"/>): hidden, about to be detected and where the nearest enemy is, safe
    ///     again, no longer hidden. A sighted player sees the enemies' circles and the cone that grows towards the character.
    /// </summary>
    public sealed class StealthWatch
    {
        private const int PollMs = 50;

        private readonly Func<Entity?> subject;
        private readonly HostMemoryReader memory;
        private readonly IAccessibilityOutputService output;
        private readonly PluginLog log;
        private readonly StealthNews news = new();
        private long lastPoll;

        public StealthWatch(Func<Entity?> subject, HostMemoryReader memory, IAccessibilityOutputService output, PluginLog log)
        {
            this.subject = subject;
            this.memory = memory;
            this.output = output;
            this.log = log;
        }

        /// <summary>A new area or character: what is held now is not news.</summary>
        public void Reset() => this.news.Reset();

        /// <summary>Per frame; <paramref name="reading"/> false while dead, paused or in a menu (nothing is said).</summary>
        public void Tick(bool reading)
        {
            var now = Environment.TickCount64;
            if (!reading || now - this.lastPoll < PollMs || this.subject() is not { } entity || !entity.TryGetComponent<Buffs>(out var buffs))
            {
                return;
            }

            this.lastPoll = now;
            var (stealth, detection) = (false, false);
            foreach (var id in buffs.StatusEffects.Keys)
            {
                var buff = BuffIds.Base(id);
                stealth |= buff == StealthNews.StealthBuff;
                detection |= buff == StealthNews.DetectionBuff;
            }

            if (this.news.Update(stealth, detection, now) is not { } change)
            {
                return;
            }

            this.log.Info($"Stealth: {change}");
            switch (change)
            {
                case StealthChange.Entered:
                    this.output.Say(SpeechKind.StatusBegins, Announcements.Stealth);
                    break;
                case StealthChange.BeingSeen:
                    this.output.Say(SpeechKind.StatusBegins, Announcements.StealthSeen(this.NearestEnemy(entity)), urgent: true);
                    break;
                case StealthChange.NoLongerSeen:
                    this.output.Say(SpeechKind.StatusEnds, Announcements.StealthUnseen);
                    break;
                default:
                    this.output.Say(SpeechKind.StatusEnds, Announcements.ResourceEnded(Announcements.Stealth));
                    break;
            }
        }

        /// <summary>
        ///     Which way the nearest enemy in play stands (<see cref="StickDirection"/> octant), null with none. The game holds
        ///     nowhere known which enemy is detecting; a unique's range is wider than the others', so it may be another.
        /// </summary>
        private int? NearestEnemy(Entity player)
        {
            if (!player.TryGetComponent<Render>(out var render))
            {
                return null;
            }

            var here = new Vector2(render.WorldPosition.X, render.WorldPosition.Y);
            var nearest = Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values
                .Where(enemy => enemy.IsValid && enemy.EntityType == EntityTypes.Monster && EntityCatalog.IsAliveEnemy(enemy) && EntityCatalog.IsInPlay(this.memory, enemy))
                .Select(enemy => enemy.TryGetComponent<Render>(out var at) ? new Vector2(at.WorldPosition.X, at.WorldPosition.Y) - here : (Vector2?)null)
                .Where(offset => offset != null)
                .MinBy(offset => offset!.Value.LengthSquared());
            return nearest is { } way ? ScreenProjection.Octant(render.WorldPosition, way) : null;
        }
    }
}
