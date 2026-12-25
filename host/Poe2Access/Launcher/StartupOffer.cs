namespace Poe2Access;

using System.Globalization;

/// <summary>Shared dialogs and opt-outs for the optional downloads at launch.</summary>
internal static class StartupOffer
{
    public const uint YesNo = 0x4;
    public const uint Question = 0x20;
    public const uint Foreground = 0x10000 | 0x40000; // MB_SETFOREGROUND | MB_TOPMOST: above a running game
    public const int AnswerYes = 6;

    /// <summary>The launcher has no game language to follow: Spanish on a Spanish Windows, English otherwise (as the update offer).</summary>
    public static string Text(string english, string spanish) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? spanish : english;

    public static void Tell(string message, uint icon) => Dialogs.Show(IntPtr.Zero, message, "Poe2Access", icon | Foreground);
}
