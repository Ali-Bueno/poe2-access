using System;
using System.Collections.Concurrent;
using System.Threading;

/// <summary>The few buffers a whole bundle is unpacked into, shared by every step of the process and handed out at most <see cref="AtOnce"/> at a time.</summary>
internal static class BundleBuffers
{
    /// <summary>Bundles unpacked at once in the whole process: each is 100 to 250 MB, and the steps run side by side.</summary>
    internal const int AtOnce = 2;

    private static readonly SemaphoreSlim Gate = new(AtOnce);
    private static readonly ConcurrentBag<byte[]> Free = new();

    /// <summary>Waits for a turn, then lends a buffer of at least <paramref name="size"/> bytes until disposed.</summary>
    public static Lease Take(int size)
    {
        Gate.Wait();
        StepGuard.Checkpoint();
        byte[]? bytes = null;
        while (Free.TryTake(out var candidate))
        {
            if (candidate.Length >= size)
            {
                bytes = candidate;
                break;
            }
        }

        return new Lease(bytes ?? new byte[size]);
    }

    internal readonly struct Lease(byte[] bytes) : IDisposable
    {
        public byte[] Bytes { get; } = bytes;

        public void Dispose()
        {
            Free.Add(this.Bytes);
            Gate.Release();
        }
    }
}
