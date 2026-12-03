namespace Poe2Accessibility
{
    /// <summary>A hideout's own lines: where the mod button is there, and the game's Hideout Editor.</summary>
    public static partial class Announcements
    {
        /// <summary>After a hideout's name, once a session: L3 there is the game's editor toggle, so the trigger stands in.</summary>
        public static string HideoutModButton => T(
            "Here the mod button is the left trigger; L3 opens the Hideout Editor",
            "Aquí el botón del mod es el gatillo izquierdo; L3 abre el editor de la guarida");

        /// <summary>The editor opened; with the trigger switch on, where the mod button is (an L3 press meant for the mod opens it).</summary>
        public static string HideoutEditorOpened(bool triggerIsModButton) => triggerIsModButton
            ? T("Hideout Editor open, L3 closes it. The mod button here is the left trigger",
                "Editor de la guarida abierto, L3 lo cierra. Aquí el botón del mod es el gatillo izquierdo")
            : T("Hideout Editor open, L3 closes it", "Editor de la guarida abierto, L3 lo cierra");

        public static string HideoutEditorClosed => T("Hideout Editor closed", "Editor de la guarida cerrado");

        /// <summary>Something picked up in the editor (A on a decoration or a character moves it).</summary>
        public static string HideoutCarrying => T("Picked up: A places it, B cancels", "Recogido: A lo coloca, B cancela");

        /// <summary>The carried thing placed or the move cancelled: the legend shows the same for both.</summary>
        public static string HideoutPutDown => T("Put down", "Soltado");
    }
}
