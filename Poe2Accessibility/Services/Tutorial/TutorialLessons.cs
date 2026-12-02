namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>A lesson page: its words' key (Announcements.TutorialPage) and the glossary sound played after them, if any.</summary>
    public readonly record struct LessonPage(string Key, string? Sound = null);

    /// <summary>Each step's pages of one or two sentences, in the order they are said (docs/tutorial.md §3).</summary>
    public static class TutorialLessons
    {
        /// <summary>D2R's tutorial sounds (assets/): two soft notes as a lesson begins, a rising arpeggio as a step is done.</summary>
        public const string MessageSound = "tutorial_message";

        public const string StepDoneSound = "tutorial_step_done";

        /// <summary>The radar's first page; the guided walk follows it (<see cref="RadarWalk"/>), then <see cref="RadarAfterWalk"/>.</summary>
        private static readonly LessonPage[] Radar = { new("radar_intro") };

        /// <summary>The radar's last pages, once the walk heard its three sounds.</summary>
        public static readonly LessonPage[] RadarAfterWalk = { new(TonesPage) };

        /// <summary>The page on the wall tones, said once: after the walk, or before the next step's if the walk was cut short.</summary>
        public const string TonesPage = "radar_tones";

        /// <summary>The camp's scanner page: it waits for the player to try the map glance (LT + R3) first (the owner, 2026-12-02).</summary>
        public const string ScannerPage = "scanner";

        /// <summary>The camp's last page, naming the quest giver as the game does.</summary>
        public const string GuideTryPage = "guide_try";

        /// <summary>The way into the camp is named while its sound was heard this recently (the reader may be busy as it plays).</summary>
        public const int ExitSoundRecentMs = 6000;

        /// <summary>The map glance is asked again this often while the scanner's page waits for it.</summary>
        public const int MapTryAgainMs = 30000;

        /// <summary>The wounded man's first page names his tap and his side as he stands then.</summary>
        public const string ManHerePage = "man_here";

        /// <summary>The chest's page: its sound already heard in the world, named with its side, like the man's (no preview).</summary>
        public const string ChestHerePage = "chest_here";

        /// <summary>
        ///     Before the first drowned: what enemies sound like, how to aim and reach them, the dodge warning and how to roll.
        ///     No drill: the sound and "¡Esquiva!" in the tutorial's fights are enough (the owner, 2026-12-01); it stays in the menu.
        /// </summary>
        private static readonly LessonPage[] Combat =
        {
            new("combat_wait"),
            new("enemy_sound", "enemy"),
            new("elite_sound", "elite"),
            new("crosshair_sound", "crosshair"),
            new("reach_sound", "reach"),
            new("dodge_sound", "dodge"),
            new("drill_how"),
            new("combat_go"),
        };

        /// <summary>The dodge practice from the menu: the warning, how to roll, and the unblockable attacks' two warnings.</summary>
        private static readonly LessonPage[] Drill =
        {
            new("drill_sound", "dodge"),
            new("drill_how"),
            new("drill_unblockable", "unblockable"),
            new("drill_unblockable_game", CueSynth.GameUnblockableSound),
        };

        /// <summary>At the Miller's approach: a boss's sound, the unblockable attacks' warnings (the mod's and the game's), his line.</summary>
        private static readonly LessonPage[] Boss =
        {
            new("boss_sound", "boss"),
            new("drill_unblockable", "unblockable"),
            new("drill_unblockable_game", CueSynth.GameUnblockableSound),
            new("miller_dodge"),
        };

        private static readonly Dictionary<TutorialStep, LessonPage[]> Steps = new()
        {
            [TutorialStep.Move] = Radar,
            [TutorialStep.WoundedMan] = new LessonPage[] { new(ManHerePage), new("man_walk") },
            [TutorialStep.Chest] = new LessonPage[] { new(ChestHerePage), new("chest_open") },
            [TutorialStep.Barrier] = new LessonPage[] { new("barrier_sound", CueSynth.BarrierSound), new("barrier_opened", OpenedWays.Kind), new("barrier_step") },
            [TutorialStep.DodgeDrill] = Combat,
            [TutorialStep.MillerDodge] = Boss,
            [TutorialStep.PassivePoint] = new LessonPage[] { new("passive_point") },
            [TutorialStep.Encampment] = new LessonPage[] { new("town_safe"), new("map_glance"), new(ScannerPage), new("quest_sound", "npc_quest"), new("guide", "beacon"), new(GuideTryPage) },
        };

        public static IReadOnlyList<LessonPage> Pages(TutorialStep step) => Steps.TryGetValue(step, out var pages) ? pages : Array.Empty<LessonPage>();

        /// <summary>The radar's pages, for its practice from the menu.</summary>
        public static IReadOnlyList<LessonPage> RadarPractice => Radar;

        /// <summary>The dodge drill's pages, before it starts.</summary>
        public static IReadOnlyList<LessonPage> DrillPages => Drill;

        /// <summary>
        ///     The steps said right behind the game's own line, never a preview: the passive point, which the game teaches with the
        ///     character frozen, and the wounded man, whose page came long after "Talk to the exile" in calm (the owner,
        ///     2026-12-01). The Miller's dodge lesson is not relied on: the game may skip its freeze for a player
        ///     who has rolled (stage C), so step 7's line comes in calm before the fight.
        /// </summary>
        public static bool AfterGameLine(TutorialStep step) => step is TutorialStep.PassivePoint or TutorialStep.WoundedMan;

        /// <summary>
        ///     Whether a step's pages are where they belong: the Miller's line at his approach (stage D: a record at step 7 must
        ///     hear its line at the arena). The drill, once the gem's barrier opened, anywhere calm: at the arena the Miller cut it
        ///     after two warnings, while the checkpoint before it stood calm for minutes (live 2026-12-01).
        /// </summary>
        /// <param name="millerDead">The Miller fell: the passive point comes after his fight, never in it (live 2026-12-01).</param>
        /// <param name="atArenaCheckpoint">The player reached the arena's checkpoint: the boss lessons are said there, before his fight.</param>
        /// <param name="targetHeard">The step's target is within its sound's reach (the chest: "that sound you hear").</param>
        public static bool PlaceReady(TutorialStep step, bool millerSeen, bool millerDead = true, bool atArenaCheckpoint = true, bool targetHeard = true) => step switch
        {
            TutorialStep.Chest => targetHeard,
            TutorialStep.MillerDodge => atArenaCheckpoint,
            TutorialStep.PassivePoint => millerDead,
            _ => true,
        };

        /// <summary>
        ///     The chest's pages too: the drowned stay around it and calm never came before it was opened (the owner, 2026-12-01).
        ///     A page said with the Miller in sight, enemies or not: calm never comes beside him (95 s waited, 2026-12-01). Only
        ///     a page with no sound: a preview hushes the world's cues, which a fight needs.
        /// </summary>
        public static bool SaysNearEnemies(TutorialStep? step, LessonPage page) => step is TutorialStep.MillerDodge or TutorialStep.Chest && page.Sound == null;


        /// <summary>A tutorial line this long after the last one comes with the message sound again.</summary>
        public const int ChimeGapMs = 12000;

        /// <summary>A game line this soon before the step began is its line: the state that passes a step can come a frame after it (stage A: 17 ms).</summary>
        public const int GameLineRecentMs = 2000;

        /// <summary>
        ///     No page begins this soon after a barrier opened: the game's quest update follows it by about 4.5 s and cut the
        ///     barrier's page (the owner, 2026-12-01).
        /// </summary>
        public const int AfterBarrierMs = 6000;

        /// <summary>
        ///     Whether a step's pages may follow now: the first step's at once (its game line can wait for the first push of the
        ///     stick, 187 s in stage A, and the start room is calm), the others after the game's own line or, failing it, after
        ///     the calm window's patience (D2R's 10 s). The frozen steps have their own rule (<see cref="AfterGameLine"/>).
        /// </summary>
        /// <param name="arrivedAt">When the player came into the area: the start room's game line may come before the step.</param>
        public static bool GameLineReady(TutorialStep step, long startedAt, long gameLineAt, long now, long arrivedAt = 0) =>
            now - startedAt >= StepSettleMs &&
            (step == TutorialStep.Move
                ? (gameLineAt > 0 && gameLineAt >= arrivedAt) || now - startedAt >= MoveLinePatienceMs
                : gameLineAt >= startedAt - GameLineRecentMs || now - startedAt >= CalmWindow.PatienceMs);

        /// <summary>
        ///     The radar's lesson follows the game's "find a way to a safe place", which comes on the first push of the stick
        ///     (the owner, 2026-12-01: then the player is looking for the man); one who never moves hears it after this long.
        /// </summary>
        public const int MoveLinePatienceMs = 45000;

        /// <summary>
        ///     A new step's first page waits this long, so the game's own line for it, which can come a moment after the state that
        ///     passed the step, goes first (stage B: a page queued 4 ms before "Misión: Llegar a Sierraclara" held it back).
        /// </summary>
        public const int StepSettleMs = 2000;

        /// <summary>The game's line came after a page of ours was asked for and while it is still said: the page gives way.</summary>
        public static bool YieldsToGameLine(System.DateTime pageAskedAt, System.DateTime gameLineAt, long now, long pageUntil) =>
            gameLineAt > pageAskedAt && now < pageUntil;

        /// <summary>A page may be said through this gate: any in a calm window; one with a sound never impatiently, its sound being the lesson.</summary>
        public static bool MaySay(LessonPage page, CalmGate gate) => gate == CalmGate.Calm || (gate == CalmGate.Impatient && page.Sound == null);

        /// <summary>
        ///     The steps whose doing the mod confirms ("Done"): the ones the game does not acknowledge itself, a way out crossed by
        ///     the radar and the guide used; the rest are followed by the game's own next line or a fight.
        /// </summary>
        public static bool ModConfirms(TutorialStep step) => step is TutorialStep.Move or TutorialStep.Encampment;

        /// <summary>
        ///     The steps whose doing plays the step-done sound without the word "Done": talking to the man (the owner, 2026-12-02:
        ///     "el sonido de completado no sale al interactuar con npc"), opening the chest, spending the point.
        /// </summary>
        public static bool DoneSound(TutorialStep step) => step is TutorialStep.WoundedMan or TutorialStep.Chest or TutorialStep.PassivePoint;

        /// <summary>
        ///     A lesson under way reminds the player who walks this far from where its last page was said: walking on past the
        ///     first barrier loses the combat lesson before the drowned (the owner, 2026-12-02).
        /// </summary>
        public const float LeaveLessonWorld = 300f;

        /// <summary>A lesson's next page follows this long after the reader fell silent (and the last page's sound ended).</summary>
        public const int FollowMs = 500;

        /// <summary>The reminder is said again, walking on, no sooner than this.</summary>
        public const int RemindGapMs = 8000;

        /// <summary>The sound a find-it step listens for, which the help ladder plays to a stuck player; null on other steps.</summary>
        public static string? FindSound(TutorialStep step) => step switch
        {
            TutorialStep.Move => "radar_exit",
            TutorialStep.WoundedMan => "friend",
            TutorialStep.Chest => "chest",
            _ => null,
        };
    }
}
