namespace Poe2Accessibility
{
    /// <summary>Spoken strings of harmful ground underfoot and the way out of it (<see cref="Services.HazardZoneWatch"/>).</summary>
    public static partial class Announcements
    {
        /// <summary>Harmful ground of no known name.</summary>
        public static string HarmfulGround => T("Harmful ground", "Suelo peligroso");

        /// <summary>The player stepped into harmful ground, and the way out when one is known: "Quicksand, out left, 2 steps".</summary>
        public static string HazardEntered(string name, int? octant, int steps) =>
            octant is { } way ? T($"{name}, out {Way(way)}, {Steps(steps)}", $"{name}, sal hacia {Way(way)}, {Steps(steps)}") : name;

        /// <summary>An area modifier that covers the ground with harm, said first: "Danger: Area has patches of Ignited Ground".</summary>
        public static string DangerousModifier(string line) => T($"Danger: {line}", $"Peligro: {line}");

        /// <summary>The player is out of the harmful ground said on stepping in.</summary>
        public static string HazardLeft => T("Out", "Fuera");

        /// <summary>
        ///     A Trial's ground stays harmful at a firing trap only along this name: the spikes' rumble or the laser's beam, said
        ///     as the ground underfoot (<see cref="HazardEntered"/>).
        /// </summary>
        public static string TrapGround(Services.TrialTrap trap) => trap switch
        {
            Services.TrialTrap.Spikes => T("Spikes", "Pinchos"),
            Services.TrialTrap.Laser => T("Laser", "Láser"),
            _ => TrialTrapName(trap),
        };
    }
}
