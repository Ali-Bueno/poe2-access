namespace Poe2Accessibility.Services
{
    /// <summary>The mod tutorial's steps over the game's Act 1 opening, in route order (docs/tutorial.md §3).</summary>
    public enum TutorialStep
    {
        Move = 1,
        WoundedMan,
        Barrier, // at the first barrier, shut until the class's first weapon is equipped: its sound shut and opened (the owner, 2026-12-01)
        DodgeDrill, // right after, still before the way on: the drowned wait past it (the lessons came amid the fights, 2026-12-01)
        FirstKill,
        Chest,
        MillerDodge = 7, // the boss's sound and the unblockable attacks at his approach; 7 as in every record before
        PassivePoint,
        Encampment,
        Done,
    }

    /// <summary>What the world shows of the opening in one tick: the states hold once true, the events are this tick's only.</summary>
    public readonly record struct TutorialFacts
    {
        public bool ManAwake { get; init; }

        public bool ManTalked { get; init; }

        public bool ChestOpened { get; init; }

        /// <summary>A barrier past the chest rooms (TutorialBlocker3 or 4) seen open.</summary>
        public bool LateBarrierOpen { get; init; }

        public bool MillerSeen { get; init; }

        /// <summary>The Miller fights: seen alive with a rare or unique enemy within reach.</summary>
        public bool MillerEngaged { get; init; }

        /// <summary>
        ///     The gem's barrier or a later one seen open: the game can open one on coming back to the area (stage C, the
        ///     bridge); the first two open as the weapons are equipped, before the barrier step's page.
        /// </summary>
        public bool AnyBarrierOpen { get; init; }

        /// <summary>The start room's barrier (TutorialBlocker1) seen open: the weapon is equipped and the first drowned are ahead.</summary>
        public bool StartBarrierOpen { get; init; }

        /// <summary>The dodge drill was passed, or its rounds ran out.</summary>
        public bool DrillOver { get; init; }

        /// <summary>The barrier's lesson was said: a lesson-only step, the game's barriers open whenever the player is ready.</summary>
        public bool BarrierTaught { get; init; }

        public bool MillerDead { get; init; }

        /// <summary>The passive point's lesson is over: the arena's barrier opened after the Miller fell.</summary>
        public bool PointSpent { get; init; }

        public bool ReachedTown { get; init; }

        public bool LeftTown { get; init; }

        /// <summary>Event: the radar sounded a way out and the player walked through it.</summary>
        public bool ExitCrossed { get; init; }

        /// <summary>Event: a tutorial barrier opened.</summary>
        public bool BarrierOpened { get; init; }

        /// <summary>
        ///     Event: the gem's barrier (TutorialBlocker3) or a later one opened. The barrier step is taught there: the second
        ///     opens as the chest's off-hand or second weapon is equipped, whatever the class, before its page could come (live 2026-12-01).
        /// </summary>
        public bool LateBarrierOpened { get; init; }

        /// <summary>The character has experience: in the Riverbank only kills give it (D2R: experience rising outside town is a kill).</summary>
        public bool Experienced { get; init; }

        /// <summary>Event: a monster the player was near died.</summary>
        public bool Kill { get; init; }

        /// <summary>Event: the player rolled with the Miller there.</summary>
        public bool Rolled { get; init; }

        /// <summary>Event: the guide was set on something.</summary>
        public bool GuideUsed { get; init; }
    }

    /// <summary>
    ///     The step machine (D2R PassedBy): a step passes by its own event while it is current, or by a state of its own or of a
    ///     later step, which a player already past it holds; every step has a state that ends it, so none waits on the impossible.
    /// </summary>
    public sealed class TutorialGuide
    {
        public TutorialGuide(TutorialStep start) => this.Current = start < TutorialStep.Move ? TutorialStep.Move : start;

        public TutorialStep Current { get; private set; }

        public bool Finished => this.Current == TutorialStep.Done;

        /// <summary>The world shows the player no further than <paramref name="furthest"/>: the step goes back to it.</summary>
        public void Cap(TutorialStep furthest)
        {
            if (furthest < this.Current)
            {
                this.Current = furthest < TutorialStep.Move ? TutorialStep.Move : furthest;
            }
        }

        /// <summary>
        ///     Moves past every step the facts close; returns the step passed by its own event (the player's doing), null when
        ///     none or only by a state, which may be the game's doing (the wounded man woke on his own in stage A).
        /// </summary>
        public TutorialStep? Update(in TutorialFacts facts)
        {
            var start = this.Current;
            var byDoing = false;
            while (this.Current < TutorialStep.Done && Passes(this.Current, facts, this.Current == start))
            {
                if (this.Current == start)
                {
                    byDoing = Event(start, facts) && !LaterHolds(start, facts);
                }

                this.Current++;
            }

            return byDoing ? start : null;
        }

        private static bool Passes(TutorialStep step, in TutorialFacts facts, bool eventCounts) =>
            (eventCounts && Event(step, facts)) || Holds(step, facts) || OwnOnly(step, facts) || LaterHolds(step, facts);

        private static bool LaterHolds(TutorialStep step, in TutorialFacts facts)
        {
            for (var later = step + 1; later < TutorialStep.Done; later++)
            {
                if (Holds(later, facts))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The state that tells a step, and every step before it, is behind the player.</summary>
        private static bool Holds(TutorialStep step, in TutorialFacts facts) => step switch
        {
            TutorialStep.Move => facts.ManAwake,
            TutorialStep.WoundedMan => facts.ManTalked,
            TutorialStep.Chest => facts.ChestOpened,
            TutorialStep.Barrier => facts.BarrierTaught,
            TutorialStep.DodgeDrill => facts.DrillOver || facts.MillerEngaged,
            TutorialStep.MillerDodge => facts.MillerDead,
            TutorialStep.PassivePoint => facts.PointSpent || facts.ReachedTown,
            TutorialStep.Encampment => facts.LeftTown,
            _ => false,
        };

        /// <summary>
        ///     A state that closes its own step only, since it can come before steps still ahead: a kill's experience (stage B:
        ///     seven kills during steps 3-4) and any tutorial barrier open (stage C: the bridge's open on coming back).
        /// </summary>
        private static bool OwnOnly(TutorialStep step, in TutorialFacts facts) => step switch
        {
            TutorialStep.FirstKill => facts.Experienced,
            _ => false,
        };

        /// <summary>The thing done that passes a step, counted only while it is current.</summary>
        /// <summary>The step's own event or state closed it, not a later step's: the player did it here.</summary>
        public static bool DoneByOwn(TutorialStep step, in TutorialFacts facts) => Event(step, facts) || Holds(step, facts);

        private static bool Event(TutorialStep step, in TutorialFacts facts) => step switch
        {
            TutorialStep.Move => facts.ExitCrossed,
            TutorialStep.FirstKill => facts.Kill,
            TutorialStep.MillerDodge => facts.Rolled,
            TutorialStep.Encampment => facts.GuideUsed,
            _ => false,
        };
    }
}
