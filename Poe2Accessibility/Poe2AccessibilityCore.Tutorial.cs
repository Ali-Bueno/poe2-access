namespace Poe2Accessibility
{
    using System;
    using System.IO;
    using System.Linq;
    using GameReader.RemoteObjects.Components;
    using Poe2Accessibility.Services;

    /// <summary>The mod tutorial's wiring in <see cref="Poe2AccessibilityCore"/> (docs/tutorial.md): built once, ticked with the frame's facts.</summary>
    public sealed partial class Poe2AccessibilityCore
    {
        /// <summary>The drill's warning sounds this far to a side, as the radar's sides do.</summary>
        private const float DrillPan = 0.9f;

        private TutorialService? tutorial;

        private void CreateTutorial(HostMemoryReader memory, SoundGlossary glossary)
        {
            var world = new TutorialWorld { Dialogue = () => this.PanelOverGame() != null };
            if (this.radar != null)
            {
                this.radar.ExitSounded = world.ExitSounded;
                this.radar.Sounded = (reading, direction, pips) => this.tutorial?.RadarSounded(reading, direction, pips);
            }

            var whoosh = CueSynth.Dodge(AudioCueService.SampleRate);
            this.tutorial = new TutorialService(this.output, new TutorialRecord(Path.Join(this.DllDirectory, "config", "tutorial.txt")), world, new RollWatch(memory, this.log!), this.log!, new Random())
            {
                PlaySound = key => glossary.Play(key, SoundGlossary.SettingGain(this.Settings, key), this.Settings.ItemSounds, this.Settings.EnemySoundSet),
                SoundMs = glossary.LengthMs,
                PlayDodge = left => this.audio?.Play(whoosh, left ? -DrillPan : DrillPan, 1f, this.bosses?.Gain ?? 1f, "dodge"),
                LostHint = () => this.lostHint?.HintNow() == true,
                EntityName = id => this.entities?.Entries().FirstOrDefault(entry => entry.Id == id)?.Name,
                WayTo = kind => (kind switch { RadarKind.Wall => this.radar?.WallAhead(), RadarKind.Exit => this.radar?.ExitAhead(), _ => null }) is { } way
                    ? Announcements.RadarSide(way)
                    : null,
                GameLineFirst = since =>
                {
                    if (this.narrator?.GameLinesSince(since) is { Count: > 0 } lines)
                    {
                        this.output.TakeFloor(Announcements.Sentences(lines));
                    }
                },
                NeverAsk = () =>
                {
                    this.Settings.Tutorial = false;
                    this.settingsStore?.Save(this.Settings);
                },
            };
            this.commands!.MenuActions = this.tutorial;
            this.commands.MapGlanced = this.tutorial.MapGlanced;
        }

        /// <summary>Per frame in the game: the tutorial's view of the frame.</summary>
        private void TickTutorial(bool playing)
        {
            if (this.tutorial == null || !this.InGame)
            {
                return;
            }

            var player = Seats.Followed.TryGetComponent<Player>(out var found) ? found : null;
            var frame = new TutorialFrame(
                this.Settings.Tutorial,
                playing && this.commands?.InSettingsMenu != true,
                this.fights?.InFight(FightState.AnyEnemy) == true && this.fights.ClosestEnemyWorld <= TutorialRules.EnemyNearWorld,
                this.output.Speaking || this.narrator?.QuestPageWaiting == true,
                this.gameState?.CurrentAreaId ?? string.Empty,
                player?.Name ?? string.Empty,
                player?.Level ?? 0,
                player?.Xp ?? 0,
                this.narrator?.LessonSaidAt ?? 0,
                this.beacon?.Target != null,
                this.entities?.SeenBlocks ?? 0,
                this.padState,
                this.narrator?.GameLineAt ?? default,
                this.fights?.InFight(FightState.RaresAndUniques) == true,
                this.gameState?.FromCreation == true && player?.Level == 1,
                this.beacon?.Target?.Id);
            this.tutorial.Tick(frame, Environment.TickCount64);
        }

        /// <summary>The world's sounds that fall quiet while a lesson's sound or the dodge drill plays.</summary>
        private bool TutorialQuiets() => this.tutorial?.QuietsWorld(Environment.TickCount64) == true;
    }
}
