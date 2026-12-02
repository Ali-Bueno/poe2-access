namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The radar's distances stretched by the player's pace, and the unexplored mark looked at again (docs/radar.md).</summary>
    internal static class RadarPaceTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AFasterPaceTellsTheWallSooner), AFasterPaceTellsTheWallSooner),
            (nameof(AWallHeardRunningHoldsWhenThePaceFalls), AWallHeardRunningHoldsWhenThePaceFalls),
            (nameof(AWayHeardSeenSoundsAgainWhenItLeadsOntoUnseenGround), AWayHeardSeenSoundsAgainWhenItLeadsOntoUnseenGround),
            (nameof(AMarkThatFlickersOrRepeatsSoonIsNotHeard), AMarkThatFlickersOrRepeatsSoonIsNotHeard),
        };

        private static RadarSensor Sensor() => new(new RadarThresholds(20, 15, 3, 200, 100, 500));

        private static void AFasterPaceTellsTheWallSooner()
        {
            var axis = new Vector2(1, 0);
            var walking = Sensor();
            var running = Sensor();
            var x = 0f;
            RadarReading? walk = null;
            RadarReading? run = null;
            walking.Update(0, Vector2.Zero, axis, new PassageScan.Result(40, false), false);
            running.Update(0, Vector2.Zero, axis, new PassageScan.Result(40, false), false, 2f);
            for (var at = 50L; at <= 400; at += 50)
            {
                x += 1f;
                var scan = new PassageScan.Result(25, false); // a wall 25 cells ahead: past walking's 15, within twice it
                walk ??= walking.Update(at, new Vector2(x, 0), axis, scan, false);
                run ??= running.Update(at, new Vector2(x, 0), axis, scan, false, 2f);
            }

            Equal(null, walk, "walking, a wall 25 cells off is still open floor");
            Equal(RadarReading.Wall, run, "at twice the pace the same wall is within the half second");
        }

        private static void AWallHeardRunningHoldsWhenThePaceFalls()
        {
            var sensor = Sensor();
            var axis = new Vector2(1, 0);
            var x = 0f;
            RadarReading? Step(long at, float depth, float pace)
            {
                x += 1f;
                return sensor.Update(at, new Vector2(x, 0), axis, new PassageScan.Result(depth, false), false, pace);
            }

            Step(0, 60, 2f);
            RadarReading? heard = null;
            for (var at = 50L; at <= 250; at += 50)
            {
                heard ??= Step(at, 30, 2f);
            }

            Equal(RadarReading.Wall, heard, "running, a wall 30 cells off is heard");
            for (var at = 300L; at <= 700; at += 50)
            {
                Equal(null, Step(at, 30, 1f), $"slowing to a walk at {at} ms does not read the same wall open");
            }
        }

        private static void AWayHeardSeenSoundsAgainWhenItLeadsOntoUnseenGround()
        {
            var watch = new RadarMarkWatch(10, 3000);
            watch.Heard(RadarMark.None, Vector2.Zero);
            Equal(false, watch.Check(0, Vector2.Zero, RadarMark.None), "seen floor heard as such: nothing new");
            Equal(false, watch.Check(250, new Vector2(5, 0), RadarMark.GoesOn), "unseen ground comes in sight: not yet held");
            Equal(false, watch.Check(500, new Vector2(9, 0), RadarMark.GoesOn), "held, but not over the walk yet");
            Equal(true, watch.Check(750, new Vector2(16, 0), RadarMark.GoesOn), "held over the walk: the way sounds again, marked");
            Equal(false, watch.Check(1000, new Vector2(30, 0), RadarMark.GoesOn), "said once");
            Equal(false, watch.Check(4000, new Vector2(45, 0), RadarMark.DeadEnd), "a dead end found must hold too");
            Equal(true, watch.Check(4250, new Vector2(56, 0), RadarMark.DeadEnd), "the way turned out a dead end: one pip");

            var primed = new RadarMarkWatch(10, 3000);
            Equal(false, primed.Check(0, Vector2.Zero, RadarMark.GoesOn), "the first look after a reset is silent");
            Equal(false, primed.Check(250, new Vector2(20, 0), RadarMark.GoesOn), "and stands as heard");
        }

        private static void AMarkThatFlickersOrRepeatsSoonIsNotHeard()
        {
            var watch = new RadarMarkWatch(10, 3000);
            watch.Heard(RadarMark.None, Vector2.Zero);
            for (var i = 1; i <= 20; i++)
            {
                var mark = i % 2 == 0 ? RadarMark.GoesOn : RadarMark.None;
                Equal(false, watch.Check(i * 250L, new Vector2(i * 4, 0), mark), $"a mark that comes and goes each look ({i}) is not news");
            }

            var field = new RadarMarkWatch(10, 3000);
            field.Heard(RadarMark.None, Vector2.Zero);
            field.Check(0, Vector2.Zero, RadarMark.GoesOn);
            Equal(true, field.Check(250, new Vector2(12, 0), RadarMark.GoesOn), "unseen ground ahead held over the walk");
            field.Check(500, new Vector2(14, 0), RadarMark.None);
            Equal(false, field.Check(750, new Vector2(26, 0), RadarMark.None), "seen again: quiet");
            field.Check(1000, new Vector2(28, 0), RadarMark.GoesOn);
            Equal(false, field.Check(1250, new Vector2(40, 0), RadarMark.GoesOn), "unseen again within the repeat time: quiet");
            Equal(true, field.Check(3500, new Vector2(60, 0), RadarMark.GoesOn), "after it, heard again");
        }
    }
}
