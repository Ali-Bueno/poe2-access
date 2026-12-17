namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    ///     Every sound the mod makes, by key, for the settings menu's last group (D2R sound glossary): landing on a
    ///     sound says its name and meaning, left or right plays it. Synthesized cues are built here; the game's own
    ///     sounds come from <see cref="GameSounds"/> and are listed only when they were extracted.
    /// </summary>
    public sealed class SoundGlossary
    {
        /// <summary>The drop each item group is heard by here: its most common one in catalog/item-sounds.json.</summary>
        private static readonly (string Key, string Sample)[] ItemGroupSamples =
        {
            (ItemSoundGroup.Flask, "Flask_Drop_01"),
            (ItemSoundGroup.Equipment, "HelmetMetal_Drop_01"),
            (ItemSoundGroup.Gem, "SupportGem_Drop_01"),
        };

        /// <summary>The Diablo IV sound each key plays while that set is chosen (<see cref="ItemSoundSet.DiabloIVSample"/>).</summary>
        private static readonly (string Key, string Sample)[] DiabloIVSamples =
        {
            ("gold", "gold"),
            ("currency", "rune"),
            ("quest_item", "quest item"),
            (ItemSoundGroup.Flask, "potion"),
            (ItemSoundGroup.Equipment, "normal equipment"),
            (ItemSoundGroup.Gem, "gem"),
            ("item", "normal equipment"),
            ("item_rare", "rare equipment"),
            ("item_unique", ItemSoundSet.LegendarySample),
            ("chest", "chest"),
            ("corpse", "corpse"),
            ("shrine", "shrine"),
        };

        /// <summary>Diablo IV sounds with no key of the game's, listed to be heard; each plays at the level of the group it belongs to.</summary>
        private static readonly (string Key, string Sample, string Level)[] DiabloIVOnly =
        {
            ("d4_magic", ItemSoundSet.MagicSample, ItemSoundGroup.Equipment),
            ("d4_scroll", ItemSoundSet.ScrollSample, "currency"),
        };

        private readonly AudioCueService audio;
        private readonly Dictionary<string, float[]> sounds = new();
        private readonly Dictionary<string, float[]> diablo = new();
        private readonly GameSounds enemySteps;
        private readonly Dictionary<string, StereoSound> stereo = new();
        private readonly List<string> keys = new();

        /// <remarks>Grouped as the settings menu's submenus: your skills, enemies, combat, defence, navigation, nearby, items.</remarks>
        public SoundGlossary(AudioCueService audio, GameSounds gameSounds, GameSounds modSounds, ItemDropSounds drops, GameSounds diabloSounds, GameSounds enemySteps)
        {
            this.audio = audio;
            this.enemySteps = enemySteps;
            var rate = AudioCueService.SampleRate;
            this.Add("charge_gained", CueSynth.ChargeGained(ChargeKind.Frenzy, 3, rate));
            this.Add("charge_lost", CueSynth.ChargeLost(ChargeKind.Frenzy, rate));
            if (gameSounds.GetStereo("power_charge") is { } power)
            {
                this.AddStereo("power_charge", power);
            }

            foreach (var key in new[] { TutorialLessons.MessageSound, TutorialLessons.StepDoneSound })
            {
                if (modSounds.Get(key) is { } tutorial)
                {
                    this.Add(key, tutorial);
                }
            }

            if (modSounds.GetStereo("combo") is { } combo)
            {
                this.AddStereo("combo", combo);
            }

            this.Add(SkillCooldownWatch.SoundKey, CueSynth.SkillReady(rate));
            this.Add(SearchMatchCue.SoundKey, CueSynth.SearchMatch(rate));
            this.Add("deployed", CueSynth.Deployed(rate));
            this.AddGame(gameSounds, rate, "tempest_bell", "ice_crystal");

            this.Add("enemy", CueSynth.Enemy(CueSynth.Layer.None, rate));
            this.Add("elite", CueSynth.Enemy(CueSynth.Layer.Elite, rate));
            this.Add("boss", CueSynth.Enemy(CueSynth.Layer.Boss, rate));
            this.Add("reach", CueSynth.ReachPing(rate));
            this.Add("crosshair", CueSynth.Crosshair(rate));

            this.Add("weak_point", CueSynth.Heartbeat(rate));
            this.Add(BossRefugeSounds.Lead, CueSynth.Refuge(rate));
            this.Add(BossThrowCue.Sound, CueSynth.ScaffoldTwice(rate));
            this.Add(FloodCue.Sound, CueSynth.Flood(rate));
            this.Add(StealthCue.Sound, CueSynth.StealthBlade(rate));
            this.Add(CueSynth.BlastSound, CueSynth.Blast(rate));
            this.AddGame(gameSounds, rate, BossRefugeSounds.Over);
            this.AddGame(gameSounds, rate, TrapWatch.StatueOpenSound);
            this.Add(CueSynth.GazeSound, CueSynth.Gaze(2, rate));
            foreach (var state in Enum.GetValues<EnemyState>())
            {
                this.Add($"state_{state}", CueSynth.StateCue(state, rate));
            }

            foreach (var empower in Enum.GetValues<GroundEmpower>())
            {
                this.Add(GroundEmpowers.SoundKey(empower), CueSynth.GroundEmpowerCue(empower, rate));
            }

            this.Add("cull", modSounds.Get("cull") ?? CueSynth.Cull(rate));

            this.Add("dodge", CueSynth.Dodge(rate));
            this.Add("unblockable", CueSynth.Unblockable(rate));
            this.AddGame(gameSounds, rate, CueSynth.GameUnblockableSound);
            this.Add("parry", CueSynth.Parry(rate));
            this.Add("shield_up", CueSynth.ShieldUp(rate));
            this.Add("shield_down", CueSynth.ShieldDown(rate));
            this.Add(PerfectTimingWatch.SoundKey, CueSynth.PerfectTiming(rate));
            this.Add("hazard", CueSynth.HazardAlarm(rate));
            this.Add(HazardZoneWatch.TickSound, CueSynth.TrapTick(rate));

            this.Add("radar_wall", RadarSynth.Cue(RadarReading.Wall, RadarSynth.Direction.Left, rate));
            this.Add("radar_open", RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate));
            this.Add("radar_exit", RadarSynth.Cue(RadarReading.Exit, RadarSynth.Direction.Left, rate));
            this.Add("radar_obstacle", RadarSynth.Obstacle(RadarSynth.Direction.Left, rate));
            this.Add("radar_unexplored", RadarSynth.WithUnexploredTail(RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate), RadarSynth.Direction.Left, rate));
            this.Add(Radar.GoalMarkKey, RadarSynth.TowardExit(RadarSynth.WithUnexploredTail(RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate), RadarSynth.Direction.Left, rate),
                RadarSynth.Cue(RadarReading.Exit, RadarSynth.Direction.Left, rate), rate));
            this.Add(Radar.SmallMarkKey, RadarSynth.WithUnexploredTail(RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate), RadarSynth.Direction.Left, rate, pips: 1));
            if (modSounds.GetLoop(LostHint.LoopName) is { } hint)
            {
                this.Add(LostHint.LoopName, Excerpt(hint, rate));
            }

            this.Add("wall_tone", Excerpt(RadarSynth.WallTone(RadarSynth.Direction.Up, rate), rate));
            this.Add(HintTrails.SoundKey, CueSynth.Trail(rate));
            this.Add(CueSynth.BarrierSound, CueSynth.Barrier(rate));
            var bench = -1;
            if (gameSounds.Variant(MinimapMarks.BenchKind, ref bench) is { } anvil)
            {
                this.Add(MinimapMarks.BenchKind, anvil);
            }

            var reforge = -1;
            if (gameSounds.Variant(MinimapMarks.ReforgeKind, ref reforge) is { } hammer)
            {
                this.Add(MinimapMarks.ReforgeKind, hammer);
            }

            var anvilTake = -1;
            if (gameSounds.Variant(MinimapMarks.AnvilKind, ref anvilTake) is { } verisium)
            {
                this.Add(MinimapMarks.AnvilKind, verisium);
            }

            this.Add("bump", RadarSynth.Bump(rate));
            this.Add("beacon", CueSynth.Ping(rate));
            if (gameSounds.Get("waypoint") is { } chime)
            {
                this.Add(DiscoveryNarrator.SoundKey, chime);
            }

            this.Add("radar2_wall", RadarSynth.Cue(RadarReading.Wall, RadarSynth.Direction.Left, rate, RadarSynth.Voice.Second));
            this.Add("radar2_open", RadarSynth.Cue(RadarReading.Open, RadarSynth.Direction.Left, rate, RadarSynth.Voice.Second));
            this.Add("radar2_exit", RadarSynth.Cue(RadarReading.Exit, RadarSynth.Direction.Left, rate, RadarSynth.Voice.Second));
            this.Add("radar2_obstacle", RadarSynth.Obstacle(RadarSynth.Direction.Left, rate, RadarSynth.Voice.Second));

            this.AddGame(gameSounds, rate, "exit", "portal", "waypoint", "checkpoint", MinimapMarks.MapDeviceKind, MinimapMarks.StashKind, MinimapMarks.WellKind, MinimapMarks.SignKind, OpenedWays.Kind, ClosedDoors.Kind, PowderBarrels.Kind, PowderBarrels.LitKind, ChaosTrial.LiftSound, LeaguePieces.BreachSound, LeaguePieces.DeliriumSound, LeaguePieces.EssenceSound, LeaguePieces.ExpeditionSound,
                LeaguePieces.AbyssSound, LeaguePieces.SpiritSound, LeaguePieces.VaalSound, LeaguePieces.StrongboxSound, LeaguePieces.AbyssChestSound, LeaguePieces.SuppliesChestSound, LeaguePieces.NotableChestSound, "chest", "corpse", "breakable", "switch", "shrine", "ritual");
            this.Add("friend", CueSynth.Enemy(CueSynth.Layer.Friend, rate));
            this.Add("npc_quest", CueSynth.Ring(rate));
            this.Add("player", CueSynth.Enemy(CueSynth.Layer.Player, rate));
            this.Add("player_down", CueSynth.Enemy(CueSynth.Layer.PlayerDown, rate));

            foreach (var (key, sample) in ItemGroupSamples)
            {
                if (drops.Sample(sample) is { } samples)
                {
                    this.Add(key, samples);
                }
            }

            this.AddGame(gameSounds, rate, "item", "item_rare", "item_unique", "currency", "gold", "quest_item");
            foreach (var (key, sample) in DiabloIVSamples)
            {
                if (diabloSounds.GetLoop(sample) is { } loop)
                {
                    this.diablo[key] = Excerpt(loop, rate);
                }
            }

            foreach (var (key, sample, _) in DiabloIVOnly)
            {
                if (diabloSounds.GetLoop(sample) is { } loop)
                {
                    this.Add(key, Excerpt(loop, rate));
                }
            }
        }

        /// <summary>Sound keys in menu order.</summary>
        public IReadOnlyList<string> Keys => this.keys;

        /// <summary>A second of a loop with soft edges, a short loop going round as in the game: what a wall right ahead sounds like.</summary>
        private static float[] Excerpt(float[] loop, int rate)
        {
            var fade = rate / 20;
            var excerpt = new float[rate];
            for (var i = 0; i < rate; i++)
            {
                excerpt[i] = loop[i % loop.Length] * Math.Min(1f, Math.Min(i, rate - 1 - i) / (float)fade);
            }

            return excerpt;
        }

        /// <summary>
        ///     The volume setting a sound plays under in the game (Poe2AccessibilityCore.ApplySoundVolumes), null for one
        ///     only the master volume sets: the glossary played every sound at 100 %, so a tester raising the enemy volume
        ///     to 300 % heard the harmful-ground alarm no louder there (2026-10-29).
        /// </summary>
        public static string? VolumeSetting(string key) => key switch
        {
            "beacon" => nameof(AccessibilitySettings.BeaconVolume),
            "dodge" or HazardZoneWatch.TickSound or "parry" or "unblockable" or CueSynth.GameUnblockableSound or TrapWatch.StatueOpenSound or CueSynth.GazeSound => nameof(AccessibilitySettings.DodgeVolume),
            "hazard" or "cull" or "crosshair" or "weak_point" or BossThrowCue.Sound or BossRefugeSounds.Lead or BossRefugeSounds.Over or
                FloodCue.Sound or CueSynth.BlastSound or StealthCue.Sound or "reach" or "enemy" or "elite" or "boss" or "friend" or "player" or "player_down" =>
                nameof(AccessibilitySettings.EnemyVolume),
            _ when key.StartsWith("state_", StringComparison.Ordinal) => nameof(AccessibilitySettings.EnemyVolume),
            "bump" or "wall_tone" => nameof(AccessibilitySettings.RadarVolume),
            _ when key.StartsWith("radar", StringComparison.Ordinal) => nameof(AccessibilitySettings.RadarVolume),
            _ when GroundEmpowers.OfSound(key) is not null => null,
            TutorialLessons.MessageSound or TutorialLessons.StepDoneSound or "shield_up" or "shield_down" or "charge_gained" or "charge_lost" or
                "power_charge" or "combo" or SkillCooldownWatch.SoundKey or SearchMatchCue.SoundKey or PerfectTimingWatch.SoundKey => null,
            _ => nameof(AccessibilitySettings.ObjectVolume),
        };

        /// <summary>The volume setting a sound plays under, 1 = 100 %; 1 for one only the master volume sets.</summary>
        public static float SettingGain(AccessibilitySettings settings, string key) =>
            VolumeSetting(key) is { } volume && typeof(AccessibilitySettings).GetField(volume)?.GetValue(settings) is int percent ? percent / 100f : 1f;

        /// <summary>Whether a key has no level of its own in the Sound menu: it follows its group's.</summary>
        public static bool ListenOnly(string key) => Array.Exists(DiabloIVOnly, sound => sound.Key == key);

        /// <summary>Plays a sound as loud as the game would, from the chosen sets: <paramref name="gain"/> is its volume setting, 1 = 100 %.</summary>
        public void Play(string key, float gain, string itemSounds, string enemySounds)
        {
            if (enemySounds == EnemySoundSet.Steps && this.enemySteps.Get(key) is { } step)
            {
                this.audio.Play(step, 0f, 1f, gain, key);
            }
            else if (itemSounds == ItemSoundSet.DiabloIV && this.diablo.TryGetValue(key, out var chosen))
            {
                this.audio.Play(chosen, 0f, 1f, gain, key);
            }
            else if (this.stereo.TryGetValue(key, out var sound))
            {
                this.audio.Play(sound, 1f, gain, key);
            }
            else if (this.sounds.TryGetValue(key, out var samples))
            {
                this.audio.Play(samples, 0f, 1f, gain, Array.Find(DiabloIVOnly, only => only.Key == key).Level ?? key);
            }
        }

        /// <summary>How long a synthesized or game sound plays, in milliseconds; 0 for one not held as samples.</summary>
        public int LengthMs(string key) => this.sounds.TryGetValue(key, out var samples) ? samples.Length * 1000 / AudioCueService.SampleRate : 0;

        /// <summary>The game's own sounds that were extracted, a loop by a second of it.</summary>
        private void AddGame(GameSounds gameSounds, int rate, params string[] keys)
        {
            foreach (var key in keys)
            {
                if ((gameSounds.GetLoop(key) is { } loop ? Excerpt(loop, rate) : gameSounds.Get(key)) is { } samples)
                {
                    this.Add(key, samples);
                }
            }
        }

        private void Add(string key, float[] samples)
        {
            this.sounds[key] = samples;
            this.keys.Add(key);
        }

        /// <summary>A sound the player's own news plays unpanned, as recorded.</summary>
        private void AddStereo(string key, StereoSound sound)
        {
            this.stereo[key] = sound;
            this.keys.Add(key);
        }
    }
}
