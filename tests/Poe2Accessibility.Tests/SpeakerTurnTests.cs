namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The name before a dialogue line: once per turn, never repeated after it.</summary>
    public static class SpeakerTurnTests
    {
        private static readonly DateTime Start = new(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ANameGoesBeforeTheLineWhenTheTurnChanges), ANameGoesBeforeTheLineWhenTheTurnChanges),
            (nameof(ANameJustSaidIsNotSaidAgainByTheScreen), ANameJustSaidIsNotSaidAgainByTheScreen),
            (nameof(AnEndedDialogueNamesItsSpeakerAgain), AnEndedDialogueNamesItsSpeakerAgain),
            (nameof(LinesAreReadUnlessTheGameSpeaksThem), LinesAreReadUnlessTheGameSpeaksThem),
            (nameof(ALineWithoutItsLabelKeepsTheNameTheDialogueShowed), ALineWithoutItsLabelKeepsTheNameTheDialogueShowed),
            (nameof(AVoicedLineInTheChatIsToldFromATypedOne), AVoicedLineInTheChatIsToldFromATypedOne),
        };

        /// <summary>"Sekhema Asala: ¡No tengas piedad!" came through the chat (2026-11-23): in English it is heard.</summary>
        private static void AVoicedLineInTheChatIsToldFromATypedOne()
        {
            var voiced = new VoicedLines();
            Equal(false, voiced.InChat("Sekhema Asala: No mercy!"), "no catalog: read");
            voiced.Add(new[] { "# voiced lines", "No mercy!", "Onward!  Before they\nrecover!", string.Empty });
            Equal(2, voiced.Count, "texts, without the header");
            Equal(true, voiced.InChat("Sekhema Asala: No mercy!"), "an NPC's line");
            Equal(true, voiced.InChat("malgdhler:Onward! Before they recover!"), "the character's bark, spacing aside");
            Equal(false, voiced.InChat("Sekhema Asala: No mercy at all!"), "other words");
            Equal(false, voiced.InChat("#malgdhler: No mercy!"), "a player channel");
            Equal(false, voiced.InChat("No mercy!"), "a notice without a speaker");
        }

        /// <summary>The Hooded One's list named him, his lines hid the label (Kingsmarch, 2026-11-28).</summary>
        private static void ALineWithoutItsLabelKeepsTheNameTheDialogueShowed()
        {
            var turn = new SpeakerTurn();
            Equal(string.Empty, turn.Speaking(string.Empty), "nothing shown yet");
            Equal("The Hooded One", turn.Speaking("The Hooded One"), "the list's label");
            Equal("The Hooded One", turn.Speaking(string.Empty), "a line without its label");
            Equal("Martial Artist", turn.Speaking("Martial Artist"), "another speaker's label");
            turn.Say("Martial Artist", Start);
            turn.ForgetTurn();
            Equal("Martial Artist", turn.Speaking(string.Empty), "a turn forgotten keeps the name");
            Equal("Martial Artist", turn.Say("Martial Artist", Start), "named again");
            turn.Forget();
            Equal(string.Empty, turn.Speaking(string.Empty), "another dialogue");
        }

        private static void LinesAreReadUnlessTheGameSpeaksThem()
        {
            Equal(false, DialogueLines.Read(DialogueLines.UnlessEnglish, "en"), "voiced in English");
            Equal(true, DialogueLines.Read(DialogueLines.UnlessEnglish, "es"), "Spanish texts");
            Equal(true, DialogueLines.Read("unknown", "pt"), "an unknown setting reads");
            Equal(true, DialogueLines.Read(DialogueLines.Always, "en"), "always");
            Equal(false, DialogueLines.Read(DialogueLines.Never, "es"), "never");
        }

        private static void ANameGoesBeforeTheLineWhenTheTurnChanges()
        {
            var turn = new SpeakerTurn();
            Equal("Farrow", turn.Say("Farrow", Start), "first line");
            Equal(string.Empty, turn.Say("Farrow", Start), "same speaker");
            Equal(string.Empty, turn.Say(string.Empty, Start), "no name read");
            Equal("Artista marcial", turn.Say("Artista marcial", Start), "the answer");
            Equal("Farrow", turn.Say("Farrow", Start), "back");
        }

        private static void ANameJustSaidIsNotSaidAgainByTheScreen()
        {
            var turn = new SpeakerTurn();
            turn.Next("Dannig");
            Equal(false, turn.JustSaid("Dannig", Start), "still waiting to be said");
            turn.Say("Farrow", Start);
            Equal(true, turn.JustSaid("Farrow", Start.AddMilliseconds(300)), "the label, a snapshot later");
            Equal(false, turn.JustSaid("Dannig", Start.AddMilliseconds(300)), "another name");
            Equal(false, turn.JustSaid("Farrow", Start.AddSeconds(5)), "long ago");
        }

        private static void AnEndedDialogueNamesItsSpeakerAgain()
        {
            var turn = new SpeakerTurn();
            turn.Say("Farrow", Start);
            turn.Forget();
            Equal(false, turn.JustSaid("Farrow", Start), "forgotten");
            Equal("Farrow", turn.Say("Farrow", Start), "new dialogue");
        }
    }
}
