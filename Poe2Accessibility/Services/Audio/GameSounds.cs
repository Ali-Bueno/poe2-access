namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    /// <summary>
    ///     The game's own sound effects, extracted on the player's machine by <c>tools/Poe2UiExtract sounds</c> into the
    ///     plugin's <c>sounds/</c> folder (never shipped). 16-bit PCM WAV at the mixer rate, folded to mono so the mixer
    ///     can pan them; each is cut to a short cue with a fade so repeats stay clear. The idle beds in <c>loops/</c> are
    ///     kept whole and brought to one loudness; the breakables' sounds in <c>breakables/</c> (one per material, got as
    ///     <c>breakables/rock</c>) are dulled and brought low, since many play at once; a searched body's is brought up
    ///     near a chest's, its sample being far quieter. Each file is read and processed on its first use, so only the sounds that
    ///     play are held in memory; a cue the player's own news plays unpanned is also read with its two channels then
    ///     (<see cref="GetStereo"/>).
    /// </summary>
    public sealed class GameSounds
    {
        private const string LoopFolder = "loops";

        public const string BreakableFolder = "breakables";

        /// <summary>The one breakable sound of older extractions, for a material without its own.</summary>
        public const string BreakableFallback = "breakable";

        /// <summary>Which object plays which file of <see cref="BreakableFolder"/>, beside that folder.</summary>
        private const string ObjectCatalog = "breakables.txt";

        /// <summary>A body searched for loot: the game's own rummage through a corpse (Corpses/Open_04).</summary>
        public const string Corpse = "corpse";

        /// <summary>The body's sound at most at this RMS and peak (about -20 dBFS): the sample sits 11 dB under the chest's.</summary>
        private const float CorpseRms = 0.1f;
        private const float CorpsePeak = 0.8f;

        /// <summary>
        ///     A recording longer than a cue is still ringing where it is cut (portal, shrine, chest: -12 to -20 dB of their
        ///     peak), so it dies away over its last moments; a sound that ends by itself needs only its end smoothed.
        /// </summary>
        private const float CutFadeSeconds = 0.3f;

        private const float EndFadeSeconds = 0.05f;

        /// <summary>The extractor's cap on a loop's length.</summary>
        private const float LoopMaxSeconds = 20f;

        /// <summary>Every loop at this RMS (about -26 dBFS), under the cues: a bed that never stops must not cover them.</summary>
        private const float LoopRms = 0.05f;

        /// <summary>Nor any peak above half scale: a crackling loop brought to that RMS would stand out in bursts.</summary>
        private const float LoopPeak = 0.5f;

        /// <summary>
        ///     Breakables at most at this peak and RMS (about -32 dBFS over the cue), well under a chest: rocks were "ultra
        ///     shrill" at the game's level (user 2026-10-27), and every breakable in range now sounds, not only the nearest.
        /// </summary>
        private const float BreakablePeak = 0.3f;
        private const float BreakableRms = 0.025f;

        /// <summary>One-pole low-pass on the breakables, taking the crack's top edge off: the shrill part, not the material.</summary>
        private const float BreakableCutoffHz = 2800f;

        private readonly Dictionary<string, Source> sounds = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Source> loops = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float[]?> loaded = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float[]?> loadedLoops = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, StereoSound?> stereo = new(StringComparer.OrdinalIgnoreCase);
        private readonly PluginLog log;
        private readonly float maxSeconds;

        private GameSounds(float maxSeconds, PluginLog log)
        {
            this.maxSeconds = maxSeconds;
            this.log = log;
        }

        /// <summary>A sound file and how it is read: its length cap, whether its end fades, and what is done to the samples after.</summary>
        private sealed record Source(string Path, float MaxSeconds, bool FadeOut, Action<float[]>? Finish);

        public int Count => this.sounds.Count;

        /// <summary>Loads every <c>name.wav</c> of <paramref name="directory"/>; a missing folder gives an empty set.</summary>
        /// <summary>One sound read up to <paramref name="maxSeconds"/>, for a cue longer than its folder's cap; null when it is not there.</summary>
        public static float[]? LoadOne(string path, float maxSeconds) => File.Exists(path) ? ReadWav(File.ReadAllBytes(path), maxSeconds, true) : null;

        public static GameSounds Load(string directory, float maxSeconds, PluginLog log)
        {
            var set = new GameSounds(maxSeconds, log);
            if (!Directory.Exists(directory))
            {
                log.Info($"No game sounds in {directory} (run tools/Poe2UiExtract sounds); synthesized cues only");
                return set;
            }

            IndexFolder(directory, maxSeconds, true, null, set.sounds);
            var breakableFolder = Path.Join(directory, BreakableFolder);
            var breakables = new Dictionary<string, Source>(StringComparer.OrdinalIgnoreCase);
            if (Directory.Exists(breakableFolder))
            {
                IndexFolder(breakableFolder, maxSeconds, true, FinishBreakable, breakables);
            }

            if (set.sounds.Remove(BreakableFallback, out var fallback))
            {
                set.sounds[BreakableFallback] = fallback with { Finish = FinishBreakable };
            }

            foreach (var (name, source) in breakables)
            {
                set.sounds[$"{BreakableFolder}/{name}"] = source;
            }

            if (set.sounds.TryGetValue(Corpse, out var corpse))
            {
                set.sounds[Corpse] = corpse with { Finish = samples => Normalize(samples, CorpseRms, CorpsePeak) };
            }

            var loopFolder = Path.Join(directory, LoopFolder);
            if (Directory.Exists(loopFolder))
            {
                IndexFolder(loopFolder, LoopMaxSeconds, false, loop => Normalize(loop, LoopRms, LoopPeak), set.loops);
            }

            LoadObjectCatalog(Path.Join(directory, ObjectCatalog), log);
            log.Info($"Game sounds found: {string.Join(", ", set.sounds.Keys)}; loops: {string.Join(", ", set.loops.Keys)}");
            return set;
        }

        /// <summary>Lists every <c>name.wav</c> of <paramref name="directory"/> as a loop (<see cref="GetLoop"/>), whole and at the level it was rendered.</summary>
        public static GameSounds LoadLoops(string directory, PluginLog log)
        {
            var set = new GameSounds(LoopMaxSeconds, log);
            if (Directory.Exists(directory))
            {
                IndexFolder(directory, LoopMaxSeconds, false, null, set.loops);
                log.Info($"Loops found in {directory}: {string.Join(", ", set.loops.Keys)}");
            }

            return set;
        }

        /// <summary>The cue, or null when it was not extracted.</summary>
        public float[]? Get(string name) => this.Fetch(this.sounds, this.loaded, name);

        /// <summary>The cue with both its channels (a mono file on both sides), read once; null when it was not extracted.</summary>
        public StereoSound? GetStereo(string name)
        {
            lock (this.stereo)
            {
                if (!this.stereo.TryGetValue(name, out var sound))
                {
                    sound = this.stereo[name] = this.sounds.TryGetValue(name, out var source) && this.ReadFile(source) is { } channels
                        ? new StereoSound(channels[0], channels[^1])
                        : null;
                }

                return sound;
            }
        }

        /// <summary>
        ///     One of a sound's takes (`name_1.wav`, `name_2.wav`…), never the one played last (<paramref name="last"/>, -1 at
        ///     first): a round robin, so a repeated cue is not the same strike each time. Null when there is none.
        /// </summary>
        public float[]? Variant(string name, ref int last)
        {
            var takes = new List<float[]>();
            for (var take = 1; this.Get($"{name}_{take}") is { } samples; take++)
            {
                takes.Add(samples);
            }

            if (takes.Count == 0)
            {
                return null;
            }

            last = RoundRobin.Next(takes.Count, last, Random.Shared);
            return takes[last];
        }

        /// <summary>The idle bed of a kind of place (portal, exit, waypoint, checkpoint), or null when it was not extracted.</summary>
        public float[]? GetLoop(string name) => this.Fetch(this.loops, this.loadedLoops, name);

        private static void LoadObjectCatalog(string file, PluginLog log)
        {
            try
            {
                if (File.Exists(file))
                {
                    Breakables.UseObjectSounds(File.ReadAllLines(file));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Error($"Object sounds {file} unreadable", ex);
            }
        }

        private static void IndexFolder(string folder, float maxSeconds, bool fadeOut, Action<float[]>? finish, Dictionary<string, Source> into)
        {
            foreach (var path in Directory.EnumerateFiles(folder, "*.wav"))
            {
                into[Path.GetFileNameWithoutExtension(path)] = new Source(path, maxSeconds, fadeOut, finish);
            }
        }

        private static void FinishBreakable(float[] samples)
        {
            LowPass(samples, BreakableCutoffHz);
            Normalize(samples, BreakableRms, BreakablePeak);
        }

        /// <summary>The sound read and processed on its first request (kept after), null when it is not there or not a usable file.</summary>
        private float[]? Fetch(Dictionary<string, Source> files, Dictionary<string, float[]?> cache, string name)
        {
            if (!files.TryGetValue(name, out var source))
            {
                return null;
            }

            lock (cache)
            {
                if (cache.TryGetValue(name, out var samples))
                {
                    return samples;
                }

                try
                {
                    samples = ReadWav(File.ReadAllBytes(source.Path), source.MaxSeconds, source.FadeOut);
                    if (samples != null)
                    {
                        source.Finish?.Invoke(samples);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    this.log.Error($"Game sound {source.Path} unreadable", ex);
                }

                return cache[name] = samples;
            }
        }

        private static void LowPass(float[] samples, float cutoffHz)
        {
            var alpha = 1f - MathF.Exp(-2f * MathF.PI * cutoffHz / AudioCueService.SampleRate);
            var state = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                state += alpha * (samples[i] - state);
                samples[i] = state;
            }
        }

        private static void Normalize(float[] samples, float rms, float peak)
        {
            var sum = 0.0;
            var highest = 0f;
            foreach (var sample in samples)
            {
                sum += sample * sample;
                highest = Math.Max(highest, Math.Abs(sample));
            }

            var current = samples.Length > 0 ? (float)Math.Sqrt(sum / samples.Length) : 0f;
            if (current > 0f)
            {
                var scale = Math.Min(rms / current, peak / highest);
                for (var i = 0; i < samples.Length; i++)
                {
                    samples[i] *= scale;
                }
            }
        }

        private float[][]? ReadFile(Source source)
        {
            try
            {
                return ReadChannels(File.ReadAllBytes(source.Path), this.maxSeconds, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>Mono samples of a 16-bit PCM WAV at the mixer rate; null for any other format.</summary>
        private static float[]? ReadWav(byte[] data, float maxSeconds, bool fadeOut)
        {
            if (ReadChannels(data, maxSeconds, fadeOut) is not { } channels)
            {
                return null;
            }

            if (channels.Length == 1)
            {
                return channels[0];
            }

            var mono = new float[channels[0].Length];
            for (var i = 0; i < mono.Length; i++)
            {
                mono[i] = (channels[0][i] + channels[1][i]) / 2f;
            }

            return mono;
        }

        /// <summary>The bytes of a PCM format chunk that are read (through bits per sample).</summary>
        private const int FormatBytes = 16;

        /// <summary>Each channel's samples of a 16-bit PCM WAV at the mixer rate (one or two); null for any other format, an empty or a damaged file.</summary>
        private static float[][]? ReadChannels(byte[] data, float maxSeconds, bool fadeOut)
        {
            if (data.Length < 44 || BitConverter.ToUInt32(data, 0) != 0x46464952 || BitConverter.ToUInt32(data, 8) != 0x45564157)
            {
                return null; // not "RIFF....WAVE"
            }

            int channels = 0, rate = 0, bits = 0, offset = 12;
            while (offset + 8 <= data.Length)
            {
                var id = BitConverter.ToUInt32(data, offset);
                var size = BitConverter.ToInt32(data, offset + 4);
                var body = offset + 8;
                if (size < 0 || (id == 0x20746D66 && body + FormatBytes > data.Length))
                {
                    return null; // a damaged file: a size that walks backwards, a format cut short
                }

                if (id == 0x20746D66)
                {
                    // "fmt "
                    channels = BitConverter.ToInt16(data, body + 2);
                    rate = BitConverter.ToInt32(data, body + 4);
                    bits = BitConverter.ToInt16(data, body + 14);
                }
                else if (id == 0x61746164)
                {
                    // "data"
                    if (channels is < 1 or > 2 || bits != 16 || rate != AudioCueService.SampleRate)
                    {
                        return null;
                    }

                    var recorded = Math.Min(size, data.Length - body) / (2 * channels);
                    var frames = Math.Min(recorded, (int)(maxSeconds * rate));
                    if (frames <= 0)
                    {
                        return null; // no sound in it: an empty cue or loop is none
                    }

                    var cut = frames < recorded;
                    var fade = fadeOut ? Math.Min(frames, (int)((cut ? CutFadeSeconds : EndFadeSeconds) * rate)) : 0;
                    var samples = new float[channels][];
                    for (var c = 0; c < channels; c++)
                    {
                        samples[c] = new float[frames];
                        for (var i = 0; i < frames; i++)
                        {
                            var tail = frames - i;
                            var left = tail < fade ? (float)tail / fade : 1f;
                            samples[c][i] = BitConverter.ToInt16(data, body + (((i * channels) + c) * 2)) / 32768f * (cut ? left * left : left);
                        }
                    }

                    return samples;
                }

                offset = body + size + (size & 1);
            }

            return null;
        }
    }
}
