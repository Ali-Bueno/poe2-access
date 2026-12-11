namespace Poe2Accessibility.Services
{
    using System;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     While the Shadow is hidden, the enemy nearest to detecting it heard (<see cref="StealthWatch.NearestToDetect"/>): the
    ///     blade (<see cref="CueSynth.StealthBlade"/>) from its side, quicker and louder up to its range (<see cref="StealthRange"/>).
    /// </summary>
    public sealed class StealthCue
    {
        public const string Sound = "stealth_near";

        /// <summary>How often the enemies' distances are read (ms).</summary>
        private const int PollMs = 100;

        private readonly AudioCueService audio;
        private readonly StealthWatch stealth;
        private readonly float[] blade = CueSynth.StealthBlade(AudioCueService.SampleRate);
        private long lastPoll;
        private long lastPlayed;

        public StealthCue(AudioCueService audio, StealthWatch stealth)
        {
            this.audio = audio;
            this.stealth = stealth;
        }

        public float Gain { get; set; } = 1f;

        /// <summary>Per frame.</summary>
        public void Tick(bool playing)
        {
            var now = Environment.TickCount64;
            if (!playing || !this.stealth.Hidden || now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            if (Seats.Followed is not { } player || this.stealth.NearestToDetect(player) is not { } enemy || StealthRange.Cue(enemy.Gap) is not { } cue ||
                now - this.lastPlayed < cue.IntervalMs || !player.TryGetComponent<Render>(out var render))
            {
                return;
            }

            this.lastPlayed = now;
            var (pan, pitch) = BeaconMath.Voice(ScreenProjection.Direction(render.WorldPosition, enemy.Offset));
            this.audio.Play(this.blade, pan, pitch, this.Gain * cue.Gain, Sound);
        }
    }
}
