namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Poe2Accessibility.Services;
    using static Check;

    public static class AudioPlaybackTests
    {
        private static readonly PluginLog Log = new(Path.Join(Path.GetTempPath(), "poe2access-tests"), false);
        private const int Timeout = AudioPlayback.TimeoutMs;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(FollowsDeviceAndSpatialChangesWhileBuffersStillReturn), FollowsDeviceAndSpatialChangesWhileBuffersStillReturn),
            (nameof(RetriesAMissingDeviceWithoutSpinning), RetriesAMissingDeviceWithoutSpinning),
            (nameof(RecoversFromRepeatedStallsWithoutRouteInformation), RecoversFromRepeatedStallsWithoutRouteInformation),
            (nameof(ReopensAfterRejectedWrites), ReopensAfterRejectedWrites),
        };

        private static void FollowsDeviceAndSpatialChangesWhileBuffersStillReturn()
        {
            var calls = new List<string>();
            using (var playback = new AudioPlayback(Log, () => calls.Add("open"), () => true, () => calls.Add("close")))
            {
                playback.Tick(new("phones", "Atmos"), 0);
                playback.Tick(new("phones", "Atmos"), Timeout);
                Equal("open", string.Join(" ", calls), "identical readings and a delayed tick keep the playing stream");
                playback.Tick(new("phones", "off"), 2 * Timeout);
                Equal("open close open", string.Join(" ", calls), "spatial sound off on the same device");
                playback.Tick(new("speakers", "off"), 3 * Timeout);
                playback.Tick(new("speakers", "Sonic"), 4 * Timeout);
                playback.Tick(new("speakers", "DTS"), 5 * Timeout);
                playback.Tick(new("speakers", "DTS", "off"), 6 * Timeout);
            }

            Equal("open close open close open close open close open close open close", string.Join(" ", calls), "each switch and shutdown releases one stream");
        }

        private static void RetriesAMissingDeviceWithoutSpinning()
        {
            var opens = 0;
            var closes = 0;
            using var playback = new AudioPlayback(Log, () =>
            {
                if (++opens <= 2) throw new InvalidOperationException("device unavailable");
            }, () => true, () => closes++);
            playback.Tick(null, 0);
            playback.Tick(null, Timeout - 1);
            Equal(1, opens, "a missing device is not opened on every tick");
            playback.Tick(null, Timeout);
            Equal(2, closes, "a failed open releases partially prepared buffers");
            playback.Tick(new("phones", null), Timeout + 1);
            Equal(3, opens, "a newly available device bypasses the retry delay");
        }

        private static void RecoversFromRepeatedStallsWithoutRouteInformation()
        {
            var opens = 0;
            var progresses = false;
            using var playback = new AudioPlayback(Log, () => opens++, () => progresses, () => { });
            playback.Tick(null, 0);
            for (var i = 1; i <= 3; i++)
            {
                var now = i * 2 * Timeout;
                progresses = true;
                playback.Tick(null, now);
                progresses = false;
                playback.Tick(null, now + Timeout - 1);
                Equal(i, opens, "a late buffer does not force a reset");
                playback.Tick(null, now + Timeout);
                playback.Tick(null, now + Timeout + 1);
                Equal(i + 1, opens, "a device that stops returning buffers is replaced");
            }
        }

        private static void ReopensAfterRejectedWrites()
        {
            var opens = 0;
            var writes = 0;
            using var playback = new AudioPlayback(Log, () => opens++, () =>
            {
                if (++writes <= 2) throw new InvalidOperationException("write rejected");
                return true;
            }, () => { });
            playback.Tick(null, 0);
            playback.Tick(null, 1);
            playback.Tick(null, 2);
            Equal(2, opens, "first refusal starts a fresh stream");
            playback.Tick(null, 3);
            playback.Tick(null, 4);
            Equal(2, opens, "repeated refusals are paced");
            playback.Tick(null, Timeout + 3);
            playback.Tick(null, Timeout + 4);
            Equal(3, writes, "the replacement stream accepts buffers");
        }
    }
}
