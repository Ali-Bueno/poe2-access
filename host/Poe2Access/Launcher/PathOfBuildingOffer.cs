namespace Poe2Access;

using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using Poe2Accessibility.Services;

/// <summary>
///     At start-up, like the update offer: when Path of Building for PoE 2 is nowhere to be found, a window says what it is
///     and what the mod does with it, and offers to download it (<see cref="PoBInstall"/>). "No" is kept in the settings
///     (OfferPathOfBuilding false), so it is asked once; the mod's settings menu turns the question back on and can download
///     it from the game.
/// </summary>
internal static class PathOfBuildingOffer
{
    public const string Setting = "OfferPathOfBuilding";
    private const string FolderSetting = "PathOfBuildingFolder";
    private const uint YesNo = 0x4;
    private const uint Question = 0x20;
    private const uint Foreground = 0x10000 | 0x40000; // MB_SETFOREGROUND | MB_TOPMOST: above a running game
    private const int AnswerYes = 6;

    private static string SettingsPath(AppFolders folders) => Path.Join(folders.Plugin("Poe2Accessibility"), "config", "settings.txt");

    /// <summary>Asks, when it is missing and the question is on; downloads it on "yes". Never stops the start-up.</summary>
    public static void Offer(AppFolders folders, string installedTag)
    {
        var settings = ReadSettings(folders);
        if (settings?[Setting] is JsonValue asked && asked.TryGetValue<bool>(out var on) && !on)
        {
            return;
        }

        var configured = settings?[FolderSetting] is JsonValue folderValue && folderValue.TryGetValue<string>(out var folder) ? folder : null;
        if (PoBInstall.Find(configured) is { } found)
        {
            Log.Write($"Path of Building (PoE 2) found in {found}");
            return;
        }

        var question = Text(
            "Path of Building is a free program, made by players, that works out a character's numbers the way the game does: " +
            "damage per second, life, energy shield, resistances, the biggest hit you can take, and more.\n\n" +
            "Poe2Access can use it to tell you your character's numbers, and what an item or a passive would change before you " +
            "equip or take it. It is not part of the game, and it is not installed on this computer.\n\n" +
            "Download it now? It is about 400 MB from its official GitHub page, put in Documents\\Path of Building PoE2. It " +
            "takes a minute or two with nothing said, and a message tells you when it is done. If you say no, you will not be " +
            "asked again; you can download it later from the mod's settings menu, under Path of Building.",
            "Path of Building es un programa gratuito, hecho por jugadores, que calcula los números de un personaje igual que el " +
            "juego: daño por segundo, vida, escudo de energía, resistencias, el mayor golpe que aguantas, y más.\n\n" +
            "Poe2Access puede usarlo para decirte los números de tu personaje, y qué cambiaría un objeto o una pasiva antes de " +
            "equiparlo o tomarla. No es parte del juego y no está instalado en este ordenador.\n\n" +
            "¿Descargarlo ahora? Son unos 400 MB desde su página oficial de GitHub, en Documentos\\Path of Building PoE2. Tarda " +
            "un minuto o dos sin decir nada, y un mensaje avisa al terminar. Si dices que no, no se volverá a preguntar; puedes " +
            "descargarlo más tarde desde el menú de ajustes del mod, en Path of Building.");
        if (Dialogs.Show(IntPtr.Zero, question, "Poe2Access", YesNo | Question | Foreground) != AnswerYes)
        {
            Log.Write("Path of Building download declined: not asked again");
            Remember(folders, settings);
            return;
        }

        try
        {
            var tag = PoBInstall.Install($"Poe2Access/{installedTag}", Log.Write);
            Tell(Text($"Path of Building {tag} is ready. In the game, hold the mod button for the settings menu: Path of Building is in it.",
                $"Path of Building {tag} está listo. En el juego, mantén el botón del mod para el menú de ajustes: Path of Building está en él."), Dialogs.Information);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or InvalidDataException or TimeoutException or TaskCanceledException or JsonException or KeyNotFoundException)
        {
            Log.Write($"Path of Building download failed: {error}");
            Tell(Text($"Path of Building could not be downloaded: {error.Message}\n\nYou can try again from the mod's settings menu.",
                $"No se pudo descargar Path of Building: {error.Message}\n\nPuedes volver a intentarlo desde el menú de ajustes del mod."), Dialogs.Error);
        }
    }

    private static JsonObject? ReadSettings(AppFolders folders)
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(SettingsPath(folders)), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Writes "do not ask again" into the settings file, keeping everything else in it.</summary>
    private static void Remember(AppFolders folders, JsonObject? settings)
    {
        try
        {
            settings ??= new JsonObject();
            settings[Setting] = false;
            var path = SettingsPath(folders);
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            File.WriteAllText(path, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Log.Write($"Could not keep the Path of Building answer: {error.Message}");
        }
    }

    /// <summary>The launcher has no game language to follow: Spanish on a Spanish Windows, English otherwise (as the update offer).</summary>
    private static string Text(string english, string spanish) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? spanish : english;

    private static void Tell(string message, uint icon) => Dialogs.Show(IntPtr.Zero, message, "Poe2Access", icon | Foreground);
}
