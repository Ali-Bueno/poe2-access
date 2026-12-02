namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;

    /// <summary>How a trap's shape tells harmful ground.</summary>
    public enum TrapGround
    {
        /// <summary>Inside the shape is harmful ground (spikes rumbling): said before the blow lands.</summary>
        Harms,

        /// <summary>The harm is told by its buff on the player; the shape, not exact, guides out and ticks ahead (a pit, a flame).</summary>
        Guides,

        /// <summary>A trap stepped on: only ticked as the player nears it.</summary>
        Marks,
    }

    /// <summary>
    ///     The ground a Trial's trap harms, from its files (docs/research/trials-and-campaign.md §1.8): a quicksand pit always,
    ///     spikes while they rumble, a flame turret's four jets while it fires once their turn is known. Pure.
    /// </summary>
    public static class TrapShapes
    {
        /// <summary>The pit's ground: GroundEffects row 277 (its art, quicksand_01.ao) +0x28 (LIKELY, unmeasured live).</summary>
        public const float QuicksandRadius = 225f;

        /// <summary>CGESanctumQuicksandLarge's "active_skill_area_of_effect_radius_+%_final" 100 doubles it.</summary>
        public const float LargeQuicksandRadius = 2 * QuicksandRadius;

        /// <summary>GSSanctumGroundSpikeExplode (GeometryAttack row 1874): a circle of radius 6 cells.</summary>
        public const float SpikeRadius = 6 * AttackAreas.WorldPerCell;

        /// <summary>The flame turret's drawn jet (LIKELY): its four LaserOrigin bones play incinerate.ao this far out.</summary>
        public const float FlameLength = 750f;

        /// <summary>The jet's half-width at its end: GSSanctumFlamethrowerTurret's cone of 8 degrees.</summary>
        public static readonly float FlameHalfWidth = FlameLength * MathF.Tan(4f * MathF.PI / 180f);

        /// <summary>Its four jets stand 90 degrees apart (the LaserOrigin1-4 bones' rest pose).</summary>
        private const int FlameJets = 4;

        /// <param name="pitRadius">The pit's radius as learnt (<see cref="PitSizes"/>).</param>
        /// <param name="flameTurn">The jets' turn from the turret's facing (<see cref="FlameCross"/>); null while unknown.</param>
        public static IEnumerable<(HazardShape Shape, TrapGround Role)> Of(TrialTrap kind, Vector2 at, float rotation, bool firing, float pitRadius, float? flameTurn)
        {
            var name = Announcements.TrapGround(kind);
            switch (kind)
            {
                case TrialTrap.Quicksand:
                    yield return (HazardShape.Circle(name, at, pitRadius), TrapGround.Guides);
                    break;
                case TrialTrap.Spikes when firing:
                    yield return (HazardShape.Circle(name, at, SpikeRadius), TrapGround.Harms);
                    break;
                case TrialTrap.Laser when firing && flameTurn is { } turn && !float.IsNaN(rotation):
                    for (var jet = 0; jet < FlameJets; jet++)
                    {
                        var (sin, cos) = MathF.SinCos(rotation + turn + (jet * 2f * MathF.PI / FlameJets));
                        yield return (new HazardShape(name, at, at + (new Vector2(cos, sin) * FlameLength), FlameHalfWidth), TrapGround.Guides);
                    }

                    break;
                case TrialTrap.Mine or TrialTrap.PressurePlate or TrialTrap.TimeTrap:
                    yield return (HazardShape.Circle(name, at, 0f), TrapGround.Marks);
                    break;
            }
        }
    }

    /// <summary>
    ///     Which of the two quicksand pits each one is (their skills differ only in size, and nothing tells which a pit casts):
    ///     the larger until the player is out of its slow where only the smaller would leave it, or slowed where only the larger reaches. Pure.
    /// </summary>
    public sealed class PitSizes
    {
        /// <summary>The slow's buff (BuffDefinitions row 861 "quicksand_aura") lags the walk: a step of doubt either way.</summary>
        public const float MarginWorld = 100f;

        /// <summary>The pit's slow on the player: "quicksand_aura" and its family.</summary>
        public const string SlowFamily = "quicksand_";

        private readonly Dictionary<uint, float> known = new();

        public void Reset() => this.known.Clear();

        public float Radius(uint pit) => this.known.TryGetValue(pit, out var radius) ? radius : TrapShapes.LargeQuicksandRadius;

        /// <summary>The player <paramref name="distance"/> from the nearest pit's centre, slowed by quicksand or not.</summary>
        public bool Observe(uint pit, float distance, bool slowed)
        {
            if (this.known.ContainsKey(pit))
            {
                return false;
            }

            if (slowed && distance > TrapShapes.QuicksandRadius + MarginWorld)
            {
                this.known[pit] = TrapShapes.LargeQuicksandRadius;
                return true;
            }

            if (!slowed && distance < TrapShapes.LargeQuicksandRadius - MarginWorld)
            {
                this.known[pit] = TrapShapes.QuicksandRadius;
                return true;
            }

            return false;
        }
    }

    /// <summary>
    ///     The flame turret's jets lie on its model's axes, but whether those are its facing's or a quarter of a right angle off is
    ///     not in the files: learnt from where the player was burnt, on a straight arm or a diagonal one, two burns agreeing. Pure.
    /// </summary>
    public sealed class FlameCross
    {
        /// <summary>A burn within this of an arm (degrees) counts for it: the jet's 8-degree cone and the player's body.</summary>
        public const float ToleranceDegrees = 15f;

        private const int Agreeing = 2;
        private int straight;
        private int diagonal;

        /// <summary>The jets' turn from the facing (radians); null until known, or when burns disagree (the jets may turn).</summary>
        public float? Turn => this.straight >= Agreeing && this.diagonal == 0 ? 0f : this.diagonal >= Agreeing && this.straight == 0 ? MathF.PI / 4f : null;

        /// <summary>A burn at <paramref name="bearing"/> (radians) from the turret's facing; true when it made the turn known.</summary>
        public bool Burnt(float bearing)
        {
            var was = this.Turn;
            var degrees = (((bearing * 180f / MathF.PI) % 90f) + 90f) % 90f;
            if (MathF.Min(degrees, 90f - degrees) <= ToleranceDegrees)
            {
                this.straight++;
            }
            else if (MathF.Abs(degrees - 45f) <= ToleranceDegrees)
            {
                this.diagonal++;
            }

            return was == null && this.Turn != null;
        }
    }
}
