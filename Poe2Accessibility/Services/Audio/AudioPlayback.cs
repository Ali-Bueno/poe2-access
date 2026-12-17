namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>The Windows playback choices that can change under a running waveOut stream.</summary>
    internal sealed record AudioRoute(string Device, string? SpatialFormat = null, string? ActiveFormat = null);

    /// <summary>Owns one output stream on the mixer thread, including retries after Windows loses it.</summary>
    internal sealed class AudioPlayback(PluginLog log, Action open, Func<bool> refill, Action close) : IDisposable
    {
        // About fourteen full queues (3 x 23 ms) without a returned buffer. Also pace retries with no device.
        internal const int TimeoutMs = 1000;

        private AudioRoute? selected;
        private long lastProgress;
        private long retryAt;
        private bool opened;
        private bool recovering;
        private bool confirmed;

        public void Tick(AudioRoute? route, long now)
        {
            if (route != this.selected)
            {
                if (this.opened)
                {
                    var change = route?.Device != this.selected?.Device ? "playback device" : "spatial audio format";
                    log.Info($"Audio cues: Windows {change} changed, reopening output");
                    this.Close();
                }

                this.selected = route;
                this.retryAt = 0;
            }

            if (!this.opened && now < this.retryAt)
            {
                return;
            }

            try
            {
                if (!this.opened)
                {
                    open();
                    this.opened = true;
                    this.confirmed = false;
                    this.lastProgress = now;
                    return;
                }

                if (refill())
                {
                    if (!this.confirmed)
                    {
                        log.Info(this.recovering ? "Audio cues: playback resumed" : "Audio cues ready (waveOut, 44.1 kHz stereo).");
                        this.confirmed = true;
                        this.recovering = false;
                    }

                    this.lastProgress = now;
                }
                else if (now - this.lastProgress >= TimeoutMs)
                {
                    this.Lost(now, "no buffer returned", retryImmediately: true);
                }
            }
            catch (Exception ex)
            {
                this.Lost(now, ex.Message, retryImmediately: this.opened && !this.recovering);
            }
        }

        public void Dispose()
        {
            if (this.opened)
            {
                this.Close();
            }
        }

        private void Lost(long now, string reason, bool retryImmediately)
        {
            if (!this.recovering)
            {
                log.Warn($"Audio cues: {reason}, retrying output");
                this.recovering = true;
            }

            this.Close();
            this.retryAt = retryImmediately ? now : now + TimeoutMs;
        }

        private void Close()
        {
            // Also releases any buffers prepared before an unsuccessful open.
            close();
            this.opened = false;
        }
    }
}
