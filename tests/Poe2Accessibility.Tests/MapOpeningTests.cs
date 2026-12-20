namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;
    using Poe2Accessibility.Services;
    using static Check;
    using static ScreenFixtures;

    /// <summary>
    ///     What an act's map says as it opens, in the words and the order a player chose (2026-12-12, docs/controls.md): the map and
    ///     its act, where they are, what is left and done there, the quest markers, the resources, once the inscription, the buttons.
    /// </summary>
    public static class MapOpeningTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AnAreaSaysWhatIsLeftAndDone), AnAreaSaysWhatIsLeftAndDone),
            (nameof(ATownSkipsWhatItDoesNotHave), ATownSkipsWhatItDoesNotHave),
            (nameof(ResourcesAreReadFromTheMapsOwnLine), ResourcesAreReadFromTheMapsOwnLine),
            (nameof(OnlyTheTitleAndTheActAreSaidAtOnce), OnlyTheTitleAndTheActAreSaidAtOnce),
            (nameof(APlaceTheCursorStartsOnIsStillRead), APlaceTheCursorStartsOnIsStillRead),
            (nameof(TheInscriptionIsSaidOnceASession), TheInscriptionIsSaidOnceASession),
            (nameof(OnceToldTheMapIsReadAsBefore), OnceToldTheMapIsReadAsBefore),
            (nameof(AMapThatIsNoActsIsLeftAlone), AMapThatIsNoActsIsLeftAlone),
            (nameof(AMovedCursorDropsTheRest), AMovedCursorDropsTheRest),
            (nameof(AMapThatTurnsOutToTravelGivesItsTextsBack), AMapThatTurnsOutToTravelGivesItsTextsBack),
            (nameof(TheNarratorKeepsTheButtonsForLast), TheNarratorKeepsTheButtonsForLast),
            (nameof(TheQuestMapsTabOpensTheSameWay), TheQuestMapsTabOpensTheSameWay),
            (nameof(TheAreaYouAreInSaysWhereItLeads), TheAreaYouAreInSaysWhereItLeads),
            (nameof(AnotherPinOfTheSamePlaceIsNoMove), AnotherPinOfTheSamePlaceIsNoMove),
        };

        // In The Venom Crypts the map opens on its underground view and the cursor goes from G3_4 to G3_4_Underground some 150 ms
        // later: taken for a move, the opening line was dropped each time (log, 2026-12-19).
        private static void AnotherPinOfTheSamePlaceIsNoMove()
        {
            var places = new Dictionary<int, IntPtr?> { [1] = (IntPtr)10, [2] = (IntPtr)10, [3] = (IntPtr)20, [4] = null, [5] = null };
            Equal(false, MapOpening.CursorMoved(1, 2, 0, id => places[id]), "the area's pin on the other layer");
            Equal(true, MapOpening.CursorMoved(1, 3, 0, id => places[id]), "another area");
            Equal(false, MapOpening.CursorMoved(1, 0, 0, id => places[id]), "no pin under the cursor");
            Equal(false, MapOpening.CursorMoved(1, 1, 0, id => places[id]), "the same pin");
            Equal(true, MapOpening.CursorMoved(1, 4, 0, id => places[id]), "a thing within the area");
            Equal(true, MapOpening.CursorMoved(4, 5, 0, id => places[id]), "two pins that stand for no place");
        }

        // The map opens with its cursor on the player's own pin, which the opening line tells instead of the pin: without the
        // areas here, the player in Jungle Ruins heard where it leads only after leaving the pin and coming back (review, 2026-12-19).
        private static void TheAreaYouAreInSaysWhereItLeads()
        {
            Localization.Set("en", new());
            var ruins = new MapHere("Jungle Ruins", Array.Empty<string>(), new[] { "Mighty Silverfist", "Troubled Camp", "Vaal Beacon" })
            {
                Connected = new[] { "Ziggurat Encampment", "Infested Barrens", "The Matlan Waterways", "The Venom Crypts" },
            };
            Equal("You are in Jungle Ruins. Completed: Mighty Silverfist. Troubled Camp. Vaal Beacon. " +
                "Connected to: Ziggurat Encampment, Infested Barrens, The Matlan Waterways and The Venom Crypts. Quest markers: Infested Barrens. Gold: 45,661",
                Announcements.MapOpened(ruins, new[] { "Infested Barrens" }, MapOpening.Amounts("45,661 gold")), "after what is done there, before the quest markers");
        }

        private const string Plaque = "Ogham county, est. 1132ic in the province of Phaaryl. Survey commissioned by the office of Count Geonor in the year of 1619ic";

        private static readonly string[] Places = { "Ogham Village", "Hunting Grounds", "Threatened Village" };

        private static readonly ScreenText Title = Text(1, "Teleport");
        private static readonly ScreenText Act = Text(2, "act 1");
        private static readonly ScreenText Army = Text(3, "223 army power");
        private static readonly ScreenText Resources = Text(4, "3,947 gold, 31 supplies, 223 army power");
        private static readonly ScreenText Inscription = Text(5, Plaque);
        private static readonly ScreenText Popup = Text(6, "Walls of wood strain against the tide as Death knocks thrice.");

        private static MapTextKind PartOf(IntPtr text) => text.ToInt64() switch
        {
            1 => MapTextKind.Title,
            2 => MapTextKind.Act,
            5 => MapTextKind.Inscription,
            _ => MapTextKind.Other,
        };

        private static void AnAreaSaysWhatIsLeftAndDone()
        {
            Localization.Set("en", new());
            var tomb = new MapHere("Tomb of the Consort", new[] { "Embattled Trove" }, new[] { "Asinia, the Praetor's Consort" });
            Equal("You are in Tomb of the Consort. Pending: Embattled Trove. Completed: Asinia, the Praetor's Consort. " +
                "Quest markers: Ogham Village. Hunting Grounds. Threatened Village. Gold: 3,947, supplies: 31, army power: 223",
                Announcements.MapOpened(tomb, Places, MapOpening.Amounts(Resources.Text)), "the whole line");
            var grelwood = new MapHere("The Grelwood", Array.Empty<string>(), new[] { "The Brambleghast", "The Tree of Souls", "Areagne, Forgotten Witch" });
            Equal("You are in The Grelwood. Completed: The Brambleghast. The Tree of Souls. Areagne, Forgotten Witch",
                Announcements.MapOpened(grelwood, Array.Empty<string>(), Array.Empty<(string, string)>()), "names that hold commas stay apart");
        }

        private static void ATownSkipsWhatItDoesNotHave()
        {
            Localization.Set("en", new());
            var town = new MapHere("Clearfell Encampment", Array.Empty<string>(), Array.Empty<string>());
            Equal("You are in Clearfell Encampment. Quest markers: Ogham Village. Hunting Grounds. Threatened Village. Gold: 3,947",
                Announcements.MapOpened(town, Places, MapOpening.Amounts("3,947 gold")), "outside the league there is only gold");
        }

        private static void ResourcesAreReadFromTheMapsOwnLine()
        {
            Localization.Set("en", new());
            Equal("gold=3,947 supplies=31 army power=223", string.Join(" ", MapOpening.Amounts(Resources.Text).Select(each => $"{each.Unit}={each.Amount}")), "in the game's order");
            Equal(0, MapOpening.Amounts("Enemy Power: 182").Count, "no amount of the player's");

            // The line as the screen reading builds it: each amount beside its picture's word, the row's texts joined.
            Localization.Set("es", new());
            Equal("oro=3.947 suministros=31 poder de ejército=223", Drawn("3.947", "31", "223"), "in Spanish");
            Localization.Set("ja", new() { ["gold"] = "ゴールド", ["supplies"] = "物資", ["army power"] = "軍のパワー" });
            Equal("ゴールド=3,947 物資=31 軍のパワー=223", Drawn("3,947", "31", "223"), "in Japanese");
            Localization.Set("en", new());

            static string Drawn(params string[] amounts) => string.Join(" ", MapOpening.Amounts(amounts
                .Zip(Announcements.PlayerResources, (amount, unit) => Announcements.Amount(amount, unit, false)).Aggregate(Announcements.LabelValue)).Select(each => $"{each.Unit}={each.Amount}"));
            Equal(0, MapOpening.Amounts("Beat them back into their graves!").Count, "words");
        }

        private static void OnlyTheTitleAndTheActAreSaidAtOnce()
        {
            var map = Opened(elsewhere: false, out _);
            Equal("Teleport|act 1", Kept(map, Title, Act, Text(7, "28"), Army, Resources), "the opening");
            Equal(string.Empty, Kept(map, Inscription, Text(8, "Clearfell Encampment"), Text(9, "Town"), Popup), "where the player is comes in the mod's words");
            Equal("gold,supplies,army power", string.Join(",", map.Resources.Select(each => each.Unit)), "the resources are kept for the end");
            Equal(true, map.Waiting, "the rest is still to say");
        }

        private static void APlaceTheCursorStartsOnIsStillRead()
        {
            var map = Opened(elsewhere: true, out _);
            Equal("Teleport|act 1", Kept(map, Title, Act, Army, Resources), "the opening");
            Equal("Required:|10 supplies, 42 army power|Forest Outpost", Kept(map, Text(8, "Required:"), Text(9, "10 supplies, 42 army power"), Text(10, "Forest Outpost"), Inscription),
                "a mission under the cursor, its cost among it");
            Equal("3,947", map.Resources[0].Amount, "the player's own resources");
            Equal(3, map.Resources.Count, "not the mission's");
        }

        private static void TheInscriptionIsSaidOnceASession()
        {
            Localization.Set("en", new());
            var map = Opened(elsewhere: false, out _);
            Kept(map, Title, Act, Inscription);
            map.Told();
            Equal($"Map inscription: {Plaque}", map.TakeInscription(), "the first time");
            map.Closed();
            Kept(map, Title, Act, Inscription);
            Equal(string.Empty, map.TakeInscription(), "never again for this map");
            Kept(map, Text(5, "Another act's words"));
            Equal("Map inscription: Another act's words", map.TakeInscription(), "another map has its own");
        }

        private static void OnceToldTheMapIsReadAsBefore()
        {
            var map = Opened(elsewhere: false, out _);
            Kept(map, Title, Act, Resources);
            map.Told();
            Equal(false, map.Waiting, "said");
            Equal(Popup.Text, Kept(map, Popup, Inscription), "the cursor back on the town reads it, the inscription stays out");
        }

        private static void AMapThatIsNoActsIsLeftAlone()
        {
            var map = new MapOpening(_ => MapTextKind.Other, () => false, () => 0);
            Equal(Popup.Text, Kept(map, Popup), "the Atlas, or any other panel");
            Equal(false, map.Waiting, "nothing begun");
        }

        private static void AMovedCursorDropsTheRest()
        {
            var map = Opened(elsewhere: false, out _);
            Kept(map, Title, Act, Resources, Inscription);
            map.Drop();
            Equal(false, map.Waiting, "the player went on");
            Equal($"Map inscription: {Plaque}", map.TakeInscription(), "not heard yet: for the next opening");
        }

        private static void AMapThatTurnsOutToTravelGivesItsTextsBack()
        {
            Localization.Set("en", new());
            var map = Opened(elsewhere: false, out _);
            Kept(map, Title, Act, Popup);
            Equal(Popup.Text, map.GiveBack(), "what was held for a line that will not come");
            Equal(false, map.Waiting, "and it is over");
        }

        private static void TheNarratorKeepsTheButtonsForLast()
        {
            Localization.Set("en", new());
            var said = new List<string>();
            var map = Opened(elsewhere: false, out var clock);
            var narrator = new ScreenNarrator(new SpeechList(said), new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false), _ => string.Empty) { WordedOpening = map.Keep, OpeningWaits = () => map.Waiting };
            narrator.Reset(true);
            var layer = Layer(21, 1, true, Title, Act, Army, Resources, Inscription, Popup);
            var bar = new ScreenLayer((IntPtr)72, 2, new[] { new ScreenText((IntPtr)70, "Show Quests", string.Empty, false, true, "X") }, false, true);
            narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.LayerOpened, layer, layer.Texts), Snapshot(layer, bar), null, IntPtr.Zero);
            narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.TextsAppeared, bar, bar.Texts), Snapshot(layer, bar), null, IntPtr.Zero);
            Equal("Teleport. Act 1", string.Join(" | ", said), "the buttons wait for where the player is");
            clock.Now += MapOpening.SettleMs;
            Equal(true, map.Due, "the map has settled");
        }

        // As the quest map came inside Hunting Grounds (the log of 2026-12-12, 14:19): one layer with the menu's tab, the map and the player's card.
        private static void TheQuestMapsTabOpensTheSameWay()
        {
            Localization.Set("en", new());
            var said = new List<string>();
            var map = Opened(elsewhere: false, out _);
            var narrator = new ScreenNarrator(new SpeechList(said), new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false), _ => string.Empty)
            {
                WordedOpening = map.Keep, OpeningWaits = () => map.Waiting,
            };
            narrator.Reset(true);
            var tab = new ScreenText((IntPtr)20, "Quests", "label_tab_title", false, true);
            var layer = Layer(21, 1, true, Inscription, Act, Text(7, "28"), Army, Resources, tab, Text(8, "Siyavash"), Text(9, "Lvl 11"), Text(10, "Hunting Grounds"));
            narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.LayerOpened, layer, layer.Texts), Snapshot(layer), null, IntPtr.Zero);
            narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.TopLayerChanged, layer, layer.Texts), Snapshot(layer), null, IntPtr.Zero);
            var popup = new[] { Inscription, Text(11, "Hunting Grounds"), Text(12, "Monster level: 10"), Popup };
            narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.TextsAppeared, layer, popup), Snapshot(layer), null, IntPtr.Zero);
            System.Threading.Thread.Sleep(350);
            narrator.Tick();
            Equal("Quests. Act 1", string.Join(" | ", said), "the tab and the act, the rest in the map's own line");
            Equal(true, map.Waiting, "which is still to come");
            Equal(3, map.Resources.Count, "with the resources");
        }

        private sealed class SpeechList : IAccessibilityOutputService
        {
            private readonly List<string> said;

            public SpeechList(List<string> said) => this.said = said;

            public string BackendName => "test";

            public void Speak(string text, bool interrupt = false) => this.said.Add(text);

            public void Urge(string text, int holdMs = 1500, bool yieldsToMoves = false) => this.said.Add(text);

            public void Repeat()
            {
            }

            public void Stop()
            {
            }

            public void Dispose()
            {
            }
        }

        private sealed class Clock
        {
            public long Now { get; set; } = 10_000;
        }

        private static MapOpening Opened(bool elsewhere, out Clock clock)
        {
            var time = clock = new Clock();
            return new MapOpening(PartOf, () => elsewhere, () => time.Now);
        }

        private static string Kept(MapOpening map, params ScreenText[] texts) => string.Join("|", map.Keep(texts).Select(text => text.Text));
    }
}
