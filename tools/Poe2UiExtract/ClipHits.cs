using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Where a clip's blow was read from (docs/research/dodge-timing.md, "Hit times from the game files" and "Untimed boss attacks").</summary>
internal enum HitSource
{
    Contact,
    DamagePattern,
    BakedContact,
    Impact,
    Landing,
    SoleEvent,
}

/// <summary>One clip's named events and damage key frames in ms from its start, a view's taken from its source (<see cref="ClipView"/>).</summary>
internal sealed record ClipTimes(IReadOnlyList<ClipEvent> Events, IReadOnlyList<int> KeyFrames, IReadOnlyList<int> Baked, int Length, bool HasEvents, bool Viewed);

/// <summary>
///     A clip's blow from its .ao and .amd: the "contact", else the first damage key frame, else the baked contact, else the "impact",
///     else a leap's landing ("hit_ground"), else the clip's one moment of named events, rig events aside: the only place the AI
///     can set its blow off (docs/research/dodge-timing.md, "Untimed boss attacks").
/// </summary>
internal static class ClipHits
{
    /// <summary>The rig event of a leap's landing, beside "leave_ground" at its take-off.</summary>
    public const string LandingEvent = "hit_ground";

    /// <summary>
    ///     Named events closer than this are one moment (the Quadrillas' "rect_slam" and "sunder" 5 ms apart); the AI's separate
    ///     hooks in one clip lie further apart (docs/research/dodge-timing.md, "Untimed boss attacks").
    /// </summary>
    public const int OneMomentMs = 50;

    /// <summary>Events every rig carries that set off nothing: steps, root motion, sound, the turn towards the target, the take-off.</summary>
    private static readonly HashSet<string> RigEvents = new(StringComparer.Ordinal)
    {
        "audio", "start_target_update", "tutorial_pause", "leave_ground", "pick_end",
    };

    private static readonly string[] RigPrefixes = { "footstep", "move" };

    private const string StepSuffix = "_step";

    /// <summary>The clip's blow; a stage a later stage of its cast follows takes no sole event (its hand-off, not a blow: <see cref="AnimationActions.Leads"/>).</summary>
    public static (int Ms, HitSource Source)? Of(ClipTimes times, bool lead = false)
    {
        int? First(Func<string, bool> named) => times.Events.Where(e => named(e.Name)).Select(e => (int?)e.Ms).FirstOrDefault();
        if (First(name => name == MonsterAnimationFiles.ContactEvent) is { } contact)
        {
            return (contact, HitSource.Contact);
        }

        if (times.KeyFrames.Count > 0)
        {
            return (times.KeyFrames[0], HitSource.DamagePattern);
        }

        if (times.Baked.Count > 0)
        {
            return (times.Baked[0], HitSource.BakedContact);
        }

        if (First(MonsterAnimationFiles.IsImpact) is { } impact)
        {
            return (impact, HitSource.Impact);
        }

        if (First(name => name == LandingEvent) is { } landing)
        {
            return (landing, HitSource.Landing);
        }

        var cues = times.Events.Where(e => !IsRig(e.Name)).ToList();
        return !lead && cues.Count > 0 && cues[^1].Ms - cues[0].Ms < OneMomentMs ? (cues[0].Ms, HitSource.SoleEvent) : null;
    }

    /// <summary>Whether an event is one every rig carries, which sets off nothing.</summary>
    public static bool IsRig(string name) =>
        RigEvents.Contains(name) || RigPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)) || name.EndsWith(StepSuffix, StringComparison.Ordinal);

    /// <summary>A clip's marks; one the .amd lacks that is a view of another takes its source's, cut to its span, of each kind it does not name itself.</summary>
    public static ClipTimes TimesOf(AnimatedObject animated, IReadOnlyDictionary<string, AmdClip> clips, string clip, int depth = 0)
    {
        var data = clips.GetValueOrDefault(clip);
        var length = data?.Length ?? 0;
        var frames = length > 0 && animated.MeleeKeyFrame.TryGetValue(clip, out var fractions)
            ? fractions.Select(fraction => (int)Math.Round(fraction * length)).ToList()
            : new List<int>();
        var own = new ClipTimes(animated.Events.GetValueOrDefault(clip) ?? new List<ClipEvent>(), frames,
            data?.Contact is { } baked ? new[] { baked } : Array.Empty<int>(), length, animated.EventClips.Contains(clip), false);
        if (data != null || !animated.Views.TryGetValue(clip, out var view) || depth >= MonsterAnimationFiles.MaxAliasDepth)
        {
            return own;
        }

        var source = TimesOf(animated, clips, view.Source, depth + 1);
        List<int> Cut(IEnumerable<int> ms) => ms.Select(time => view.Map(time)).OfType<int>().ToList();
        var events = !view.KeepsNamedEvents ? own.Events
            : own.Events.Concat(source.Events.Where(e => own.Events.All(mine => mine.Name != e.Name))
                    .Select(e => view.Map(e.Ms) is { } ms ? new ClipEvent(e.Name, ms) : (ClipEvent?)null).OfType<ClipEvent>())
                .OrderBy(e => e.Ms).ToList();
        var viewed = new ClipTimes(events, own.KeyFrames.Count > 0 ? own.KeyFrames : Cut(source.KeyFrames), own.Baked.Count > 0 ? own.Baked : Cut(source.Baked),
            view.Length(source.Length), own.HasEvents || (view.KeepsNamedEvents && source.HasEvents), false);
        return viewed with { Viewed = Of(own) == null && Of(viewed) != null };
    }
}
