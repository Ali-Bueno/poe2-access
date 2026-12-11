using System;
using System.Collections.Generic;
using System.Linq;
using Poe2Accessibility.Services;

/// <summary>
///     What a cue plays when its bank or sample is gone: another take of the same sample, then the closest sample of the closest
///     bank by name, then a cue already extracted. Deterministic (ties by ordinal name) and pure; a patch must not silence a
///     cue or fail the step (docs/compatibility.md, "A sound the game took away").
/// </summary>
internal static class SoundFallback
{
    /// <summary>Where a missing cue's sound comes from instead.</summary>
    internal sealed record Choice(string Bank, string Sample, string Why);

    /// <summary>
    ///     The sample to play for <paramref name="bank"/>/<paramref name="sample"/>; null when no bank has a sample sharing a word.
    ///     <paramref name="samplesOf"/> gives a bank's sample names, null when it cannot be opened.
    /// </summary>
    public static Choice? Choose(string bank, string sample, IReadOnlyCollection<string> banks, Func<string, IReadOnlyList<string>?> samplesOf)
    {
        var wanted = SampleWords(sample);
        if (banks.Contains(bank, StringComparer.OrdinalIgnoreCase) && samplesOf(bank) is { } own && Closest(sample, wanted, own, takesOnly: true) is { } take)
        {
            return new Choice(bank, take, "another take of the bank");
        }

        var bankWords = BankWords(bank);
        foreach (var other in banks.Where(name => !name.Equals(bank, StringComparison.OrdinalIgnoreCase))
                     .Select(name => (Name: name, Shared: Shared(bankWords, BankWords(name)))).Where(item => item.Shared > 0)
                     .OrderByDescending(item => item.Shared).ThenBy(item => item.Name, StringComparer.Ordinal).Take(MostBanks))
        {
            if (samplesOf(other.Name) is { } samples && Closest(sample, wanted, samples, takesOnly: false) is { } near)
            {
                return new Choice(other.Name, near, $"the bank {other.Name}, named like {bank}");
            }
        }

        return null;
    }

    /// <summary>How many banks are tried, best name first: each is opened to read its samples.</summary>
    private const int MostBanks = 6;

    /// <summary>The cue already extracted that stands in for <paramref name="cue"/>: its folder, its name without a number, then the most words in common.</summary>
    public static string? Sibling(string cue, IEnumerable<string> extracted)
    {
        var names = extracted.Where(name => name != cue).Order(StringComparer.Ordinal).ToList();
        var folder = cue.Contains('/') ? cue[..cue.IndexOf('/')] : null;
        var stem = Stem(cue);
        return names.FirstOrDefault(name => Stem(name) == stem)
               ?? (folder is null ? null : names.FirstOrDefault(name => name.StartsWith(folder + "/", StringComparison.Ordinal)))
               ?? names.Select(name => (Name: name, Shared: Shared(NamedKinds.Words(cue), NamedKinds.Words(name)))).Where(item => item.Shared > 0)
                   .OrderByDescending(item => item.Shared).Select(item => item.Name).FirstOrDefault();
    }

    private static string Stem(string name) => name.TrimEnd("0123456789_".ToCharArray());

    /// <summary>The sample of <paramref name="samples"/> nearest the wanted one; only takes (the same words but for a number) when <paramref name="takesOnly"/>.</summary>
    private static string? Closest(string sample, IReadOnlyList<string> wanted, IReadOnlyList<string> samples, bool takesOnly)
    {
        var scored = samples.Where(name => !name.Equals(sample, StringComparison.OrdinalIgnoreCase))
            .Select(name => (Name: name, Words: SampleWords(name)))
            .Select(item => (item.Name, Shared: Shared(wanted, item.Words), Extra: item.Words.Count))
            .Where(item => item.Shared > 0 && (!takesOnly || (item.Shared == wanted.Count && item.Extra == wanted.Count)));
        return scored.OrderByDescending(item => item.Shared).ThenBy(item => item.Extra).ThenBy(item => item.Name, StringComparer.Ordinal).Select(item => item.Name).FirstOrDefault();
    }

    private static int Shared(IReadOnlyList<string> a, IReadOnlyList<string> b) => a.Count(word => b.Any(other => Same(word, other)));

    private static bool Same(string a, string b) => a == b || (Math.Min(a.Length, b.Length) >= 5 && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal)));

    /// <summary>The words of a sample's name without its numbers (take numbers, zero-padded counters).</summary>
    private static List<string> SampleWords(string name) => NamedKinds.Words(name).Where(word => !word.All(char.IsDigit)).ToList();

    /// <summary>The words of a bank's name without versions, counters and one-letter prefixes ("Waypoint4.0", "Breakables_01", "G4_2_2_StatueBreak").</summary>
    private static List<string> BankWords(string name) => SampleWords(name).Where(word => word.Length >= MinBankWord).ToList();

    /// <summary>A shorter piece of a bank's name (the "G" of "G4_2_2") names no material or object.</summary>
    private const int MinBankWord = 3;
}
