namespace Poe2Access;

using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using Microsoft.Win32;
using Poe2Accessibility.Services;
using static Poe2Access.StartupOffer;

/// <summary>Offers the official ViGEmBus setup before starting the game on Windows.</summary>
internal static class KeyboardDriverOffer
{
    private const string Setting = "KeyboardPad";
    private const string Installer = "ViGEmBus_1.22.0_x64_x86_arm64.exe";
    private const string Url = "https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/" + Installer;
    // SHA-256 of the official v1.22.0 asset signed by Nefarius Software Solutions e.U.
    private const string Sha256 = "89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A";
    private const int RebootRequired = 3010; // ERROR_SUCCESS_REBOOT_REQUIRED

    private static bool Installed()
    {
        using var service = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus");
        return service != null;
    }

    public static void Offer(AppFolders folders)
    {
        try
        {
            if (!OfferSettings.NeedsDriver(PrismLibrary.WineVersion() != null, Installed(), OfferSettings.ReadSettings(folders)))
            {
                return;
            }

            var question = Text(
                "To use the keyboard as an Xbox controller, Poe2Access needs the free ViGEmBus driver. You can skip this if you use a physical controller.\n\nDownload it from the official GitHub release and open the installer? Windows may ask for administrator permission. Choosing No turns off the keyboard pad. To ask again, enable Use keyboard as controller in General settings and restart Poe2Access.",
                "Para usar el teclado como mando de Xbox, Poe2Access necesita el controlador gratuito ViGEmBus. Si usas un mando físico, puedes omitir este paso.\n\n¿Descargarlo desde la página oficial de GitHub y abrir el instalador? Windows puede pedir permiso de administrador. Si eliges No, se desactivará el mando de teclado. Para volver a recibir la oferta, activa Usar el teclado como mando en los ajustes generales y reinicia Poe2Access.");
            if (Dialogs.Show(IntPtr.Zero, question, "Poe2Access", YesNo | Question | Foreground) != AnswerYes)
            {
                OfferSettings.Remember(folders, Setting, Log.Write);
                return;
            }

            int result = Install();
            Log.Write($"ViGEmBus setup exited with {result}");
            if (result == RebootRequired)
            {
                Tell(Text("Restart Windows to finish installing ViGEmBus.", "Reinicia Windows para terminar de instalar ViGEmBus."), Dialogs.Information);
            }
            else if (result == 0 && Installed())
            {
                Tell(Text("ViGEmBus installed. Ctrl+Shift+Delete switches the keyboard pad on and off.",
                    "ViGEmBus instalado. Control más Mayúsculas más Suprimir activa y desactiva el mando de teclado."), Dialogs.Information);
            }
            else
            {
                Failed();
            }
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or
            InvalidDataException or TaskCanceledException or Win32Exception or System.Security.SecurityException or InvalidOperationException)
        {
            Log.Write($"ViGEmBus setup failed: {error}");
            Failed();
        }
    }

    private static void Failed() => Tell(Text(
        "ViGEmBus installation did not finish. You can still use a physical controller. Restart Poe2Access to try again.",
        "No se completó la instalación de ViGEmBus. Puedes seguir usando un mando físico. Reinicia Poe2Access para volver a intentarlo."), Dialogs.Error);

    private static int Install()
    {
        var folder = Directory.CreateTempSubdirectory("Poe2Access-");
        var path = Path.Join(folder.FullName, Installer);
        try
        {
            using var client = new HttpClient { MaxResponseContentBufferSize = 16 * 1024 * 1024 };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Poe2Access/1.0");
            var bytes = client.GetByteArrayAsync(Url).GetAwaiter().GetResult();
            File.WriteAllBytes(path, bytes);
            using var file = File.OpenRead(path);
            if (Convert.ToHexString(SHA256.HashData(file)) != Sha256)
            {
                throw new InvalidDataException("ViGEmBus SHA-256 mismatch");
            }

            using var setup = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })
                ?? throw new InvalidOperationException("Could not start ViGEmBus setup");
            setup.WaitForExit();
            return setup.ExitCode;
        }
        finally
        {
            try
            {
                File.Delete(path);
                folder.Delete();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Log.Write($"ViGEmBus cleanup: {error.Message}");
            }
        }
    }
}
