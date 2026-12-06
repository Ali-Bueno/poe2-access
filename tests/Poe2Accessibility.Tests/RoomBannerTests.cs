namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     A place banner is said within its trigger's radius of the room's turned marker (docs/research/rooms.md, "Title cards as
    ///     room names"), the box when the turn is unsure; and the minimap's landmarks are said once on approach.
    /// </summary>
    public static class RoomBannerTests
    {
        private const int Sub = 23;

        /// <summary>
        ///     Camp: 3 by 2 sub-tiles (69 by 46 cells), a chest only it has, a checkpoint, a banner marker at (30, 20), radius 15. Gate:
        ///     2 by 2, two checkpoints that look the same mirrored across; its marker at x 10 (the mirror says 35) or at x 22 (the
        ///     mirror says 23).
        /// </summary>
        private static string Catalog(int gateX) => @"{
            ""classes"": [], ""soft"": [], ""softAccepts"": [], ""families"": [""a/b""], ""tiles"": {},
            ""objectKeys"": [""Metadata/Chests/CampChest"", ""Metadata/MiscellaneousObjects/Checkpoint"", ""Metadata/NPC/Camper""],
            ""uniqueKeys"": [0, 2],
            ""rooms"": [
                { ""label"": ""title:Camp"", ""set"": ""x"", ""w"": 3, ""h"": 2, ""families"": [0], ""runs"": [], ""objects"": [5, 9, 0, 50, 8, 1], ""title"": [30, 20, 15] },
                { ""label"": ""title:Gate"", ""set"": ""x"", ""w"": 2, ""h"": 2, ""families"": [0], ""runs"": [], ""objects"": [5, 5, 2, 40, 5, 2], ""title"": [" + gateX + @", 30, 10] }
            ]
        }";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheMarkerFollowsTheTurn), TheMarkerFollowsTheTurn),
            (nameof(AnUnsureTurnFallsBackToTheBox), AnUnsureTurnFallsBackToTheBox),
            (nameof(ABannerIsNewWithinItsRadius), ABannerIsNewWithinItsRadius),
            (nameof(TheTriggerRadiusIsReadFromTheScript), TheTriggerRadiusIsReadFromTheScript),
            (nameof(AManorBannerKnowsItsSpot), AManorBannerKnowsItsSpot),
            (nameof(ALandmarkIsSaidOnceThenAgainUnlessABannerNamedIt), ALandmarkIsSaidOnceThenAgainUnlessABannerNamedIt),
        };

        private static List<NamedRoom> Match(string catalogJson, params (int Key, float X, float Y)[] live)
        {
            var catalog = RoomCatalog.Parse(catalogJson);
            var area = Enumerable.Range(0, 400).Select(i => new TilePlacement("metadata/terrain/a/b/fill.tdt", 0, 0, 0, new Vector2(i % 20, i / 20) * Sub)).ToList();
            return RoomObjectMatcher.Match(catalog, RoomObjectMatcher.Candidates(catalog, area), live.Select(spot => (spot.Key, new Vector2(spot.X, spot.Y))).ToList(), Sub);
        }

        private static void TheMarkerFollowsTheTurn()
        {
            // Turn 0, the camp's corner at (92, 46): the marker is the corner plus (30, 20).
            var camp = Match(Catalog(10), (0, 97, 55), (1, 142, 54)).Single(room => room.Label == "title:Camp");
            Equal(0, camp.Turn, "found as filed");
            Equal("122,66,15", $"{camp.Spot!.Value.X},{camp.Spot.Value.Y},{camp.Spot.Value.Radius}", "the marker as filed");

            // Turn 1 (mirrored across, x becomes 68 - x): the chest at 5 is at 63, the checkpoint at 50 is at 18; the marker 30 is at 38.
            var mirrored = Match(Catalog(10), (0, 92 + 63, 55), (1, 92 + 18, 54)).Single(room => room.Label == "title:Camp");
            Equal(1, mirrored.Turn, "found mirrored across");
            Equal("130,66", $"{mirrored.Spot!.Value.X},{mirrored.Spot.Value.Y}", "the marker mirrored with the room");
        }

        private static void AnUnsureTurnFallsBackToTheBox()
        {
            // Two checkpoints at 5 and 40 of a 46-cell room look the same turned 0 and mirrored across (mirrored down is off the grid).
            var checkpoints = new[] { (1, 92f + 5, 46f + 5), (1, 92f + 40, 46f + 5) };
            var apart = Match(Catalog(10).Replace("[5, 5, 2, 40, 5, 2]", "[5, 5, 1, 40, 5, 1]"), checkpoints).Single(room => room.Label == "title:Gate");
            Equal(-1, apart.Turn, "two turns fit, and put the marker 25 cells apart");
            Equal(null, apart.Spot, "no spot");
            Equal(true, apart.Covers(new Vector2(92 + 40, 46 + 5)) && !apart.Covers(new Vector2(92 + 60, 46 + 5)), "the box says it instead");

            var together = Match(Catalog(22).Replace("[5, 5, 2, 40, 5, 2]", "[5, 5, 1, 40, 5, 1]"), checkpoints).Single(room => room.Label == "title:Gate");
            Equal(true, together.Spot is { Radius: 10 } && Math.Abs(together.Spot.Value.X - (92 + 22)) <= 1.5f, "two turns that agree on the spot keep it (22 and 23 are a cell apart)");
        }

        private static void ABannerIsNewWithinItsRadius()
        {
            var room = new NamedRoom("title:Camp", 0, 0, 200, 200, 0, new TitleSpot(100, 100, 30));
            Equal(true, room.Covers(new Vector2(120, 120)), "within the radius");
            Equal(false, room.Covers(new Vector2(131, 100)), "past it, though inside the box");
            Equal(true, room.Contains(new Vector2(131, 100)), "the box still holds it");
            Equal(true, RoomMatcher.TitleCovers(new[] { room }, new Vector2(100, 129)), "a landmark there is named by the banner");
            Equal(false, RoomMatcher.TitleCovers(new[] { room }, new Vector2(100, 131)), "not past the radius");
            Equal(false, RoomMatcher.TitleCovers(new[] { new NamedRoom("chapel", 0, 0, 200, 200) }, new Vector2(10, 10)), "a room that is no banner names nothing");
            Equal("title:Camp", RoomMatcher.At(new[] { room }, new Vector2(110, 90))?.Label, "At follows the circle");
            Equal(null, RoomMatcher.At(new[] { room }, new Vector2(190, 190)), "and not the box");

            var tracker = new RoomTracker(awayCells: 100);
            Equal<bool?>(null, tracker.Enter(RoomMatcher.At(new[] { room }, new Vector2(190, 190)), new Vector2(190, 190)), "walking the box's corner says nothing");
            Equal<bool?>(false, tracker.Enter(RoomMatcher.At(new[] { room }, new Vector2(120, 100)), new Vector2(120, 100)), "reaching the marker's circle says the banner once");
            var unsure = room with { Turn = -1, Spot = null };
            Equal<bool?>(false, new RoomTracker(100).Enter(RoomMatcher.At(new[] { unsure }, new Vector2(190, 190)), new Vector2(190, 190)), "an unsure turn says it on entering the box");
        }

        private static void TheTriggerRadiusIsReadFromTheScript()
        {
            const string Script = "version 3\nclient\n{\n\tProximityTrigger\n\t{\n\t\tradius = 50\n\t\ton_triggered = { ShowTitleCard( TitleCardA, TitleCardASubtitle ); }\n\t}\n}";
            var objects = new[] { ("metadata/terrain/x/objects/atitle.ot", Script), ("metadata/terrain/x/objects/other.ot", "radius = 9") };
            var radii = RoomTitles.Radii(objects);
            Equal(1, radii.Count, "only title scripts");
            Equal(50, radii["metadata/terrain/x/objects/atitle"], "grid cells");
            Equal<int?>(null, RoomTitles.RadiusOfScript("on_triggered = { ShowTitleCard( A ); }"), "no radius, no spot");

            var keys = RoomTitles.Keys(objects);
            const string Arm = "1 1 0 0 \"c.ao\" \"Metadata/Chests/Wood\" 0\n" +
                               "322 545 0 -0 0 0 0 1 0 0 0 1 \"Metadata/Terrain/Doodads/Tools/marker3.ao\" \"Metadata/Terrain/X/Objects/ATitle\" 0\n";
            Equal("322,545,50", string.Join(",", RoomObjects.TitleSpot(Arm, keys, radii) is { } spot ? new[] { spot.X, spot.Y, spot.Radius } : Array.Empty<int>()), "the marker's cell and the radius");
            Equal<(int, int, int)?>(null, RoomObjects.TitleSpot("1 1 0 0 \"c.ao\" \"Metadata/Chests/Wood\" 0\n", keys, radii), "a room without a marker");
        }

        private static void AManorBannerKnowsItsSpot()
        {
            var path = RoomTests.Find(System.IO.Path.Join("Poe2Accessibility", "catalog", "rooms.json"));
            if (path == null)
            {
                return;
            }

            var catalog = RoomCatalog.Parse(System.IO.File.ReadAllText(path));
            var titled = catalog.Rooms.Where(room => RoomTitles.IsTitle(room.Label)).ToList();
            Equal(true, titled.Count > 100 && titled.Count(room => room.Title is { Radius: > 0 }) * 10 >= titled.Count * 9, "nearly every banner room carries its marker and radius");
            Equal(true, titled.Where(room => room.Title != null).All(room => room.Title!.Value.X >= 0 && room.Title.Value.X < room.Width * Sub && room.Title.Value.Y >= 0 && room.Title.Value.Y < room.Height * Sub),
                "the marker lies inside its room");
        }

        private static void ALandmarkIsSaidOnceThenAgainUnlessABannerNamedIt()
        {
            var tidalCay = new ScanEntry(10, ScanCategory.PointsOfInterest, "Tidal Cay", 100, 100, 0, MinimapMarks.LandmarkKind);
            Equal(true, LandmarkApproach.Is(tidalCay), "a labelled minimap landmark");
            Equal(false, LandmarkApproach.Is(tidalCay with { Kind = MinimapMarks.QuestObjectKind }) || LandmarkApproach.Is(tidalCay with { Category = ScanCategory.Npcs }), "not a quest object or a character");

            var landmarks = new LandmarkApproach();
            Equal("Tidal Cay", landmarks.Line(tidalCay, false), "said on the first approach");
            Equal("Tidal Cay, you've been here", landmarks.Line(tidalCay, false), "and as visited on the next");
            Equal(null, landmarks.Line(tidalCay with { Id = 11, Name = "Hall" }, true), "nothing where a banner named the place");
            Equal("Hall", landmarks.Line(tidalCay with { Id = 11, Name = "Hall" }, false), "the banner not said, the landmark still is new");
            landmarks.Reset();
            Equal("Tidal Cay", landmarks.Line(tidalCay, false), "a new area starts again");
        }
    }
}
