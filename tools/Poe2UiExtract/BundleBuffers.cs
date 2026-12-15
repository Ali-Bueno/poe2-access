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

    /// <summary>How long a wait for a turn lasts before it looks at whether its step was stopped.</summary>
    private static readonly TimeSpan WaitSlice = TimeSpan.FromSeconds(1);

    /// <summary>Waits for a turn, then lends a buffer of at least <paramref name="size"/> bytes until disposed; a step stopped meanwhile throws and keeps no turn.</summary>
    public static Lease Take(int size)
    {
        while (!Gate.Wait(WaitSlice))
        {
            StepGuard.Checkpoint();
        }

        try
        {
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
        catch
        {
            Gate.Release();
            throw;
        }
    }

    /// <summary>Lets the idle buffers go once nothing more is unpacked: kept, they hold 200 to 500 MB for the rest of the process.</summary>
    public static void Drop()
    {
        while (Free.TryTake(out _))
        {
        }
    }

    /// <summary>Buffers kept for the next unpacking.</summary>
    internal static int Idle => Free.Count;

    /// <summary>Turns free now; both when no step holds one (for the test that a stopped step leaks none).</summary>
    internal static int FreeTurns => Gate.CurrentCount;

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
