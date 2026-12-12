using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Index = LibBundle3.Index;

/// <summary>
///     `voiced-lines`: the English text of every line a character speaks aloud (NPCTextAudio, NPCTalkDialogueTextAudio, and the
///     player characters' own barks from CharacterTextAudio), so the plugin can tell a voiced line in the chat from a line a
///     player typed. One distinct cleaned text per line, sorted. Each column is found by what it holds near where it was measured.
/// </summary>
internal static class VoicedLinesExtractor
{
    // Measured offsets (dat-strings 2026-12-12): NPCTextAudio 0x8F rows (text +0x18, shared with boss-mechanics), CharacterTextAudio 0x28 rows
    // (text +0x8, audio path +0x10), NPCTalkDialogueTextAudio 0x130 rows (text +0x18). The tables have no other audio column
    // for NPCTextAudio and NPCTalkDialogueTextAudio, so all their rows count.
    private const int CharacterTextOffset = 0x8;
    private const int CharacterAudioOffset = 0x10;
    private const int TalkTextOffset = 0x18;

    // Rows the data names, to verify a column by its content.
    private const string KnownCharacterLine = "Marauder3";
    private const string KnownCharacterText = "The dead should remember their place.";
    private const string KnownTalkLine = "HuntressDelwynIntroConvoA";
    private const string KnownTalkText = "You know why I did it";

    private static readonly string[] Header =
    {
        "# Voiced lines: the English text of every line a character speaks aloud (NPCTextAudio, NPCTalkDialogueTextAudio, CharacterTextAudio),",
        "# one distinct cleaned text per line, sorted. Made by `voiced-lines`. The plugin tells a voiced line in the chat from one a player typed.",
    };

    public static int Run(Index index, string outFile)
    {
        if (DatTable.Open(index, "npctextaudio") is not { } npc)
        {
            Say.Out.WriteLine("NPCTextAudio not found: voiced lines left out.");
            return 1;
        }

        var texts = new HashSet<string>(StringComparer.Ordinal);
        var main = new DatColumnSearch();
        var npcText = main.Text(npc, "NPCTextAudio.Text", BossColumns.LineTextOffset, known: (DatColumnSearch.RowOf(npc, BossColumns.KnownLine), text => text == BossColumns.KnownLineText));
        if (!main.Report("voiced-lines"))
        {
            return 1;
        }

        var tables = new List<string> { "NPCTextAudio" };
        Add(texts, npc, npcText);

        if (DatTable.Open(index, "charactertextaudio") is { } characters)
        {
            var search = new DatColumnSearch();
            var text = search.Text(characters, "CharacterTextAudio.Text", CharacterTextOffset, known: (DatColumnSearch.RowOf(characters, KnownCharacterLine), t => t == KnownCharacterText));
            var audio = search.Text(characters, "CharacterTextAudio.Audio", CharacterAudioOffset, t => t.Length == 0 || t.StartsWith("Audio/", StringComparison.Ordinal),
                known: (DatColumnSearch.RowOf(characters, KnownCharacterLine), t => t.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)));
            if (search.Report("voiced-lines"))
            {
                Add(texts, characters, text, audio);
                tables.Add("CharacterTextAudio");
            }
            else
            {
                Say.Out.WriteLine("CharacterTextAudio's columns not found: the player characters' barks left out.");
            }
        }

        if (DatTable.Open(index, "npctalkdialoguetextaudio") is { } talks)
        {
            var search = new DatColumnSearch();
            var text = search.Text(talks, "NPCTalkDialogueTextAudio.Text", TalkTextOffset, known: (DatColumnSearch.RowOf(talks, KnownTalkLine), t => t.StartsWith(KnownTalkText, StringComparison.Ordinal)));
            if (search.Report("voiced-lines"))
            {
                Add(texts, talks, text);
                tables.Add("NPCTalkDialogueTextAudio");
            }
            else
            {
                Say.Out.WriteLine("NPCTalkDialogueTextAudio's text column not found: its lines left out.");
            }
        }

        var lines = texts.OrderBy(text => text, StringComparer.Ordinal).ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile))!);
        File.WriteAllLines(outFile, Header.Concat(lines));
        Say.Out.WriteLine($"Wrote {outFile}: {lines.Count} voiced lines from {string.Join(", ", tables)}.");
        return 0;
    }

    /// <summary>The cleaned text of each row (with an audio file, when the table names one), whitespace collapsed to single spaces.</summary>
    private static void Add(HashSet<string> texts, DatTable table, int textColumn, int audioColumn = -1)
    {
        for (var row = 0; row < table.RowCount; row++)
        {
            if (audioColumn >= 0 && string.IsNullOrEmpty(table.StringOrNull(row, audioColumn)))
            {
                continue;
            }

            if (table.StringOrNull(row, textColumn) is not { } raw)
            {
                continue;
            }

            var clean = string.Join(' ', BossScripts.Clean(raw).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (clean.Length > 0)
            {
                texts.Add(clean);
            }
        }
    }
}
