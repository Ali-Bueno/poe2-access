using System;
using System.IO;
using System.Linq;

/// <summary>
///     `drill` command: runs steps on the game's own files with every table's rows lengthened by N bytes in memory, as a patch
///     that adds columns at the end would, and prints which steps still succeed (docs/compatibility.md, "The drill").
/// </summary>
internal static class Drill
{
    private static readonly string[] Steps = { "action-types", "shrines", "spectres", "passive-tree", "trial-data", "game-ids", "game-keys", "game-names", "buff-names", "gems" };

    public static int Run(string gameDir, int extra)
    {
        var folder = Path.Combine(Path.GetTempPath(), "poe2-drill-" + Environment.ProcessId);
        Directory.CreateDirectory(folder);
        DatTable.Alter = (path, bytes) => path.EndsWith(".datc64", StringComparison.OrdinalIgnoreCase) ? Lengthen(bytes, extra) : bytes;
        try
        {
            Say.Out.WriteLine($"drill: every table's rows {extra} bytes longer");
            return Batch.Run(gameDir, Steps.SelectMany(step => new[] { step, Path.Combine(folder, step + ".out") }).ToArray());
        }
        finally
        {
            DatTable.Alter = null;
            Directory.Delete(folder, true);
        }
    }

    /// <summary>The same table with <paramref name="extra"/> zero bytes at the end of every row; the variable section follows unchanged.</summary>
    internal static byte[] Lengthen(byte[] data, int extra)
    {
        var rows = BitConverter.ToInt32(data, 0);
        var marker = data.AsSpan(4).IndexOf(new byte[] { 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB, 0xBB });
        if (rows <= 0 || marker <= 0 || marker % rows != 0)
        {
            return data;
        }

        var size = marker / rows;
        var longer = new byte[data.Length + (rows * extra)];
        BitConverter.GetBytes(rows).CopyTo(longer, 0);
        for (var row = 0; row < rows; row++)
        {
            Array.Copy(data, 4 + (row * size), longer, 4 + (row * (size + extra)), size);
        }

        Array.Copy(data, 4 + marker, longer, 4 + (rows * (size + extra)), data.Length - 4 - marker);
        return longer;
    }
}
