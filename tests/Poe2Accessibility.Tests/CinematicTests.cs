namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>A video's skip prompt said once, and a travel's narration line by line as the video reaches each.</summary>
    public static class CinematicTests
    {
        private const string Prompt = "Presiona A para saltar";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheNarrationFollowsTheVideo), TheNarrationFollowsTheVideo),
            (nameof(LinesPassedBeforeTheVideoWasToldAreStillSaid), LinesPassedBeforeTheVideoWasToldAreStillSaid),
            (nameof(AVideoWithNoNarrationSaysItsPrompt), AVideoWithNoNarrationSaysItsPrompt),
            (nameof(ATravelsVideoIsToldByItsLoadWithoutThePrompt), ATravelsVideoIsToldByItsLoadWithoutThePrompt),
            (nameof(BesideTheTravelNpcTheNarrationStartsAtOnce), BesideTheTravelNpcTheNarrationStartsAtOnce),
            (nameof(APlainLoadSaysNothing), APlainLoadSaysNothing),
            (nameof(EnglishHearsTheVoice), EnglishHearsTheVoice),
            (nameof(EveryTravelWithAVideoHasItsLinesInOrder), EveryTravelWithAVideoHasItsLinesInOrder),
            (nameof(TheGamesOwnVideoElementNamesTheVideo), TheGamesOwnVideoElementNamesTheVideo),
            (nameof(SubtitlesAreReadAsSentences), SubtitlesAreReadAsSentences),
        };

        private static void InSpanish(Action test)
        {
            try
            {
                Localization.Detect("es");
                test();
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static void TheNarrationFollowsTheVideo() => InSpanish(() =>
        {
            var tracker = new CinematicTracker();
            tracker.StateChanged(true, 1000);
            Equal(0, tracker.Tick(null, "G2_1", 1500).Count, "no prompt yet");
            Equal("Cinemática. Presiona A para saltar | La condesa ha escapado con la bestia.", string.Join(" | ", tracker.Tick(Prompt, "G2_1", 3500)), "prompt, then the line under way");
            Equal(true, tracker.Playing, "playing");
            Equal(0, tracker.Tick(Prompt, "G2_1", 7000).Count, "between lines");
            Equal("Todo intento de controlarla ha terminado en cataclismo.", tracker.Tick(Prompt, "G2_1", 7300).Single(), "second line at 6.3 s");
            Equal(0, tracker.Tick(null, "G2_1", 7400).Count, "the prompt going does not end it");
            Equal(3, tracker.Tick(null, "G2_1", 40000).Count, "the rest");
            Equal(0, tracker.Tick(null, "G2_1", 50000).Count, "said once");
            tracker.StateChanged(false, 51000);
            Equal(false, tracker.Playing, "over with the load");
        });

        private static void LinesPassedBeforeTheVideoWasToldAreStillSaid() => InSpanish(() =>
        {
            var tracker = new CinematicTracker();
            tracker.StateChanged(true, 0);
            Equal(1, tracker.Tick(Prompt, string.Empty, 2500).Count, "the prompt alone while the area is unknown");
            Equal(2, tracker.Tick(Prompt, "G3_1", 3000).Count, "both lines begun by 3 s");
            Equal("Act2_Transition", tracker.Video, "video");
        });

        private static void AVideoWithNoNarrationSaysItsPrompt() => InSpanish(() =>
        {
            var tracker = new CinematicTracker();
            tracker.StateChanged(false, 0);
            Equal("Cinemática. Presiona A para saltar", tracker.Tick(Prompt, string.Empty, 100).Single(), "after creating a character");
            Equal(0, tracker.Tick(Prompt, "G2_1", 30000).Count, "no load, no narration");
            tracker.StateChanged(true, 40000);
            Equal(1, tracker.Tick(Prompt, "G1_4", 43000).Count, "a load to an area with no video of its own");
        });

        private static void ATravelsVideoIsToldByItsLoadWithoutThePrompt() => InSpanish(() =>
        {
            // 2026-11-17, the Matriarchs' travel from G2_town: the prompt showed 39.3 s into a 40.9 s load.
            var tracker = new CinematicTracker();
            tracker.StateChanged(true, 0, "G2_town");
            Equal(0, tracker.Tick(null, "G3_1", 3900).Count, "a plain load may still end");
            Equal("Cinemática. | La bestia se ha vuelto demasiado poderosa. | Ya no podemos contenerla por medios mortales.", string.Join(" | ", tracker.Tick(null, "G3_1", 4000)), "the video, and the lines begun by then");
            Equal(true, tracker.Playing, "playing");
            Equal(0, tracker.Tick(Prompt, "G3_1", 4100).Count, "a prompt after that is not news");
            Equal(5, tracker.Tick(null, "G3_1", 39300).Count, "the rest as the narrator reaches them");
        });

        private static void BesideTheTravelNpcTheNarrationStartsAtOnce() => InSpanish(() =>
        {
            var tracker = new CinematicTracker();
            tracker.StateChanged(true, 0, "G2_town", byTravelNpc: true);
            Equal(0, tracker.Tick(null, string.Empty, 30).Count, "the area ahead not known yet");
            Equal("Cinemática. | La bestia se ha vuelto demasiado poderosa.", string.Join(" | ", tracker.Tick(null, "G3_1", 63)), "from the first instant");
            tracker.StateChanged(true, 0, "G2_town", byTravelNpc: true);
            Equal(0, tracker.Tick(null, "G2_6", 100).Count, "beside the NPC, to an area with no video");
        });

        private static void APlainLoadSaysNothing() => InSpanish(() =>
        {
            var tracker = new CinematicTracker();
            tracker.StateChanged(true, 0, "G1_town");
            Equal(0, tracker.Tick(null, "G2_1", 2500).Count, "by waypoint from the town, a plain load ends first");
            tracker.StateChanged(true, 3000, "G1_12");
            Equal(0, tracker.Tick(null, "G2_1", 30000).Count, "a slow load from outside a town");
            Equal(false, tracker.Playing, "not playing");
        });

        private static void EnglishHearsTheVoice()
        {
            var tracker = new CinematicTracker();
            tracker.StateChanged(true, 0);
            Equal("Cinematic. Press A to skip", tracker.Tick("Press A to skip", "G2_1", 30000).Single(), "the prompt alone");
            Equal(0, Announcements.Narration("Act1_Transition").Count, "no lines in the voice's language");
        }

        private static void EveryTravelWithAVideoHasItsLinesInOrder() => InSpanish(() =>
        {
            foreach (var area in new[] { "G2_1", "G3_1", "G4_town", "G5_1", "G_Endgame_Town" })
            {
                var lines = Announcements.Narration(Cinematics.VideoTo(area)!);
                Equal(true, lines.Count >= 5, $"{area} has lines");
                Equal(true, lines.Zip(lines.Skip(1), (a, b) => a.Seconds < b.Seconds).All(inOrder => inOrder), $"{area} in order");
            }

            Equal(null, Cinematics.VideoTo("G1_town"), "a town has none");
        });

        private static void TheGamesOwnVideoElementNamesTheVideo() => InSpanish(() =>
        {
            Equal("Act5_TheFall", PlayingVideo.NameOf("Art/Videos/Act5_TheFall.bk2"), "a video's file");
            Equal(null, PlayingVideo.NameOf("Art/Videos/Loading.bk2"), "the loading screen's own loop is no cinematic");
            Equal(null, PlayingVideo.NameOf("garbage"), "no path");

            var tracker = new CinematicTracker(video => new[] { (1.0, $"{video} 1"), (3.0, $"{video} 2") });
            tracker.StateChanged(true, 0, "G4_town", byTravelNpc: true);
            tracker.VideoSeen(new PlayingVideo(true, null), 100);
            Equal(0, tracker.Tick(null, "G5_1", 9000).Count, "a slow plain load beside the travel NPC: the game holds no video");
            tracker.StateChanged(false, 10000);
            tracker.VideoSeen(new PlayingVideo(true, null), 10100);
            Equal(0, tracker.Tick(null, string.Empty, 10100).Count, "play");
            tracker.VideoSeen(new PlayingVideo(true, "Act5_TheFall"), 20000);
            Equal("Cinemática.", tracker.Tick(null, string.Empty, 20000).Single(), "a video inside an area");
            Equal("Act5_TheFall 1", tracker.Tick(null, string.Empty, 21000).Single(), "its clock is its own");
            tracker.VideoSeen(new PlayingVideo(true, null), 22000);
            Equal(0, tracker.Tick(Prompt, string.Empty, 22010).Count, "skipped: the rest is not said, nor its prompt again");
            Equal(false, tracker.Playing, "over");
        });

        private static void SubtitlesAreReadAsSentences()
        {
            var lines = CinematicSubtitles.Parse("\uFEFF1\r\n00:00:06,166 --> 00:00:07,900\r\nCualquier intento\r\nde controlarla\r\n\r\n2\r\n00:00:07,900 --> 00:00:09,966\r\nha terminado en <i>cataclismo</i>.\r\n\r\n3\r\n00:01:10,500 --> 00:01:12,000\r\nHemos llegado\r\n\r\n4\r\n00:01:13,300 --> 00:01:14,000\r\na casa.");
            Equal("Cualquier intento de controlarla ha terminado en cataclismo. | Hemos llegado | a casa.", string.Join(" | ", lines.Select(line => line.Text)), "a sentence over two cues is one; a pause parts two");
            Equal("6.166 70.5 73.3", string.Join(" ", lines.Select(line => line.Seconds.ToString(System.Globalization.CultureInfo.InvariantCulture))), "each at its first cue");
            Equal(null, CinematicSubtitles.FileSuffix("en"), "the voice speaks English");
            Equal("ES PTBR", $"{CinematicSubtitles.FileSuffix("es")} {CinematicSubtitles.FileSuffix("pt")}", "the game's file endings");
        }
    }
}
