namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using static Check;

    /// <summary>
    ///     The extractor's blow of a clip (<see cref="ClipHits"/>, <see cref="ClipView"/>): views of other clips, a leap's landing and a
    ///     clip's sole event moment; docs/research/dodge-timing.md, "Untimed boss attacks".
    /// </summary>
    public static class ClipHitTests
    {
        private const string Amd = "rig.amd";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ViewsAreParsedWithTheirSpan), ViewsAreParsedWithTheirSpan),
            (nameof(AViewTakesItsSourcesDamagePattern), AViewTakesItsSourcesDamagePattern),
            (nameof(AViewIsCutToItsSpan), AViewIsCutToItsSpan),
            (nameof(AViewsOwnMarksWin), AViewsOwnMarksWin),
            (nameof(AViewExcludingNamedEventsHasNoContact), AViewExcludingNamedEventsHasNoContact),
            (nameof(ALeapLandsAtHitGround), ALeapLandsAtHitGround),
            (nameof(ASoleEventMomentTimesTheClip), ASoleEventMomentTimesTheClip),
            (nameof(SeveralMomentsOrALeadStayUntimed), SeveralMomentsOrALeadStayUntimed),
            (nameof(AChildAoKeepsInheritedMarks), AChildAoKeepsInheritedMarks),
        };

        /// <summary>An .ao whose AnimationController holds <paramref name="views"/> and <paramref name="clips"/>, with an optional Melee section.</summary>
        private static string Ao(string views, string clips, string melee = "", string extends = "Metadata/Parent") =>
            $"version 3\nextends \"{extends}\"\n\nAnimationController\n{{\n\tmetadata = \"{Amd}\"\n{views}\tanimations = '[{clips}]'\n}}\n" +
            (melee.Length > 0 ? $"\nMelee\n{{\n\tanimations = '[{melee}]'\n}}\n" : string.Empty);

        private static string Clip(string name, params (string Event, double Seconds)[] events) =>
            $"{{ \"name\": \"{name}\", \"events\": [{string.Join(", ", Array.ConvertAll(events, e => $"{{ \"type\": \"StandardEventType\", \"time\": {e.Seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}, \"name\": \"{e.Event}\" }}"))}] }}";

        private static string AmdClips(params (string Name, int Length)[] clips) =>
            string.Concat(Array.ConvertAll(clips, c => $"\"{c.Name}\"\n\tonce\n\t{c.Length}\n\t0\n"));

        /// <summary>The blow of <paramref name="clip"/> read through the extractor's readers from in-memory files.</summary>
        private static (int Ms, HitSource Source)? Hit(Dictionary<string, string> files, string ao, string clip, bool lead = false) => Hit(files, ao, clip, out _, lead);

        private static (int Ms, HitSource Source)? Hit(Dictionary<string, string> files, string ao, string clip, out ClipTimes times, bool lead = false)
        {
            var reader = new MonsterAnimationFiles(path => files.TryGetValue(path, out var text) ? Encoding.Unicode.GetBytes(text) : null);
            var animated = reader.Ao(ao);
            times = ClipHits.TimesOf(animated, reader.Amd(Amd), clip);
            return ClipHits.Of(times, lead);
        }

        private static void ViewsAreParsedWithTheirSpan()
        {
            var views = ClipView.Parse(
                "\tview_of = \"submerge_01\"\n\t\tview_name = \"submerge_idle_01\"\n\t\tview_begin = 990\n\t\tview_looping = true\n" +
                "\t\tview_exclude_event = \"StandardEvent\"\n\tview_of = \"submerge_dive_01\"\n\t\tview_name = \"submerge_dive_01_01\"\n\t\tview_end = 650\n");
            Equal(2, views.Count, "two views (the Mud Burrower's head)");
            Equal(new ClipView("submerge_idle_01", "submerge_01", 990, null, false), views[0], "a looping idle from 990 ms, its events dropped");
            Equal(new ClipView("submerge_dive_01_01", "submerge_dive_01", 0, 650, true), views[1], "the dive's first 650 ms");
            Equal((int?)150, views[1].Map(150), "an event inside the span");
            Equal((int?)null, views[1].Map(700), "an event past its end");
            Equal(650, views[1].Length(1200), "a view's length is its span");
            Equal(210, views[0].Length(1200), "or what is left of the source after its start");
        }

        private static void AViewTakesItsSourcesDamagePattern()
        {
            // Brakkus's holy_combo_01 is a view of combo_01, which marks its blow only by a damage pattern (learnt live at 759 ms).
            var files = new Dictionary<string, string>
            {
                ["guard.ao"] = Ao("\tview_of = \"combo_01\"\n\t\tview_name = \"holy_combo_01\"\n\t\tview_exclude_event = \"SoundEvent\"\n",
                    Clip("combo_01", ("start_target_update", 0.0), ("combo_impact", 2.27)),
                    "{ \"name\": \"combo_01\", \"melee_data\": { \"damage_patterns\": [ { \"shape\": \"Cone\", \"key_frames\": [ [ 0.2165, 0.0 ] ] } ] } }"),
                [Amd] = AmdClips(("combo_01", 3266)),
            };
            Equal(((int Ms, HitSource Source)?)(707, HitSource.DamagePattern), Hit(files, "guard.ao", "holy_combo_01", out var times), "the source's key frame");
            Equal(3266, times.Length, "and its length");
            Equal(true, times.Viewed, "timed through the view");
        }

        private static void AViewIsCutToItsSpan()
        {
            var files = new Dictionary<string, string>
            {
                ["head.ao"] = Ao("\tview_of = \"dive_01\"\n\t\tview_name = \"dive_01_02\"\n\t\tview_begin = 650\n",
                    Clip("dive_01", ("contact", 0.2), ("contact", 0.9))),
                [Amd] = AmdClips(("dive_01", 1200)),
            };
            Equal(((int Ms, HitSource Source)?)(250, HitSource.Contact), Hit(files, "head.ao", "dive_01_02", out var times), "the contact after the view's start, from it");
            Equal(550, times.Length, "the rest of the dive");
        }

        private static void AViewsOwnMarksWin()
        {
            // The reactor centipede's storm_ball_02 views storm_ball_01 (contact 0.9 s) but lists its own contact at 1.0 s.
            var files = new Dictionary<string, string>
            {
                ["centipede.ao"] = Ao("\tview_of = \"storm_ball_01\"\n\t\tview_name = \"storm_ball_02\"\n",
                    Clip("storm_ball_01", ("contact", 0.9)) + ", " + Clip("storm_ball_02", ("contact", 1.0))),
                [Amd] = AmdClips(("storm_ball_01", 2466)),
            };
            Equal(((int Ms, HitSource Source)?)(1000, HitSource.Contact), Hit(files, "centipede.ao", "storm_ball_02", out var times), "its own contact");
            Equal(2466, times.Length, "the length still from the source");
        }

        private static void AViewExcludingNamedEventsHasNoContact()
        {
            var files = new Dictionary<string, string>
            {
                ["boss.ao"] = Ao("\tview_of = \"emerge_01\"\n\t\tview_name = \"emerge_idle_01\"\n\t\tview_exclude_event = \"StandardEvent\"\n",
                    Clip("emerge_01", ("contact", 0.5))),
                [Amd] = AmdClips(("emerge_01", 2000)),
            };
            Equal(((int Ms, HitSource Source)?)null, Hit(files, "boss.ao", "emerge_idle_01"), "an idle pose drops the source's contact");
        }

        private static void ALeapLandsAtHitGround()
        {
            // Brakkus's leapslam_01: no contact; the leap was learnt live at 858 ms.
            var files = new Dictionary<string, string>
            {
                ["guard.ao"] = Ao(string.Empty,
                    Clip("leapslam_01", ("leave_ground", 0.334), ("hit_ground", 0.815), ("create_wall", 0.837), ("slam", 0.84)) + ", " +
                    Clip("attack_01", ("hit_ground", 0.2), ("contact", 0.6))),
                [Amd] = AmdClips(("leapslam_01", 1500), ("attack_01", 1000)),
            };
            Equal(((int Ms, HitSource Source)?)(815, HitSource.Landing), Hit(files, "guard.ao", "leapslam_01"), "the landing");
            Equal(((int Ms, HitSource Source)?)(600, HitSource.Contact), Hit(files, "guard.ao", "attack_01"), "a contact still wins");
        }

        private static void ASoleEventMomentTimesTheClip()
        {
            var files = new Dictionary<string, string>
            {
                ["miller.ao"] = Ao(string.Empty,
                    Clip("charge_end_01", ("swipe", 0.215)) + ", " +
                    Clip("heavy_slam_pillar_01", ("footstep", 0.3), ("rect_slam", 1.162), ("sunder", 1.167), ("move", 1.5), ("audio", 0.0))),
                [Amd] = AmdClips(("charge_end_01", 1000), ("heavy_slam_pillar_01", 3766)),
            };
            Equal(((int Ms, HitSource Source)?)(215, HitSource.SoleEvent), Hit(files, "miller.ao", "charge_end_01"), "the Miller's swipe (learnt live at 330-344 ms)");
            Equal(((int Ms, HitSource Source)?)(1162, HitSource.SoleEvent), Hit(files, "miller.ao", "heavy_slam_pillar_01"), "the Quadrilla's two names of one moment, rig events aside");
        }

        private static void SeveralMomentsOrALeadStayUntimed()
        {
            var files = new Dictionary<string, string>
            {
                ["priest.ao"] = Ao(string.Empty,
                    Clip("blood_volley_01", ("proj1", 3.068), ("proj2", 3.617), ("proj3", 4.696)) + ", " + Clip("channel_start_01", ("beam_start", 0.6))),
                [Amd] = AmdClips(("blood_volley_01", 6333), ("channel_start_01", 1000)),
            };
            Equal(((int Ms, HitSource Source)?)null, Hit(files, "priest.ao", "blood_volley_01"), "three moments: which one is the blow is not in the files");
            Equal(((int Ms, HitSource Source)?)null, Hit(files, "priest.ao", "channel_start_01", lead: true), "a lead stage's event is its hand-off");
            Equal(((int Ms, HitSource Source)?)(600, HitSource.SoleEvent), Hit(files, "priest.ao", "channel_start_01"), "the same clip on a stage nothing follows");
        }

        private static void AChildAoKeepsInheritedMarks()
        {
            // A map variant of the Miller lists ground_slam_01 again with no contact: its parent's contact still times it.
            var files = new Dictionary<string, string>
            {
                ["parent.ao"] = Ao(string.Empty, Clip("ground_slam_01", ("contact", 1.803))),
                ["child.ao"] = Ao(string.Empty, Clip("ground_slam_01", ("smash", 1.9)), extends: "parent"),
                [Amd] = AmdClips(("ground_slam_01", 3000)),
            };
            Equal(((int Ms, HitSource Source)?)(1803, HitSource.Contact), Hit(files, "child.ao", "ground_slam_01"), "the inherited contact");
        }
    }
}
