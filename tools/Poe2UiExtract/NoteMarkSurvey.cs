using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
///     `note-marks` command, a research aid: how far each place of the radar table stands from the game's own marks in the rooms
///     that hold its tile, so a note pinned to the wrong part of a room is found without walking there. A line is the area, the
///     note, the room, the mark's icon and the cells from the note's tile to it (0 on the tile); "no mark" when no room with the
///     tile has one. Tile and room meet by the tile's class (<see cref="RoomFiles"/>), so only tagged and big tiles are told.
/// </summary>
internal static class NoteMarkSurvey
{
    private const int PieceCells = 23;
    private static readonly Regex Spot = new("^(\\d+) (\\d+) .*\"(Metadata/[^\"]*MinimapIcon[^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly Regex Icon = new("icon\\s*=\\s*\"(\\w+)\"", RegexOptions.Compiled);

    public static int Run(LibBundle3.Index index, string catalogDir)
    {
        var files = BundleFiles.ByLowerPath(index);
        var icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rooms = new List<(string Path, RoomFiles.Room Room, List<(int X, int Y, string Mark)> Marks)>();
        foreach (var (path, file) in files.Where(pair => pair.Key.StartsWith("metadata/terrain/", StringComparison.Ordinal) && pair.Key.EndsWith(".arm", StringComparison.Ordinal)))
        {
            var text = file.ReadText().Replace("\r", string.Empty);
            try
            {
                rooms.Add((path, RoomFiles.Parse(text), Spot.Matches(text).Select(spot => (int.Parse(spot.Groups[1].Value), int.Parse(spot.Groups[2].Value), spot.Groups[3].Value)).ToList()));
            }
            catch (Exception ex) when (ex is FormatException or IndexOutOfRangeException or ArgumentOutOfRangeException)
            {
                // a room of an older version, which the rooms command leaves out too
            }
        }

        foreach (var table in new[] { "important_tgt_files.txt", "landmarks.json" })
        {
            foreach (var (area, rows) in JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(Path.Join(catalogDir, table)))!)
            {
                foreach (var (key, label) in rows)
                {
                    var end = key.IndexOf(".tdt", StringComparison.OrdinalIgnoreCase);
                    var tile = (end < 0 ? key : key[..end]).ToLowerInvariant() + ".tdt";
                    if (!files.TryGetValue(tile, out var record) || RoomFiles.Read(record.Read().ToArray())?.Key is not { } tileKey || RoomFiles.Class(tileKey) is not { } cls || !(cls.StartsWith("tag:") || cls.StartsWith("big:")))
                    {
                        Say.Out.WriteLine($"{area}\t{label}\t{Path.GetFileNameWithoutExtension(tile)}\tnot told by its tile");
                        continue;
                    }

                    var folder = "/" + area.TrimStart('G').ToLowerInvariant();
                    var found = new SortedSet<string>(StringComparer.Ordinal);
                    foreach (var (path, room, marks) in rooms.Where(room => IsOfArea(room.Path, folder)))
                    {
                        var cells = RoomFiles.Cells(room).Where(cell => cell.Value == cls).Select(cell => cell.Key).ToList();
                        if (cells.Count == 0)
                        {
                            continue;
                        }

                        foreach (var (x, y, mark) in marks)
                        {
                            var away = cells.Min(cell => Math.Max(Math.Max(cell.X * PieceCells - x, x - ((cell.X + 1) * PieceCells)), Math.Max(Math.Max(cell.Y * PieceCells - y, y - ((cell.Y + 1) * PieceCells)), 0)));
                            found.Add($"{away,4} cells  {IconOf(files, icons, mark)}  ({path.Split('/')[^1]})");
                        }

                        if (marks.Count == 0)
                        {
                            found.Add($"   - no mark  ({path.Split('/')[^1]})");
                        }
                    }

                    Say.Out.WriteLine($"{area}\t{label}\t{Path.GetFileNameWithoutExtension(tile)}\t{cls[..Math.Min(cls.Length, 30)]}\t{(found.Count == 0 ? "no room of the area asks for it" : string.Join("; ", found.Take(4)))}");
                }
            }
        }

        return 0;
    }

    /// <summary>Whether a room lies in an area's folder: "gallows/act1/1_11", one its parts share ("2_5" of 2_5_1), or an interlude's "act4_interlude/part1/p1_4".</summary>
    private static bool IsOfArea(string path, string folder)
    {
        var parts = path.Split('/');
        var own = parts.Length > 5 && parts[2] == "gallows" ? "/" + parts[parts[3].EndsWith("_interlude", StringComparison.Ordinal) ? 5 : 4] : string.Empty;
        return own.Length > 1 && (folder == own || folder.StartsWith(own + "_", StringComparison.Ordinal));
    }

    private static string IconOf(Dictionary<string, LibBundle3.Records.FileRecord> files, Dictionary<string, string> icons, string mark)
    {
        if (!icons.TryGetValue(mark, out var icon))
        {
            icons[mark] = icon = files.TryGetValue(mark.ToLowerInvariant() + ".ot", out var file) && Icon.Match(file.ReadText()) is { Success: true } found ? found.Groups[1].Value : mark.Split('/')[^1];
        }

        return icon;
    }
}
