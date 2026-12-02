namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>Harmful ground and the way out of it: shapes, the safe trail, the exit, what is said and the trap ticks ahead.</summary>
    public static class HazardZoneTests
    {
        private static readonly Func<Vector2, Vector2, bool> Open = (_, _) => true;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AShapeMeasuresFromItsEdge), AShapeMeasuresFromItsEdge),
            (nameof(TheTrailKeepsSpacedRecentSafePoints), TheTrailKeepsSpacedRecentSafePoints),
            (nameof(OutOfAKnownShapeIsTheNearestClearRingPoint), OutOfAKnownShapeIsTheNearestClearRingPoint),
            (nameof(WithoutAShapeTheWayOutIsBackAlongTheTrail), WithoutAShapeTheWayOutIsBackAlongTheTrail),
            (nameof(GroundIsSaidOnceSettledAndNotAgainSoon), GroundIsSaidOnceSettledAndNotAgainSoon),
            (nameof(TheGroundIsNamedByItsBuffOrItsFamily), TheGroundIsNamedByItsBuffOrItsFamily),
            (nameof(OnlyWhatLiesAheadOrBesideTicks), OnlyWhatLiesAheadOrBesideTicks),
            (nameof(TicksQuickenAndSwellNearTheEdge), TicksQuickenAndSwellNearTheEdge),
            (nameof(TheTrapTickIsTwoShortTicks), TheTrapTickIsTwoShortTicks),
            (nameof(MapModifiersOfHarmfulGroundAreToldApart), MapModifiersOfHarmfulGroundAreToldApart),
            (nameof(TrapsGiveTheirShapes), TrapsGiveTheirShapes),
            (nameof(APitsSizeIsLearntFromTheSlow), APitsSizeIsLearntFromTheSlow),
            (nameof(AFlamesTurnIsLearntFromTwoBurnsAgreeing), AFlamesTurnIsLearntFromTwoBurnsAgreeing),
        };

        private static void AShapeMeasuresFromItsEdge()
        {
            var pit = HazardShape.Circle("pit", new Vector2(100, 0), 50);
            Near(-50f, pit.Gap(new Vector2(100, 0)), "the centre is a radius inside");
            Near(50f, pit.Gap(Vector2.Zero), "outside, the distance to its edge");
            var beam = new HazardShape("beam", Vector2.Zero, new Vector2(1000, 0), 20);
            Near(-20f, beam.Gap(new Vector2(500, 0)), "on the beam's line");
            Near(30f, beam.Gap(new Vector2(500, 50)), "beside it, from its edge");
            Near(80f, beam.Gap(new Vector2(1100, 0)), "past its end, from the end");
            Equal(new Vector2(500, 0), beam.Nearest(new Vector2(500, 300)), "the nearest point of its line");
        }

        private static void TheTrailKeepsSpacedRecentSafePoints()
        {
            var trail = new SafeTrail();
            trail.Safe(Vector2.Zero, 0);
            trail.Safe(new Vector2(10, 0), 100);
            trail.Safe(new Vector2(30, 0), 200);
            Equal(2, trail.Points.Count(), "a point too near the last is not kept");
            trail.Harmed(new Vector2(35, 0));
            Equal(1, trail.Points.Count(), "a point the player is harmed on was not safe");
            trail.Safe(new Vector2(500, 0), SafeTrail.KeptMs + 1);
            Equal(new Vector2(500, 0), trail.Points.Single(), "old points are forgotten");
        }

        private static void OutOfAKnownShapeIsTheNearestClearRingPoint()
        {
            var pit = HazardShape.Circle("pit", Vector2.Zero, 200);
            var here = new Vector2(150, 0);
            var exit = HazardExit.Find(here, new[] { pit }, Array.Empty<Vector2>(), Open);
            Equal(true, exit != null, "a way out is found");
            Equal(true, pit.Gap(exit!.Value) >= HazardExit.MarginWorld, "clear of the pit by the margin");
            Equal(true, exit.Value.X > here.X, "away from the centre, the near side");
            var walledRight = HazardExit.Find(here, new[] { pit }, Array.Empty<Vector2>(), (from, to) => to.X <= from.X);
            Equal(true, walledRight!.Value.X <= here.X, "a wall on the near side sends the player across");
        }

        private static void WithoutAShapeTheWayOutIsBackAlongTheTrail()
        {
            var trail = new[] { new Vector2(-300, 0), new Vector2(-100, 0), new Vector2(400, 0) };
            Equal(new Vector2(-100, 0), HazardExit.Find(Vector2.Zero, Array.Empty<HazardShape>(), trail, Open), "the nearest point walked on safe");
            Equal(new Vector2(-300, 0), HazardExit.Find(Vector2.Zero, Array.Empty<HazardShape>(), trail, (_, to) => to.X != -100), "one behind a wall is passed over");
            var beam = new HazardShape("beam", new Vector2(-150, -500), new Vector2(-150, 500), 30);
            Equal(new Vector2(-300, 0), HazardExit.Find(Vector2.Zero, new[] { beam }, trail, (_, to) => to.X < 0), "one inside a known shape's margin is passed over");
            Equal(null, HazardExit.Find(Vector2.Zero, Array.Empty<HazardShape>(), Array.Empty<Vector2>(), Open), "no trail, no way");
        }

        private static void GroundIsSaidOnceSettledAndNotAgainSoon()
        {
            var news = new HazardNews();
            Equal(HazardNewsKind.None, news.Update("Quicksand", 0), "not at the first touch");
            Equal(HazardNewsKind.Entered, news.Update("Quicksand", HazardNews.SettleMs), "said once settled in it");
            Equal(HazardNewsKind.None, news.Update("Quicksand", HazardNews.SettleMs + 100), "said once");
            Equal(HazardNewsKind.Left, news.Update(null, 1000), "out is said");
            Equal(HazardNewsKind.None, news.Update("Quicksand", 2000), "back in at once…");
            Equal(HazardNewsKind.None, news.Update("Quicksand", 2000 + HazardNews.SettleMs), "…is not said again soon");
            Equal(HazardNewsKind.None, news.Update(null, 3000), "nor its way out");
            Equal(HazardNewsKind.None, news.Update("Quicksand", 3000), "touched");
            Equal(HazardNewsKind.None, news.Update(null, 3100), "an edge brushed is not said either way");
            news.Update("Burning", 20000);
            Equal(HazardNewsKind.Entered, news.Update("Burning", 20000 + HazardNews.SettleMs), "other ground is said");
        }

        private static void TheGroundIsNamedByItsBuffOrItsFamily()
        {
            var names = new Dictionary<string, string> { ["quicksand_display_buff"] = "Arenas movedizas", ["ground_fire_burn"] = "Quemadura" };
            string NameOf(string id) => names.GetValueOrDefault(id, string.Empty);
            Equal("Quemadura", HazardNames.Pick("ground_fire_burn", new[] { "ground_fire_burn" }, NameOf), "its own name");
            Equal("Arenas movedizas", HazardNames.Pick("quicksand_aura", new[] { "quicksand_aura", "quicksand_display_buff" }, NameOf), "its family's");
            Equal(string.Empty, HazardNames.Pick("vortex_79", new[] { "vortex_79", "quicksand_display_buff" }, NameOf), "none of another family");
        }

        private static void OnlyWhatLiesAheadOrBesideTicks()
        {
            var right = new Vector2(1, 0);
            Equal(true, TrapAhead.IsAhead(right, 200, right), "ahead where the stick points");
            Equal(false, TrapAhead.IsAhead(right, 200, -right), "behind");
            Equal(false, TrapAhead.IsAhead(right, 200, right * 0.3f), "the stick barely pushed");
            Equal(false, TrapAhead.IsAhead(right, TrapAhead.AheadWorld + 1, right), "too far ahead");
            Equal(true, TrapAhead.IsAhead(right, TrapAhead.BesideWorld, Vector2.Zero), "right beside, whatever the stick");
            Equal(false, TrapAhead.IsAhead(right, -10, right), "inside is not ahead");
            Equal(true, TrapAhead.IsAhead(new Vector2(1, 0.9f), 200, right), "within 45 degrees");
            Equal(false, TrapAhead.IsAhead(new Vector2(1, 1.2f), 200, right), "past 45 degrees");
        }

        private static void TicksQuickenAndSwellNearTheEdge()
        {
            Equal(300, TrapAhead.IntervalMs(0), "every 0.3 s at the edge");
            Equal(1600, TrapAhead.IntervalMs(TrapAhead.AheadWorld), "every 1.6 s at the far end");
            Near(1f, TrapAhead.Gain(0), "full at the edge");
            Near(0.35f, TrapAhead.Gain(TrapAhead.AheadWorld), "a third far off");
        }

        private static void TheTrapTickIsTwoShortTicks()
        {
            var tick = CueSynth.TrapTick(44100);
            Near(0.09f, tick.Length / 44100f, "18 ms, a 50 ms gap, 22 ms", 0.002f);
            Near(0.8f, tick.Max(MathF.Abs), "its peak", 0.001f);
            Near(0f, tick[(int)(0.04f * 44100)], "silence between the ticks");
        }

        private static void MapModifiersOfHarmfulGroundAreToldApart()
        {
            Equal(true, AreaModifiers.IsHarmfulGround("map_base_ground_fire_damage_to_deal_per_10_seconds"), "ignited ground");
            Equal(true, AreaModifiers.IsHarmfulGround("map_ground_ice_base_magnitude"), "chilled ground");
            Equal(true, AreaModifiers.IsHarmfulGround("map_monsters_drop_ground_fire_on_death_base_radius"), "burning ground on death");
            Equal(false, AreaModifiers.IsHarmfulGround("map_ground_consecrated_life_regeneration_rate_per_minute_%"), "consecrated ground heals");
            Equal(false, AreaModifiers.IsHarmfulGround("map_monsters_movement_speed_+%"), "another modifier");
        }

        private static void TrapsGiveTheirShapes()
        {
            var pit = TrapShapes.Of(TrialTrap.Quicksand, Vector2.Zero, 0f, false, 300f, null).ToList();
            Equal(1, pit.Count, "quicksand is one circle");
            Equal(TrapGround.Guides, pit[0].Role, "its slow tells the harm, the circle the way");
            Near(300f, pit[0].Shape.Radius, "of the pit's radius as learnt");
            Equal(0, TrapShapes.Of(TrialTrap.Spikes, Vector2.Zero, 0f, false, 0f, null).Count(), "spikes at rest are hidden");
            var spike = TrapShapes.Of(TrialTrap.Spikes, Vector2.Zero, 0f, true, 0f, null).Single();
            Equal(TrapGround.Harms, spike.Role, "rumbling, they harm");
            Near(65.2f, spike.Shape.Radius, "6 cells", 0.1f);
            Equal(0, TrapShapes.Of(TrialTrap.Laser, Vector2.Zero, 0f, true, 0f, null).Count(), "a flame's jets while their turn is unknown");
            var jets = TrapShapes.Of(TrialTrap.Laser, Vector2.Zero, MathF.PI / 2, true, 0f, 0f).Select(found => found.Shape).ToList();
            Equal(4, jets.Count, "four jets");
            Near(-TrapShapes.FlameHalfWidth, jets.Min(jet => jet.Gap(new Vector2(0, 500))), "one along the facing");
            Equal(true, jets.All(jet => jet.Gap(new Vector2(300, 300)) > 0f), "none on the diagonal");
            Equal(TrapGround.Marks, TrapShapes.Of(TrialTrap.Mine, Vector2.Zero, 0f, false, 0f, null).Single().Role, "a mine is only ticked");
        }

        private static void APitsSizeIsLearntFromTheSlow()
        {
            var pits = new PitSizes();
            Near(TrapShapes.LargeQuicksandRadius, pits.Radius(1), "the larger until known");
            Equal(false, pits.Observe(1, 400, false), "out of a large pit's reach tells nothing");
            Equal(true, pits.Observe(1, 300, false), "unslowed where a large pit would slow: the smaller");
            Near(TrapShapes.QuicksandRadius, pits.Radius(1), "learnt");
            Equal(false, pits.Observe(1, 400, true), "kept once learnt");
            Equal(true, pits.Observe(2, 400, true), "slowed past the smaller's reach: the larger");
            Near(TrapShapes.LargeQuicksandRadius, pits.Radius(2), "learnt too");
            Equal(false, pits.Observe(3, 280, true), "slowed within a step of the smaller's edge: either");
        }

        private static void AFlamesTurnIsLearntFromTwoBurnsAgreeing()
        {
            var cross = new FlameCross();
            Equal(false, cross.Burnt(MathF.PI / 2 + 0.05f), "one burn is not enough");
            Equal(true, cross.Burnt(-0.1f), "two on straight arms");
            Near(0f, cross.Turn, "the jets on the facing's axes");
            var diagonal = new FlameCross();
            diagonal.Burnt(MathF.PI / 4);
            diagonal.Burnt(3 * MathF.PI / 4 + 0.1f);
            Near(MathF.PI / 4, diagonal.Turn, "on the diagonals");
            diagonal.Burnt(0f);
            Equal(null, diagonal.Turn, "burns that disagree: the jets may turn, unknown again");
        }
    }
}
