namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>Kinds of gameplay news whose delivery the player picks in the settings menu (D2R speech priority).</summary>
    public enum SpeechKind
    {
        StatusBegins,
        StatusEnds,
        LifeAndMana,
        BossLife,
        EnemyNames,
        Quest,
        Places,
        GroundItems,
        Arrivals,
        Charges,
        Combo,
        Cooldowns,
    }

    /// <summary>
    ///     D2R speech priority: each kind of news is delivered at one of four levels — waits its turn, cuts in when
    ///     urgent, cuts in, or cuts in and holds (later interrupts queue behind it for a moment). Menus and the focus
    ///     always interrupt; they are not news.
    /// </summary>
    public static class SpeechPriority
    {
        public const string Waits = "waits";
        public const string Urgent = "urgent";
        public const string CutsIn = "cuts";
        public const string Holds = "holds";

        /// <summary>The levels in the settings menu's order, quietest first.</summary>
        public static readonly string[] Levels = { Waits, Urgent, CutsIn, Holds };

        /// <summary>The player's level for a kind (from the settings); unset, the D2R defaults apply.</summary>
        public static Func<SpeechKind, string>? Chosen { get; set; }

        /// <summary>Whether the player is in a fight with any enemy (<see cref="FightWatch"/>); null: never.</summary>
        public static Func<bool>? InFight { get; set; }

        /// <summary>
        ///     News skipped in a fight: a place's name, a part of the map, a trial's room, not urgent ("paso estrecho",
        ///     "Puente", "Esquina inferior derecha. Explorado 79 por ciento" heard at 21 life against the Miller, stage D). Urgent
        ///     place news (a map's hint, a discovery, a trail) still speaks, and so does what <see cref="Say"/> is told to say
        ///     in fights.
        /// </summary>
        public static bool QuietInFight(SpeechKind kind, bool urgent) => kind == SpeechKind.Places && !urgent;

        /// <summary>The log, for a line skipped.</summary>
        public static Action<string>? Skipped { get; set; }

        /// <summary>D2R defaults: a state beginning and an arrival hold, a state ending cuts in; quest lines, pick-ups, charges, combo and skills ready wait.</summary>
        public static string Default(SpeechKind kind) => kind switch
        {
            SpeechKind.StatusBegins or SpeechKind.Arrivals => Holds,
            SpeechKind.StatusEnds => CutsIn,
            SpeechKind.Quest or SpeechKind.GroundItems or SpeechKind.Charges or SpeechKind.Combo or SpeechKind.Cooldowns => Waits,
            _ => Urgent,
        };

        /// <summary>Whether this news interrupts what is being said (a held line holds only through <see cref="Say"/>).</summary>
        public static bool Interrupts(SpeechKind kind, bool urgent = false) => Level(kind) switch
        {
            Holds or CutsIn => true,
            Urgent => urgent,
            _ => false,
        };

        /// <summary>
        ///     News that is a number true only now (a percentage, a count held), not something that happened. Urgent news of
        ///     these kinds is never one: a boss's turn or defeat, a partner down, life at its last mark are said however late.
        ///     Neither is a line that says something <paramref name="happened"/> under a reading kind (a flask drunk, a buff
        ///     begun, rage full): the kind only says which setting the player turns, not what the line is. The level
        ///     does not matter: a held line is never aged, and the others are judged by the kind alone.
        /// </summary>
        public static bool IsReading(SpeechKind kind, bool urgent = false, bool happened = false) =>
            !urgent && !happened && kind is SpeechKind.LifeAndMana or SpeechKind.BossLife or SpeechKind.Charges or SpeechKind.Combo;

        /// <summary>
        ///     Speaks a piece of news at the level the player chose for its kind; urgent news cutting in also holds. News
        ///     held only by its level (a state that began, an arrival) yields to the player's own move.
        ///     <paramref name="happened"/>: the line reports an event under a kind that otherwise carries readings, or names only
        ///     worth hearing now: enemies coming one after another queued up, and the player died behind their list (2026-11-24).
        ///     <paramref name="inFights"/>: place news said in a fight too, at its level: the way on where it is walked into (a
        ///     fork and its unexplored ways, the ways left pending, a way opened) and what the player comes near (a checkpoint, an
        ///     exit, a shrine). Skipped like the rest, a fork's line was never heard, and the owner wants it when it comes, not
        ///     after the fight (2026-12-15: "puede ser durante el combate si el aviso salta en ese mismo momento").
        /// </summary>
        public static void Say(this IAccessibilityOutputService output, SpeechKind kind, string text, bool urgent = false, bool happened = false, bool inFights = false)
        {
            if (!inFights && QuietInFight(kind, urgent) && InFight?.Invoke() == true)
            {
                Skipped?.Invoke(text);
                return; // skipped, not queued: said after the fight it would be stale (stage D, 2026-12-01)
            }

            if (Level(kind) == Holds || (urgent && Level(kind) == Urgent))
            {
                output.Urge(text, yieldsToMoves: !urgent);
                return;
            }

            if (kind == SpeechKind.EnemyNames && !happened && !Interrupts(kind, urgent))
            {
                output.SpeakPassing(text);
                return;
            }

            var reading = IsReading(kind, urgent, happened);
            if (kind == SpeechKind.LifeAndMana && !Interrupts(kind, urgent))
            {
                // A waiting life warning was dropped by a state beginning 80 ms later (2026-10-24).
                if (reading)
                {
                    output.Mention(text);
                }
                else
                {
                    output.MentionNews(text);
                }

                return;
            }

            if (reading)
            {
                output.SpeakReading(text, Interrupts(kind, urgent));
                return;
            }

            output.Speak(text, Interrupts(kind, urgent));
        }

        private static string Level(SpeechKind kind) => Chosen?.Invoke(kind) is { } chosen && Array.IndexOf(Levels, chosen) >= 0 ? chosen : Default(kind);
    }
}
