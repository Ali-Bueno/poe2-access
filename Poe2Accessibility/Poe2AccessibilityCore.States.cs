namespace Poe2Accessibility
{
    using System;
    using System.Linq;
    using GameReader;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Services;

    /// <summary>Game state and area changes of <see cref="Poe2AccessibilityCore"/>: what is said when the game attaches, changes state, closes or loads an area.</summary>
    public sealed partial class Poe2AccessibilityCore
    {
        private bool InGame => this.gameState?.CurrentState == GameStateTypes.InGameState;

        /// <summary>When the game went to "not loaded"; zero once announced or left (see <see cref="AnnounceLastingClose"/>).</summary>
        private long closedSince;

        /// <summary>A "not loaded" state shorter than this is a transition, not the game closing.</summary>
        private const int ClosedSettleMs = 2000;

        /// <summary>
        ///     A state the game may only pass through is said once it has lasted this long: entering the game goes
        ///     through character selection for 18 ms ("Cargando. Selección de personaje. Cargando área", 2026-10-24).
        ///     The others are said at once, before the area name or the menu they bring.
        /// </summary>
        private const int StateSettleMs = 150;

        private static readonly System.Collections.Generic.HashSet<GameStateTypes> PassingStates = new()
        {
            GameStateTypes.SelectCharacterState, GameStateTypes.WaitingState, GameStateTypes.LoadingState,
        };

        /// <summary>The state announcement waiting out <see cref="StateSettleMs"/>; Detected keeps "Game detected" when replaced.</summary>
        private (string Text, bool Detected, long At, bool Queued)? pendingState;

        /// <summary>
        ///     "Area: X, level N" waiting for the instance it names: the area row can change before the game loads the new
        ///     instance (a new Clearfell from the instance list said the town's level 15, 2026-11-02).
        /// </summary>
        private (string Name, bool Resumed, long At)? pendingArea;

        /// <summary>An area announcement waits at most this long for its instance, then says what it has.</summary>
        private const long AreaInstanceWaitMs = 15000;

        private void OnAttachedChanged(bool attached)
        {
            this.processProbe?.Reset();
            if (attached)
            {
                this.NoteGameBuild();

                // The game asks for a restart to change its language: a game started again under a running host speaks
                // the new one (a fresh install starts in English; Español applies on the next start, 2026-10-24).
                Localization.Detect(this.Settings.Language, message => this.log?.Info(message));
            }

            // With state announcements on, "Game detected" and the screen follow at once and would cut the attach line off.
            if (!attached || !this.Settings.AnnounceGameState)
            {
                this.output.Speak(attached ? Announcements.GameAttached : Announcements.GameNotAttached, false);
            }
        }

        private void OnGameStateChanged(GameStateTypes previous, GameStateTypes current)
        {
            // The state is already current and the event does not fire again: each step stands alone (as OnAreaChanged's).
            this.Isolated("state research", current, static (core, current) => core.research?.OnStateChanged(current));
            this.Isolated("state character", current, static (core, current) =>
            {
                if (current is GameStateTypes.SelectCharacterState or GameStateTypes.CreateCharacterState)
                {
                    core.tutorial?.LeftGame(); // a character deleted and made again by the same name is entered anew
                }

                if (current == GameStateTypes.SelectCharacterState)
                {
                    core.creationHelpSaid = false;
                    core.classHelpSaid = false;
                    core.flasks?.ForgetCosts();
                    core.partnerFlasks?.ForgetCosts();
                    core.alerts?.Resources.ForgetCharacter();
                    core.partnerAlerts?.Resources.ForgetCharacter();
                    core.narrator?.CharacterChanged();
                }
            });
            this.Isolated("state barriers", current, static (core, current) =>
            {
                if (current == GameStateTypes.AreaLoadingState)
                {
                    // A respawn reloads the same area without an area change; its barriers come back reading open for a
                    // moment ("Se abrió el paso" after a death, 2026-10-24): learnt again without a word.
                    core.barriers?.Reset();
                    // Its flasks come back full: no news ("Frasco de vida menor recargado, 6 usos" before "En juego", stage E).
                    core.flasks?.Reset();
                    core.partnerFlasks?.Reset();
                }
            });
            this.Isolated("state cinematics", current, static (core, current) => core.cinematics?.StateChanged(current == GameStateTypes.AreaLoadingState));
            this.Isolated("state screen", current, static (core, current) =>
            {
                core.screen?.Reset(false);
                if (core.screen != null)
                {
                    core.screen.PreGame = current != GameStateTypes.InGameState;
                }

                if (core.longText != null)
                {
                    core.longText.PreGame = current != GameStateTypes.InGameState;
                }
            });
            // What waited behind a kept line was the last screen's: the hideout's hints came after the game menu's first move.
            this.Isolated("state speech", static core => core.output.DropWaiting());
            this.Isolated("state narrator", current, static (core, current) =>
            {
                core.narrator?.Reset(current == GameStateTypes.InGameState);
                if (core.narrator != null)
                {
                    // The game menu's screen carries the pause banner and a loading tip: its focus alone opens it.
                    core.narrator.ReadScreenMessages = current != GameStateTypes.EscapeState;
                    core.narrator.LoadingArea = current == GameStateTypes.AreaLoadingState;
                    core.narrator.SaidTitle = current == GameStateTypes.EscapeState ? Announcements.ForState(current) : string.Empty;
                }
            });
            this.Isolated("state semantics", current, static (core, current) =>
            {
                if (core.semantics != null)
                {
                    core.semantics.InGame = current == GameStateTypes.InGameState;
                }
            });
            if (previous == GameStateTypes.EscapeState && current == GameStateTypes.InGameState)
            {
                // Back to play from the game menu: its long pause banner stops (user 2026-10-28). Options opened from
                // the menu are read after this, as their page arrives.
                this.Isolated("state stop", static core => core.output.Stop());
            }

            if (!this.Settings.AnnounceGameState)
            {
                return;
            }

            if (current == GameStateTypes.GameNotLoaded)
            {
                // Leaving the game for character selection passes through "not loaded" for a moment: only a state
                // that lasts is the game closing.
                this.closedSince = Environment.TickCount64;
                return;
            }

            if (previous == GameStateTypes.EscapeState && current == GameStateTypes.InGameState)
            {
                return; // the game menu closed (D2R: closing is not news), or Options opened from it: its page speaks
            }

            var reallyClosed = previous == GameStateTypes.GameNotLoaded && this.closedSince == 0;
            this.closedSince = 0;
            if (previous == GameStateTypes.AreaLoadingState && current == GameStateTypes.InGameState && this.pendingState?.Detected != true)
            {
                // A new area's name follows at once and replaces it ("En juego" before every area name was noise,
                // 2026-10-25); a respawn in the same area keeps it as the end of the load.
                this.pendingState = (Announcements.ForState(current), false, Environment.TickCount64, false);
                return;
            }

            // Taking an exit, the game's own "Entrando a Sierraclara..." was cut off by "Cargando área" (2026-10-25).
            var queued = previous == GameStateTypes.InGameState && current == GameStateTypes.AreaLoadingState;
            this.pendingState = (Announcements.ForState(current), reallyClosed || this.pendingState?.Detected == true, Environment.TickCount64, queued);
            if (!PassingStates.Contains(current))
            {
                this.pendingState = this.pendingState.Value with { At = long.MinValue / 2 };
                this.AnnounceSettledState();
            }

            this.SayCreationClassHelp(current);
        }

        /// <summary>Per frame: the state reached, once it has settled; a passing one is replaced unsaid.</summary>
        private void AnnounceSettledState()
        {
            if (this.pendingState is not { } pending || Environment.TickCount64 - pending.At < StateSettleMs)
            {
                return;
            }

            this.pendingState = null;
            // Held: the screen's first focus cut "Menú del juego." and "Selección de personaje." 300 ms in (2026-10-26).
            var text = pending.Detected ? $"{Announcements.GameDetected} {pending.Text}" : pending.Text;
            this.output.Keep(text, SpeechFloor.MessageHoldMs(text), !pending.Queued, yieldsToMoves: true);
        }

        /// <summary>Per frame: "Game closed" once the game has stayed unloaded for a while.</summary>
        private void AnnounceLastingClose()
        {
            if (this.closedSince != 0 && Environment.TickCount64 - this.closedSince >= ClosedSettleMs)
            {
                this.closedSince = 0;
                if (this.Settings.AnnounceGameState)
                {
                    this.output.Speak(Announcements.ForState(GameStateTypes.GameNotLoaded), true);
                }
            }
        }

        private void OnAreaChanged(string areaName, bool resumed)
        {
            // The game state's own tick stops at an exception from here: a reset that fails must still leave the area named.
            this.Isolated("area reset", (Name: areaName, Resumed: resumed), static (core, area) => core.ResetAreaState(area.Name, area.Resumed, newArea: true));
            this.Isolated("area narration", resumed, static (core, resumed) => core.narrator?.NewArea(resumed));
            if (this.Settings.AnnounceArea)
            {
                if (this.pendingState is { Detected: false } loaded && loaded.Text == Announcements.ForState(GameStateTypes.InGameState))
                {
                    this.pendingState = null;
                }

                this.pendingArea = (areaName, resumed, Environment.TickCount64);
                this.areaReadyAt = null;
                this.AnnounceLoadedArea();
            }
        }

        /// <summary>
        ///     Another instance of the area the game was already in (a trial's next room): no area is named and the HUD's
        ///     texts are not new, but entity ids start over, so what is kept per entity or address goes as for a new area.
        /// </summary>
        private void OnInstanceChanged(string hash) =>
            this.ResetAreaState(this.gameState?.CurrentAreaName ?? string.Empty, resumed: false, newArea: false);

        /// <summary>Forgets what the watches hold of an area's entities; <paramref name="newArea"/> also hands the scanner the area's name.</summary>
        private void ResetAreaState(string areaName, bool resumed, bool newArea)
        {
            this.beacon?.Clear(false);
            this.timedGuide.Reset();
            this.timedRanking = null;
            this.commands?.OnAreaChanged(); // the scanner's choice was of the area left
            this.bosses?.Reset();
            this.trialScope.Reset();
            this.weakPoint?.Reset();
            this.arenaLog?.Reset();
            this.bossEffects?.Reset();
            this.shield?.Reset();
            this.perfectTiming?.Reset();
            this.culls?.Reset();
            this.deployed?.Reset();
            this.traps?.Reset();
            this.hazardZones?.Reset();
            this.trialDoors?.Reset();
            this.chaosTrial?.Reset();
            this.leagues?.Reset();
            this.temple?.Reset(resumed || !newArea);
            this.essences?.Reset();
            this.rulesets?.Reset();
            this.enemyStates?.Reset();
            this.groundEmpower?.Reset();
            this.bossChase?.Reset();
            this.alerts?.Statuses.Reset();
            this.partnerAlerts?.Statuses.Reset();
            this.alerts?.Stealth.Reset();
            this.partnerAlerts?.Stealth.Reset();
            this.alerts?.Charges.Reset();
            this.partnerAlerts?.Charges.Reset();
            this.alerts?.Resources.Reset();
            this.partnerAlerts?.Resources.Reset();
            this.alerts?.Cooldowns.Reset();
            this.partnerAlerts?.Cooldowns.Reset();
            this.pickups?.Reset();
            this.partnerPickups?.Reset();
            this.gold?.Reset();
            this.flasks?.Reset();
            this.partnerFlasks?.Reset();
            this.coopDowns.Reset();
            this.barriers?.Reset();
            this.targets?.Reset();
            this.discoveries?.Reset(areaName, resumed);
            this.enemyNews?.Reset();
            if (newArea)
            {
                this.entities?.AreaEntered(areaName); // another instance of the same area the scanner binds by itself
            }

            this.lostHint?.Reset();
            this.mapPart.Reset();
            this.partsDone.Reset();
            this.carried.Reset();
            this.nearby?.Reset();
            this.places?.Reset();
            this.forks?.Reset();
        }

        /// <summary>The tile table of the instance the last area announcement read: GameHelper makes a new one each load.</summary>
        private object? areaTilesSaid;

        /// <summary>When the instance to announce was first there; the corner waits for the player's place in it.</summary>
        private long? areaReadyAt;

        /// <summary>Per frame: the pending area announcement once the game has loaded an instance since the last one said.</summary>
        private void AnnounceLoadedArea()
        {
            this.SayLateTagline();
            if (this.pendingArea is not var (name, resumed, at))
            {
                return;
            }

            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            var tiles = area.TgtTilesLocations;
            if (!resumed && (area.AreaHash.Length == 0 || ReferenceEquals(tiles, this.areaTilesSaid)) && Environment.TickCount64 - at < AreaInstanceWaitMs)
            {
                return;
            }

            var now = Environment.TickCount64;
            this.areaReadyAt ??= now;
            if (this.Settings.AreaCorner && now - this.areaReadyAt < PlayerSettlesMs)
            {
                return; // the line waits behind "Loading area" anyway; the player's place may still be the last area's
            }

            this.pendingArea = null;
            this.areaTilesSaid = tiles;
            var level = AreaLevel();
            this.log?.Info($"Area level {level} (instance {area.AreaHash})");
            // Kept for its length, right behind "Loading area": waiting its turn, the prompt of the exit beside the player
            // took its place, or it came after the quest page and the player's next question cut it (user 2026-11-11).
            var tagline = this.AreaTaglineLine(name);
            // The banner can fill a frame after the line is built (Shrike Island: its texts 40 ms after the line, 2026-11-21).
            this.lateTagline = tagline.Length == 0 ? (name, Environment.TickCount64 + LateTaglineMs) : null;
            var line = Announcements.Area(name, level) + tagline + this.AreaLayoutLine() + this.AreaCornerLine() + this.HideoutModButtonLine();
            this.output.Keep(line, SpeechFloor.MessageHoldMs(line), SpeechPriority.Interrupts(SpeechKind.Places), yieldsToMoves: true);
            this.nearby?.Arrived();
        }

        private bool hideoutModButtonSaid;

        /// <summary>The hideout's mod button as last found on the skill bar; null before the bar was read.</summary>
        private (string Glyph, bool Swap, string? AlsoFires)? hideoutModChoice;

        /// <summary>
        ///     The hideout's mod button: the secondary skill set's button (<see cref="HideoutModButton"/>), else the left
        ///     trigger with what it fires; before the bar is read, the left trigger as the game's default swap.
        /// </summary>
        private (string Glyph, bool Swap, string? AlsoFires) hideoutModButton => this.hideoutModChoice ?? (HideoutModButton.DefaultGlyph, true, null);

        /// <summary>The hideout's mod button as spoken ("LT", "R1"), for the editor's line; null when L3 is the mod button there too.</summary>
        private string? HideoutModButtonName => this.Settings.TriggerModButtonInHideout && this.Settings.ControllerCommands
            ? Announcements.ButtonName(this.hideoutModButton.Glyph, ControllerGlyphs.PlayStationSeen)
            : null;

        /// <summary>
        ///     Looks for the secondary skill set's button on the skill bar (a bar not read keeps the last choice). A change
        ///     after the hideout's line was said is said too when asked: the player rebound the swap on the bind screen.
        /// </summary>
        private void ChooseHideoutModButton(bool sayChange)
        {
            if (this.focus == null || this.semantics?.ModButtonBindings(this.focus.LayerContainer) is not var (bindings, title))
            {
                return;
            }

            var swap = HideoutModButton.SwapGlyph(bindings, title);
            var glyph = swap ?? HideoutModButton.DefaultGlyph;
            (string Glyph, bool Swap, string? AlsoFires) chosen = (glyph, swap != null, swap == null ? HideoutModButton.BoundOn(bindings, glyph) : null);
            if (this.hideoutModChoice == chosen)
            {
                return;
            }

            this.hideoutModChoice = chosen;
            this.log?.Info(swap != null
                ? $"Hideout mod button: {glyph}, the secondary skill set's button"
                : $"Hideout mod button: {glyph}, no secondary skill set button on the bar{(chosen.AlsoFires is { } bound ? $"; it fires {bound}" : string.Empty)}");
            if (sayChange && this.hideoutModButtonSaid)
            {
                this.output.Speak(this.HideoutModButtonSentence(), false);
            }
        }

        private string HideoutModButtonSentence() =>
            Announcements.ModButtonInHideout(Announcements.ButtonName(this.hideoutModButton.Glyph, ControllerGlyphs.PlayStationSeen), this.hideoutModButton.Swap, this.hideoutModButton.AlsoFires) + ".";

        /// <summary>" Here the mod button is LT, the secondary skill set's button…" after the first hideout of the session where a button stands in.</summary>
        private string HideoutModButtonLine()
        {
            if (this.hideoutModButtonSaid || !this.IsHideout() || !this.Settings.TriggerModButtonInHideout || !this.Settings.ControllerCommands)
            {
                return string.Empty;
            }

            this.Isolated("hideout mod button", 0, static (core, _) => core.ChooseHideoutModButton(false));
            this.hideoutModButtonSaid = true;
            return " " + this.HideoutModButtonSentence();
        }

        private readonly AreaBanner areaBanner = new AreaBanner();

        /// <summary>How long after the area line a banner not yet filled is still looked for.</summary>
        private const int LateTaglineMs = 4000;

        /// <summary>The area whose banner was not filled when its line was said, and until when it is looked for.</summary>
        private (string Name, long Until)? lateTagline;

        /// <summary>Per frame: a tagline that came after its area line, said after it, queued.</summary>
        private void SayLateTagline()
        {
            if (this.lateTagline is not var (name, until))
            {
                return;
            }

            if (Environment.TickCount64 > until || this.pendingArea != null)
            {
                this.lateTagline = null;
                return;
            }

            if (this.AreaTaglineLine(name) is { Length: > 0 } tagline)
            {
                this.lateTagline = null;
                this.log?.Info($"Area tagline after its line: {tagline.Trim()}");
                this.output.Speak(tagline.Trim());
            }
        }

        /// <summary>The banner's tagline as a sentence, once per area (docs/research/ui-layers.md, arrival banner).</summary>
        private string AreaTaglineLine(string areaName)
        {
            var hud = this.narrator == null || this.elements == null ? null : this.screen?.Current.Find(this.narrator.HudLayer);
            if (hud == null)
            {
                return string.Empty;
            }

            var groups = hud.Texts.Where(text => string.Equals(text.Text, areaName, StringComparison.CurrentCultureIgnoreCase)).Select(this.SiblingTexts).ToList();
            if (this.areaBanner.TakeOnce(this.gameState?.CurrentAreaId ?? string.Empty, areaName, groups) is not { } tagline)
            {
                return string.Empty;
            }

            return " " + (".!?…".Contains(tagline[^1]) ? tagline : tagline + ".");
        }

        /// <summary>The texts held by the parent of a text element, itself included.</summary>
        private System.Collections.Generic.IReadOnlyList<string> SiblingTexts(Poe2Accessibility.Models.ScreenText text)
        {
            var texts = new System.Collections.Generic.List<string>();
            if (this.elements!.TryReadElement(text.Address, out var info) && this.elements.ReadAncestors(info, 1) is { Count: 1 } parent)
            {
                foreach (var child in this.elements.ReadChildren(parent[0]))
                {
                    if (this.elements.TryReadText(child, out var childText) && childText.Length > 0)
                    {
                        texts.Add(childText);
                    }
                }
            }

            return texts;
        }

        /// <summary>
        ///     An area was entered and its line is not said yet: the quest page of the area follows it. Never for longer than
        ///     the line may wait for its instance, so a line that fails to come out does not keep the page back.
        /// </summary>
        private bool AreaLinePending() => this.pendingArea is { } area && Environment.TickCount64 - area.At <= AreaInstanceWaitMs + PlayerSettlesMs;
    }
}
