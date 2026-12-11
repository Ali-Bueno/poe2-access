namespace Poe2Access;

/// <summary>Says that the game data is being regenerated, how far it is, and when it is done, in the plugin's language.</summary>
internal sealed class GameDataNarrator : IDisposable
{
    private const int ProgressSeconds = 30;
    private const int FirstSilenceSeconds = 30;
    private const int SilenceEverySeconds = 60;
    private const int FinalLineHoldMilliseconds = 2_000;

    private readonly LauncherVoice voice;
    private readonly StepsLeft left;
    private readonly int total;
    private readonly ProgressPacer pacer = new(TimeSpan.FromSeconds(ProgressSeconds));
    private readonly SilenceReminder silence = new(TimeSpan.FromSeconds(FirstSilenceSeconds), TimeSpan.FromSeconds(SilenceEverySeconds));
    private int done;
    private int failed;

    private GameDataNarrator(LauncherVoice voice, string[] order)
    {
        this.voice = voice;
        this.left = new StepsLeft(order);
        this.total = order.Length;
    }

    /// <summary>Opens PRISM from the plugin folder and says the opening line; silent (logged) when PRISM is not there.</summary>
    /// <param name="order">The steps in the order they run, so a silent spell can say which one works.</param>
    public static GameDataNarrator Start(string pluginFolder, string[] order, StartupPhrases.Phrase opening)
    {
        var narrator = new GameDataNarrator(new LauncherVoice(pluginFolder), order);
        var now = DateTime.UtcNow;
        narrator.pacer.Start(now);
        narrator.silence.Start(0, now);
        narrator.voice.Say(opening, interrupt: true);
        return narrator;
    }

    /// <param name="name">Which step: several run at once, so the count alone does not tell what is still working.</param>
    public void StepDone(string name)
    {
        this.left.Done(name);
        Interlocked.Increment(ref this.done);
    }

    /// <summary>A step kept its earlier data: the closing line says how many did, so "ready" is not said of a failed update.</summary>
    public void StepFailed() => Interlocked.Increment(ref this.failed);

    /// <summary>Called while waiting: says the progress when a full interval has passed since the last line, or that a step still works when the count stays put.</summary>
    public void Poll()
    {
        var count = Volatile.Read(ref this.done);
        var now = DateTime.UtcNow;
        if (this.pacer.Due(count, now))
        {
            this.voice.Say(StartupPhrases.Progress, false, count, this.total);
        }

        if (this.silence.Due(count, now) is { } minutes && this.left.First is { } step)
        {
            this.voice.Say(StartupPhrases.StepSilent, false, step, minutes);
        }
    }

    public void Dispose()
    {
        var kept = Volatile.Read(ref this.failed);
        if (kept > 0)
        {
            this.voice.Say(StartupPhrases.Partial, false, kept, this.total);
        }
        else
        {
            this.voice.Say(StartupPhrases.Ready);
        }

        this.voice.Dispose(FinalLineHoldMilliseconds);
    }
}
