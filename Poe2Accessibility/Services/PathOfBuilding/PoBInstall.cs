namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Security.Cryptography;
    using System.Text.Json;
    using System.Threading;

    /// <summary>
    ///     Where Path of Building Community for Path of Exile 2 is, and getting it: its official portable release from its
    ///     GitHub page, checked against the checksum GitHub gives the file, unpacked into Documents\Path of Building PoE2.
    ///     Nothing is run: the mod's helper (PoBCalc) loads its Lua scripts. Shared with the launcher (linked into
    ///     Poe2Access), which offers it at start-up; the settings menu offers it in the game. BCL only.
    /// </summary>
    public static class PoBInstall
    {
        /// <summary>Its official repository and the release file that needs no installer.</summary>
        public const string Repository = "PathOfBuildingCommunity/PathOfBuilding-PoE2";

        public const string PortableAsset = "PathOfBuildingCommunity-PoE2-Portable.zip";

        private const string LatestUrl = "https://api.github.com/repos/" + Repository + "/releases/latest";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";
        private const string Sha256Prefix = "sha256:";

        private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan DownloadQuiet = TimeSpan.FromSeconds(60);

        /// <summary>The names its Windows installer may record itself under (the PoE 2 edition beside the PoE 1 one).</summary>
        private static readonly string[] InstallerNames = { "Path of Building Community (PoE2)", "Path of Building (PoE2)", "Path of Building-PoE2" };

        /// <summary>Where the mod unpacks it.</summary>
        public static string DefaultFolder => Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Path of Building PoE2");

        /// <summary>Whether <paramref name="folder"/> holds Path of Building's scripts and the LuaJIT library the helper loads.</summary>
        public static bool Holds(string folder) =>
            folder.Length > 0 && File.Exists(Path.Join(folder, "Launch.lua")) && File.Exists(Path.Join(folder, "lua51.dll")) &&
            File.Exists(Path.Join(folder, "Modules", "Main.lua"));

        /// <summary>The first place that holds it: the folder the settings name, the mod's own, then where its installer puts it; null when none.</summary>
        public static string? Find(string? configured = null) => Candidates(configured).FirstOrDefault(Holds);

        /// <summary>Every place looked in, in order (for the log when none holds it).</summary>
        public static IEnumerable<string> Candidates(string? configured = null)
        {
            if (!string.IsNullOrWhiteSpace(configured))
            {
                yield return configured.Trim().Trim('"');
            }

            yield return DefaultFolder;
            foreach (var folder in InstallerFolders())
            {
                yield return folder;
            }

            var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            foreach (var name in InstallerNames)
            {
                yield return Path.Join(roaming, name);
                yield return Path.Join(local, "Programs", name);
            }
        }

        /// <summary>
        ///     Downloads the latest portable release and unpacks it into <see cref="DefaultFolder"/>, replacing an older copy there;
        ///     returns the release's tag. Throws (HttpRequestException, IOException, InvalidDataException, TimeoutException…) when
        ///     it cannot: nothing half-unpacked is left in the folder.
        /// </summary>
        /// <param name="userAgent">The client's name for GitHub ("Poe2Access/v2026.12.14-7").</param>
        /// <param name="log">Each step, for the log.</param>
        public static string Install(string userAgent, Action<string> log, CancellationToken cancel = default)
        {
            var (tag, url, sha256) = Latest(userAgent);
            log($"Path of Building: latest release {tag}, {url}");
            var work = Path.Join(Path.GetTempPath(), "Poe2AccessPathOfBuilding");
            DeleteFolder(work);
            Directory.CreateDirectory(work);
            try
            {
                var zip = Path.Join(work, PortableAsset);
                using (var client = Client(userAgent, DownloadTimeout))
                using (var response = client.Send(new HttpRequestMessage(HttpMethod.Get, url), HttpCompletionOption.ResponseHeadersRead, cancel))
                {
                    response.EnsureSuccessStatusCode();
                    using var body = response.Content.ReadAsStream(cancel);
                    using var file = File.Create(zip);
                    Copy(body, file, cancel);
                }

                if (sha256.Length > 0)
                {
                    using var file = File.OpenRead(zip);
                    if (!Convert.ToHexString(SHA256.HashData(file)).Equals(sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("the download does not match the checksum GitHub gives the file");
                    }

                    log("Path of Building: the checksum matches");
                }

                // Unpacked beside the place first, so a failure leaves any copy there whole. ExtractToDirectory refuses an
                // entry that would land outside the folder.
                var target = DefaultFolder;
                var fresh = target + ".new";
                DeleteFolder(fresh);
                ZipFile.ExtractToDirectory(zip, fresh);
                if (!Holds(fresh))
                {
                    DeleteFolder(fresh);
                    throw new InvalidDataException($"{PortableAsset} holds no Launch.lua and lua51.dll");
                }

                var old = target + ".old";
                DeleteFolder(old);
                if (Directory.Exists(target))
                {
                    Directory.Move(target, old);
                }

                Directory.Move(fresh, target);
                DeleteFolder(old);
                log($"Path of Building: {tag} unpacked into {target}");
                return tag;
            }
            finally
            {
                DeleteFolder(work);
            }
        }

        /// <summary>The latest release's tag, its portable file's address and SHA-256 (empty when GitHub gives none).</summary>
        private static (string Tag, string Url, string Sha256) Latest(string userAgent)
        {
            using var client = Client(userAgent, CheckTimeout);
            using var response = client.Send(new HttpRequestMessage(HttpMethod.Get, LatestUrl));
            response.EnsureSuccessStatusCode();
            using var reader = new StreamReader(response.Content.ReadAsStream());
            return ParseLatest(reader.ReadToEnd());
        }

        /// <summary>The tag, portable file address and SHA-256 of a GitHub "latest release" answer. Pure.</summary>
        public static (string Tag, string Url, string Sha256) ParseLatest(string json)
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var tag = root.GetProperty("tag_name").GetString() ?? string.Empty;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                if (asset.GetProperty("name").GetString() != PortableAsset)
                {
                    continue;
                }

                var url = asset.GetProperty("browser_download_url").GetString() ?? string.Empty;
                var digest = asset.TryGetProperty("digest", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
                var sha256 = digest.StartsWith(Sha256Prefix, StringComparison.OrdinalIgnoreCase) ? digest[Sha256Prefix.Length..] : string.Empty;
                if (!url.StartsWith("https://github.com/" + Repository + "/", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"the release file is not on {Repository}'s page: {url}");
                }

                return (tag, url, sha256);
            }

            throw new InvalidDataException($"the latest release ({tag}) has no {PortableAsset}");
        }

        private static HttpClient Client(string userAgent, TimeSpan timeout)
        {
            var client = new HttpClient { Timeout = timeout };
            var slash = userAgent.IndexOf('/');
            client.DefaultRequestHeaders.UserAgent.Add(slash > 0
                ? new ProductInfoHeaderValue(userAgent[..slash], userAgent[(slash + 1)..])
                : new ProductInfoHeaderValue(userAgent.Length > 0 ? userAgent : "Poe2Access", null));
            return client;
        }

        /// <summary>Copies the body, failing when no data comes for <see cref="DownloadQuiet"/> (the client's timeout covers only the headers' wait).</summary>
        private static void Copy(Stream body, Stream file, CancellationToken cancel)
        {
            var buffer = new byte[1 << 16];
            while (true)
            {
                var read = body.ReadAsync(buffer, cancel).AsTask();
                if (!read.Wait(DownloadQuiet, cancel))
                {
                    throw new TimeoutException("the download stopped, no data for a minute");
                }

                if (read.Result == 0)
                {
                    return;
                }

                file.Write(buffer, 0, read.Result);
            }
        }

        private static IEnumerable<string> InstallerFolders()
        {
            if (!OperatingSystem.IsWindows())
            {
                yield break;
            }

            foreach (var hive in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
            {
                foreach (var name in InstallerNames)
                {
                    string? folder = null;
                    try
                    {
                        using var key = hive.OpenSubKey(UninstallKey + name);
                        folder = (key?.GetValue("InstallLocation") as string)?.Trim().Trim('"');
                        if (string.IsNullOrEmpty(folder) && key?.GetValue("UninstallString") is string uninstall)
                        {
                            folder = Path.GetDirectoryName(uninstall.Trim().Trim('"'));
                        }
                    }
                    catch (Exception error) when (error is System.Security.SecurityException or IOException or UnauthorizedAccessException)
                    {
                        // An unreadable key is a place not to look.
                    }

                    if (!string.IsNullOrEmpty(folder))
                    {
                        yield return folder;
                    }
                }
            }
        }

        private static void DeleteFolder(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Left for the next try, which deletes it first.
            }
        }
    }
}
