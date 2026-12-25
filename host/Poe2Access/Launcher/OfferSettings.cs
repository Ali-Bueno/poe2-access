namespace Poe2Access;

using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class OfferSettings
{
    public static bool NeedsDriver(bool wine, bool installed, JsonObject? settings) =>
        !wine && !installed && !(settings?["KeyboardPad"] is JsonValue value && value.TryGetValue<bool>(out var enabled) && !enabled);

    private static string SettingsPath(AppFolders folders) => Path.Join(folders.Plugin("Poe2Accessibility"), "config", "settings.txt");

    public static JsonObject? ReadSettings(AppFolders folders)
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
    public static bool Remember(AppFolders folders, string setting, Action<string> log)
    {
        try
        {
            var settings = ReadSettings(folders);
            if (settings == null && File.Exists(SettingsPath(folders)))
            {
                log($"Could not read settings to keep the {setting} answer");
                return false;
            }

            settings ??= new JsonObject();
            settings[setting] = false;
            var path = SettingsPath(folders);
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            File.WriteAllText(path, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log($"Could not keep the {setting} answer: {error.Message}");
            return false;
        }
    }
}
