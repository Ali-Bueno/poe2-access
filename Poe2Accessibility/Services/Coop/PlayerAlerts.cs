namespace Poe2Accessibility.Services
{
    using System;
    using System.Runtime.ExceptionServices;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     One local player's own news: low life and mana, level up, states begun and ended, charges, skills ready. The plugin keeps one
    ///     for the player it follows and one for the partner while both local players are read (<see cref="Seats"/>).
    /// </summary>
    public sealed class PlayerAlerts
    {
        private readonly Func<Entity?> subject;
        private readonly IAccessibilityOutputService output;

        /// <summary>Three quarters, half and a quarter; re-armed 10 points above.</summary>
        private readonly VitalAlarm lifeAlarm = new(10, 75, 50, 25);

        /// <summary>
        ///     Three quarters, half, a quarter and a tenth; re-armed 30 points above: mana is spent and refilled constantly,
        ///     and at 10 the half was said every 8 s through the Miller fight (2026-10-24). Three quarters, re-armed nearly
        ///     full (<see cref="VitalAlarm.RearmCeiling"/>), since 2026-11-13: a caster with a deep pool heard nothing of the
        ///     mana going until half of it was gone. Urgent only when nearly gone.
        /// </summary>
        private readonly VitalAlarm manaAlarm = new(30, 75, 50, 25, 10);

        /// <summary>Three quarters, half, a quarter and gone (under 1); re-armed 10 points above.</summary>
        private readonly VitalAlarm shieldAlarm = new(10, 75, 50, 25, EnergyShieldGone);

        private const int EnergyShieldGone = 1;

        /// <summary>The values last read: a warning needs the value itself to fall, not its maximum to grow.</summary>
        private int lastLife = int.MaxValue, lastMana = int.MaxValue, lastShield = int.MaxValue;

        /// <summary>From here down the energy shield's news cuts in when urgent.</summary>
        private const int UrgentEnergyShield = 25;

        /// <summary>
        ///     Energy shield news only for a pool at least this share of life: a sliver from one piece of gear (a helmet on a
        ///     warrior) would break in every fight.
        /// </summary>
        private const float EnergyShieldMinShare = 0.2f;

        private (string Character, int Level) lastLevel;

        /// <summary><paramref name="audio"/> null: the charges and skills ready are only said (the partner's).</summary>
        public PlayerAlerts(Func<Entity?> subject, HostMemoryReader memory, UiElementReader elements, AudioCueService? audio, IAccessibilityOutputService output, PluginLog log)
        {
            this.subject = subject;
            this.output = output;
            this.Statuses = new StatusWatch(subject, output, log);
            this.Stealth = new StealthWatch(subject, memory, output, log);
            this.Charges = new ChargeWatch(subject, audio, output, log);
            this.Cooldowns = new SkillCooldownWatch(subject, memory, elements, audio, output, log);
            var skillStats = new SkillStatSets(subject, memory, elements, log);
            this.Resources = new ResourceWatch(subject, output, log) { SkillMaximum = skillStats.Value };
        }

        public StatusWatch Statuses { get; }

        /// <summary>The Shadow's Stealth, said with the harmful states' switch.</summary>
        public StealthWatch Stealth { get; }

        public ChargeWatch Charges { get; }

        /// <summary>The class resources the game's tables name, beside the charges (docs/research/class-mechanics.md).</summary>
        public ResourceWatch Resources { get; }

        public SkillCooldownWatch Cooldowns { get; }

        /// <summary>The player's character name, "" when there is none.</summary>
        public static string Name(Entity? entity) => entity != null && entity.TryGetComponent<Player>(out var player) ? player.Name : string.Empty;

        /// <summary>Per frame in the game state; <paramref name="playing"/> false while dead, paused or in a menu.</summary>
        public void Tick(AccessibilitySettings settings, bool playing)
        {
            if (this.subject() is not { } entity)
            {
                return;
            }

            // Each watch runs whatever the one before it did: a status reading that throws must not take the charges, the
            // resources and the cooldowns with it. The first fault is thrown on once all have run, for the caller's report.
            ExceptionDispatchInfo? fault = null;
            var args = (alerts: this, entity, settings, playing);
            Attempt(ref fault, args, static a => a.alerts.WatchLife(a.entity, a.settings));
            Attempt(ref fault, args, static a => a.alerts.WatchLevel(a.entity, a.settings));
            Attempt(ref fault, args, static a => a.alerts.Statuses.Tick(a.playing && a.settings.StatusAlerts));
            Attempt(ref fault, args, static a => a.alerts.Stealth.Tick(a.playing, a.settings.StatusAlerts));
            Attempt(ref fault, args, static a => a.alerts.Charges.Tick(a.playing, a.settings));
            Attempt(ref fault, args, static a => a.alerts.Resources.Tick(a.playing, a.settings));
            Attempt(ref fault, args, static a => a.alerts.Cooldowns.Tick(a.playing, a.settings));
            fault?.Throw();
        }

        /// <summary>Runs one watch; its exception is kept (the first one) to be thrown once all have run.</summary>
        private static void Attempt<TState>(ref ExceptionDispatchInfo? fault, TState state, Action<TState> step)
        {
            try
            {
                step(state);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                fault ??= ExceptionDispatchInfo.Capture(ex);
            }
        }

        /// <summary>"Level 3" when the character levels up; the first reading of a character is only remembered.</summary>
        private void WatchLevel(Entity entity, AccessibilitySettings settings)
        {
            if (!entity.TryGetComponent<Player>(out var character) || character.Level <= 0)
            {
                return;
            }

            if (this.lastLevel.Character == character.Name && character.Level > this.lastLevel.Level && settings.AnnounceLevelUp)
            {
                this.output.Speak(Announcements.LevelUp(character.Level), false);
            }

            this.lastLevel = (character.Name, character.Level);
        }

        /// <summary>A warning when life, mana or energy shield falls below a threshold, and when the energy shield is gone.</summary>
        private void WatchLife(Entity entity, AccessibilitySettings settings)
        {
            if (!entity.TryGetComponent<Life>(out var life) || !life.IsAlive || life.Health.Total <= 0)
            {
                return;
            }

            var (lifeNow, manaNow, shieldNow) = (life.Health.Current, life.Mana.Current, life.EnergyShield.Current);
            var (lifeSame, manaSame, shieldSame) = (lifeNow >= this.lastLife, manaNow >= this.lastMana, shieldNow >= this.lastShield);
            (this.lastLife, this.lastMana, this.lastShield) = (lifeNow, manaNow, shieldNow);
            if (settings.AnnounceLowLife && this.lifeAlarm.Update(life.Health.CurrentInPercent(), lifeSame) is { } threshold)
            {
                this.output.Say(SpeechKind.LifeAndMana, Announcements.LowLife(threshold), threshold <= settings.LowLifeBelow);
            }

            if (settings.AnnounceLowMana && life.Mana.Total > 0 && this.manaAlarm.Update(life.Mana.CurrentInPercent(), manaSame) is { } manaThreshold)
            {
                this.output.Say(SpeechKind.LifeAndMana, Announcements.LowMana(manaThreshold), manaThreshold <= 10);
            }

            if (settings.AnnounceEnergyShield && life.EnergyShield.Total >= life.Health.Total * EnergyShieldMinShare &&
                this.shieldAlarm.Update(life.EnergyShield.CurrentInPercent(), shieldSame) is { } shieldThreshold)
            {
                this.output.Say(
                    SpeechKind.LifeAndMana,
                    shieldThreshold == EnergyShieldGone ? Announcements.EnergyShieldGone : Announcements.LowEnergyShield(shieldThreshold),
                    shieldThreshold <= UrgentEnergyShield);
            }
        }
    }
}
