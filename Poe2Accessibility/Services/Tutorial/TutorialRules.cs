namespace Poe2Accessibility.Services
{
    /// <summary>What the Riverbank shows on arrival of the steps behind its player (TutorialArrival rules).</summary>
    /// <param name="Riverbank">The area is the Riverbank; elsewhere the world caps nothing.</param>
    /// <param name="Blocker1Closed">TutorialBlocker1, the start room's barrier, seen closed.</param>
    /// <param name="ChestClosed">A tutorial chest seen still closed.</param>
    /// <param name="MillerAlive">The Bloated Miller seen alive.</param>
    public readonly record struct TutorialArrival(bool Riverbank, bool Blocker1Closed, bool ChestClosed, bool MillerAlive, long Experience);

    /// <summary>The tutorial's pure decisions on areas, a returning character and the Riverbank's dodge warnings (docs/tutorial.md).</summary>
    public static class TutorialRules
    {
        /// <summary>WorldAreas ids (docs/research/tutorial-steps.md §1).</summary>
        public const string Riverbank = "G1_1";

        public const string Encampment = "G1_town";

        /// <summary>
        ///     The furthest step the world allows: a record is never ahead of it. The start room's barrier closed with no
        ///     experience yet is the start (a character deleted before its first kill had none either); a tutorial chest still
        ///     closed is no later than the chest; the Miller alive no later than his fight.
        /// </summary>
        public static TutorialStep WorldCap(in TutorialArrival world) =>
            !world.Riverbank ? TutorialStep.Done
            : world.Blocker1Closed && world.Experience == 0 ? TutorialStep.Move
            : world.ChestClosed ? TutorialStep.Chest
            : world.MillerAlive ? TutorialStep.MillerDodge
            : TutorialStep.Done;

        /// <summary>
        ///     Every monster warns in the Riverbank only while this character's tutorial runs there (owner, 2026-11-30); otherwise
        ///     the owner's own choice stands untouched.
        /// </summary>
        public static bool AllMonstersWarn(bool tutorialRunning, string areaId, bool ownersChoice) =>
            ownersChoice || (tutorialRunning && areaId == Riverbank);

        /// <summary>
        ///     An enemy this close holds the lessons back; farther, they go on. The item sounds' range (1300) held the combat
        ///     lessons 23 s for drowned standing past the opened barrier (the owner, 2026-12-01).
        /// </summary>
        public const float EnemyNearWorld = 600f;

        /// <summary>The dodge warning comes with the word "¡Esquiva!" while this character's tutorial runs in the Riverbank.</summary>
        public static bool SaysDodge(bool tutorialRunning, string areaId) => tutorialRunning && areaId == Riverbank;

        /// <summary>
        ///     A roll that passes the Miller's step: in his fight, never one of the drill's (stage D: a drill roll 160 cells
        ///     from the Miller, not yet fighting, passed it).
        /// </summary>
        public static bool FightRoll(bool rolled, bool millerFighting, bool drillRunning) => rolled && millerFighting && !drillRunning;

        /// <summary>A character the tutorial starts for: level 1 in the Riverbank with no record, the question allowed.</summary>
        public static bool Asks(bool tutorialSetting, bool hasRecord, int level, string areaId) =>
            tutorialSetting && !hasRecord && level == 1 && areaId == Riverbank;
    }
}
