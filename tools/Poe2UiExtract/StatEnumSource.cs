using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
///     The text of the host's GameStats enum (host/GameReader/RemoteEnums/GameStats.cs) from the Id of every Stats row, in
///     row order: a stat's key in memory is its row plus one. An Id is made a C# name by GameHelper's old rule ('+' to
///     "positive_", '%' to "percentage", '-' to "negative_"), so a name in the code still reads as the game's Id and
///     <c>nameof</c> looks it up in catalog/game-ids.txt. An Id the rule cannot make a name of stops the file, never renamed. Pure.
/// </summary>
internal static partial class StatEnumSource
{
    /// <summary>Where the file goes, from the repository's root.</summary>
    public const string DefaultPath = @"host\GameReader\RemoteEnums\GameStats.cs";

    // The words C# reserves (contextual ones are names): an Id that is one would need an '@' the game's Id lacks.
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
        "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
        "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long",
        "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
        "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct", "switch",
        "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void",
        "volatile", "while",
    };

    /// <summary>The C# name of a Stats Id by GameHelper's rule; null when the result is not one (a blank, a leading digit, another sign, a keyword).</summary>
    public static string? Name(string id)
    {
        var name = id.Replace("+", "positive_", StringComparison.Ordinal).Replace("%", "percentage", StringComparison.Ordinal)
            .Replace("-", "negative_", StringComparison.Ordinal);
        return Identifier().IsMatch(name) && !Keywords.Contains(name) ? name : null;
    }

    /// <summary>The file for the Ids in row order, or why there is none: the first Id with no name, or two Ids with one name.</summary>
    public static (string? Text, string? Problem) Write(IReadOnlyList<string> ids)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var text = new StringBuilder();
        text.AppendLine("namespace GameReader.RemoteEnums");
        text.AppendLine("{");
        text.AppendLine("    /// <summary>");
        text.AppendLine("    ///     Every stat of the game's Stats table, by its Id: a stat's key in memory is its row plus one. Made by");
        text.AppendLine("    ///     `tools/Poe2UiExtract game-stats` from the game's own files; rerun it after a patch that adds or removes Stats rows,");
        text.AppendLine("    ///     never edit it by hand. In an Id '+' is written \"positive_\", '%' \"percentage\" and '-' \"negative_\".");
        text.AppendLine("    ///     The plugin looks the stats it reads up by name in catalog/game-ids.txt, and this enum stands in only without it.");
        text.AppendLine("    /// </summary>");
        text.AppendLine("    public enum GameStats");
        text.AppendLine("    {");
        text.AppendLine("#pragma warning disable CS1591, SA1602");
        for (var row = 0; row < ids.Count; row++)
        {
            if (Name(ids[row]) is not { } name)
            {
                return (null, $"Stats row {row} '{ids[row]}' makes no C# name");
            }

            if (seen.TryGetValue(name, out var first))
            {
                return (null, $"Stats rows {first} '{ids[first]}' and {row} '{ids[row]}' make the same name {name}");
            }

            seen[name] = row;
            text.AppendLine($"        {name} = {row} + 1,");
        }

        text.AppendLine("#pragma warning restore CS1591, SA1602");
        text.AppendLine("    }");
        text.AppendLine("}");
        return (text.ToString(), null);
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex Identifier();
}
