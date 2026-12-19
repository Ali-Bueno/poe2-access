namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>The tutorial and HUD change rules of <see cref="ScreenNarrator"/>, with the in-menu test and the quest page that waits for it.</summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>The objective / tutorial box: new texts read, lessons that hold the character kept whole.</summary>
        private void OnTutorialChange(ScreenChange change, ScreenSnapshot snapshot, AccessibleUiNode? focus, System.Collections.Generic.List<ScreenText> legends)
        {
            // The box shows the same hint again whenever a panel or the radial menu closes: not news, until a reminder
            // is due. Shown again later during play it can be the game waiting for that very action — the dodge lesson
            // holds the character stunned until B (Riverbank boss, 2026-10-24, silent for minutes): said again then.
            var hints = change.Kind == ScreenChangeKind.TopLayerChanged
                ? new List<ScreenText>()
                : change.Texts.Where(text => this.TutorialIsNews(text.Text, focus == null && snapshot.TopInteractive?.Address == this.HudLayer)).ToList();
            if (hints.Count > 0)
            {
                // Its button line is the lesson's instruction: "You received a passive point. View to open the menus"
                // holds the character until View (2026-10-24: only the first line was said, the player stood still).
                hints.AddRange(legends);
            }
            if (hints.Count > 0)
            {
                // A lesson is said whole and what would cut it waits ("Before going on, engrave your uncut skill gem" cut by
                // the beacon, 2026-10-24; "Navigate to your passive tree" by inventory moves, 2026-10-26). In a menu it
                // cuts in, then the focus it cut off; in play the objectives' speech setting says whether it waits.
                var inMenu = focus != null;
                var cutFocus = inMenu && this.deferredFocus == null &&
                               (DateTime.UtcNow - this.lastFocusAt).TotalMilliseconds < SpeechFloor.SpokenMs(this.lastFocusSpeech);
                this.NoteGameLine(DescribeLesson(hints));
                this.Speak("objective", DescribeLesson(hints), inMenu || SpeechPriority.Interrupts(SpeechKind.Quest), Hold.Lesson);
                this.LessonSaidAt = Environment.TickCount64;
                if (cutFocus)
                {
                    this.output.Speak(this.lastFocusSpeech);
                }
            }
        }

        /// <summary>When the game's objective box last had a line said (Environment.TickCount64): the mod tutorial's pages follow it.</summary>
        public long LessonSaidAt { get; private set; }

        /// <summary>
        ///     When the game's last objective or quest line was asked for, as the speech sink counts time: the tutorial's page
        ///     being said gives way to it (stage B, 2026-12-01).
        /// </summary>
        public DateTime GameLineAt => this.gameLines.Count == 0 ? default : this.gameLines[^1].At;

        /// <summary>The game's objective and quest lines asked for after <paramref name="since"/>, in order.</summary>
        public IReadOnlyList<string> GameLinesSince(DateTime since) => this.gameLines.Where(line => line.At > since).Select(line => line.Text).ToList();

        /// <summary>The game's lines of the last moments: two can come together (a quest page, then the objective).</summary>
        private const int GameLinesKept = 4;

        private readonly List<(DateTime At, string Text)> gameLines = new();

        /// <summary>A quest page waits to be said (for a menu or the area's line): the tutorial waits for it too.</summary>
        public bool QuestPageWaiting => this.questPage.Waiting;

        private void NoteGameLine(string text)
        {
            if (this.gameLines.Count == GameLinesKept)
            {
                this.gameLines.RemoveAt(0);
            }

            this.gameLines.Add((DateTime.UtcNow, text));
        }

        /// <summary>A panel with no focus covers the game (<see cref="ScreenSnapshot.PanelOver"/>).</summary>
        public Func<bool>? PanelOverGame { get; set; }

        /// <summary>A quest page that waited for a menu or for the area's line can be said now.</summary>
        public bool QuestPageDue => this.questPage.Waiting && !this.InMenu && !this.AreaUnnamed;

        private bool AreaUnnamed => this.AreaLinePending?.Invoke() ?? false;

        /// <summary>The character selection was reached: what was said of the last character's quests says nothing of the next one's.</summary>
        public void CharacterChanged() => this.questPage.Reset();

        /// <summary>The player is in a menu: the focus is in a panel, or a panel without focus covers the game.</summary>
        private bool InMenu
        {
            get
            {
                var layer = this.FocusLayer?.Invoke() ?? IntPtr.Zero;
                return (layer != IntPtr.Zero && layer != this.HudLayer) || this.PanelOverGame?.Invoke() == true;
            }
        }

        /// <summary>A HUD action's title with the button of the legend that repeats it; none when the encounter tracker says that line itself.</summary>
        private List<ScreenText> WithLegendButtons(List<ScreenText> lines, IReadOnlyList<ScreenText> legends)
        {
            var result = new List<ScreenText>(lines.Count);
            foreach (var line in lines)
            {
                var button = legends.FirstOrDefault(legend => legend.Text == line.Text)?.Button ?? string.Empty;
                var spoken = Announcements.WithButton(line.Text, button);
                if (button.Length == 0 || this.EncounterLinesShown?.Invoke().Contains(spoken) != true)
                {
                    result.Add(line with { Text = spoken });
                }
            }

            return result;
        }

        /// <summary>New HUD texts (quest tracker, shrines, ground items) once per area, never the whole HUD.</summary>
        private void OnHudChange(ScreenChange change, ScreenSnapshot snapshot, IReadOnlyList<ScreenText> legends)
        {
            var tracker = this.CheckQuestPage(snapshot);
            this.hudSpoken.UnionWith(tracker.Select(text => ScreenDiffer.Shape(text.Text)));
            if (this.hudBaseline)
            {
                this.hudBaseline = false;
                this.hudSpoken.UnionWith(change.Texts.Select(text => ScreenDiffer.Shape(text.Text)));
                return;
            }

            // Closing every panel makes the HUD the top layer: that is not news. What appears on it is, once per
            // area — the quest tracker reappears whenever a panel closes; bare numbers are flask charges and timers.
            if (change.Kind != ScreenChangeKind.TopLayerChanged)
            {
                var ignored = this.IgnoredHudText?.Invoke() ?? IntPtr.Zero;
                // The alert line keeps its last text after it fades: the HUD reopening lists it again, so only an alert
                // that appears while the HUD is up is news ("Inventario lleno" on every panel close, 2026-10-27).
                var alerts = change.Texts.Where(text => !IsNumber(text.Text) && (this.IsSkillBarText?.Invoke(text.Address) ?? false)).ToList();
                var alertNews = change.Kind == ScreenChangeKind.TextsAppeared ? alerts.Where(text => this.AlertIsNews(text.Text)).ToList() : new List<ScreenText>();
                if (alertNews.Count > 0)
                {
                    // Held: "Ya no llevas ningún objeto" cut "Inventario lleno" off 120 ms in (2026-10-26).
                    this.Speak("alert", Describe(alertNews), false, Hold.Message);
                }

                // By its shape: the mana orb's "Maná, 108/223" was news at every panel closed, with other numbers each time.
                var news = change.Texts.Except(alerts).Where(text => text.Address != ignored && !IsNumber(text.Text) && !GaugeLine.IsMatch(text.Text) &&
                                                                     this.hudSpoken.Add(ScreenDiffer.Shape(text.Text))).ToList();
                // A tooltip that shows again while the HUD is up is another item's, or the same one aimed at again: news
                // each time, whatever was said of that title before (a second stack of a currency was silent). The HUD
                // coming back from behind a panel shows again what it showed before, which is none.
                var shownAgain = news.Count == 0 && change.Kind == ScreenChangeKind.TextsAppeared && !this.InMenu &&
                                 (DateTime.UtcNow - this.hudBackAt).TotalMilliseconds >= HudBackMs &&
                                 change.Texts.Any(text => !IsNumber(text.Text) && !PropertyLine.IsMatch(text.Text));
                var itemTarget = (news.Count > 0 || shownAgain) && this.ItemTargetNamed?.Invoke() == true;
                var item = news.Count > 0 || shownAgain ? this.GroundItemName?.Invoke(change.Texts.Select(text => text.Text)) : null;
                if (item != null || (itemTarget && news.Count > 0 && change.Texts.Any(text => PropertyLine.IsMatch(text.Text))))
                {
                    var quality = change.Texts.FirstOrDefault(text => QualityLine.IsMatch(text.Text));
                    // The game shows this tooltip for what A uses, already named with the button: on the ground the name is all
                    // (the owner, 2026-12-01: "ahí debe decir solo el nombre"); its stats are read in the inventory.
                    var said = itemTarget ? string.Empty : quality == null ? item ?? string.Empty : $"{item}, {quality.Text}";
                    var settling = said == this.groundItemSaid && (DateTime.UtcNow - this.groundItemAt).TotalMilliseconds < FocusTextMergeMs;
                    if (item is not "" && !itemTarget && !settling && DateTime.UtcNow >= this.hudQuietUntil && this.QuietGroundItems?.Invoke() != true)
                    {
                        this.Speak("ground item", said, false);
                        this.groundItemSaid = said;
                    }

                    this.groundItemAt = DateTime.UtcNow; // the stats that follow ("Attacks per Second: 1.40") are its tooltip
                }
                else if (news.Where(text => !PropertyLine.IsMatch(text.Text)).ToList() is { Count: > 0 } lines && DateTime.UtcNow >= this.hudQuietUntil &&
                         (DateTime.UtcNow - this.groundItemAt).TotalMilliseconds >= FocusTextMergeMs)
                {
                    if (this.GroundItemShown?.Invoke(change.Texts.Select(text => text.Text)) == true)
                    {
                        // A ground item the mod does not name (the game's filter hides it): its tooltip is not news; the
                        // lines that follow it are its own (2026-12-19).
                        this.groundItemAt = DateTime.UtcNow;
                        return;
                    }

                    var spoken = this.WithLegendButtons(lines, legends);
                    RemoveObjectiveSummaries(spoken, tracker, change.Texts);
                    if (spoken.Count > 0)
                    {
                        this.Speak("hud", Describe(spoken), false);
                    }
                }
            }
        }

        // The HUD can repeat a shortened tracker objective after a different quest's title and objective.
        private static void RemoveObjectiveSummaries(List<ScreenText> lines, List<ScreenText> tracker, IReadOnlyList<ScreenText> appeared)
        {
            var objectives = tracker.Where(text => text.Name == GameLayout.InGameUi.QuestLineName).Select(text => text.Text).ToList();
            for (var i = 1; i < appeared.Count; i++)
            {
                if (appeared[i - 1].Text.EndsWith(':'))
                {
                    objectives.Add(appeared[i].Text);
                }
            }

            lines.RemoveAll(line => !line.IsControl && line.Button.Length == 0 && line.Text.Any(char.IsWhiteSpace) &&
                objectives.Any(full => full.Length > line.Text.Length && char.IsWhiteSpace(full[line.Text.Length]) &&
                                       full.StartsWith(line.Text, StringComparison.Ordinal)));
        }

        /// <summary>A hint never said in this area; or said long ago and shown again while playing (the HUD on top, no panel just closed).</summary>
        private bool TutorialIsNews(string text, bool playing)
        {
            var now = DateTime.UtcNow;
            var boxBack = !playing || (now - this.hudBackAt).TotalMilliseconds < HudBackMs;
            if (this.tutorialSpoken.TryGetValue(text, out var said) && !LessonReminder.IsDue(now - said, boxBack, LessonReminder.AsksAButton(text)))
            {
                return false;
            }

            this.tutorialSpoken[text] = now;
            return true;
        }

        /// <summary>
        ///     A lesson box found at a new address: the game made it anew, and what it showed before the address was known
        ///     (it is looked for every 0.4 s) went to another reader and was lost ("…gema de habilidad [A]", "Presiona RT…",
        ///     2026-12-01). Its texts are read now as news; what was already said stays said.
        /// </summary>
        private void LessonLayerFound(IntPtr layer)
        {
            if (!this.inGame || layer == IntPtr.Zero || this.seenSnapshot?.Find(layer) is not { Texts.Count: > 0 } box)
            {
                return;
            }

            var hints = box.Texts.Where(text => this.TutorialIsNews(text.Text, true)).ToList();
            if (hints.Count == 0)
            {
                return;
            }

            this.NoteGameLine(DescribeLesson(hints));
            this.Speak("objective", DescribeLesson(hints), SpeechPriority.Interrupts(SpeechKind.Quest), Hold.Lesson);
            this.LessonSaidAt = Environment.TickCount64;
        }

        /// <summary>
        ///     The player pushes the stick and the character stands still: the lesson on screen, if any, is what holds it
        ///     ("You have low mana. Press D-pad right…" held the Monk in silence, 2026-10-24). Said again, kept whole.
        /// </summary>
        public void RepeatLesson()
        {
            var lesson = this.seenSnapshot?.Find(this.TutorialLayer) is { Texts.Count: > 0 } box ? box : this.seenSnapshot?.Find(this.TipLayer);
            if (!this.inGame || lesson is not { Texts.Count: > 0 })
            {
                return;
            }

            this.Speak("lesson held", DescribeLesson(lesson.Texts), false, Hold.Lesson);
        }

        /// <summary>
        ///     A lesson's lines, a line that goes on from its button glyph read with the button first, where the game draws it:
        ///     "View para abrir los menús", not "Para abrir los menús., View" (live 2026-12-01).
        /// </summary>
        private static string DescribeLesson(IEnumerable<ScreenText> texts) => Describe(texts.Select(text =>
            text.Button.Length > 0 && text.Text.Length > 0 && char.IsLower(text.Text[0]) ? text with { Text = $"{text.Button} {text.Text}", Button = string.Empty } : text));
    }
}
