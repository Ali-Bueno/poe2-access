using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
///     The bank's sample for a drop event whose name it does not carry letter for letter: the bank says a piece's words in
///     another form ("WoodenStaff_Drop" is "WoodStaff_Drop_01", "Rune_Drop" "Item_Runes_Drop_01") or under the event's
///     own folders ("Expedition/ArcaneFlux_Drop" is "Item_Expedition_ArcaneFlux_Drop_01"). Pure, for the tests. Every wooden
///     staff and quarterstaff lay silent without it (the owner, 2026-12-15).
/// </summary>
internal static partial class DropSampleWords
{
    /// <summary>An event's name: its file without the folders and the sound suffixes.</summary>
    internal static string EventName(string path) => EventSuffix().Replace(Path.GetFileName(path.Replace("event:/", string.Empty)), string.Empty);

    /// <summary>
    ///     The sample that ends with the event's words and says before them only "Item" or a folder of the event; of several
    ///     the one that adds least, and none when two add as little, or when the event is named "Drop" alone.
    /// </summary>
    /// <param name="firstSamples">The bank's first takes, named "..._01".</param>
    internal static string? For(string eventPath, IEnumerable<string> firstSamples)
    {
        var wanted = Words(EventName(eventPath));
        if (wanted.Count < 2)
        {
            return null;
        }

        var folders = Path.GetDirectoryName(eventPath.Replace("event:/", string.Empty))?.Split('/', '\\').SelectMany(Words).Append("item").ToHashSet() ?? new HashSet<string>();
        var fits = firstSamples.Select(sample => (Sample: sample, Words: Words(sample[..^3])))
            .Where(fit => fit.Words.Count >= wanted.Count && fit.Words.Skip(fit.Words.Count - wanted.Count).SequenceEqual(wanted) &&
                          fit.Words.Take(fit.Words.Count - wanted.Count).All(folders.Contains))
            .OrderBy(fit => fit.Words.Count).Take(2).ToList();
        return fits.Count == 1 || (fits.Count == 2 && fits[0].Words.Count < fits[1].Words.Count) ? fits[0].Sample : null;
    }

    /// <summary>A name's words, lower case and in one form: no plural, "wooden" as "wood".</summary>
    private static List<string> Words(string name) =>
        WordPattern().Matches(name).Select(word => word.Value.ToLowerInvariant())
            .Select(word => word == "wooden" ? "wood" : word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word)
            .ToList();

    [GeneratedRegex(@"\.(once\.)?ogg(2d)?(SG)?$|SG$")]
    private static partial Regex EventSuffix();

    [GeneratedRegex(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+")]
    private static partial Regex WordPattern();
}
