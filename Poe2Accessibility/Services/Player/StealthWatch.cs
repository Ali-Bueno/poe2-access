namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteEnums;
    using GameReader.RemoteEnums.Entity;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The Shadow's Stealth (<see cref="StealthNews"/>): hidden, about to be detected and where the enemy nearest to it is, safe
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

        /// <summary>Whether the character is in Stealth.</summary>
        public bool Hidden => this.news.Hidden;

        /// <summary>A new area or character: what is held now is not news.</summary>
        public void Reset() => this.news.Reset();

        /// <summary>Per frame; <paramref name="playing"/> false while dead, paused or in a menu, <paramref name="spoken"/> whether the changes are said.</summary>
        public void Tick(bool playing, bool spoken)
        {
            var now = Environment.TickCount64;
            if (!playing || now - this.lastPoll < PollMs || this.subject() is not { } entity || !entity.TryGetComponent<Buffs>(out var buffs))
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
            if (!spoken)
            {
                return;
            }

            switch (change)
            {
                case StealthChange.Entered:
                    this.output.Say(SpeechKind.StatusBegins, Announcements.Stealth);
                    break;
                case StealthChange.BeingSeen:
                    this.output.Say(SpeechKind.StatusBegins, Announcements.StealthSeen(this.SideOfNearest(entity)), urgent: true);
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
        ///     The enemy in play nearest to detecting the character: how far it stands outside its range (grid cells, under 0
        ///     inside it) and the way to it. The game holds nowhere known which enemy is detecting. Null with none.
        /// </summary>
        public (Vector2 Offset, float Gap)? NearestToDetect(Entity player)
        {
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            var cell = area.WorldToGridConvertor;
            if (cell <= 0 || !player.TryGetComponent<Render>(out var render))
            {
                return null;
            }

            var here = new Vector2(render.WorldPosition.X, render.WorldPosition.Y);
            (Vector2 Offset, float Gap)? nearest = null;
            foreach (var enemy in area.AwakeEntities.Values)
            {
                if (!enemy.IsValid || enemy.EntityType != EntityTypes.Monster || !enemy.TryGetComponent<Render>(out var at))
                {
                    continue;
                }

                // Ten times a second over every enemy: the dear questions only of one that could be the nearest.
                var offset = new Vector2(at.WorldPosition.X, at.WorldPosition.Y) - here;
                var distance = offset.Length() / cell;
                if (distance - StealthRange.Widest > (nearest?.Gap ?? StealthRange.Reach) || !EntityCatalog.IsAliveEnemy(enemy) || !EntityCatalog.IsInPlay(this.memory, enemy))
                {
                    continue;
                }

                var gap = distance - Range(enemy);
                if (nearest is not { } found || gap < found.Gap)
                {
                    nearest = (offset, gap);
                }
            }

            return nearest;
        }

        /// <summary>How near this enemy detects (grid cells).</summary>
        private static float Range(Entity enemy)
        {
            var (blinded, alert) = (false, false);
            if (enemy.TryGetComponent<Buffs>(out var buffs))
            {
                foreach (var id in buffs.StatusEffects.Keys)
                {
                    var buff = BuffIds.Base(id);
                    blinded |= StealthNews.BlindedBuffs.Contains(buff);
                    alert |= buff == StealthNews.HighAlertBuff;
                }
            }

            return StealthRange.Of(enemy.TryGetComponent<ObjectMagicProperties>(out var magic) && magic.Rarity == Rarity.Unique, blinded, alert);
        }

        /// <summary>Which way the enemy nearest to detecting the character stands (<see cref="StickDirection"/> octant), null with none.</summary>
        private int? SideOfNearest(Entity player) =>
            this.NearestToDetect(player) is { } enemy && player.TryGetComponent<Render>(out var render) ? ScreenProjection.Octant(render.WorldPosition, enemy.Offset) : null;
    }
}
