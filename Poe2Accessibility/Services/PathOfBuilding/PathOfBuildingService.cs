namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    ///     Path of Building's calculations in the game (docs/controls.md, Path of Building): the character's numbers, and what wearing the
    ///     focused item or taking or refunding the focused passive would change. The settings menu's Path of Building actions
    ///     (calculate, the skill calculated, the download) are its <see cref="IMenuActions"/>. Answers come on <see cref="Tick"/>.
    /// </summary>
    public sealed class PathOfBuildingService : IMenuActions
    {
        private readonly PoBRunner runner;
        private readonly IAccessibilityOutputService output;
        private readonly UiSemantics semantics;
        private readonly Func<AccessibilitySettings> settings;
        private readonly Action save;
        private readonly PluginLog log;
        private Task<string>? download;
        private int mainSkill;
        private int lastPenalty = PoBPenalty.Endgame;
        private bool lastPenaltyKnown;

        public PathOfBuildingService(PoBRunner runner, IAccessibilityOutputService output, UiSemantics semantics, Func<AccessibilitySettings> settings, Action save, PluginLog log)
        {
            this.runner = runner;
            this.output = output;
            this.semantics = semantics;
            this.settings = settings;
            this.save = save;
            this.log = log;
        }

        /// <summary>The area now: its Id, whether it is a hideout and its level; given by the core.</summary>
        public Func<(string Id, bool Hideout, int Level)>? Area { get; set; }

        /// <summary>The user agent the download says it is ("Poe2Access/0.4.0").</summary>
        public string UserAgent { get; set; } = "Poe2Access";

        /// <summary>What a run was for: the character's numbers, or the labels of the what-ifs after the character as it is.</summary>
        private sealed record Asked(PoBEnemy Enemy, int AreaLevel, IReadOnlyList<string> WhatIfs, string Character);

        /// <summary>Path of Building's options for each character's build, as its last calculation this session listed them.</summary>
        private readonly Dictionary<string, IReadOnlyList<PoBOption>> optionsOf = new(StringComparer.Ordinal);

        /// <summary>The parts of each character's skills, as its last calculation this session listed them.</summary>
        private readonly Dictionary<string, IReadOnlyList<PoBSkillParts>> partsOf = new(StringComparer.Ordinal);

        /// <summary>The skills that build up stages of each character, as its last calculation this session listed them.</summary>
        private readonly Dictionary<string, IReadOnlyList<PoBSkillStages>> stagesOf = new(StringComparer.Ordinal);

        /// <summary>Per frame: keeps the act's penalty for a hideout, says an answer that came.</summary>
        public void Tick()
        {
            if (this.Area?.Invoke() is { Id.Length: > 0 } area && PoBPenalty.ActOf(area.Id) > 0)
            {
                this.lastPenalty = PoBPenalty.Of(area.Id, false, null);
                this.lastPenaltyKnown = true;
            }

            if (this.download is { IsCompleted: true } done)
            {
                this.download = null;
                this.output.Speak(done.IsCompletedSuccessfully ? Announcements.PoBDownloaded(done.Result) : Announcements.PoBDownloadFailed(done.Exception?.InnerException?.Message ?? "?"), false);
            }

            if (this.runner.TakeFinished() is not { } answer || answer.Tag is not Asked asked)
            {
                return;
            }

            if (PoBOptions.Read(answer.Lines) is { Count: > 0 } options)
            {
                this.optionsOf[asked.Character] = options;
                this.partsOf[asked.Character] = PoBParts.Read(answer.Lines);
                this.stagesOf[asked.Character] = PoBStages.Read(answer.Lines);
            }

            if (answer.Error != null || answer.Versions.Count == 0 || answer.Versions[0].Error is { } first)
            {
                this.output.Speak(Announcements.PoBFailed(answer.Error ?? (answer.Versions.Count == 0 ? "no result" : answer.Versions[0].Error!)), true);
                return;
            }

            var now = answer.Versions[0];
            if (asked.WhatIfs.Count == 0)
            {
                this.output.Speak(Announcements.PoBSummary(now, Announcements.PoBEnemyWords(asked.Enemy, asked.AreaLevel)), true);
                return;
            }

            var lines = new List<string>();
            for (var at = 0; at < asked.WhatIfs.Count && at + 1 < answer.Versions.Count; at++)
            {
                var then = answer.Versions[at + 1];
                lines.Add(then.Error is { } error ? Announcements.PoBFailed(error) : Announcements.PoBChanges(asked.WhatIfs[at], PoBResult.Changes(now, then)));
            }

            this.output.Speak(Announcements.Sentences(lines), true);
        }

        /// <summary>L3 held and R3 in a menu: on an item or a passive, what it would change; elsewhere the character's numbers.</summary>
        public void OnFocused(IntPtr address)
        {
            if (this.Ready() is not { } folder || this.Character() is not { } character)
            {
                return;
            }

            if (address == IntPtr.Zero || this.semantics.PoBTargetAt(address) is not { } target)
            {
                this.Start(folder, character, Array.Empty<(string, PoBCharacter)>());
                return;
            }

            var whatIfs = new List<(string Label, PoBCharacter Version)>();
            if (target.Item != IntPtr.Zero)
            {
                if (this.semantics.PoBItemText(target.Item) is not { } item)
                {
                    this.output.Speak(Announcements.PoBNothingToTry, true);
                    return;
                }

                foreach (var slot in PoBItems.SlotsFor(item.ItemClass))
                {
                    var version = character.Wearing(slot, item.Text);
                    // A two-handed weapon empties the off hand; beside a bow only a quiver is ever held, so it stays.
                    if (slot == PoBItems.MainHand && PoBItems.TakesBothHands(item.ItemClass) && !PoBItems.KeepsOffHand(item.ItemClass, "Quiver"))
                    {
                        version = version.Wearing(PoBItems.OffHand, string.Empty);
                    }

                    whatIfs.Add((Announcements.PoBWearing(slot), version));
                }
            }
            else if (target.Allocated)
            {
                whatIfs.Add((Announcements.PoBRefunding(target.Name), character.WithNodes(Array.Empty<int>(), new[] { target.Node }, 0)));
            }
            else if (target.Path.Count == 0)
            {
                this.output.Speak(Announcements.PoBNoWay, true);
                return;
            }
            else
            {
                whatIfs.Add((Announcements.PoBTaking(target.Name, target.Path.Count), character.WithNodes(target.Path, Array.Empty<int>(), 0)));
            }

            this.Start(folder, character, whatIfs);
        }

        public IReadOnlyList<string> Entries(string menu) =>
            menu == SettingsMenu.PoBSkillsMenu ? this.semantics.PoBSkillIds().Distinct().Select(id => PoBSkillChoices.KeyPrefix + id).ToList()
            : menu == SettingsMenu.PoBPartsMenu ? this.Parts().Select(parts => PoBParts.KeyPrefix + parts.GemId)
                .Concat(this.Stages().Select(stages => PoBStages.KeyPrefix + stages.GemId)).ToList()
            : menu == SettingsMenu.PoBFlasksMenu ? this.semantics.PoBFlasksWorn().Select(flask => SettingsMenu.PoBNoFlaskKey + flask.Slot).ToList()
            : menu == SettingsMenu.PoBOptionsMenu ? this.Options().Select(option => option.Section).Distinct().Select(section => PoBOptions.SectionPrefix + section).ToList()
            : menu.StartsWith(PoBOptions.SectionPrefix, StringComparison.Ordinal)
                ? this.Options().Where(option => option.Section == menu[PoBOptions.SectionPrefix.Length..]).Select(option => PoBOptions.OptionPrefix + option.Var).ToList()
            : Array.Empty<string>();

        public string? Name(string key) =>
            key == SettingsMenu.PoBNoSkillKey ? Announcements.PoBNoSkills
            : key.StartsWith(PoBSkillChoices.KeyPrefix, StringComparison.Ordinal) ? UiSemantics.PoBSkillName(key[PoBSkillChoices.KeyPrefix.Length..])
            : key == SettingsMenu.PoBNoOptionKey || key == SettingsMenu.PoBNoPartKey ? Announcements.PoBOptionsNotListed
            : key.StartsWith(PoBParts.KeyPrefix, StringComparison.Ordinal) ? UiSemantics.PoBSkillName(key[PoBParts.KeyPrefix.Length..])
            : key.StartsWith(PoBStages.KeyPrefix, StringComparison.Ordinal) ? Announcements.PoBStagesOf(UiSemantics.PoBSkillName(key[PoBStages.KeyPrefix.Length..]))
            : key == SettingsMenu.PoBNoFlaskKey ? Announcements.PoBNoFlasks
            : key.StartsWith(SettingsMenu.PoBNoFlaskKey, StringComparison.Ordinal)
                ? this.semantics.PoBFlasksWorn().FirstOrDefault(flask => flask.Slot == key[SettingsMenu.PoBNoFlaskKey.Length..]).Name ?? key[SettingsMenu.PoBNoFlaskKey.Length..]
            : key.StartsWith(PoBOptions.SectionPrefix, StringComparison.Ordinal) ? Announcements.PoBSectionName(key[PoBOptions.SectionPrefix.Length..])
            : key.StartsWith(PoBOptions.OptionPrefix, StringComparison.Ordinal) && this.Option(key) is { } option
                ? (option.Section == "Quest Rewards" && option.Tooltip.Length > 0 ? $"{option.Name}, {option.Tooltip}" : option.Name)
            : null;

        public string Change(string key, int step)
        {
            if (key.StartsWith(PoBParts.KeyPrefix, StringComparison.Ordinal) && key != SettingsMenu.PoBNoPartKey && this.Part(key) is { } parts)
            {
                var chosen = this.settings().PoBSkillParts ??= new();
                var name = UiSemantics.PoBCharacterName();
                PoBOptions.Set(chosen, name, parts.GemId, PoBParts.Step(parts, PoBOptions.Values(chosen, name).GetValueOrDefault(parts.GemId), step));
                this.save();
                return this.PartValue(parts);
            }

            if (key.StartsWith(PoBStages.KeyPrefix, StringComparison.Ordinal) && this.Stage(key) is { } stages)
            {
                var chosen = this.settings().PoBSkillParts ??= new();
                var name = UiSemantics.PoBCharacterName();
                var stored = PoBStages.Stored(stages.GemId);
                PoBOptions.Set(chosen, name, stored, PoBStages.Step(stages, PoBOptions.Values(chosen, name).GetValueOrDefault(stored), step));
                this.save();
                return this.StageValue(stages);
            }

            if (key.StartsWith(SettingsMenu.PoBNoFlaskKey, StringComparison.Ordinal))
            {
                return this.Run(key);
            }

            if (key == SettingsMenu.PoBNoOptionKey || key == SettingsMenu.PoBNoPartKey)
            {
                this.OnFocused(IntPtr.Zero); // the calculation lists them
                return string.Empty;
            }

            if (!key.StartsWith(PoBOptions.OptionPrefix, StringComparison.Ordinal) || this.Option(key) is not { } option)
            {
                return this.Run(key);
            }

            var lines = this.settings().PoBOptions ??= new();
            var character = UiSemantics.PoBCharacterName();
            PoBOptions.Set(lines, character, option.Var, PoBOptions.Step(option, PoBOptions.Values(lines, character).GetValueOrDefault(option.Var), step));
            this.save();
            return this.OptionValue(option);
        }

        public string Value(string key) => key switch
        {
            SettingsMenu.PoBNoSkillKey => string.Empty,
            SettingsMenu.PoBNoOptionKey or SettingsMenu.PoBNoPartKey => Announcements.PoBCharacterHint,
            _ when key.StartsWith(PoBParts.KeyPrefix, StringComparison.Ordinal) => this.Part(key) is { } parts ? this.PartValue(parts) : string.Empty,
            _ when key.StartsWith(PoBStages.KeyPrefix, StringComparison.Ordinal) => this.Stage(key) is { } stages ? this.StageValue(stages) : string.Empty,
            SettingsMenu.PoBNoFlaskKey => string.Empty,
            _ when key.StartsWith(SettingsMenu.PoBNoFlaskKey, StringComparison.Ordinal) =>
                this.InUse().Contains(key[SettingsMenu.PoBNoFlaskKey.Length..]) ? Announcements.PoBInUse : Announcements.PoBNotInUse,
            _ when key.StartsWith(PoBOptions.OptionPrefix, StringComparison.Ordinal) => this.Option(key) is { } option ? this.OptionValue(option) : string.Empty,
            _ when key.StartsWith(PoBSkillChoices.KeyPrefix, StringComparison.Ordinal) =>
                this.LeftOut().Contains(key[PoBSkillChoices.KeyPrefix.Length..]) ? Announcements.PoBLeftOut : Announcements.PoBCounted,
            "pob_character" => Announcements.PoBCharacterHint,
            "pob_skill" => this.SkillValue(),
            _ => PoBInstall.Find(this.settings().PathOfBuildingFolder) is { } folder ? Announcements.PoBInstalledAt(folder) : Announcements.PoBNotInstalled,
        };

        public string Run(string key)
        {
            if (key.StartsWith(SettingsMenu.PoBNoFlaskKey, StringComparison.Ordinal))
            {
                if (key == SettingsMenu.PoBNoFlaskKey)
                {
                    return string.Empty;
                }

                var lines = this.settings().PoBFlasksInUse ??= new();
                var character = UiSemantics.PoBCharacterName();
                var slot = key[SettingsMenu.PoBNoFlaskKey.Length..];
                var inUse = !this.InUse().Contains(slot);
                PoBOptions.Set(lines, character, slot, inUse ? "true" : null);
                this.save();
                return inUse ? Announcements.PoBInUse : Announcements.PoBNotInUse;
            }

            if (key.StartsWith(PoBSkillChoices.KeyPrefix, StringComparison.Ordinal))
            {
                if (key == SettingsMenu.PoBNoSkillKey)
                {
                    return string.Empty;
                }

                var counted = PoBSkillChoices.Toggle(this.settings().PoBSkillsLeftOut ??= new(), UiSemantics.PoBCharacterName(), key[PoBSkillChoices.KeyPrefix.Length..]);
                this.save();
                return counted ? Announcements.PoBCounted : Announcements.PoBLeftOut;
            }

            switch (key)
            {
                case "pob_character":
                    this.OnFocused(IntPtr.Zero);
                    return string.Empty;
                case "pob_skill":
                    var count = this.semantics.PoBSkillNames().Count;
                    this.mainSkill = count == 0 ? 0 : (this.mainSkill + 1) % (count + 1); // 0 is the biggest, then each skill
                    return this.SkillValue();
                default:
                    if (this.download != null)
                    {
                        return Announcements.PoBDownloading;
                    }

                    var agent = this.UserAgent;
                    this.download = Task.Run(() => PoBInstall.Install(agent, line => this.log.Info($"Path of Building download: {line}"), CancellationToken.None));
                    return Announcements.PoBDownloading;
            }
        }

        /// <summary>The options Path of Building listed for the asking character's build this session; empty before a calculation.</summary>
        private IReadOnlyList<PoBOption> Options() => this.optionsOf.GetValueOrDefault(UiSemantics.PoBCharacterName()) ?? Array.Empty<PoBOption>();

        private IReadOnlyList<PoBSkillParts> Parts() => this.partsOf.GetValueOrDefault(UiSemantics.PoBCharacterName()) ?? Array.Empty<PoBSkillParts>();

        private IReadOnlyList<PoBSkillStages> Stages() => this.stagesOf.GetValueOrDefault(UiSemantics.PoBCharacterName()) ?? Array.Empty<PoBSkillStages>();

        private PoBSkillStages? Stage(string key) => this.Stages().FirstOrDefault(stages => stages.GemId == key[PoBStages.KeyPrefix.Length..]);

        private string StageValue(PoBSkillStages stages) =>
            Announcements.PoBStageCount(PoBStages.Of(stages, PoBOptions.Values(this.settings().PoBSkillParts ?? new(), UiSemantics.PoBCharacterName()).GetValueOrDefault(PoBStages.Stored(stages.GemId))), stages.Most);

        /// <summary>The flasks and charms the asking character counts in use, by slot.</summary>
        private IReadOnlySet<string> InUse() =>
            PoBOptions.Values(this.settings().PoBFlasksInUse ?? new(), UiSemantics.PoBCharacterName()).Where(pair => pair.Value == "true").Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal);

        private PoBSkillParts? Part(string key) => this.Parts().FirstOrDefault(parts => parts.GemId == key[PoBParts.KeyPrefix.Length..]);

        /// <summary>The part calculated of a skill, by Path of Building's label ("Blood Waves").</summary>
        private string PartValue(PoBSkillParts parts)
        {
            var chosen = PoBOptions.Values(this.settings().PoBSkillParts ?? new(), UiSemantics.PoBCharacterName()).GetValueOrDefault(parts.GemId);
            return int.TryParse(chosen, out var part) && part >= 1 && part <= parts.Labels.Count ? parts.Labels[part - 1] : parts.Labels[0];
        }

        private PoBOption? Option(string key) => this.Options().FirstOrDefault(option => option.Var == key[PoBOptions.OptionPrefix.Length..]);

        /// <summary>An option's value as said: on or off, the answer's label, the number, or "not set" for an empty default.</summary>
        private string OptionValue(PoBOption option)
        {
            var value = PoBOptions.Values(this.settings().PoBOptions ?? new(), UiSemantics.PoBCharacterName()).GetValueOrDefault(option.Var) ?? option.Default;
            return option.IsCheck ? (value == "true" ? Announcements.On : Announcements.Off)
                : option.IsList ? option.Choices.FirstOrDefault(choice => choice.Value == value)?.Label ?? value
                : value.Length == 0 ? Announcements.PoBNotSet : value;
        }

        private IReadOnlySet<string> LeftOut() => PoBSkillChoices.LeftOut(this.settings().PoBSkillsLeftOut ?? new(), UiSemantics.PoBCharacterName());

        private string SkillValue()
        {
            var names = this.semantics.PoBSkillNames();
            return names.Count == 0 ? Announcements.PoBNoSkills
                : this.mainSkill > 0 && this.mainSkill <= names.Count ? names[this.mainSkill - 1]
                : Announcements.PoBBiggestSkill;
        }

        /// <summary>Path of Building's folder when a run can start; null (said why) when not.</summary>
        private string? Ready()
        {
            if (this.runner.Busy)
            {
                this.output.Speak(Announcements.PoBBusy, true);
                return null;
            }

            if (!this.runner.HelperThere)
            {
                this.output.Speak(Announcements.PoBHelperMissing, true);
                return null;
            }

            if (PoBInstall.Find(this.settings().PathOfBuildingFolder) is not { } folder)
            {
                this.output.Speak(Announcements.PoBMissing, true);
                return null;
            }

            return folder;
        }

        private PoBCharacter? Character()
        {
            var area = this.Area?.Invoke() ?? (string.Empty, false, 0);
            var settings = this.settings();
            var enemy = new PoBEnemy(settings.PoBEnemyLevel, PoBEnemy.Bosses.Contains(settings.PoBEnemyBoss) ? settings.PoBEnemyBoss : PoBEnemy.NoBoss, settings.PoBEnemyRare);
            var penalty = PoBPenalty.Of(area.Id, area.Hideout, this.lastPenaltyKnown ? this.lastPenalty : null);
            var character = this.semantics.PoBCharacterNow(penalty, area.Level, enemy, this.mainSkill, this.LeftOut());
            if (character != null)
            {
                this.log.Info(this.semantics.PoBNote);
                character = character with
                {
                    Inputs = PoBOptions.Inputs(this.Options(), PoBOptions.Values(settings.PoBOptions ?? new(), UiSemantics.PoBCharacterName())),
                    Skills = PoBStages.Apply(
                        PoBParts.Apply(character.Skills, this.Parts(), PoBOptions.Values(settings.PoBSkillParts ?? new(), UiSemantics.PoBCharacterName())),
                        this.Stages(), PoBOptions.Values(settings.PoBSkillParts ?? new(), UiSemantics.PoBCharacterName())),
                    InUse = this.InUse(),
                };
            }

            if (character == null)
            {
                this.output.Speak(Announcements.PoBNoCharacter, true);
            }

            return character;
        }

        private void Start(string folder, PoBCharacter character, IReadOnlyList<(string Label, PoBCharacter Version)> whatIfs)
        {
            var files = new List<string> { character.ToXml() };
            files.AddRange(whatIfs.Select(whatIf => whatIf.Version.ToXml()));
            if (this.runner.Start(folder, files, new Asked(character.Enemy, character.AreaLevel, whatIfs.Select(whatIf => whatIf.Label).ToList(), UiSemantics.PoBCharacterName())))
            {
                this.output.Speak(Announcements.PoBCalculating, true);
            }
            else
            {
                this.output.Speak(Announcements.PoBBusy, true);
            }
        }
    }

    /// <summary>The settings menu's actions: the Path of Building ones ("pob_…") to it, the rest to the tutorial.</summary>
    public sealed class MenuActionsRouter : IMenuActions
    {
        private readonly IMenuActions? tutorial;
        private readonly IMenuActions pathOfBuilding;

        public MenuActionsRouter(IMenuActions? tutorial, IMenuActions pathOfBuilding)
        {
            this.tutorial = tutorial;
            this.pathOfBuilding = pathOfBuilding;
        }

        public string Value(string key) => Is(key) ? this.pathOfBuilding.Value(key) : this.tutorial?.Value(key) ?? string.Empty;

        public string Run(string key) => Is(key) ? this.pathOfBuilding.Run(key) : this.tutorial?.Run(key) ?? string.Empty;

        public string? Name(string key) => Is(key) ? this.pathOfBuilding.Name(key) : this.tutorial?.Name(key);

        public IReadOnlyList<string> Entries(string menu) => this.pathOfBuilding.Entries(menu);

        public string Change(string key, int step) => Is(key) ? this.pathOfBuilding.Change(key, step) : this.tutorial?.Change(key, step) ?? string.Empty;

        private static bool Is(string key) => key.StartsWith("pob_", StringComparison.Ordinal);
    }
}
