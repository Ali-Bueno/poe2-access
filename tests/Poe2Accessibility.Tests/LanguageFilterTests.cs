namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Poe2Accessibility.Services;

    /// <summary>Catalogs keep only the languages in use, and are read again when the language changes.</summary>
    public static class LanguageFilterTests
    {
        private const string Table = "{ \"de\": { \"a\": \"Eins\" }, \"en\": { \"a\": \"One\" }, \"es\": { \"a\": \"Uno\" }, \"th\": { \"a\": \"Nueng\" } }";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(OnlyTheKeptLanguagesStay), OnlyTheKeptLanguagesStay),
            (nameof(EnglishAndTheGameLanguageStayAlongTheMods), EnglishAndTheGameLanguageStayAlongTheMods),
            (nameof(AFieldNamedLikeALanguageStays), AFieldNamedLikeALanguageStays),
            (nameof(NestedTablesAndFirstAndLastPlacesAreCut), NestedTablesAndFirstAndLastPlacesAreCut),
            (nameof(AFileWithAByteOrderMarkIsRead), AFileWithAByteOrderMarkIsRead),
            (nameof(ACatalogIsReadAgainWhenTheLanguageChanges), ACatalogIsReadAgainWhenTheLanguageChanges),
            (nameof(RunCellsTellEachCellOfItsRuns), RunCellsTellEachCellOfItsRuns),
        };

        private static Dictionary<string, Dictionary<string, string>> Parse(byte[] json) =>
            JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json)!;

        private static string Languages(string json) => string.Join(",", Parse(Encoding.UTF8.GetBytes(json)).Keys.OrderBy(key => key, StringComparer.Ordinal));

        private static void OnlyTheKeptLanguagesStay() =>
            Check.Expect("en,es", string.Join(",", Parse(LanguageFilter.Keep(Encoding.UTF8.GetBytes(Table), new[] { "es", "en" })).Keys.OrderBy(key => key, StringComparer.Ordinal)), "languages kept");

        private static void EnglishAndTheGameLanguageStayAlongTheMods()
        {
            var kept = Parse(LanguageFilter.Keep(Encoding.UTF8.GetBytes(Table), new[] { "th", "en", "de" }));
            Check.Expect("de,en,th", string.Join(",", kept.Keys.OrderBy(key => key, StringComparer.Ordinal)), "languages kept");
            Check.Expect("Nueng", kept["th"]["a"], "text of a kept language");
        }

        private static void AFieldNamedLikeALanguageStays()
        {
            const string bases = "{ \"bases\": { \"x\": { \"class\": \"Boots\", \"es\": 40 } }, \"names\": { \"en\": { \"x\": \"Boots\" }, \"de\": { \"x\": \"Stiefel\" } } }";
            var text = Encoding.UTF8.GetString(LanguageFilter.Keep(Encoding.UTF8.GetBytes(bases), new[] { "en" }));
            Check.Expect(true, text.Contains("\"es\": 40", StringComparison.Ordinal), "an id read as a language stays");
            Check.Expect(false, text.Contains("Stiefel", StringComparison.Ordinal), "the other language of the table goes");
        }

        private static void NestedTablesAndFirstAndLastPlacesAreCut()
        {
            const string nested = "{\"texts\":[{\"stats\":\"a b\",\"texts\":{\"de\":[\"x\"],\"en\":[\"y\"],\"ja\":[\"z\"]}},{\"texts\":{\"ja\":[\"q\"],\"en\":[\"r\"]}}],\"names\":{\"de\":{\"k\":\"v\"},\"en\":{\"k\":\"w\"}}}";
            using var document = JsonDocument.Parse(LanguageFilter.Keep(Encoding.UTF8.GetBytes(nested), new[] { "ja", "en" }));
            var blocks = document.RootElement.GetProperty("texts").EnumerateArray().ToList();
            Check.Expect("en,ja", string.Join(",", blocks[0].GetProperty("texts").EnumerateObject().Select(property => property.Name)), "first block");
            Check.Expect("en,ja", string.Join(",", blocks[1].GetProperty("texts").EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal)), "second block");
            Check.Expect("en", string.Join(",", document.RootElement.GetProperty("names").EnumerateObject().Select(property => property.Name)), "names");
        }

        private static void AFileWithAByteOrderMarkIsRead()
        {
            var file = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(file, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Table)).ToArray());
                Check.Expect("en", Languages(Localization.ReadKept(file)), "languages read under English");
            }
            finally
            {
                File.Delete(file);
            }
        }

        private static void ACatalogIsReadAgainWhenTheLanguageChanges()
        {
            var file = Path.GetTempFileName();
            var seen = new List<string>();
            try
            {
                File.WriteAllText(file, Table);
                Localization.Detect("es");
                Localization.Reloadable(file, () => seen.Add(Languages(Localization.ReadKept(file))));
                Localization.Detect("es");
                Check.Expect(0, seen.Count, "reads when the language stays");
                Localization.Detect("de");
                Check.Expect(1, seen.Count, "reads when the language changes");
                Check.Expect(true, seen[0].Contains("de", StringComparison.Ordinal) && seen[0].Contains("en", StringComparison.Ordinal) && !seen[0].Contains("th", StringComparison.Ordinal), "the new language is the one kept");
            }
            finally
            {
                Localization.Reloadable(file, () => { });
                Localization.Detect("en");
                File.Delete(file);
            }
        }

        private static void RunCellsTellEachCellOfItsRuns()
        {
            var cells = new RunCells(new[] { 2, 5, 3, 7, 3, 1, 0, 8, 4, 9, 2, 6 });
            Check.Expect(5, cells.Count, "cell count");
            Check.Expect("5,2,7", string.Join(",", cells[0].X, cells[0].Y, cells[0].Class), "first cell");
            Check.Expect("7,2,7", string.Join(",", cells[2].X, cells[2].Y, cells[2].Class), "last cell of the first run");
            Check.Expect("9,4,6", string.Join(",", cells[3].X, cells[3].Y, cells[3].Class), "past an empty run");
            Check.Expect("10,4,6", string.Join(",", cells.Last().X, cells.Last().Y, cells.Last().Class), "last cell");
            Check.Expect(5, cells.Select((cell, at) => cells[at] == cell ? 1 : 0).Sum(), "indexer and enumerator agree");
        }
    }
}
