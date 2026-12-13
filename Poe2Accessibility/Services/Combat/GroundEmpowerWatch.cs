namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     A skill of the player's picking up a ground surface (Cyclone through Ignited, Chilled or Shocked Ground, Blood or
    ///     Sand): the game shows it as the whirl taking on the surface's colour and its own sound loop; the mod plays a short
    ///     figure of its own for each kind, from the centre, as the pickup's buff appears on the player.
    /// </summary>
    public sealed class GroundEmpowerWatch
    {
        private const int PollMs = 100;

        private readonly AudioCueService audio;
        private readonly GroundEmpowerNews news = new();
        private readonly Dictionary<GroundEmpower, float[]> cues =
            Enum.GetValues<GroundEmpower>().ToDictionary(empower => empower, empower => CueSynth.GroundEmpowerCue(empower, AudioCueService.SampleRate));

        private readonly List<GroundEmpower> held = new();
        private long lastPoll;

        public GroundEmpowerWatch(AudioCueService audio) => this.audio = audio;

        /// <summary>A new area: nothing is held.</summary>
        public void Reset() => this.news.Clear();

        /// <summary>Per frame; <paramref name="sounds"/> is the setting.</summary>
        public void Tick(bool playing, bool sounds)
        {
            var now = Environment.TickCount64;
            if (!playing || !sounds || now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            if (!Seats.Followed.TryGetComponent<Buffs>(out var buffs))
            {
                return;
            }

            this.held.Clear();
            foreach (var id in buffs.StatusEffects.Keys)
            {
                if (GroundEmpowers.FromBuffId(id) is { } empower)
                {
                    this.held.Add(empower);
                }
            }

            foreach (var empower in this.news.Update(this.held, now))
            {
                this.audio.Play(this.cues[empower], 0f, 1f, 1f, GroundEmpowers.SoundKey(empower));
            }
        }
    }
}
