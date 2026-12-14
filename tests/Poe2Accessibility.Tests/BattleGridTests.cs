namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     The Conquerors battlefield's positions by row, lane and side, and what a troop gains or loses against a lane's squads
    ///     (docs/research/conquerors-league.md "The battlefield's positions", "Matchups").
    /// </summary>
    public static class BattleGridTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheFortifiedGatesPositionsAreReadByRowLaneAndSide), TheFortifiedGatesPositionsAreReadByRowLaneAndSide),
            (nameof(AnotherCameraReadsTheSame), AnotherCameraReadsTheSame),
            (nameof(ThePlayersPositionsAloneAreNotEnough), ThePlayersPositionsAloneAreNotEnough),
            (nameof(AWeaknessAndAnEffectiveTroopAreSaid), AWeaknessAndAnEffectiveTroopAreSaid),
            (nameof(BlockedRangedAndResistedElementsAreSaid), BlockedRangedAndResistedElementsAreSaid),
            (nameof(ATroopWithNothingAgainstTheLaneSaysNothing), ATroopWithNothingAgainstTheLaneSaysNothing),
            (nameof(TheLanePreviewTellsTheOtherPosition), TheLanePreviewTellsTheOtherPosition),
            (nameof(TheLanePreviewTellsThisPositionWhenTheTroopCameFromTheOther), TheLanePreviewTellsThisPositionWhenTheTroopCameFromTheOther),
        };

        /// <summary>
        ///     The Fortified Gate's battle window in the game's child order (live 2026-12-13): the player's front positions as
        ///     measured while a troop was held; the back row and the enemy's along each lane, which narrows away from the camera.
        /// </summary>
        private static List<(double X, double Y)> FortifiedGate()
        {
            var backs = new (double X, double Y)[] { (80, 160), (456, 417), (832, 698), (1208, 979) };
            var lanes = new (double X, double Y)[] { (173, -146), (173, -125), (173, -118), (172, -110) };
            (double X, double Y) At(int lane, double steps) => (backs[lane].X + (lanes[lane].X * steps), backs[lane].Y + (lanes[lane].Y * steps));
            const double PlayerFront = 1, EnemyFront = 2.42, EnemyBack = 3.42;
            return new List<(double X, double Y)>
            {
                At(0, EnemyFront), At(0, PlayerFront), At(1, EnemyFront), At(1, PlayerFront), At(2, PlayerFront), At(3, EnemyFront), At(3, PlayerFront),
                At(0, EnemyBack), At(0, 0), At(1, EnemyBack), At(1, 0), At(2, EnemyBack), At(2, 0), At(3, EnemyBack), At(3, 0),
            };
        }

        private static readonly BattleCell[] FortifiedGateCells =
        {
            new(1, 4, true, true), new(1, 4, true, false), new(2, 4, true, true), new(2, 4, true, false), new(3, 4, true, false),
            new(4, 4, true, true), new(4, 4, true, false),
            new(1, 4, false, true), new(1, 4, false, false), new(2, 4, false, true), new(2, 4, false, false), new(3, 4, false, true),
            new(3, 4, false, false), new(4, 4, false, true), new(4, 4, false, false),
        };

        private static void TheFortifiedGatesPositionsAreReadByRowLaneAndSide()
        {
            var cells = BattleGrid.Read(FortifiedGate());
            Equal(true, cells is not null, "the layout is recognised");
            Equal(string.Join("; ", FortifiedGateCells), string.Join("; ", cells!), "each position's lane, row and side");
            Equal("Front row, lane 3 of 4", Announcements.BattlePlace(true, false, 3, 4), "a place of the player's");
            Equal("Enemy, back row, lane 1 of 4", Announcements.BattlePlace(false, true, 1, 4), "a place of the enemy's");
        }

        /// <summary>The right stick moves the camera: the same field drawn smaller, turned a little and elsewhere reads the same.</summary>
        private static void AnotherCameraReadsTheSame()
        {
            var turn = 8 * Math.PI / 180;
            var moved = FortifiedGate().Select(p => ((p.X * Math.Cos(turn) * 0.7) - (p.Y * Math.Sin(turn) * 0.7) + 300, (p.X * Math.Sin(turn) * 0.7) + (p.Y * Math.Cos(turn) * 0.7) - 120)).ToList();
            Equal(string.Join("; ", FortifiedGateCells), string.Join("; ", BattleGrid.Read(moved) ?? Array.Empty<BattleCell>()), "the same cells");
        }

        /// <summary>With a troop held only the player's positions show: two per lane say nothing of which line is a lane.</summary>
        private static void ThePlayersPositionsAloneAreNotEnough()
        {
            var players = FortifiedGate().Where((_, i) => !FortifiedGateCells[i].Enemy).ToList();
            Equal(true, BattleGrid.Read(players) is null, "no layout from the player's seven");
        }

        private static TroopCard Card(string name, string count, params string[] pictures) => new(name, count, pictures);

        private static readonly TroopCard Spearwoman = Card("Lancera faridun", "15", "icontaghuman", "icontaglightweight", "icontagmelee",
            "featureiconeffectiveagainstbeasts", "iconenemyresistancefireweak");

        private static readonly TroopCard Javelineer = Card("Lanzadora de jabalina faridun", "7", "icontaghuman", "icontagranged", "iconenemyresistancefireweak");

        private static void AWeaknessAndAnEffectiveTroopAreSaid()
        {
            var serpent = Card("Serpiente hechizante", "8", "icontagbeast", "icontagmelee", "featureicondazeshumans");
            Equal("Disadvantage: you take 100% more damage from Lancera faridun", TroopMatchup.Say(serpent, new[] { Spearwoman, Javelineer }), "the spearwoman is effective against beasts");
            var thaumaturge = Card("Taumaturgo de hierro", "15", "icontaghuman", "icontagranged", "featureicondamagefire");
            Equal("Advantage: you deal 100% more damage to Lancera faridun and Lanzadora de jabalina faridun", TroopMatchup.Say(thaumaturge, new[] { Spearwoman, Javelineer }), "fire on troops weak to it");
        }

        private static void BlockedRangedAndResistedElementsAreSaid()
        {
            var infantry = Card("Infantería pesada faridun", "14", "icontaghuman", "icontagmelee", "featureiconblocksrangedattacks");
            Equal("Advantage: you take 75% less damage from Lanzadora de jabalina faridun", TroopMatchup.Say(infantry, new[] { Javelineer }), "it blocks the javelins");
            var horror = Card("Horror alado", "23", "icontagundead", "icontagranged", "featureicondamagelightning");
            var golem = Card("Gólem", "4", "icontaggargantuan", "iconenemyresistancelightningstrong", "featureiconblocksrangedattacks");
            Equal("Disadvantage: you deal 50% less damage to Gólem; you deal 75% less damage to Gólem", TroopMatchup.Say(horror, new[] { golem }), "resisted and blocked");
        }

        private static void TheLanePreviewTellsTheOtherPosition()
        {
            // Live 2026-12-14: the Winged Horror held over front lane 1, the panel "Horror alado, 23" and "Tirador ezomita, 34".
            Equal(((string?)null, (string?)"Tirador ezomita, 34"), LanePreview.Read(new[] { "Tirador ezomita, 34" }, false), "the archer stands behind");
            Equal(((string?)null, (string?)string.Empty), LanePreview.Read(Array.Empty<string>(), false), "nothing behind");
            Equal(((string?)null, (string?)null), LanePreview.Read(new[] { "A, 1", "B, 2" }, false), "two mates: not a lane of two");
        }

        private static void TheLanePreviewTellsThisPositionWhenTheTroopCameFromTheOther()
        {
            // The Thaumaturge lifted from back lane 4 and held over front lane 4: "Reemplazar" would send the Serpent back.
            Equal(((string?)"Serpiente hechizante, 8", (string?)null), LanePreview.Read(new[] { "Serpiente hechizante, 8" }, true), "the serpent stands here");
            // The Cleaver lifted from back lane 2 and held over front lane 2, the Infantry there: no other card (live 2026-12-14).
            Equal(((string?)null, (string?)null), LanePreview.Read(Array.Empty<string>(), true), "no card: not known");
        }

        private static void ATroopWithNothingAgainstTheLaneSaysNothing()
        {
            var cleaver = Card("Hendidor ezomita", "30", "icontaghuman", "icontagmelee");
            Equal(string.Empty, TroopMatchup.Say(cleaver, new[] { Javelineer }), "no rule applies");
        }
    }
}
