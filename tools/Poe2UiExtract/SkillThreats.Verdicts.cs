using System.Collections.Generic;
using System.Linq;

/// <summary>The verdicts <see cref="SkillThreats"/> gives a skill and their tokens in hit-times.txt; pure, so the tests build it alone.</summary>
internal sealed partial class SkillThreats
{
    public enum Verdict
    {
        Melee,
        Ranged,
        Calm,
        Mute,
    }

    public const string MeleeToken = "melee";
    public const string RangedToken = "ranged";
    public const string CalmToken = "calm";

    /// <summary>Carried between an action's skills only: a mute skill keeps a calm one from deciding, and is never written.</summary>
    public const string MuteToken = "mute";

    /// <summary>The verdict of an action its skills play together: a hit from afar wins, then a blow, then calm; mute only when every skill is.</summary>
    public static Verdict Combine(IEnumerable<Verdict> verdicts)
    {
        var all = verdicts.ToList();
        return all.Contains(Verdict.Ranged) ? Verdict.Ranged
            : all.Contains(Verdict.Melee) ? Verdict.Melee
            : all.Count > 0 && all.All(verdict => verdict == Verdict.Calm) ? Verdict.Calm
            : Verdict.Mute;
    }

    /// <summary>The flag token written to hit-times.txt; null for a mute action.</summary>
    public static string? Token(Verdict verdict) => verdict == Verdict.Mute ? null : Name(verdict);

    /// <summary>Every verdict's token, the mute one included, for carrying between skills.</summary>
    public static string Name(Verdict verdict) => verdict switch
    {
        Verdict.Melee => MeleeToken,
        Verdict.Ranged => RangedToken,
        Verdict.Calm => CalmToken,
        _ => MuteToken,
    };

    /// <summary>The verdict a token stands for.</summary>
    public static Verdict Parse(string token) => token switch
    {
        MeleeToken => Verdict.Melee,
        RangedToken => Verdict.Ranged,
        CalmToken => Verdict.Calm,
        _ => Verdict.Mute,
    };
}
