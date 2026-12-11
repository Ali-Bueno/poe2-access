namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     The searches that need no measured place (docs/compatibility.md, "Found with nobody touching it"): the fields 1.0
    ///     moved one by one, which no shift of a whole group brought back.
    /// </summary>
    public static partial class RobustnessTests
    {
        private static IEnumerable<(string Name, Action Test)> SelfFound() => new (string, Action)[]
        {
            (nameof(ALabelSaysItsOwnTextAtThreePlaces), ALabelSaysItsOwnTextAtThreePlaces),
            (nameof(LabelsKeepTheirColoursAtOnePlace), LabelsKeepTheirColoursAtOnePlace),
            (nameof(ATickIsTheByteACrowdSplitsOn), ATickIsTheByteACrowdSplitsOn),
            (nameof(ACrowdSettlesAMovedTick), ACrowdSettlesAMovedTick),
            (nameof(TheLikelyFocusIsReadAfterOneMove), TheLikelyFocusIsReadAfterOneMove),
            (nameof(AMenuThatSaysNothingIsNoticed), AMenuThatSaysNothingIsNoticed),
            (nameof(WhatTheSearchesFoundIsForOneGameAndOneMod), WhatTheSearchesFoundIsForOneGameAndOneMod),
        };

        private static void ALabelSaysItsOwnTextAtThreePlaces()
        {
            const int font = 0x40;
            byte[] Label(string words, int tagged, int text, int copy, string? markup = null)
            {
                var block = new byte[ElementBytes];
                foreach (var at in new[] { font, font + 0x250, font + 0x4B0 })
                {
                    PutWString(block, at, words.Length % 2 == 0 ? "Fontin" : "Optimus");
                }

                PutWString(block, tagged, markup ?? words);
                PutWString(block, text, words);
                PutWString(block, copy, words);
                return block;
            }

            LabelFields? Find(IEnumerable<byte[]> labels) => LabelFieldSearch.Texts(labels.ToList(), InlineWString, Step);
            var words = new[] { "Play", "Options", "Exit", "Back", "Accept", "Cancel", "Save" };
            Equal((LabelFields?)new LabelFields(0x358, 0x490, 0x538), Find(words.Select(word => Label(word, 0x358, 0x490, 0x538))), "as 1.0: the markup moved alone");
            Equal((LabelFields?)new LabelFields(0x100, 0x600, 0x700), Find(words.Select(word => Label(word, 0x100, 0x600, 0x700))), "each anywhere");
            Equal(
                (LabelFields?)new LabelFields(0x600, 0x358, 0x490),
                Find(words.Select(word => Label(word, 0x600, 0x358, 0x490)).Append(Label("Go", 0x600, 0x358, 0x490, "<<a>>Go"))),
                "a label with markup says which of the three holds it");
            Equal((LabelFields?)null, Find(words.Take(LabelFieldSearch.MinTexts - 1).Select(word => Label(word, 0x358, 0x490, 0x538))), "too few texts");
            Equal((LabelFields?)null, Find(Enumerable.Repeat(Label("Play", 0x358, 0x490, 0x538), 20)), "one text many times is one fact: the fonts repeat so");
            Equal(
                (LabelFields?)null,
                Find(words.Select(word => Label(word, 0x358, 0x490, 0x538)).Concat(words.Select(word => Label(word, 0x100, 0x600, 0x700)))),
                "two sets of places as good as each other: none");
        }

        private static void LabelsKeepTheirColoursAtOnePlace()
        {
            const int color = 0x638;
            var labels = Enumerable.Range(0, 60).Select(index =>
            {
                var block = new byte[ElementBytes];
                BitConverter.TryWriteBytes(block.AsSpan(color), 0xFF000000u | (uint)((index % 12) * 0x10101));
                BitConverter.TryWriteBytes(block.AsSpan(0x200), 0xFFFF0000u | (uint)(index % 4)); // opaque by chance, few values
                BitConverter.TryWriteBytes(block.AsSpan(0x300), 0x7F000000u | (uint)index);
                return block;
            }).ToList();
            Equal((int?)color, LabelFieldSearch.Color(labels), "the place of many opaque colours");
            Equal((int?)null, LabelFieldSearch.Color(labels.Take(LabelFieldSearch.MinColorLabels - 1).ToList()), "too few labels");
            Equal((int?)null, LabelFieldSearch.Color(labels.Where((_, index) => index % 12 < 3).Concat(labels.Where((_, index) => index % 12 < 3)).Concat(labels.Where((_, index) => index % 12 < 3)).ToList()), "too few colours");
        }

        /// <summary>Boxes as 1.0's options hold them: the tick, a byte few of them set, and one that is no flag.</summary>
        private static List<byte[]> Boxes(int tick, int count) => Enumerable.Range(0, count).Select(index =>
        {
            var block = new byte[ElementBytes];
            block[tick] = (byte)(index % 5 < 3 ? 1 : 0);
            block[tick + 2] = (byte)(index % 13 == 0 ? 1 : 0);
            block[0x400] = (byte)(index % 3);
            block[0x404] = 1;
            return block;
        }).ToList();

        private static void ATickIsTheByteACrowdSplitsOn()
        {
            Equal((int?)0x612, CrowdFlag.Find(Boxes(0x612, 103), 0x50A), "the options' boxes");
            Equal((int?)null, CrowdFlag.Find(Boxes(0x612, CrowdFlag.MinControls - 1), 0x50A), "too few boxes");
            var unticked = Boxes(0x612, 60);
            unticked.ForEach(box => box[0x612] = 0);
            Equal((int?)null, CrowdFlag.Find(unticked, 0x50A), "nothing ticked: nothing to tell by");
            var two = Boxes(0x612, 103);
            two.ForEach(box => box[0x620] = box[0x612]);
            Equal((int?)null, CrowdFlag.Find(two, 0x50A), "two bytes that split alike: not chosen between");
        }

        private static void ACrowdSettlesAMovedTick()
        {
            var log = new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false);
            var controls = new ControlFields(new CompatibilityReport(log), () => 0);
            var asked = 0;
            controls.Crowd(ControlGroup.CheckBox, 0x60A, () =>
            {
                asked++;
                return Boxes(0x612, 103);
            });
            Equal(8, controls.Current(ControlGroup.CheckBox), "moved by 8, found with nobody ticking a box");
            controls.Crowd(ControlGroup.CheckBox, 0x60A, () =>
            {
                asked++;
                return Boxes(0x612, 103);
            });
            Equal(1, asked, "settled: the crowd is not read again");
            var remembered = controls.ProvedShifts().Where(field => field.Value != null).ToDictionary(field => field.Key, field => field.Value!.Value);

            var next = new ControlFields(new CompatibilityReport(log), () => 0);
            next.Recall(remembered);
            Equal(8, next.Current(ControlGroup.CheckBox), "the next session starts from there");
            Equal(0, next.Current(ControlGroup.Slider), "the others where measured");
        }

        private static void TheLikelyFocusIsReadAfterOneMove()
        {
            // As 1.0 keeps them: the focus, the hovered slot 0x18 after it with the same element, and the element left far after.
            const int measured = 0x820, lag = 8, hover = 0x18, focus = 0x838, left = 0xA70;
            static Dictionary<int, long> Slots(long now, long before, int at = focus) => new() { [measured] = 0, [at] = now, [at + lag] = 0, [at + hover] = now, [left] = before };
            var check = new FocusSlotCheck(measured, lag, hover);
            check.See(Slots(0x1000, 0));
            Equal((int?)focus, check.Likely, "at rest: the focus and the hovered slot hold the same control");
            check.See(Slots(0x2000, 0x1000));
            Equal((int?)focus, check.Likely, "one move: it took a new control and another slot the one it left");
            Equal((int?)null, check.Judged, "not settled yet");
            check.See(Slots(0x3000, 0x2000));
            check.See(Slots(0x2000, 0x3000));
            Equal((int?)focus, check.Judged, "three moves settle it, back and forth too");

            var healthy = new FocusSlotCheck(focus, lag, hover);
            healthy.See(Slots(0x1000, 0));
            healthy.See(Slots(0x2000, 0x1000));
            Equal((int?)null, healthy.Likely, "where measured: nothing else is read");
            healthy.See(Slots(0x3000, 0x2000));
            healthy.See(Slots(0x4000, 0x3000));
            Equal((int?)focus, healthy.Judged, "and it is settled there");

            // The passive tree: the free cursor fills the hovered slot alone, and a slot keeps the node it left.
            var tree = new FocusSlotCheck(focus, lag, hover);
            for (var node = 1; node <= 20; node++)
            {
                tree.See(new Dictionary<int, long> { [focus] = 0, [focus + hover] = 0x1000 * node, [left] = 0x1000 * (node - 1) });
            }

            Equal((int?)null, tree.Judged ?? tree.Likely, "a free cursor is no focus");

            // The hovered slot empties for a frame on each move, and the element left is kept a frame late.
            var late = new FocusSlotCheck(measured, lag, hover);
            late.See(Slots(0x1000, 0));
            for (var step = 2; step < 6; step++)
            {
                late.See(new Dictionary<int, long> { [measured] = 0, [focus] = 0x1000 * step, [focus + hover] = 0, [left] = 0x1000 * (step - 2) });
                late.See(Slots(0x1000 * step, 0x1000 * (step - 1)));
            }

            Equal((int?)focus, late.Judged, "the slots of one move change over two frames");
        }

        private static void AMenuThatSaysNothingIsNoticed()
        {
            // Presses two seconds apart, each judged a moment later; true when it is told.
            static bool Press(MuteMenu watch, int count, Func<int, MuteDirections> direction, bool menu = true, bool read = false)
            {
                var told = false;
                for (var press = 0; press < count; press++)
                {
                    told |= watch.Tick(press * 2000, direction(press), menu, read);
                    told |= watch.Tick((press * 2000) + MuteMenu.AnswerMs, MuteDirections.None, menu, read);
                }

                return told;
            }

            static MuteDirections UpDown(int press) => press % 2 == 0 ? MuteDirections.Up : MuteDirections.Down;
            var watch = new MuteMenu();
            Equal(true, Press(watch, MuteMenu.Presses, UpDown), "up and down, and nothing said");
            Equal(false, Press(watch, MuteMenu.Presses, UpDown), "told once");
            watch.Reset();
            Equal(true, Press(watch, MuteMenu.Presses, UpDown), "a new game process: again");
            Equal(false, Press(new MuteMenu(), MuteMenu.Presses - 1, UpDown), "too few presses");
            Equal(false, Press(new MuteMenu(), 20, _ => MuteDirections.Down), "one way alone may be a list's end");
            Equal(false, Press(new MuteMenu(), 20, UpDown, menu: false), "no menu up");
            Equal(false, Press(new MuteMenu(), 20, UpDown, read: true), "something is read");
            var quick = new MuteMenu();
            var told = false;
            for (var press = 0; press <= MuteMenu.Presses; press++)
            {
                told |= quick.Tick(press * 100, UpDown(press), true, false);
            }

            Equal(true, told, "quick presses count too, each judged by the next");
        }

        private static void WhatTheSearchesFoundIsForOneGameAndOneMod()
        {
            var fields = new Dictionary<string, int> { ["UiManager.Current"] = 0x838, ["Control.CheckBox"] = -8 };
            var text = LayoutMemory.Format("game1 mod1", fields);
            Equal(0x838, LayoutMemory.Parse(text, "game1 mod1")["UiManager.Current"], "read back");
            Equal(-8, LayoutMemory.Parse(text, "game1 mod1")["Control.CheckBox"], "a shift may be negative");
            Equal(0, LayoutMemory.Parse(text, "game2 mod1").Count, "another build of the game: nothing");
            Equal(0, LayoutMemory.Parse(text, "game1 mod2").Count, "another mod: its own numbers hold");
            Equal(0, LayoutMemory.Parse("rubbish", "game1 mod1").Count, "a broken file: nothing");

            var path = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "layout-memory.txt");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            System.IO.File.Delete(path);
            var memory = new LayoutMemory(path);
            Equal(0, memory.Recall("game1 mod1").Count, "no file yet");
            var proved = fields.ToDictionary(field => field.Key, field => (int?)field.Value);
            Equal(true, memory.Keep(proved), "kept");
            Equal(false, memory.Keep(proved), "nothing new to keep");
            Equal(2, new LayoutMemory(path).Recall("game1 mod1").Count, "the next session has them");
            var later = new LayoutMemory(path);
            later.Recall("game1 mod1");
            later.Keep(new Dictionary<string, int?> { ["Element.Text"] = 0x490 });
            Equal(3, new LayoutMemory(path).Recall("game1 mod1").Count, "a later find joins them");
            later.Keep(new Dictionary<string, int?> { ["Control.CheckBox"] = null });
            Equal(false, new LayoutMemory(path).Recall("game1 mod1").ContainsKey("Control.CheckBox"), "one proved where measured after all is dropped");
        }
    }
}
