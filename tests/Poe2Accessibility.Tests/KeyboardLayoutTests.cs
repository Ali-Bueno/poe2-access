namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.IO;
    using Poe2Access;
    using GameReader.Utils;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The keyboard pad's key map and stick maths (the hook and the virtual pad need the driver and are tried live).</summary>
    public static class KeyboardLayoutTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(DriverOfferRespectsInstalledAndDeclined), DriverOfferRespectsInstalledAndDeclined),
            (nameof(ToggleNeedsBothModifiers), ToggleNeedsBothModifiers),
            (nameof(EveryActionHasADefaultKeyAndNoKeyIsShared), EveryActionHasADefaultKeyAndNoKeyIsShared),
            (nameof(TheDefaultsAreTheOldPoe2KeyboardLayout), TheDefaultsAreTheOldPoe2KeyboardLayout),
            (nameof(AnOverrideMovesAnActionAndAFreedKeyIsGone), AnOverrideMovesAnActionAndAFreedKeyIsGone),
            (nameof(ABadOverrideIsReportedAndSkipped), ABadOverrideIsReportedAndSkipped),
            (nameof(ATakenKeyGoesToTheLaterAction), ATakenKeyGoesToTheLaterAction),
            (nameof(KeyNamesTakeLettersDigitsAndVkNames), KeyNamesTakeLettersDigitsAndVkNames),
            (nameof(OppositeKeysCancelAndDiagonalsAreNotFaster), OppositeKeysCancelAndDiagonalsAreNotFaster),
            (nameof(GestureKeysMapToTheirGestures), GestureKeysMapToTheirGestures),
        };

        private static void DriverOfferRespectsInstalledAndDeclined()
        {
            Equal(true, OfferSettings.NeedsDriver(false, false, null), "first Windows launch without driver");
            Equal(false, OfferSettings.NeedsDriver(false, true, null), "driver already installed");
            Equal(false, OfferSettings.NeedsDriver(true, false, null), "no Windows driver under Proton");
            var temp = Directory.CreateTempSubdirectory("Poe2OfferTest");
            try
            {
                var folders = new AppFolders(temp.FullName, temp.FullName, temp.FullName);
                Equal(true, OfferSettings.Remember(folders, "KeyboardPad", Console.WriteLine), "decline driver");
                Equal(true, OfferSettings.Remember(folders, "OfferPathOfBuilding", Console.WriteLine), "decline PoB");
                var settings = OfferSettings.ReadSettings(folders)!;
                Equal(false, OfferSettings.NeedsDriver(false, false, settings), "PoB answer preserves driver opt-out");
                settings["KeyboardPad"] = true;
                Equal(true, OfferSettings.NeedsDriver(false, false, settings), "re-enable to retry");
                Equal(false, OfferSettings.NeedsDriver(false, true, settings), "enabled with driver");
            }
            finally
            {
                temp.Delete(recursive: true);
            }
        }

        private static void ToggleNeedsBothModifiers()
        {
            Equal(false, KeyboardLayout.CanToggle(false, false, false, false), "Delete alone passes through");
            Equal(false, KeyboardLayout.CanToggle(true, false, false, false), "Ctrl+Delete passes through");
            Equal(false, KeyboardLayout.CanToggle(false, true, false, false), "Shift+Delete passes through");
            Equal(false, KeyboardLayout.CanToggle(true, true, true, false), "Alt chord passes through");
            Equal(false, KeyboardLayout.CanToggle(true, true, false, true), "text field keeps the chord");
            Equal(true, KeyboardLayout.CanToggle(true, true, false, false), "Ctrl+Shift+Delete toggles");
        }

        private static void EveryActionHasADefaultKeyAndNoKeyIsShared()
        {
            foreach (var action in Enum.GetValues<KeyboardAction>())
            {
                Equal(true, KeyboardLayout.Defaults.ContainsKey(action), $"{action} has a default key");
            }

            Equal(KeyboardLayout.Defaults.Count, KeyboardLayout.Defaults.Values.Distinct().Count(), "no two actions share a default key");
            Equal(KeyboardLayout.Defaults.Count, KeyboardLayout.Build(null).Count, "the map holds them all");
        }

        private static void TheDefaultsAreTheOldPoe2KeyboardLayout()
        {
            var map = KeyboardLayout.Build(null);
            Equal(KeyboardAction.A, map[(uint)VK.RETURN], "Enter confirms");
            Equal(KeyboardAction.LeftStickUp, map[(uint)'W'], "W walks up");
            Equal(KeyboardAction.RightStickLeft, map[(uint)VK.HOME], "Home is the right stick left");
            Equal(KeyboardAction.LeftThumb, map[(uint)'G'], "G is L3");
            Equal(KeyboardAction.Start, map[(uint)VK.ESCAPE], "Esc is Start");
            Equal(KeyboardAction.Toggle, map[(uint)VK.DELETE], "Delete is the base key of the switch");
        }

        private static void AnOverrideMovesAnActionAndAFreedKeyIsGone()
        {
            var map = KeyboardLayout.Build(new Dictionary<string, string> { ["a"] = "SPACE", ["Tap"] = "None" });
            Equal(KeyboardAction.A, map[(uint)VK.SPACE], "A is on the space bar (names ignore case)");
            Equal(false, map.ContainsKey((uint)VK.RETURN), "Enter is free");
            Equal(false, map.Values.Contains(KeyboardAction.Tap), "Tap has no key");
            Equal(false, map.ContainsKey((uint)VK.F1), "F1 is free");
        }

        private static void ABadOverrideIsReportedAndSkipped()
        {
            var problems = new List<string>();
            var map = KeyboardLayout.Build(new Dictionary<string, string> { ["Jump"] = "SPACE", ["B"] = "NOSUCHKEY" }, problems);
            Equal(2, problems.Count, "both are reported");
            Equal(KeyboardAction.B, map[(uint)'Q'], "B keeps its key");
        }

        private static void ATakenKeyGoesToTheLaterAction()
        {
            // X takes Y's key: the later action in the enum (Y comes after X) wins, and X loses it.
            var map = KeyboardLayout.Build(new Dictionary<string, string> { ["X"] = "R" });
            Equal(KeyboardAction.Y, map[(uint)'R'], "the later action keeps the key");
            Equal(false, map.Values.Contains(KeyboardAction.X), "the earlier one is left without");
        }

        private static void KeyNamesTakeLettersDigitsAndVkNames()
        {
            Equal((uint?)'R', KeyboardLayout.KeyOf("r"), "a letter, either case");
            Equal((uint?)'5', KeyboardLayout.KeyOf("5"), "a digit");
            Equal((uint?)VK.F9, KeyboardLayout.KeyOf("f9"), "a VK name");
            Equal((uint?)VK.PRIOR, KeyboardLayout.KeyOf(" PRIOR "), "spaces around are ignored");
            Equal((uint?)null, KeyboardLayout.KeyOf("NOSUCHKEY"), "an unknown name");
            Equal((uint?)null, KeyboardLayout.KeyOf("123"), "a number of several digits is no key");
            Equal((uint?)null, KeyboardLayout.KeyOf("?"), "a sign is no letter or digit");
        }

        private static void OppositeKeysCancelAndDiagonalsAreNotFaster()
        {
            Equal((short)0, KeyboardLayout.Stick(true, true, false, false).Y, "up and down cancel");
            Equal((short)0, KeyboardLayout.Stick(false, false, true, true).X, "left and right cancel");
            Equal(((short)0, short.MaxValue), KeyboardLayout.Stick(true, false, false, false), "up is a full push up");
            Equal((short.MaxValue, (short)0), KeyboardLayout.Stick(false, false, false, true), "right is a full push right");
            var (x, y) = KeyboardLayout.Stick(true, false, false, true);
            var length = Math.Sqrt(((double)x * x) + ((double)y * y));
            Equal(true, Math.Abs(length - short.MaxValue) < 2, "a diagonal is as long as a straight push");
            Equal(true, x > 0 && y > 0, "up and right are both positive");
            Equal(((short)0, (short)0), KeyboardLayout.Stick(false, false, false, false), "no key, the centre");
        }

        private static void GestureKeysMapToTheirGestures()
        {
            Equal(PadGesture.Tap, KeyboardLayout.ToGesture(KeyboardAction.Tap), "Tap");
            Equal(PadGesture.LongHold, KeyboardLayout.ToGesture(KeyboardAction.LongHold), "LongHold");
            Equal(PadGesture.FlickRight, KeyboardLayout.ToGesture(KeyboardAction.FlickRight), "FlickRight");
            Equal(true, Enum.GetValues<KeyboardAction>().Where(KeyboardLayout.IsGesture).All(action => KeyboardLayout.ToGesture(action) >= 0), "every gesture action converts");
            Equal(false, KeyboardLayout.IsGesture(KeyboardAction.Toggle), "the switch is no gesture");
            Equal(false, KeyboardLayout.IsGesture(KeyboardAction.RightStickRight), "a stick is no gesture");
        }
    }
}
