namespace Poe2Accessibility
{
    using System.Collections.Generic;
    
    /// <summary>Spoken strings of the Conquerors' mission map: its hire box and what a pin's tooltip says (docs/research/conquerors-league.md).</summary>
    public static partial class Announcements
    {
        /// <summary>The supplies and the army power the map's bar shows beside the gold, by their pictures' words.</summary>
        public static string SuppliesUnit => InlineIconWord("conquerorssupplies")!;

        public static string PowerUnit => InlineIconWord("iconpower")!;

        /// <summary>The hire box's amount field, which the game leaves without a name.</summary>
        public static string UnitsToHire => T("Units to hire", "Unidades a contratar");

        /// <summary>
        ///     A button of the hire box by its place around the amount field: two before it, two after (-2 remove all … 2 add the
        ///     maximum), and the frame's last child, the bar under them all (324×36 below the row, dump 2026-12-14), the slider.
        /// </summary>
        public static string? HireButton(int fromField) => fromField switch
        {
            -2 => PictureControl("buttonremovemax"),
            -1 => PictureControl("buttonremoveone"),
            1 => PictureControl("buttonaddone"),
            2 => PictureControl("buttonaddmax"),
            6 => T("Amount slider", "Barra de cantidad"),
            _ => null,
        };

        /// <summary>The hire box's opening line: the pin, then the troop with what the window gives of it, empty parts left out.</summary>
        public static string HireIntro(string title, string troop, string available, string power, string cost)
        {
            var facts = new List<string>();
            if (available.Length > 0)
            {
                facts.Add(T($"{available} available", $"{available} disponibles"));
            }

            if (power.Length > 0)
            {
                facts.Add(T($"power {power} each", $"poder {power} cada una"));
            }

            if (cost.Length > 0)
            {
                facts.Add(T($"{cost} gold each", $"{cost} oro cada una"));
            }

            var troopLine = facts.Count == 0 ? troop : troop.Length == 0 ? Clauses(facts) : $"{troop}: {Clauses(facts)}";
            return Sentences(new[] { title, troopLine });
        }

        /// <summary>What the box would hire: "Contratar 15 unidades por 285 oro" (the amount is the field's own text).</summary>
        public static string HireOffer(string amount, string total) => total.Length > 0
            ? T($"Hire {amount} for {total} gold", $"Contratar {amount} por {total} oro")
            : T($"Hire {amount}", $"Contratar {amount}");

        /// <summary>The troops hired once the box closed and the gold went down.</summary>
        public static string HireDone(int count, string troop, string gold) =>
            T($"Hired {count} {troop}. Gold: {gold}", $"Contratadas {count} {troop}. Oro: {gold}");

        /// <summary>A recruitment pin: its name and the troops it offers.</summary>
        public static string PinRecruits(string name, int troops) => troops switch
        {
            0 => T($"{name}: no troops to hire", $"{name}: sin tropas para contratar"),
            1 => T($"{name}: 1 troop to hire", $"{name}: 1 tropa para contratar"),
            _ => T($"{name}: {troops} troops to hire", $"{name}: {troops} tropas para contratar"),
        };

        /// <summary>A mission pin's requirement against the map's bar: its label, what it asks and the verdict.</summary>
        public static string PinRequirement(string label, string asks, string verdict)
        {
            var core = label.Length > 0 ? $"{label} {asks}" : asks;
            return verdict.Length > 0 ? $"{core}: {verdict}" : core;
        }

        public static string PinEnough => T("you have enough", "tienes suficiente");

        public static string PinShortOf(string unit, long missing) => T($"you lack {missing} {unit}", $"te faltan {missing} {unit}");

        public static string PinShortPower(long have) => T($"you lack power (you have {have})", $"te falta poder (tienes {have})");
    }
}
