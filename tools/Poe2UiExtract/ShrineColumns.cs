using System;
using System.Linq;

/// <summary>Find the shrine columns from ordinary rows that still exist, including when all lesser rows have gone.</summary>
internal sealed record ShrineColumns(int Id, int Template, int? Lesser, int Seconds, int Description, int Name, int TemplateBuff, int[] OrdinaryRows)
{
    // Measured on 0.5.5f and Steam 27643583 with dat-kinds and dat-keys. Search from these positions.
    private const int BuffTemplateOffset = 0xD;
    private const int LesserOffset = 0x80;
    private const int SecondsOffset = 0x59;
    private const int DescriptionOffset = 0x81;
    private const int NameOffset = 0x91;
    private const int TemplateBuffOffset = 0x8;
    // 0.5.5f and 1.0 ordinary rows last 45 seconds. Use that check only if there is no contrasting group.
    private const int OrdinarySeconds = 45;
    private const int MaxSeconds = 600;

    // These ordinary shrines use the same stem in Shrines, BuffDefinitions and both ClientStrings keys.
    private static readonly string[] Stems = { "Fire", "Lightning", "Cold", "Gloom", "Acceleration" };

    public static ShrineColumns? Find(DatTable shrines, DatTable templates, DatTable buffs, DatTable strings, DatColumnSearch search)
    {
        var rows = Enumerable.Range(0, shrines.RowCount).ToArray();
        var id = search.Find(shrines, "Shrines.Id", DatColumnSearch.IdColumn, offset =>
            DatColumnSearch.IsIdColumn(shrines, offset) && rows.Any(row =>
                Stems.Any(stem => shrines.StringOrNull(row, offset) == stem + "Shrine")));
        if (id < 0)
        {
            return null;
        }

        var ids = rows.Select(row => shrines.String(row, id)).ToArray();
        var known = Stems.Select(stem => (Row: Array.IndexOf(ids, stem + "Shrine"), Stem: stem, Buff: $"shrine_{stem.ToLowerInvariant()}_2"))
            .Where(entry => entry.Row >= 0).ToArray();
        var ordinary = known.Select(entry => entry.Row).ToArray();

        // The other BuffTemplates key is for monsters. Check the entire chain to the player's buff on each surviving row.
        var template = search.Find(shrines, "Shrines.Player_ShrineBuffsKey", BuffTemplateOffset, offset =>
            DatColumnSearch.IsKey(shrines, offset, templates.RowCount, wide: true) && known.All(entry =>
                DatAnchors.IdOf(templates, shrines.Key(entry.Row, offset))?.Trim() == entry.Buff + "_player"));
        if (template < 0)
        {
            return null;
        }

        var templateBuff = search.Find(templates, "BuffTemplates.BuffDefinitions", TemplateBuffOffset, offset =>
            DatColumnSearch.IsKey(templates, offset, buffs.RowCount, wide: true) && known.All(entry =>
                DatAnchors.IdOf(buffs, templates.Key((int)shrines.Key(entry.Row, template), offset)) == entry.Buff));
        int Text(string field, int measured, string suffix) => search.Find(shrines, field, measured, offset =>
            DatColumnSearch.IsKey(shrines, offset, strings.RowCount, wide: true) && known.All(entry =>
                DatAnchors.IdOf(strings, shrines.Key(entry.Row, offset)) == $"Shrine{entry.Stem}{suffix}"));

        var description = Text("Shrines.Description", DescriptionOffset, "Activation");
        var name = Text("Shrines.Name", NameOffset, "Name");
        var lesserRows = ids.Select(value => value.EndsWith("Lesser", StringComparison.Ordinal)).ToArray();
        // With no lesser rows a zero byte is indistinguishable from padding. No flag is needed in that case.
        int? lesser = lesserRows.Any(value => value)
            ? search.Find(shrines, "Shrines.IsLesserShrine", LesserOffset, offset =>
                rows.All(row => shrines.Byte(row, offset) == (lesserRows[row] ? 1 : 0)))
            : null;

        var unique = rows.Where(row => ids[row].StartsWith("Unique", StringComparison.Ordinal)).ToArray();
        var seconds = search.Find(shrines, "Shrines.Duration", SecondsOffset, offset =>
        {
            if (offset + sizeof(int) > shrines.RowSize)
            {
                return false;
            }

            // Compare the groups instead of assuming one particular shrine's duration survives a balance patch.
            var normal = shrines.Int32(ordinary[0], offset);
            return rows.All(row => shrines.Int32(row, offset) is > 0 and <= MaxSeconds) &&
                   ordinary.All(row => shrines.Int32(row, offset) == normal) &&
                   unique.All(row => shrines.Int32(row, offset) > normal) &&
                   rows.All(row => !lesserRows[row] || shrines.Int32(row, offset) < normal) &&
                   (unique.Length > 0 || lesser.HasValue || normal == OrdinarySeconds);
        });

        return search.AllFound ? new ShrineColumns(id, template, lesser, seconds, description, name, templateBuff, ordinary) : null;
    }
}
