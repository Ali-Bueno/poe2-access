namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    /// <summary>
    ///     Runs the helper (pobcalc\PoBCalc.exe beside the plugin) on versions of a character, one run at a time, off the game's
    ///     thread: the files go to the temporary folder, the helper starts Path of Building once for all of them (about five
    ///     seconds) and writes their numbers; the answer is picked up by <see cref="TakeFinished"/> on the mod's tick.
    /// </summary>
    public sealed class PoBRunner
    {
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(120);

        private readonly string helperFolder;
        private readonly PluginLog log;
        private readonly object gate = new();
        private Task? running;
        private (IReadOnlyList<PoBNumbers> Versions, string? Error, object? Tag, IReadOnlyList<string> Lines)? finished;

        public PoBRunner(string pluginFolder, PluginLog log)
        {
            this.helperFolder = Path.Join(pluginFolder, "pobcalc");
            this.log = log;
        }

        /// <summary>Gets a value indicating whether a run has not finished yet.</summary>
        public bool Busy
        {
            get
            {
                lock (this.gate)
                {
                    return this.running is { IsCompleted: false };
                }
            }
        }

        /// <summary>Gets a value indicating whether the helper is where the plugin's deploy puts it.</summary>
        public bool HelperThere => File.Exists(this.Helper) && File.Exists(this.Driver);

        private string Helper => Path.Join(this.helperFolder, "PoBCalc.exe");

        private string Driver => Path.Join(this.helperFolder, "driver.lua");

        /// <summary>Starts a run on the files (the character as it is first); false when one is still running.</summary>
        /// <param name="tag">What the run was for, handed back with its answer.</param>
        public bool Start(string pathOfBuilding, IReadOnlyList<string> files, object? tag)
        {
            lock (this.gate)
            {
                if (this.running is { IsCompleted: false })
                {
                    return false;
                }

                this.finished = null;
                this.running = Task.Run(() =>
                {
                    var answer = this.Run(pathOfBuilding, files);
                    lock (this.gate)
                    {
                        this.finished = (answer.Versions, answer.Error, tag, answer.Lines);
                    }
                });
                return true;
            }
        }

        /// <summary>The last run's answer, once; null while running or when already taken.</summary>
        public (IReadOnlyList<PoBNumbers> Versions, string? Error, object? Tag, IReadOnlyList<string> Lines)? TakeFinished()
        {
            lock (this.gate)
            {
                var answer = this.finished;
                this.finished = null;
                return answer;
            }
        }

        /// <returns>The versions' numbers, the run's error and the answer's lines (the options and skill parts Path of Building listed for the first version).</returns>
        private (IReadOnlyList<PoBNumbers> Versions, string? Error, IReadOnlyList<string> Lines) Run(string pathOfBuilding, IReadOnlyList<string> files)
        {
            var work = Path.Join(Path.GetTempPath(), "Poe2AccessPoB");
            var written = new List<string>();
            try
            {
                Directory.CreateDirectory(work);
                for (var at = 0; at < files.Count; at++)
                {
                    var path = Path.Join(work, $"v{at + 1}.xml");
                    File.WriteAllText(path, files[at], new UTF8Encoding(false));
                    written.Add(path);
                }

                var list = Path.Join(work, "list.txt");
                var output = Path.Join(work, "out.txt");
                File.WriteAllLines(list, written);
                File.Delete(output);
                var start = new ProcessStartInfo(this.Helper) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var argument in new[] { pathOfBuilding, this.Driver, list, output })
                {
                    start.ArgumentList.Add(argument);
                }

                var clock = Stopwatch.StartNew();
                using var helper = Process.Start(start) ?? throw new InvalidOperationException("the helper did not start");
                _ = helper.StandardOutput.ReadToEndAsync(); // Path of Building prints as it loads; read so it never blocks
                var errors = helper.StandardError.ReadToEndAsync();
                if (!helper.WaitForExit(Patience))
                {
                    try
                    {
                        helper.Kill(entireProcessTree: true);
                    }
                    catch (InvalidOperationException)
                    {
                        // It ended meanwhile.
                    }

                    return (Array.Empty<PoBNumbers>(), "it took longer than two minutes", Array.Empty<string>());
                }

                var lines = File.Exists(output) ? File.ReadAllLines(output) : Array.Empty<string>();
                var (versions, error) = PoBResult.Read(lines);
                if (error != null && errors.Wait(TimeSpan.FromSeconds(2)) && errors.Result.Trim() is { Length: > 0 } printed)
                {
                    this.log.Info($"Path of Building helper said: {(printed.Length > 500 ? printed[..500] : printed)}");
                }

                this.log.Info($"Path of Building: {files.Count} versions in {clock.ElapsedMilliseconds} ms, exit {helper.ExitCode}{(error != null ? $", {error}" : string.Empty)}");
                return (versions, error, lines);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                this.log.Info($"Path of Building helper failed: {error.Message}");
                return (Array.Empty<PoBNumbers>(), error.Message, Array.Empty<string>());
            }
            finally
            {
                // The character as it is (v1.xml) stays until the next run, beside the answer: what was sent can be read
                // when a number looks wrong, and it opens in Path of Building. The what-ifs go.
                foreach (var path in written.Skip(1))
                {
                    try
                    {
                        File.Delete(path);
                    }
                    catch (IOException)
                    {
                        // Overwritten by the next run.
                    }
                }
            }
        }
    }
}
