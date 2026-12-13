namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    /// <summary>
    ///     The Build Planner files the game lists (Documents\My Games\Path of Exile 2\BuildPlanner, GGG developer docs),
    ///     read again when one changes; the active build is the file whose passives the tree marks.
    /// </summary>
    public sealed class BuildPlanFolder
    {
        /// <summary>The folder is looked at again at most this often.</summary>
        private const int RescanMs = 5000;

        private readonly string folder;
        private readonly string config;
        private readonly string? online;
        private readonly Dictionary<string, (DateTime Written, BuildPlan? Plan)> files = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Each file's plan as read, before <see cref="BuildPlan.InStageOrder"/> over the folder; <see cref="files"/> holds the ordered one.</summary>
        private readonly Dictionary<string, BuildPlan?> read = new(StringComparer.OrdinalIgnoreCase);
        private long? scannedAt;
        private (DateTime Written, string Text) configRead = (DateTime.MinValue, string.Empty);

        /// <summary>Per character, the file its own tree's marks matched last and when: one character's build is never another's.</summary>
        private readonly Dictionary<string, (string? Path, DateTime At)> matched = new(StringComparer.Ordinal);

        /// <summary>Per character, the file the planner's own list named last.</summary>
        private readonly Dictionary<string, string> named = new(StringComparer.Ordinal);

        /// <summary>Per character, whether the last matching found build files and none held half of the tree's marks.</summary>
        private readonly Dictionary<string, bool> noneMatched = new(StringComparer.Ordinal);

        /// <summary>Per character, the last build and source told to <see cref="Log"/>.</summary>
        private readonly Dictionary<string, string> told = new(StringComparer.Ordinal);

        /// <summary>Per character and class, the build files already told to be of another class.</summary>
        private readonly HashSet<string> toldOtherClass = new(StringComparer.Ordinal);

        /// <param name="online">Where the game keeps the website's builds (<see cref="Online"/>); null: not read.</param>
        public BuildPlanFolder(string folder, string config, string? online = null)
        {
            this.online = online;
            this.folder = folder;
            this.config = config;
        }

        /// <summary>Told once per change of a character's build or of where it was read from (set by the plugin).</summary>
        public Action<string>? Log { get; set; }

        public static string Default => Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Path of Exile 2", "BuildPlanner");

        /// <summary>The game's copies of the builds followed on the website, one "id.json" each (the 1.0 exe's own path).</summary>
        public static string Online => Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Path of Exile 2", "OnlineBuildPlans");

        public const string OnlineExtension = ".json";

        /// <summary>The game's settings file, which keeps each character's active build ("active_builds").</summary>
        public static string DefaultConfig => Localization.ConfigPath();

        /// <summary>
        ///     The character's active build without the tree open: what the tree's marks showed since the game last wrote its
        ///     settings (a build, or none), else the file those settings name for the character; null when there is none.
        /// </summary>
        public BuildPlan? Active(string character, string characterClass = "")
        {
            var who = new Who(character, characterClass);
            character = who.Key;
            this.Rescan();
            var onTree = this.matched.TryGetValue(character, out var seen);
            if (!this.ReadConfig() || (onTree && seen.At >= this.configRead.Written))
            {
                return this.PlanAt(seen.Path, who); // the settings being written, or older than what this character's tree showed
            }

            if (this.SettingsFile(who.Name) is not { } name)
            {
                // Settings written after what the tree showed and naming no build: the build was removed in the game.
                this.matched.Remove(character);
                this.named.Remove(character);
                this.Tell(who, null, "the game's settings name none");
                return null;
            }

            var set = this.files.FirstOrDefault(file => IsFile(file.Key, name));
            if (set.Key != null && this.OfOtherClass(set.Value.Plan, who, set.Key))
            {
                return null;
            }

            this.Tell(who, set.Key ?? name, set.Key != null ? "the game's settings" : "the game's settings, no such file read");
            return set.Value.Plan;
        }

        /// <summary>
        ///     The plan the tree's marks are: the one holding most of the marked passives, if at least half of them, and
        ///     among equals the one with the fewest passives besides, then the file the game's settings name; null for a
        ///     build only on the website (no file to read notes from). Remembered for <paramref name="character"/>, whose
        ///     tree it is; for nobody when the name is not known.
        /// </summary>
        public BuildPlan? Matching(string character, IReadOnlyCollection<string> markedIds, string characterClass = "")
        {
            var who = new Who(character, characterClass);
            var key = who.Key;
            if (markedIds.Count == 0)
            {
                this.noneMatched[key] = false;
                this.Remember(who, null, "the tree marks no node");
                return null;
            }

            this.Rescan();
            var ranked = this.files.Where(file => file.Value.Plan != null && !this.OfOtherClass(file.Value.Plan, who, file.Key))
                .Select(file => (Path: file.Key, Plan: file.Value.Plan!, Fit: file.Value.Plan!.Fit(markedIds)))
                .OrderByDescending(entry => entry.Fit.Shared).ThenBy(entry => entry.Fit.Others).ToList();
            if (ranked.Count == 0 || ranked[0].Fit.Shared * 2 < markedIds.Count)
            {
                this.noneMatched[key] = ranked.Count > 0;
                this.Remember(who, null, $"no file holds half of the tree's {markedIds.Count} marked nodes");
                return null;
            }

            this.noneMatched[key] = false;

            // Files of one tree (a guide's variants) differ in their gems alone: the planner's list says which is active,
            // else the game's settings.
            var alike = ranked.TakeWhile(entry => entry.Fit == ranked[0].Fit).ToList();
            var listed = alike.Count > 1 && this.named.TryGetValue(key, out var shown) && alike.Any(entry => entry.Path == shown) ? shown : null;
            var name = alike.Count > 1 && listed == null && this.ReadConfig() ? this.SettingsFile(who.Name) : null;
            var chosen = alike.FirstOrDefault(entry => entry.Path == listed || (name != null && IsFile(entry.Path, name)));
            var match = chosen.Path != null ? chosen : alike[0];
            var among = alike.Count == 1 ? string.Empty : chosen.Path == null ? $", first of {alike.Count} files alike" : listed != null ? $", the planner's list among {alike.Count} files alike" : $", the game's settings among {alike.Count} files alike";
            this.Remember(who, match.Path, $"the tree's marks: {match.Fit.Shared} of {markedIds.Count} marked, {match.Fit.Others} besides{among}");
            return match.Plan;
        }

        /// <summary>
        ///     The next stage of <paramref name="plan"/>'s guide for its ascendancy points: of the folder's other files from the
        ///     same guide ("link") and ascendancy, the one naming the fewest ascendancy passives not <paramref name="taken"/>,
        ///     at least one; its file name without extension, null with none. A guide splits a build by level ("Lvl 1-23",
        ///     "Act 3-6"), and a stage can name fewer ascendancy passives than the trials have given (kehgan, 2026-11-19).
        /// </summary>
        public string? NextAscendancyStage(BuildPlan plan, IReadOnlySet<string> taken)
        {
            this.Rescan();
            if (plan.Link.Length == 0)
            {
                return null;
            }

            return this.files.Where(file => file.Value.Plan is { } other && !ReferenceEquals(other, plan) &&
                    string.Equals(other.Link, plan.Link, StringComparison.OrdinalIgnoreCase) && string.Equals(other.Ascendancy, plan.Ascendancy, StringComparison.OrdinalIgnoreCase))
                .Select(file => (Name: IsOnline(file.Key) ? file.Value.Plan!.Name : Path.GetFileNameWithoutExtension(file.Key), Left: file.Value.Plan!.AscendancyLeft(taken), Size: file.Value.Plan!.Passives.Count))
                .Where(entry => entry.Left > 0)
                .OrderBy(entry => entry.Left).ThenBy(entry => entry.Size).ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .Select(entry => entry.Name).FirstOrDefault();
        }

        /// <summary>
        ///     The plan and the folder's other files of its guide (same "link" and ascendancy): a stage names a skill an
        ///     ascendancy's choice grants only from a later level (the Weapon Master's Sangre de la arena is in "75 Update" and
        ///     "80" of the owner's guide, not in "Act 2 Real", 2026-12-13). The plan alone when it names no guide.
        /// </summary>
        public IReadOnlyList<BuildPlan> Guide(BuildPlan plan)
        {
            this.Rescan();
            return plan.Link.Length == 0 ? new[] { plan }
                : this.files.Select(file => file.Value.Plan).OfType<BuildPlan>()
                    .Where(other => ReferenceEquals(other, plan) || (string.Equals(other.Link, plan.Link, StringComparison.OrdinalIgnoreCase) &&
                                                                     string.Equals(other.Ascendancy, plan.Ascendancy, StringComparison.OrdinalIgnoreCase)))
                    .Append(plan).Distinct().ToList();
        }

        /// <summary>Whether the last <see cref="Matching"/> of the character found build files and none held half of the nodes the tree marks (a build of the website has no file at all).</summary>
        public bool FilesButNoMatch(string character, string characterClass = "") => this.noneMatched.GetValueOrDefault(new Who(character, characterClass).Key);

        /// <summary>
        ///     The planner's own list showing <paramref name="name"/> as the character's build: the file of that name, or
        ///     the only one whose "name" it is, is the active one. A name of no file (none, a website build) tells nothing.
        /// </summary>
        public void Shown(string character, string name, string characterClass = "")
        {
            var who = new Who(character, characterClass);
            this.Rescan();
            if (character.Length == 0 || this.FileNamed(name.Trim()) is not { } path || this.OfOtherClass(this.files[path].Plan, who, path))
            {
                return;
            }

            this.named[who.Key] = path;
            this.Remember(who, path, "the planner's list");
        }

        private string? FileNamed(string name)
        {
            bool Is(string text) => string.Equals(text.Trim(), name, StringComparison.OrdinalIgnoreCase);
            var titled = this.files.Where(file => file.Value.Plan is { } plan && Is(plan.Name)).Select(file => file.Key).ToList();
            return this.files.Keys.FirstOrDefault(path => Is(Path.GetFileNameWithoutExtension(path))) ?? (titled.Count == 1 ? titled[0] : null);
        }

        private static bool IsOnline(string path) => path.EndsWith(OnlineExtension, StringComparison.OrdinalIgnoreCase);

        private static IEnumerable<string> Files(string? folder, string extension) =>
            Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*" + extension) : Enumerable.Empty<string>();

        private static bool IsFile(string path, string name) => string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase);

        /// <summary>Reads the game's settings again once written; false while they cannot be read.</summary>
        private bool ReadConfig()
        {
            try
            {
                var written = File.Exists(this.config) ? File.GetLastWriteTimeUtc(this.config) : DateTime.MinValue;
                if (written != this.configRead.Written)
                {
                    this.configRead = (written, written == DateTime.MinValue ? string.Empty : File.ReadAllText(this.config));
                }

                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>The name of the file the settings read last give the character's build; null with none.</summary>
        private string? SettingsFile(string character) =>
            BuildPlan.ActivePath(this.configRead.Text, character) is { } path ? Path.GetFileName(path) : null;

        /// <summary>The plan of a file as it reads now: one written again is read again, one gone is no build.</summary>
        private BuildPlan? PlanAt(string? path, Who who) =>
            path != null && this.files.TryGetValue(path, out var file) && !this.OfOtherClass(file.Plan, who, path) ? file.Plan : null;

        /// <summary>Whether the plan is for a class other than the character's, told once; a build of another class is never the character's.</summary>
        private bool OfOtherClass(BuildPlan? plan, Who who, string path)
        {
            if (plan == null || BuildClassMatch.PlanClass(plan, PassiveTreeCatalog.Shared) is not { } planClass ||
                !BuildClassMatch.Differs(planClass, who.Class, PassiveTreeCatalog.Shared.EnglishClassNames))
            {
                return false;
            }

            if (this.Log != null && this.toldOtherClass.Add(who.Key + "\u001f" + path))
            {
                this.Log($"Build plan: {Path.GetFileName(path)} is a {planClass} build, not this {who.Class} character's");
            }

            return true;
        }

        private void Remember(Who who, string? path, string source)
        {
            if (who.Name.Length > 0)
            {
                this.matched[who.Key] = (path, DateTime.UtcNow);
                this.Tell(who, path, source);
            }
        }

        private void Tell(Who who, string? path, string source)
        {
            var line = $"{(path == null ? "no file" : Path.GetFileName(path))} ({source})";
            if (this.Log != null && !(this.told.TryGetValue(who.Key, out var last) && last == line))
            {
                this.told[who.Key] = line;
                this.Log($"Build plan: {who.Name} follows {line}");
            }
        }

        /// <summary>A character by name and class: a recreated character of the same name but another class starts clean.</summary>
        private readonly record struct Who(string Name, string Class)
        {
            public string Key => this.Name + "\u001f" + this.Class;
        }

        /// <summary>A file's plan; null for one that is no build file, whatever it holds: one bad file must not hide the others.</summary>
        private static BuildPlan? ParseFile(string path)
        {
            var text = File.ReadAllText(path);
            try
            {
                return IsOnline(path) ? BuildPlan.ParseOnline(text) : BuildPlan.Parse(text);
            }
            catch (Exception exception) when (exception is InvalidOperationException or FormatException or OverflowException)
            {
                return null;
            }
        }

        private void Rescan()
        {
            var now = Environment.TickCount64;
            if (this.scannedAt is { } at && now - at < RescanMs)
            {
                return;
            }

            this.scannedAt = now;
            try
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var changed = false;
                foreach (var path in Files(this.folder, ".build").Concat(Files(this.online, OnlineExtension)))
                {
                    seen.Add(path);
                    var written = File.GetLastWriteTimeUtc(path);
                    if (!this.files.TryGetValue(path, out var known) || known.Written != written)
                    {
                        this.read[path] = ParseFile(path);
                        this.files[path] = (written, null);
                        changed = true;
                    }
                }

                foreach (var gone in this.files.Keys.Where(path => !seen.Contains(path)).ToList())
                {
                    this.files.Remove(gone);
                    this.read.Remove(gone);
                    changed = true;
                }

                if (changed)
                {
                    // A stage written or gone changes the order the guide's other stages take their ascendancy passives in.
                    var plans = this.read.Values.OfType<BuildPlan>().ToList();
                    foreach (var path in this.files.Keys.ToList())
                    {
                        this.files[path] = (this.files[path].Written, this.read[path]?.InStageOrder(plans));
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A file being written: read on the next scan.
            }
        }
    }
}
