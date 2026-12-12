using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
///     `place-marks` command: the campaign places the game marks on the minimap itself, { area folder ("1_11"): [what the mark's
///     lit and spent icons share] }. A mark is an .ot built on SecretRoomMinimapIcon (or its copies 2 to 5) with an icon; it
///     is the area's when one of the area's rooms (.arm) places it, so a file no room uses is left out. Read-only on the game.
/// </summary>
internal static class PlaceMarkExtractor
{
    private static readonly Regex Base = new("extends\\s+\"Metadata/MiscellaneousObjects/SecretRoomMinimapIcon\\d*\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Icon = new("icon\\s*=\\s*\"(\\w+?)(?:Active)?\"", RegexOptions.Compiled);
    private static readonly Regex Area = new("/gallows/act\\d+/([^/]+)/", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Placed = new("\"(Metadata/[^\"]*MinimapIcon[^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static int Run(LibBundle3.Index index, string outFile)
    {
        var marks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in index.Files.Values.Where(file => file.Path is { } path && path.EndsWith(".ot", StringComparison.OrdinalIgnoreCase) && path.Contains("minimapicon", StringComparison.OrdinalIgnoreCase)))
        {
            var text = file.ReadText();
            if (Base.IsMatch(text) && Icon.Match(text) is { Success: true } icon)
            {
                marks[file.Path[..^".ot".Length]] = icon.Groups[1].Value;
            }
        }

        var areas = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var room in index.Files.Values.Where(file => file.Path is { } path && path.EndsWith(".arm", StringComparison.OrdinalIgnoreCase) && Area.IsMatch(path)))
        {
            foreach (Match placed in Placed.Matches(room.ReadText()))
            {
                if (marks.TryGetValue(placed.Groups[1].Value, out var key))
                {
                    var area = Area.Match(room.Path).Groups[1].Value;
                    (areas.TryGetValue(area, out var keys) ? keys : areas[area] = new SortedSet<string>(StringComparer.Ordinal)).Add(key);
                }
            }
        }

        if (areas.Count == 0)
        {
            Say.Out.WriteLine("No room places a mark: place-marks left as it was.");
            return 1;
        }

        var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        File.WriteAllText(outFile, JsonSerializer.Serialize(areas, options).Replace("\r\n", "\n") + "\n", new UTF8Encoding(false));
        Say.Out.WriteLine($"{areas.Sum(area => area.Value.Count)} marks in {areas.Count} areas, of {marks.Count} files -> {outFile}");
        return 0;
    }
}
