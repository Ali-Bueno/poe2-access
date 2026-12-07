namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The hideout's mod button: the secondary skill set's button, wherever it is bound (<see cref="HideoutModButton"/>, issue #20).</summary>
    public static class HideoutModButtonTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheSwapIsTheActionBothSetsShow), TheSwapIsTheActionBothSetsShow),
            (nameof(TheSwapMovedOffTheTriggerIsFound), TheSwapMovedOffTheTriggerIsFound),
            (nameof(AnActionInBothSetsIsToldApartByTheSetTitle), AnActionInBothSetsIsToldApartByTheSetTitle),
            (nameof(NoSwapLeavesTheTriggerAndSaysWhatItFires), NoSwapLeavesTheTriggerAndSaysWhatItFires),
        };

        private const string Swap = "Activar set de habilidades secundario";
        private const string Title = "Set de habilidades secundario";

        private static HideoutModButton.Binding B(int index, string glyph, string bound, bool skill = false) => new(index, glyph, bound, skill);

        /// <summary>The bar read live on 2026-10-23 (docs/research/skill-bar.md): LT swap in both sets.</summary>
        private static void TheSwapIsTheActionBothSetsShow()
        {
            var bar = new[]
            {
                B(3, "TriggerLeft", Swap), B(2, "ShoulderButtonLeft", string.Empty), B(11, "DPadDown", "Alternar mapa"),
                B(8, "DPadLeft", "Usar frasco de vida"), B(7, "Button4", "Interactuar"), B(4, "Button1", "Saeta básica", true),
                B(6, "Button3", "Esquivar rodando/Esprintar"), B(1, "TriggerRight", "Saetas de fragmentación", true),
                B(15, "TriggerLeft", Swap), B(14, "ShoulderButtonLeft", string.Empty), B(23, "DPadDown", "Contexto 2"), B(20, "DPadLeft", "Contexto 3"),
            };
            Equal("TriggerLeft", HideoutModButton.SwapGlyph(bar, Title), "the swap on LT");
            Equal(GameLayout.PadButtons.LeftTrigger, HideoutModButton.PadBit("TriggerLeft"), "LT's bit");
        }

        private static void TheSwapMovedOffTheTriggerIsFound()
        {
            var bar = new[] { B(3, "TriggerLeft", "Golpe de escarcha", true), B(0, "ShoulderButtonRight", Swap), B(12, "ShoulderButtonRight", Swap), B(15, "TriggerLeft", string.Empty) };
            Equal("ShoulderButtonRight", HideoutModButton.SwapGlyph(bar, Title), "the swap on RB, a skill on LT");
            Equal(GameLayout.PadButtons.RightShoulder, HideoutModButton.PadBit("ShoulderButtonRight"), "RB's bit");
        }

        private static void AnActionInBothSetsIsToldApartByTheSetTitle()
        {
            var bar = new[] { B(8, "DPadLeft", "Usar frasco de vida"), B(20, "DPadLeft", "Usar frasco de vida"), B(0, "ShoulderButtonRight", Swap), B(12, "ShoulderButtonRight", Swap) };
            Equal("ShoulderButtonRight", HideoutModButton.SwapGlyph(bar, Title), "a flask on both sets is not the swap");
            Equal(null, HideoutModButton.SwapGlyph(bar, string.Empty), "two alike with no title to tell them apart: none");
        }

        private static void NoSwapLeavesTheTriggerAndSaysWhatItFires()
        {
            var bar = new[] { B(3, "TriggerLeft", "Golpe de escarcha", true), B(15, "TriggerLeft", "Golpe de escarcha", true), B(7, "Button4", "Interactuar") };
            Equal(null, HideoutModButton.SwapGlyph(bar, Title), "a skill on both sets is no swap");
            Equal("Golpe de escarcha", HideoutModButton.BoundOn(bar, HideoutModButton.DefaultGlyph), "what LT also fires");
            Equal(null, HideoutModButton.BoundOn(new[] { B(3, "TriggerLeft", string.Empty) }, HideoutModButton.DefaultGlyph), "an empty LT fires nothing");
        }
    }
}
