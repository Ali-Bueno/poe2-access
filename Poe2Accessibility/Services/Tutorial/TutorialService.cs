namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>What the tutorial reads of one frame, gathered by the core.</summary>
    /// <param name="Enabled">The Tutorial setting.</param>
    /// <param name="InWorld">Playing with nothing over the game, the mod's menu closed.</param>
    /// <param name="GameLineAt">When the game's objective box last had a line said.</param>
    /// <param name="Guiding">The guide is set on something.</param>
    /// <param name="SeenBlocks">The explored blocks of the area: more of them is progress.</param>
    public readonly record struct TutorialFrame(
        bool Enabled, bool InWorld, bool EnemyNear, bool Speaking, string AreaId, string Character, int Level, long Experience,
        long GameLineAt, bool Guiding, int SeenBlocks, GamepadReader.PadState Pad, DateTime GameLineUtc = default, bool RareNear = false,
        bool JustCreated = false, uint? GuideTargetId = null);

    /// <summary>
    ///     The mod tutorial (docs/tutorial.md): the start question, the steps' lessons in calm windows, the help ladder, the
    ///     practices and the record, wired to the core's frame; the decisions live in the pure classes it holds.
    /// </summary>
    public sealed partial class TutorialService : IMenuActions
    {
        private readonly IAccessibilityOutputService output;
        private readonly TutorialRecord record;
        private readonly TutorialWorld world;
        private readonly RollWatch rolls;
        private readonly PluginLog log;
        private readonly CalmWindow calm = new();
        private readonly HelpLadder ladder = new();
        private readonly AnswerFlicks flicks = new();
        private readonly DodgeDrill drill;

        private Mode mode;
        private string character = string.Empty;
        private string area = string.Empty;
        private TutorialEntry? entry;
        private TutorialGuide? guide;
        private bool enabled;
        private int level;
        private long experience;
        private long arrivedAt;
        private bool capPending;
        private bool millerCapped;
        private uint lastButtons;

        public TutorialService(IAccessibilityOutputService output, TutorialRecord record, TutorialWorld world, RollWatch rolls, PluginLog log, Random random)
        {
            this.output = output;
            this.record = record;
            this.world = world;
            this.rolls = rolls;
            this.log = log;
            this.drill = new DodgeDrill(BossWatch.LeadMs, random);
        }

        private enum Mode
        {
            Idle,
            Asking,
            Running,
        }

        /// <summary>Plays a sound of the glossary by its key, as loud as the game would.</summary>
        public Action<string>? PlaySound { get; set; }

        public Func<string, int>? SoundMs { get; set; }

        /// <summary>Plays the real dodge warning on the left (true) or the right.</summary>
        public Action<bool>? PlayDodge { get; set; }

        /// <summary>Sounds the lost hint now; false when it has nowhere to lead.</summary>
        public Func<bool>? LostHint { get; set; }

        /// <summary>Says the game's objective and quest lines asked for after the given moment again at once, cutting the page that held them back.</summary>
        public Action<DateTime>? GameLineFirst { get; set; }

        /// <summary>"Never ask again": the Tutorial setting off and saved, for every character.</summary>
        public Action? NeverAsk { get; set; }

        /// <summary>This character's tutorial runs (the Riverbank's every-monster dodge warnings hang on it).</summary>
        public bool Running => this.enabled && this.mode == Mode.Running && this.guide is { Finished: false };

        /// <summary>The world's own sounds are quiet: a preview plays, or the dodge drill runs.</summary>
        /// <summary>
        ///     The first barrier, opened as the weapon is equipped, is not heard until the barrier and combat lessons end with
        ///     "Ya puedes seguir avanzando": its sound called the player on through them (the owner, 2026-12-02).
        /// </summary>
        public bool QuietsOpenedWays => this.Running && this.guide?.Current is TutorialStep.Barrier or TutorialStep.DodgeDrill;

        public bool QuietsWorld(long now) => now < this.quietUntil || this.drill.Running;

        public RollWatch Rolls => this.rolls;

        public void Tick(in TutorialFrame frame, long now)
        {
            this.enabled = frame.Enabled;
            var levelled = frame.Character == this.character && this.level > 0 && frame.Level > this.level;
            (this.level, this.experience) = (frame.Level, frame.Experience);
            if (frame.Character != this.character && frame.Level > 0 && frame.AreaId.Length > 0)
            {
                this.Enter(frame, now);
            }

            if (frame.AreaId != this.area)
            {
                this.Arrive(frame.AreaId, now);
            }

            var rolled = this.rolls.Tick(frame.InWorld);
            var bPressed = (frame.Pad.Buttons & ~this.lastButtons & GameLayout.PadButtons.B) != 0;
            this.lastButtons = frame.Pad.Buttons;
            var gate = this.calm.Check(new CalmFacts(frame.InWorld, frame.EnemyNear, frame.Speaking), now);
            var facts = frame.InWorld ? this.world.Poll(this.guide?.Current ?? TutorialStep.Move, frame.AreaId, rolled, this.GuideSetNow(frame), now) : default;
            if (facts.BarrierOpened)
            {
                this.barrierOpenedAt = now;
            }
            this.wasGuiding = this.GuideCounts(frame);
            var engaged = facts.MillerSeen && !facts.MillerDead && frame.RareNear;
            facts = facts with { Experienced = frame.Experience > 0, MillerEngaged = engaged, Rolled = TutorialRules.FightRoll(facts.Rolled, engaged, this.drill.Running) };
            if (this.mode == Mode.Asking && frame.Enabled)
            {
                this.TickQuestion(frame, gate, facts, now);
            }
            else if (this.Running && frame.InWorld)
            {
                this.TickSteps(frame, facts, gate, now);
            }

            if (!frame.InWorld)
            {
                this.ladder.Progress(now); // in a panel or the mod's menu the player is not stuck: the stall counts in the world only
            }

            if (levelled)
            {
                this.PointGained(now);
            }

            this.TickPractice(frame, gate, facts.ExitCrossed, rolled || bPressed, now);
            this.TickWalk(gate, now);
            this.TickLesson(frame, gate, now);
        }

        private bool wasGuiding;

        /// <summary>The guide is on what the camp's lesson asks for: Renly, or anything where he is not seen.</summary>
        private bool GuideCounts(in TutorialFrame frame) =>
            frame.Guiding && (this.world.RenlyId is not { } renly || frame.GuideTargetId == renly);

        /// <summary>The guide was just set on what counts.</summary>
        private bool GuideSetNow(in TutorialFrame frame) => this.GuideCounts(frame) && !this.wasGuiding;

        /// <summary>Back at the character list or creation: whoever comes in next is entered again, even by the same name.</summary>
        public void LeftGame()
        {
            this.StopAll();
            this.character = string.Empty;
            this.area = string.Empty;
            this.mode = Mode.Idle;
        }

        /// <summary>Another character: its record, unless it belongs to a deleted one of the same name; then ask, run or rest.</summary>
        private void Enter(in TutorialFrame frame, long now)
        {
            this.character = frame.Character;
            this.world.Forget();
            this.StopAll();
            this.mode = Mode.Idle;
            this.guide = null;
            this.entry = this.record.Get(this.character);
            if (this.entry is { } old && (frame.JustCreated || !old.SameCharacter(frame.Level, frame.Experience)))
            {
                this.log.Info(frame.JustCreated
                    ? $"Tutorial: {this.character} was just created: a new character of a deleted one's name, its record dropped"
                    : $"Tutorial: {this.character} has less than its record (level {old.Level}, experience {old.Experience}): a new character, its record dropped");
                this.record.Remove(this.character);
                this.entry = null;
            }

            if (this.entry is { } known && (known.Step == TutorialStep.Done || known.Flags.HasFlag(TutorialFlags.Off)))
            {
                return;
            }

            if (this.entry is { } later && later.Flags.HasFlag(TutorialFlags.Later) && frame.AreaId is not (TutorialRules.Riverbank or TutorialRules.Encampment))
            {
                this.entry = later with { Step = TutorialStep.Done }; // past the camp: the opening is behind it, nothing to ask
                this.Save();
                return;
            }

            if (this.entry is { } yes && !yes.Flags.HasFlag(TutorialFlags.Later))
            {
                this.StartRunning(yes.Step, now);
            }
            else if (frame.Enabled && (this.entry != null || TutorialRules.Asks(true, false, frame.Level, frame.AreaId)))
            {
                this.mode = Mode.Asking;
                this.questionSaidAt = null;
            }

            this.log.Info($"Tutorial: {this.character}, {this.mode}{(this.guide != null ? $" at {this.guide.Current}" : string.Empty)}");
        }

        private void Arrive(string areaId, long now)
        {
            if (this.mode == Mode.Asking && this.questionSaidAt != null)
            {
                this.Answer(StartAnswer.NotNow, now, quietly: true); // left without an answer
            }

            this.area = areaId;
            this.arrivedAt = now;
            this.millerDeadAt = 0;
            this.firstLineAt = 0;
            this.objectiveAt = 0;
            this.moveHintAt = long.MinValue / 2;
            this.capPending = true;
            this.millerCapped = false;
            this.calm.Arrived(now);
            this.world.Reset();
            this.rolls.Reset();
            this.StopPractice();
            this.Save();
        }

        private void StartRunning(TutorialStep step, long now)
        {
            this.mode = Mode.Running;
            this.guide = new TutorialGuide(step);
            (this.pointLesson, this.pointTaught) = (null, false);
            if (this.entry is { } known && known.Flags.HasFlag(TutorialFlags.Drill))
            {
                this.world.DrillOver();
            }

            this.capPending = true;
            this.NewStep(now);
        }

        /// <summary>The step, flags, level and experience now, written when they changed.</summary>
        private void Save()
        {
            if (this.character.Length == 0 || this.entry is not { } known)
            {
                return;
            }

            var now = known with
            {
                Step = this.guide?.Current ?? known.Step,
                Level = Math.Max(known.Level, this.level),
                Experience = this.level >= known.Level ? Math.Max(known.Experience, this.experience) : known.Experience,
            };
            this.entry = now;
            this.record.Set(this.character, now);
        }

        private void SetFlags(TutorialFlags add, TutorialFlags remove)
        {
            var known = this.entry ?? new TutorialEntry(TutorialStep.Move, TutorialFlags.None, this.level, this.experience);
            this.entry = known with { Flags = (known.Flags | add) & ~remove };
            this.Save();
        }

        public string Value(string key) => key switch
        {
            "tutorial_character" => this.character.Length == 0 ? Announcements.NoCharacter : this.mode == Mode.Running ? Announcements.On : Announcements.Off,
            "practice_radar" => this.PracticeOn(Practice.Radar) ? Announcements.PracticeRunningHint : Announcements.PracticeHint,
            _ => this.PracticeOn(Practice.Dodge) ? Announcements.PracticeRunningHint : Announcements.PracticeHint,
        };

        public string Run(string key)
        {
            switch (key)
            {
                case "tutorial_character" when this.character.Length > 0:
                    if (this.mode == Mode.Running)
                    {
                        this.SetFlags(TutorialFlags.Off, TutorialFlags.Later);
                        this.StopAll();
                        this.mode = Mode.Idle;
                    }
                    else
                    {
                        this.SetFlags(TutorialFlags.None, TutorialFlags.Off | TutorialFlags.Later);
                        this.StartRunning(this.entry is { Step: < TutorialStep.Done } known ? known.Step : TutorialStep.Move, Environment.TickCount64);
                    }

                    this.log.Info($"Tutorial: {this.character} turned {this.mode} from the menu");
                    return this.Value(key);
                case "practice_radar":
                    return this.AskPractice(Practice.Radar);
                case "practice_dodge":
                    return this.AskPractice(Practice.Dodge);
                default:
                    return this.Value(key);
            }
        }

        private void StopAll()
        {
            this.walk.Stop();
            this.stepLesson = null;
            this.StopPractice();
        }
    }
}
