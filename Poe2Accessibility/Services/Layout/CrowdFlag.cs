namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     An on/off byte found on a crowd of controls of one class, with nobody touching them: at its place every control
    ///     holds 0 or 1 and a fair part of them holds each. The options keep over a hundred check boxes loaded at once, and
    ///     only one byte of them splits so (measured on 1.0: 62 ticked and 41 not; the next one, 8 and 95). Pure.
    /// </summary>
    public static class CrowdFlag
    {
        /// <summary>
        ///     Controls the byte is judged on: the options' hundred. A small panel's boxes may all be unticked, and some other
        ///     byte of theirs split instead.
        /// </summary>
        public const int MinControls = 40;

        /// <summary>One in this many must hold the rarer value.</summary>
        private const int RareShare = 6;

        private const int MinRare = 4;

        /// <summary>
        ///     The byte's place from <paramref name="from"/> on: the one whose split is the evenest, twice as even as any
        ///     other's; null when the controls are too few or no byte stands out.
        /// </summary>
        public static int? Find(IReadOnlyList<byte[]> controls, int from)
        {
            if (controls.Count < MinControls)
            {
                return null;
            }

            var ranked = new List<(int Place, int Rare)>();
            var last = controls.Min(control => control.Length);
            for (var at = Math.Max(0, from); at < last; at++)
            {
                var on = 0;
                var flags = true;
                foreach (var control in controls)
                {
                    if (control[at] > 1)
                    {
                        flags = false;
                        break;
                    }

                    on += control[at];
                }

                if (flags && Math.Min(on, controls.Count - on) is var rare && rare > 0)
                {
                    ranked.Add((at, rare));
                }
            }

            var best = ranked.OrderByDescending(place => place.Rare).Take(2).ToList();
            return best.Count > 0 && best[0].Rare >= Math.Max(MinRare, controls.Count / RareShare) && (best.Count == 1 || best[1].Rare * 2 <= best[0].Rare)
                ? best[0].Place
                : null;
        }
    }
}
