namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     Which button is the mod button in a hideout's gameplay, where L3 is the game's editor toggle: the button that
    ///     only activates the secondary skill set (held, it shows the other set and fires nothing), on whatever button the
    ///     player put it (issue #20: a skill on LT, so every gesture on LT cast it). Found on the skill bar: the swap is an
    ///     action, not a skill, and it is the binding the button keeps in both sets (held, the button still shows it: "LT,
    ///     Activar set de habilidades secundario" in both, docs/research/skill-bar.md).
    /// </summary>
    public static class HideoutModButton
    {
        /// <summary>The left trigger's glyph file: the game's default place for the swap, and the mod button when none is found.</summary>
        public const string DefaultGlyph = "TriggerLeft";

        /// <summary>One binding of the skill bar: index (0..11 primary, 12..23 the same buttons' secondary), glyph file, what it fires, whether a skill.</summary>
        public sealed record Binding(int Index, string Glyph, string Bound, bool Skill);

        /// <summary>
        ///     The glyph file of the secondary set's button; null when no binding is it. An action the player put on the same
        ///     button in both sets (a flask on both) would look the same, so among several the one named with the
        ///     secondary set's title (the game's own words: "Activar set de habilidades secundario" holds "Set de
        ///     habilidades secundario") is taken; that title alone also finds it if the held button shows nothing.
        /// </summary>
        public static string? SwapGlyph(IReadOnlyList<Binding> bindings, string secondaryTitle)
        {
            var perSet = GameLayout.SkillSlot.ButtonsPerSet;
            var actions = bindings.Where(binding => binding.Index < perSet && !binding.Skill && binding.Bound.Length > 0 && PadBit(binding.Glyph) != 0).ToList();
            var mirrored = actions.Where(binding => bindings.Any(other => other.Index == binding.Index + perSet && other.Bound == binding.Bound)).ToList();
            if (mirrored.Count == 1)
            {
                return mirrored[0].Glyph;
            }

            var named = (mirrored.Count > 0 ? mirrored : actions)
                .Where(binding => secondaryTitle.Length > 0 && binding.Bound.Contains(secondaryTitle, StringComparison.OrdinalIgnoreCase)).ToList();
            return named.Count == 1 ? named[0].Glyph : null;
        }

        /// <summary>What a button fires in the primary set (a skill, a flask), or null when it is empty or not on the bar.</summary>
        public static string? BoundOn(IReadOnlyList<Binding> bindings, string glyph) =>
            bindings.FirstOrDefault(binding => binding.Index < GameLayout.SkillSlot.ButtonsPerSet && binding.Glyph == glyph && binding.Bound.Length > 0)?.Bound;

        /// <summary>The pad state's bit for a skill bar button's glyph file; 0 for one the pad reading does not know.</summary>
        public static uint PadBit(string glyph) => glyph switch
        {
            "Button4" => GameLayout.PadButtons.A,
            "Button3" => GameLayout.PadButtons.B,
            "Button1" => GameLayout.PadButtons.X,
            "Button2" => GameLayout.PadButtons.Y,
            "ShoulderButtonLeft" => GameLayout.PadButtons.LeftShoulder,
            "ShoulderButtonRight" => GameLayout.PadButtons.RightShoulder,
            "TriggerLeft" => GameLayout.PadButtons.LeftTrigger,
            "TriggerRight" => GameLayout.PadButtons.RightTrigger,
            "DPadUp" => GameLayout.PadButtons.DPadUp,
            "DPadDown" => GameLayout.PadButtons.DPadDown,
            "DPadLeft" => GameLayout.PadButtons.DPadLeft,
            "DPadRight" => GameLayout.PadButtons.DPadRight,
            _ => 0,
        };
    }
}
