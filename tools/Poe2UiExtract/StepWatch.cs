using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;

/// <summary>Watches the steps of one run on a timer and tells <see cref="StepGuard"/> which to stop when memory or time runs away.</summary>
internal sealed class StepWatch : IDisposable
{
    private static readonly TimeSpan Every = TimeSpan.FromMilliseconds(500);
    private readonly ConcurrentDictionary<StepGuard.Budget, bool> running = new();
    private readonly long baseline = GC.GetTotalMemory(true); // the opened index, collected: what the steps add is measured from it
    private static readonly TimeSpan CollectionPause = TimeSpan.FromSeconds(2);
    private readonly Timer timer;
    private DateTime nextCollection = DateTime.MinValue;
    private readonly long ceiling;
    private readonly TimeSpan timeLimit;

    public StepWatch(long ceiling = StepGuard.GrowthCeilingBytes, TimeSpan? timeLimit = null)
    {
        this.ceiling = ceiling;
        this.timeLimit = timeLimit ?? StepGuard.TimeLimit;
        this.timer = new Timer(_ => this.Tick(), null, Every, Every);
    }

    public void Add(StepGuard.Budget budget) => this.running[budget] = true;

    public void Remove(StepGuard.Budget budget) => this.running.TryRemove(budget, out _);

    public void Dispose() => this.timer.Dispose();

    private void Tick()
    {
        try
        {
            var steps = this.running.Keys.ToList();
            if (steps.Count == 0)
            {
                return;
            }

            var grown = GC.GetTotalMemory(false) - this.baseline;
            var now = DateTime.UtcNow;
            if (grown > this.ceiling && now >= this.nextCollection)
            {
                grown = GC.GetTotalMemory(true) - this.baseline; // most of it is garbage a collection returns
                this.nextCollection = now + CollectionPause;
            }
            else if (grown > StepGuard.GarbageBytes && grown <= this.ceiling && now >= this.nextCollection)
            {
                // The collector lets garbage pile up to a share of the machine's memory, which is how a run took 10 GB; asked at a fixed amount instead.
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: false);
                this.nextCollection = now + CollectionPause;
            }
            else if (grown > this.ceiling && now < this.nextCollection)
            {
                grown = 0; // collected a moment ago and under the ceiling then: the garbage since is not a step's
            }

            var view = steps.Select(step => new StepGuard.Running(step.Name, step.Allocated, now - step.Started, step.StopReason != null)).ToList();
            foreach (var (name, reason) in StepGuard.Decide(view, grown, this.ceiling, this.timeLimit))
            {
                steps.First(step => step.Name == name).Stop(reason);
                Say.Out.WriteLine($"{name}: stopped, {reason}");
            }
        }
        catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException)
        {
            // A step ending while the list was read: the next tick judges again.
        }
    }
}
