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

        /// <summary>Stepping in, the way across where the player heads and the nearest way out: "Quicksand, across up 4 steps, out down 1 step".</summary>
        public static string HazardEnteredBoth(string name, int across, int acrossSteps, int @out, int outSteps) =>
            T($"{name}, across {Way(across)} {Steps(acrossSteps)}, out {Way(@out)} {Steps(outSteps)}",
              $"{name}, cruzar hacia {Way(across)} {Steps(acrossSteps)}, salir hacia {Way(@out)} {Steps(outSteps)}");

        /// <summary>A timed trap on the way strikes: wait.</summary>
        public static string TrapWait => T("Wait", "Espera");

        /// <summary>The timed trap on the way has stopped: pass now.</summary>
        public static string TrapNow => T("Now", "Ahora");

        /// <summary>The guide's route crosses harmful ground it cannot keep off, said three steps before it: "Cross quicksand, 4 steps".</summary>
        public static string RouteCrossing(string name, int steps) => T($"Cross {name}, {Steps(steps)}", $"Hay que cruzar {name}, {Steps(steps)}");

        /// <summary>
        ///     The glance at harmful ground ahead: "Quicksand up, 2 steps, 5 steps wide, round by the left" (0 steps: the player
        ///     stands in it; no width: its end is not seen; no way round said when none).
        /// </summary>
        public static string HazardGlance(string name, int octant, int steps, int? width, int? round)
        {
            var line = steps == 0 ? T($"In {name}, heading {Way(octant)}", $"En {name}, hacia {Way(octant)}") : T($"{name} {Way(octant)}, {Steps(steps)}", $"{name} hacia {Way(octant)}, a {Steps(steps)}");
            if (width is { } wide)
            {
                line += T($", {Steps(wide)} across", $", {Steps(wide)} de ancho");
            }

            if (steps > 0 && width != null)
            {
                line += round is { } side ? T($", round by {Way(side)}", $", se rodea por {Way(side)}") : T(", no way round", ", no se rodea");
            }

            return line;
        }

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
