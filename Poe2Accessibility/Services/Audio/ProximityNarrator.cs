namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Names what the player walks up to or stands on (checkpoints, NPCs, the stash, chests, items on the ground,
    ///     exits), once per approach, after what is being said; and what A uses, with the button, whenever the game's
    ///     target moves to something else (Finn beside the stash took A, 2026-10-24). Design: docs/proximity.md.
    /// </summary>
    public sealed class ProximityNarrator
    {
        private const int PollMs = 250;

        /// <summary>About half a second of walking; announced again after moving three steps away.</summary>
        private const float ReachWorld = 200f;
        private const float RearmWorld = 300f;

        /// <summary>
        ///     The same thing is named again only after a minute (a fight around a checkpoint repeated it every 8 s); an item
        ///     whenever it is walked back to (user 2026-10-26: walking away and back said nothing).
        /// </summary>
        private const int RepeatCooldownMs = 60000;

        /// <summary>D2R ground items: up to four names per utterance, later groups 900 ms apart.</summary>
        private const int NamesPerUtterance = 4;
        private const int UtteranceGapMs = 900;

        /// <summary>A name waits this long, so the game's target can settle on it and the name carry the button once.</summary>
        private const int NameHoldMs = 350;

        /// <summary>The game's target is read this often and must hold this long before it is named (walking sweeps it).</summary>
        private const int TargetPollMs = 100;
        private const int TargetSettleMs = 200;

        /// <summary>Another player walking past takes the target for a moment ("CaçaDoStorm, Cazadora, A" in the camp).</summary>
        private const int PlayerSettleMs = 1000;

        /// <summary>No target this long: the next one is news even if it is the last one named.</summary>
        private const int TargetForgetMs = 3000;

        private static readonly ScanCategory[] Announced =
        {
            ScanCategory.Exits, ScanCategory.PointsOfInterest, ScanCategory.Waypoints, ScanCategory.Encounters, ScanCategory.Npcs, ScanCategory.Objects, ScanCategory.Chests,
            ScanCategory.Items,
        };

        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        private readonly ProximityTracker tracker = new(ReachWorld, RearmWorld, RepeatCooldownMs, entry => entry.Category != ScanCategory.Items);
        private readonly Queue<(ScanEntry Entry, long At)> pending = new();
        private long lastPoll = long.MinValue / 2;
        private long lastSpoken = long.MinValue / 2;
        private long lastTargetPoll = long.MinValue / 2;
        private readonly BreakablePrompts prompts = new();
        private readonly LandmarkApproach landmarks = new();
        private uint? candidate;
        private long candidateSince;
        private uint? target;
        private uint? targetSpoken;
        private Vector2 targetSpokenAt;

        /// <summary>
        ///     The one named with the button that the player then walked away from: named again once back within reach.
        ///     A lone item kept the game's target, so walking back over it said nothing; a second item took the target
        ///     and the first was named again (user 2026-10-26).
        /// </summary>
        private uint? targetLeft;
        private readonly TargetRepeat repeats = new();

        /// <summary>
        ///     An exit's label shows "Hold A (Show Options)" after a press, drawn outside the UI tree (2026-10-24): said
        ///     once per area, the first time an exit takes the target.
        /// </summary>
        private bool exitOptionsSaid;

        /// <summary>
        ///     A strongbox's label shows "Hold: Apply Currency" on a gamepad (<c>GamepadInteractInfoStrongboxAltOnly</c>,
        ///     drawn with the label outside the UI tree): said once per area, the first time a strongbox takes the target.
        /// </summary>
        private bool currencyHintSaid;

        /// <summary>The NPCs whose held option was said in this area, each once.</summary>
        private readonly HoldHints holds = new();

        /// <summary>The descriptions said in this area (<see cref="ScanEntry.About"/>), each once.</summary>
        private readonly HashSet<string> aboutSaid = new(StringComparer.Ordinal);

        /// <summary>Where the player stood as the area's line went out, until they walk out of reach of it.</summary>
        private Vector2? arrivedAt;
        private bool arriving;

        public ProximityNarrator(EntityCatalog catalog, IAccessibilityOutputService output)
        {
            this.catalog = catalog;
            this.output = output;
        }

        /// <summary>Which items are named on approach (<see cref="LootFilter"/> level, settings).</summary>
        public string LootLevel { get; set; } = LootFilter.All;

        /// <summary>
        ///     True while loot is not named (a fight, <see cref="FightWatch"/>; <see cref="FightState.QuietsInFight"/>); kept
        ///     out of the tracker, so what dropped is named once the fight is over.
        /// </summary>
        public Func<bool> QuietLoot { get; set; } = () => false;

        /// <summary>Whether labelled minimap landmarks are named on approach (the rooms' setting: places walked into).</summary>
        public Func<bool> NameLandmarks { get; set; } = () => true;

        /// <summary>Whether a game banner already names the place at a world position (<see cref="PlaceNarrator.BannerAt"/>).</summary>
        public Func<float, float, bool> BannerAt { get; set; } = (_, _) => false;

        /// <summary>
        ///     The object last named with its button, while the player stands at it: what a panel opened there belongs to.
        ///     Empty after a character, an item or an exit took the button.
        /// </summary>
        public string UsedObject { get; private set; } = string.Empty;

        /// <summary>A new area: everything near is news again.</summary>
        public void Reset()
        {
            this.UsedObject = string.Empty;
            this.tracker.Reset();
            this.landmarks.Reset();
            this.pending.Clear();
            this.candidate = null;
            this.target = null;
            this.targetSpoken = null;
            this.targetLeft = null;
            this.repeats.Reset();
            this.exitOptionsSaid = false;
            this.currencyHintSaid = false;
            this.holds.Reset();
            this.aboutSaid.Clear();
            this.prompts.Reset();
            this.arriving = false;
            this.arrivedAt = null;
        }

        /// <summary>The area's line goes out now: where the player stands is where they arrived.</summary>
        public void Arrived() => this.arriving = true;

        /// <summary>
        ///     Per frame; paused while a panel or dialogue is open, so closing one does not repeat what is near.
        ///     <paramref name="nearby"/> names what is walked up to, <paramref name="interact"/> what A uses.
        /// </summary>
        public void Tick(bool active, bool nearby, bool interact)
        {
            if (!active)
            {
                return;
            }

            var now = Environment.TickCount64;
            if (interact && now - this.lastTargetPoll >= TargetPollMs)
            {
                this.lastTargetPoll = now;
                this.TrackTarget(now);
            }

            if (nearby && now - this.lastPoll >= PollMs &&
                Seats.Followed.TryGetComponent<Render>(out var player))
            {
                this.lastPoll = now;
                // Gold is said once, as it is picked up ("Recogido 2 de oro", GoldWatch); its sound leads the way to it.
                var quietLoot = this.QuietLoot();
                var landmarksOn = this.NameLandmarks();
                var near = this.catalog.Entries().Where(entry => EntityCatalog.IsEntity(entry) && Announced.Contains(entry.Category) && entry.Kind != "gold" && !PowderBarrels.IsSoundOnly(entry.Kind) &&
                    !(quietLoot && FightState.QuietsInFight(entry.Category, entry.Kind)) && (landmarksOn || !LandmarkApproach.Is(entry)) &&
                    (entry.Category != ScanCategory.Items || LootFilter.Allows(this.LootLevel, entry.Loot)));
                foreach (var entry in this.tracker.Update(player.WorldPosition.X, player.WorldPosition.Y, near, now))
                {
                    this.pending.Enqueue((entry, now));
                }
            }

            if (this.pending.Count > 0 && now - this.pending.Peek().At >= NameHoldMs && now - this.lastSpoken >= UtteranceGapMs)
            {
                var names = new List<string>();
                var targeted = string.Empty;
                for (var taken = 0; taken < NamesPerUtterance && this.pending.Count > 0; taken++)
                {
                    // Already named with the button: not again. The one A uses is its own sentence, so the button
                    // is not heard as part of the list ("Finn, Alijo, A", 2026-10-24).
                    var entry = this.pending.Dequeue().Entry;
                    if (entry.Id == this.targetSpoken || (FightState.QuietsInFight(entry.Category, entry.Kind) && this.QuietLoot()))
                    {
                        continue;
                    }

                    if (entry.Id == this.target)
                    {
                        targeted = this.Label(entry);
                    }
                    else if (LandmarkApproach.Is(entry))
                    {
                        // A landmark: once, then "ya estuviste aquí"; nothing where the game's banner has named the place.
                        if (this.landmarks.Line(entry, this.BannerAt(entry.WorldX, entry.WorldY)) is { } landmark)
                        {
                            names.Add(landmark);
                        }
                    }
                    else
                    {
                        names.Add(entry.Name);
                    }
                }

                if (names.Count > 0 || targeted.Length > 0)
                {
                    // In a fight too: exits, checkpoints, shrines and characters still guide there, loot by its own setting
                    // (FightState.QuietsInFight). Skipped with the place news since stage D, a checkpoint come near in a fight
                    // was never named (the owner, 2026-12-15: "lo mismo vale para puntos de control, interés, sala de jefe").
                    this.output.Say(SpeechKind.Places, Announcements.Sentences(new[] { Announcements.Nearby(names), targeted }.Where(part => part.Length > 0)), inFights: true);
                    this.lastSpoken = now;
                }
            }
        }

        /// <summary>Follows the game's target; a new one that holds is named at once with the button.</summary>
        private void TrackTarget(long now)
        {
            var current = this.catalog.InteractTarget();
            if (current != null && FightState.QuietsInFight(current.Category, current.Kind) && this.QuietLoot())
            {
                current = null;
            }

            if (!Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            if (this.arriving)
            {
                this.arriving = false;
                this.arrivedAt = here;
            }
            else if (this.arrivedAt is { } stood && Vector2.Distance(here, stood) > ReachWorld)
            {
                this.arrivedAt = null; // walked off: coming back to that spot is a move like any other
            }

            if (current != null && current.Id == this.targetSpoken)
            {
                this.targetSpokenAt = new Vector2(current.WorldX, current.WorldY); // an NPC walks
            }

            if (this.UsedObject.Length > 0 && Vector2.Distance(here, this.targetSpokenAt) > RearmWorld)
            {
                this.UsedObject = string.Empty;
            }

            if (this.targetSpoken is { } spoken && Vector2.Distance(here, this.targetSpokenAt) > RearmWorld)
            {
                this.targetLeft = spoken;
                this.targetSpoken = null;
            }

            if (current?.Id != this.candidate)
            {
                this.candidate = current?.Id;
                this.candidateSince = now;
                return;
            }

            if (current == null)
            {
                this.target = null;
                if (now - this.candidateSince >= TargetForgetMs)
                {
                    this.targetSpoken = null;
                }

                return;
            }

            if (now - this.candidateSince < (current.Category == ScanCategory.Players ? PlayerSettleMs : TargetSettleMs))
            {
                return;
            }

            this.target = current.Id;
            var fresh = this.repeats.Says(current.Id, now);
            this.repeats.Seen(current.Id, now);
            if (current.Id == this.targetSpoken)
            {
                return;
            }

            if (!fresh)
            {
                // Lost and found again within moments (a roll out of reach and back): the same approach, named once.
                this.targetSpoken = current.Id;
                this.targetSpokenAt = new Vector2(current.WorldX, current.WorldY);
                return;
            }

            if (current.Id == this.targetLeft)
            {
                if (Vector2.Distance(here, new Vector2(current.WorldX, current.WorldY)) > ReachWorld)
                {
                    return; // still the game's target from afar: named when walked back to
                }

                this.targetLeft = null;
            }

            // What A takes now cuts in, like a focus: queued behind other lines it came late and A took the next item
            // ("Ballesta tensa, A" heard while A already held a bow, 2026-10-26). A queued name of it is skipped later.
            // The player's own move: it waited out "Inventario lleno" and the quest page (user 2026-11-11). Not where the
            // player arrived and still stands: there it waits for the area's line, which it used to replace.
            var label = this.Label(current);
            if (this.prompts.Repeats(current.Kind == "breakable", current.Name, now))
            {
                return;
            }

            if (this.arrivedAt != null)
            {
                this.output.Speak(label, true);
                return;
            }

            this.output.Moved(label);
        }

        /// <summary>
        ///     Back to play from a panel: what A uses, said again when it is still what it was before the panel opened, so
        ///     closing says where the player landed ("Varric, A" after the mission map, 2026-12-11). Nothing near is repeated.
        /// </summary>
        public void SayTargetAgain()
        {
            if (this.target is { } id && id == this.targetSpoken && this.catalog.InteractTarget() is { } current && current.Id == id)
            {
                this.output.Speak(this.Label(current), true);
            }
        }

        /// <summary>A name, with the interact button when A uses it now.</summary>
        private string Label(ScanEntry entry)
        {
            if (entry.Id != this.target)
            {
                return entry.Name;
            }

            this.targetSpoken = entry.Id;
            this.targetSpokenAt = new Vector2(entry.WorldX, entry.WorldY);
            this.UsedObject = entry.Category is ScanCategory.Objects or ScanCategory.Chests or ScanCategory.Encounters ? entry.Name : string.Empty;
            if (entry.Id == this.targetLeft)
            {
                this.targetLeft = null;
            }

            // A dimmed object answers A with nothing on screen (Goddess of Justice, issue #16): the player hears why.
            var label = Announcements.WithButton(entry.Dimmed ? Announcements.Unavailable(entry.Name) : entry.Name, ControllerGlyphs.Interact);
            if (entry.About.Length > 0 && !entry.Timed && this.aboutSaid.Add(entry.About))
            {
                // What the game's box says the object is for, once an area: the Blood Chalice said its name and the button,
                // nothing of what using it does (user 2026-11-12). Not against a clock: the objective has said it.
                return Announcements.WithCost($"{label}. {entry.About}", entry.Cost);
            }

            if (entry.Strongbox && !this.currencyHintSaid)
            {
                this.currencyHintSaid = true;
                return $"{label}. {Announcements.HoldToApplyCurrency(ControllerGlyphs.Interact)}";
            }

            if (entry.Hold.Length > 0 && this.holds.First(entry.Id))
            {
                return $"{label}; {Announcements.HoldTo(ControllerGlyphs.Interact, entry.Hold)}";
            }

            if (entry.Category != ScanCategory.Exits || this.exitOptionsSaid)
            {
                return Announcements.WithCost(label, entry.Cost);
            }

            this.exitOptionsSaid = true;
            return $"{label}. {Announcements.HoldForOptions(ControllerGlyphs.Interact)}";
        }
    }
}
