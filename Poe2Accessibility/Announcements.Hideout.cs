namespace Poe2Accessibility
{
    /// <summary>A hideout's own lines: where the mod button is there, and the game's Hideout Editor.</summary>
    public static partial class Announcements
    {
        /// <summary>
        ///     After a hideout's name, once a session, and again when the player rebinds it: L3 there is the game's editor
        ///     toggle, so the secondary skill set's button stands in ("LT"). With no such button on the bar the left
        ///     trigger does, and what it also fires is said, with the way out (issue #20).
        /// </summary>
        public static string ModButtonInHideout(string button, bool secondarySetButton, string? alsoFires) =>
            secondarySetButton
                ? T($"Here the mod button is {button}, the secondary skill set's button; L3 opens the Hideout Editor",
                    $"Aquí el botón del mod es {button}, el del set de habilidades secundario; L3 abre el editor de la guarida")
                : alsoFires is { } bound
                    ? T($"Here the mod button is {button}, and it also fires {bound}; give the secondary skill set a button and the mod takes that one. L3 opens the Hideout Editor",
                        $"Aquí el botón del mod es {button}, y también lanza {bound}; asigna el set de habilidades secundario a un botón y el mod usará ese. L3 abre el editor de la guarida")
                    : T($"Here the mod button is {button}; L3 opens the Hideout Editor", $"Aquí el botón del mod es {button}; L3 abre el editor de la guarida");

        /// <summary>The editor opened; with the hideout switch on, where the mod button is (an L3 press meant for the mod opens it).</summary>
        public static string HideoutEditorOpened(string? modButton) => modButton is { } button
            ? T($"Hideout Editor open, L3 closes it. The mod button here is {button}",
                $"Editor de la guarida abierto, L3 lo cierra. Aquí el botón del mod es {button}")
            : T("Hideout Editor open, L3 closes it", "Editor de la guarida abierto, L3 lo cierra");

        public static string HideoutEditorClosed => T("Hideout Editor closed", "Editor de la guarida cerrado");

        /// <summary>Something picked up in the editor (A on a decoration or a character moves it).</summary>
        public static string HideoutCarrying => T("Picked up: A places it, B cancels", "Recogido: A lo coloca, B cancela");

        /// <summary>The carried thing placed or the move cancelled: the legend shows the same for both.</summary>
        public static string HideoutPutDown => T("Put down", "Soltado");
    }
}
