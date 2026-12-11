using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

/// <summary>
///     Stops one runaway step of a batch (memory far past a normal run, time far past a normal step) without ending the others:
///     a step reaches <see cref="Checkpoint"/> where it opens a table or a bundle and throws when it was told to stop, and the
///     launcher keeps its previous catalog (docs/compatibility.md, "A step that runs away").
/// </summary>
internal static class StepGuard
{
    /// <summary>What the steps may hold, live, on top of the opened index: three times the 0.85 GB a whole run held at most (measured on 1.0's files, 2026-12-11).</summary>
    internal const long GrowthCeilingBytes = 3L * 1024 * 1024 * 1024;

    /// <summary>What may pile up uncollected on top of the index before a collection is asked for (an index run's garbage reached 3.6 GB when left alone).</summary>
    internal const long GarbageBytes = 3L * 1024 * 1024 * 1024 / 2;

    /// <summary>The longest a step may run: the slowest of today's takes 17 s here (places), so a slow disk has fourteen times that.</summary>
    internal static readonly TimeSpan TimeLimit = TimeSpan.FromMinutes(4);

    /// <summary>How many checkpoints of a hot loop pass between two real ones.</summary>
    private const int HotMask = 0x3FF;

    private static readonly AsyncLocal<Budget?> Current = new();
    private static int stopping;

    [ThreadStatic]
    private static int hot;

    [ThreadStatic]
    private static long lastAllocated;

    [ThreadStatic]
    private static Budget? lastBudget;

    /// <summary>One running step: what it has allocated and, once told, why it must stop.</summary>
    internal sealed class Budget(string name)
    {
        private long allocated;
        private volatile string? stopReason;

        public string Name { get; } = name;

        public DateTime Started { get; } = DateTime.UtcNow;

        public long Allocated => Interlocked.Read(ref this.allocated);

        public string? StopReason => this.stopReason;

        internal void Add(long bytes) => Interlocked.Add(ref this.allocated, bytes);

        internal void Stop(string reason)
        {
            this.stopReason ??= reason;
            Interlocked.Increment(ref stopping);
        }
    }

    /// <summary>The thrown stop: the step ends here, the batch goes on.</summary>
    internal sealed class StoppedException(string reason) : Exception(reason);

    /// <summary>The calling step and the tasks it starts belong to the budget until it is disposed.</summary>
    public static Budget Begin(string name)
    {
        var budget = new Budget(name);
        Current.Value = budget;
        return budget;
    }

    /// <summary>Counts what the calling thread allocated for its step and throws when the step was told to stop.</summary>
    public static void Checkpoint()
    {
        if (Current.Value is not { } budget)
        {
            return;
        }

        var now = GC.GetAllocatedBytesForCurrentThread();
        if (ReferenceEquals(lastBudget, budget))
        {
            budget.Add(now - lastAllocated);
        }

        lastBudget = budget;
        lastAllocated = now;
        if (Volatile.Read(ref stopping) != 0 && budget.StopReason is { } reason)
        {
            throw new StoppedException(reason);
        }
    }

    /// <summary>A checkpoint for a loop that passes here very often: one in a thousand counts.</summary>
    public static void HotCheckpoint()
    {
        if ((++hot & HotMask) == 0)
        {
            Checkpoint();
        }
    }

    /// <summary>One step as the watch sees it.</summary>
    internal sealed record Running(string Name, long Allocated, TimeSpan Elapsed, bool Stopped);

    /// <summary>
    ///     The steps to stop now: every one past the time limit, and, when the process holds more than the ceiling over its
    ///     start even after a collection, the heaviest of the others (one at a time: the rest may recover).
    /// </summary>
    internal static IReadOnlyList<(string Name, string Reason)> Decide(IReadOnlyList<Running> running, long grownBytes, long ceilingBytes, TimeSpan timeLimit)
    {
        var stops = new List<(string, string)>();
        foreach (var step in running.Where(step => !step.Stopped && step.Elapsed > timeLimit))
        {
            stops.Add((step.Name, $"ran {step.Elapsed.TotalSeconds:0} s, past the {timeLimit.TotalSeconds:0} s a step may take"));
        }

        var live = running.Where(step => !step.Stopped && stops.All(stop => stop.Item1 != step.Name)).ToList();
        if (grownBytes > ceilingBytes && live.Count > 0 && running.All(step => !step.Stopped))
        {
            var heaviest = live.OrderByDescending(step => step.Allocated).ThenBy(step => step.Name, StringComparer.Ordinal).First();
            stops.Add((heaviest.Name, $"memory grew {grownBytes >> 20} MB, past the {ceilingBytes >> 20} MB a batch may add"));
        }

        return stops;
    }
}
