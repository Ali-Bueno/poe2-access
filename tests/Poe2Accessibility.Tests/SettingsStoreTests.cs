namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Converters;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>A player's settings outlive a value that no longer reads, a broken file and a stop mid-write.</summary>
    public static class SettingsStoreTests
    {
        public enum Sound
        {
            Growl,
            Footsteps,
        }

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AValueThatNoLongerReadsKeepsItsDefaultAndTheRest), AValueThatNoLongerReadsKeepsItsDefaultAndTheRest),
            (nameof(ABrokenFileIsKeptAsideAndNotWrittenOver), ABrokenFileIsKeptAsideAndNotWrittenOver),
            (nameof(ASaveLeavesNoTemporaryFile), ASaveLeavesNoTemporaryFile),
        };

        private static void AValueThatNoLongerReadsKeepsItsDefaultAndTheRest()
        {
            var read = SettingsStore<Sample>.Parse(
                "{ \"Volume\": 3, \"Set\": \"Bells\", \"Radar\": false, \"Count\": \"many\", \"Gone\": 1 }", out var skipped);
            Equal(3, read!.Volume, "a good number before the bad value");
            Equal(Sound.Footsteps, read.Set, "a sound set this version does not know keeps the default");
            Equal(false, read.Radar, "a good value after the bad one");
            Equal(7, read.Count, "a word where a number was keeps the default");
            Equal("Set,Count", string.Join(",", skipped), "the values that did not read");
        }

        private static void ABrokenFileIsKeptAsideAndNotWrittenOver()
        {
            WithFile("{ \"Volume\": 3, \"Radar\": fal", (file, store) =>
            {
                var loaded = store.Load(new Sample());
                Equal(9, loaded.Volume, "the defaults run");
                Equal(true, File.Exists(file + ".unreadable"), "a copy aside");
                store.Save(loaded);
                Equal("{ \"Volume\": 3, \"Radar\": fal", File.ReadAllText(file), "the player's file is not written over by the defaults");
                loaded.Volume = 4;
                store.Save(loaded);
                Equal(4, JsonConvert.DeserializeObject<Sample>(File.ReadAllText(file))!.Volume, "a real change is saved");
            });
        }

        private static void ASaveLeavesNoTemporaryFile()
        {
            WithFile("{ \"Volume\": 3 }", (file, store) =>
            {
                var loaded = store.Load(new Sample());
                loaded.Radar = false;
                store.Save(loaded);
                Equal(false, File.Exists(file + ".tmp"), "the temporary file moved into place");
                Equal(3, JsonConvert.DeserializeObject<Sample>(File.ReadAllText(file))!.Volume, "the saved file");
            });
        }

        private static void WithFile(string text, Action<string, SettingsStore<Sample>> test)
        {
            var folder = Path.Join(Path.GetTempPath(), "poe2access-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var file = Path.Join(folder, "settings.txt");
            File.WriteAllText(file, text);
            try
            {
                test(file, new SettingsStore<Sample>(file, new PluginLog(folder, false)));
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        public sealed class Sample
        {
            public int Volume = 9;

            [JsonConverter(typeof(StringEnumConverter))]
            public Sound Set = Sound.Footsteps;

            public bool Radar = true;

            public int Count = 7;
        }
    }
}
