namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The world map's pin under the cursor, told from the game's data when its popup was not heard: in a 5:4 window the
    ///     game builds part of some popups a moment late (the Trial's level and words, 2026-11-08) and the screen reading
    ///     had only its title. So once the cursor rests on a pin, its words not having been said, name, monster level, words
    ///     and the area's other pins come from its MapPins row (<see cref="UiSemantics.DescribePin"/>). A popup that was
    ///     heard is left alone: the screen reading also gives its quests. The quests' marks are told too: a place the map marks
    ///     with its exclamation mark says "Quest marker here" under the cursor, and each time the map opens or shows another act
    ///     the places it marks there are said once. An act's map opens with its own line (<see cref="MapOpening"/>), said here.
    /// </summary>
    public sealed class MapPinNarrator
    {
        /// <summary>The popup is read a few frames after the cursor lands: it is waited for this long.</summary>
        private const int SettleMs = 700;

        /// <summary>The current area's popup is read with the panel's title, a moment before its pin is seen.</summary>
        private const int OpeningLeadMs = 2000;

        private readonly MissionPopupPoll missionPoll = new();

        private readonly UiSemantics semantics;
        private readonly IAccessibilityOutputService output;
        private readonly PluginLog log;
        private readonly Func<bool> questMarks;
        private IntPtr pin;
        private IntPtr glancedCanvas;
        private DateTime since;
        private bool settled;
        private bool opening = true;

        /// <summary>The opening of an act's map: what it holds back and what is still to say.</summary>
        public MapOpening? Opening { get; set; }

        /// <summary>The name of the area the player is in, for a place the map does not show.</summary>
        public Func<string>? AreaName { get; set; }

        /// <summary>Whether an area's pin ends with the areas it connects to (setting AnnounceMapConnections).</summary>
        public Func<bool> Connections { get; set; } = () => true;

        /// <param name="questMarks">Whether the quests' marks are told (setting AnnounceQuestMarks).</param>
        public MapPinNarrator(UiSemantics semantics, IAccessibilityOutputService output, PluginLog log, Func<bool>? questMarks = null)
        {
            this.semantics = semantics;
            this.output = output;
            this.log = log;
            this.questMarks = questMarks ?? (() => true);
        }

        /// <param name="worldScreen">The shown world map, zero while none is (<see cref="UiSemantics.WorldScreen"/>).</param>
        public void Tick(IntPtr worldScreen)
        {
            if (worldScreen == IntPtr.Zero)
            {
                if (this.Opening?.Closed() == false)
                {
                    return;
                }

                (this.pin, this.settled, this.opening, this.glancedCanvas) = (IntPtr.Zero, false, true, IntPtr.Zero);
                return;
            }

            var hovered = this.semantics.HoveredPin(worldScreen);
            var now = DateTime.UtcNow;
            var byPopup = false;
            if (hovered == IntPtr.Zero && this.questMarks())
            {
                // Only a fresh popup can confirm a mission when the settle delay expires.
                if (!this.missionPoll.Due(now))
                {
                    return;
                }

                hovered = this.semantics.MissionInPopup(worldScreen);
                byPopup = hovered != IntPtr.Zero;
            }

            if (this.opening && this.Opening is { Waiting: true } map && !this.TellOpening(worldScreen, hovered, map))
            {
                return;
            }

            if (hovered != this.pin)
            {
                (this.pin, this.since, this.settled) = (hovered, this.opening ? now.AddMilliseconds(-OpeningLeadMs) : now, false);
                return;
            }

            if (this.settled || hovered == IntPtr.Zero || (now - this.since).TotalMilliseconds < SettleMs + (this.opening ? OpeningLeadMs : 0))
            {
                return;
            }

            this.settled = true;
            var first = this.opening;
            this.opening = false;

            // The look at the marks comes once a map's first pin has been told: on opening, after the current area's.
            var canvas = this.questMarks() ? this.semantics.MapCanvas(worldScreen) : IntPtr.Zero;
            var glance = canvas != IntPtr.Zero && canvas != this.glancedCanvas;
            if (byPopup)
            {
                this.TellMission(worldScreen, hovered, quest: canvas != IntPtr.Zero);
            }
            else
            {
                this.TellPin(worldScreen, hovered, first, quest: canvas != IntPtr.Zero);
            }

            if (glance)
            {
                this.glancedCanvas = canvas;
                this.Glance(worldScreen);
            }
        }

        /// <summary>
        ///     The opened act map's line, once it has settled, then its inscription. False while it waits or once said: the place
        ///     under the cursor is in it. True when the pins go on as ever: the cursor moved or started elsewhere, or it is no such map.
        /// </summary>
        private bool TellOpening(IntPtr worldScreen, IntPtr hovered, MapOpening map)
        {
            if (this.pin == IntPtr.Zero)
            {
                (this.pin, this.since) = (hovered, DateTime.UtcNow.AddMilliseconds(-OpeningLeadMs));
            }
            else if (MapOpening.CursorMoved(this.pin, hovered, IntPtr.Zero, this.semantics.PlaceOfPin))
            {
                this.log.Info($"Map opening dropped: the hovered pin went from {this.semantics.PinIdOf(this.pin)} to {this.semantics.PinIdOf(hovered)}");
                map.Drop();
                (this.opening, this.glancedCanvas) = (false, this.semantics.MapCanvas(worldScreen));
                return true;
            }
            else if (hovered != this.pin && hovered != IntPtr.Zero)
            {
                // Another pin of the same place: the underground view's own, set as the map opens. The line still comes.
                this.pin = hovered;
            }

            if (!map.Due)
            {
                return false;
            }

            if (!this.semantics.ShowsActMap(worldScreen))
            {
                this.log.Info($"Map opening given back: no act's map shown (page kind {this.semantics.MapPageKinds(worldScreen)})");
                if (map.GiveBack() is { Length: > 0 } texts)
                {
                    this.output.Speak(texts);
                }

                return true;
            }

            var elsewhere = this.semantics.CursorElsewhere(worldScreen);
            var places = this.questMarks() ? this.semantics.QuestMarks(worldScreen).Marks.Select(mark => mark.Place).Where(place => place.Length > 0).Distinct().ToList() : new List<string>();
            var here = this.semantics.MapHereOf(worldScreen, this.AreaName?.Invoke() ?? string.Empty);
            if (!elsewhere && this.Connections())
            {
                // The cursor starts on the player's own pin, which this line tells instead of the pin: where it leads goes here.
                here = here with { Connected = this.semantics.ConnectedAreasHere(worldScreen) };
            }

            var line = Announcements.MapOpened(here, places, map.Resources);
            this.log.Info($"Map opened: page kind {this.semantics.MapPageKinds(worldScreen)}, cursor elsewhere {elsewhere}: {line}");
            map.Told();
            foreach (var part in new[] { line, map.TakeInscription() }.Where(part => part.Length > 0))
            {
                this.output.Speak(part);
            }

            // A place the cursor started on is told next, queued as the opening's first pin is.
            (this.opening, this.glancedCanvas, this.settled) = (elsewhere, this.semantics.MapCanvas(worldScreen), !elsewhere);
            return elsewhere;
        }

        /// <summary>
        ///     A settled mission: its popup was read whole as it came (MissionPinLine), so only its quest marker is added, as
        ///     "Quest marker here: A Call to Arms". It is found once its popup shows, after the popup was said, so the quests'
        ///     names are those the popup did not say before the cursor came.
        /// </summary>
        private void TellMission(IntPtr worldScreen, IntPtr row, bool quest)
        {
            if (quest && this.semantics.QuestMarkOf(worldScreen, row) is { } mark)
            {
                this.output.Speak(Announcements.QuestMarkerHere(mark.Quests.Where(name => !this.output.SaidSince(name, this.since.AddMilliseconds(-SettleMs)))));
            }
        }

        /// <summary>The settled pin: its popup's missing parts or the whole from data, then what its area's pictures say.</summary>
        private void TellPin(IntPtr worldScreen, IntPtr hovered, bool first, bool quest)
        {
            if (this.semantics.PinWords(hovered) is not { Any: true } words)
            {
                return;
            }

            if (words.Heard(text => this.output.SaidSince(text, this.since)))
            {
                // The popup was heard, maybe without its level: the screen reading said Keth's words but not "Nivel de
                // monstruos: 21" at 16:9 (2026-11-08), the level arriving after them. The missing level alone, after it.
                var kind = this.semantics.PinParts(worldScreen, hovered).Kind;
                var level = this.semantics.PinLevelStart;
                if (kind.Length > 0 && !this.output.SaidSince(kind, this.since) &&
                    !(level.Length > 0 && kind.StartsWith(level, StringComparison.Ordinal) && this.output.SaidSince(level, this.since)))
                {
                    this.log.Info($"Map pin heard without its kind, told from its data: {kind}");
                    this.output.Speak(kind);
                }

                this.TellArea(worldScreen, hovered, heard: true, quest);
                return;
            }

            if (this.semantics.DescribePin(worldScreen, hovered) is not { Length: > 0 } line)
            {
                return;
            }

            // The first pin is the current area's, after the panel's title: queued. A pin the cursor moved to: at once.
            this.log.Info($"Map pin not heard, told from its data: {line}");
            this.output.Speak(line, !first);
            this.TellArea(worldScreen, hovered, heard: false, quest);
        }

        /// <summary>Another act's map, or one to travel by, as it is shown: the places it marks for the quests, and its inscription.</summary>
        private void Glance(IntPtr worldScreen)
        {
            var places = this.semantics.QuestMarks(worldScreen).Marks.Select(mark => mark.Place).Where(place => place.Length > 0).Distinct().ToList();
            this.log.Info($"Map shown: page kind {this.semantics.MapPageKinds(worldScreen)}, quest markers: {string.Join(" | ", places)}");
            foreach (var part in new[] { Announcements.QuestMarkers(places), this.Opening?.TakeInscription() ?? string.Empty }.Where(part => part.Length > 0))
            {
                this.output.Speak(part);
            }
        }

        /// <summary>
        ///     What the map's pictures say and no text does: the quests marking the area, whether it was entered, and on a travel
        ///     map what is within it.
        /// </summary>
        /// <param name="quest">Whether to say that a quest marks the area, and then the closest teleport when it has none active.</param>
        private void TellArea(IntPtr worldScreen, IntPtr hovered, bool heard, bool quest)
        {
            var pictures = this.semantics.PinArea(worldScreen, hovered);
            var lines = new List<string>();
            var mark = quest ? this.semantics.QuestMarkOf(worldScreen, hovered) : null;
            if (mark != null)
            {
                // The popup names the area's quests ("The Mad Wolf of Ogham. Infiltrate the Manor", live 2026-11-28): the mark
                // adds its own word, and a quest's name only when the popup did not say it.
                lines.Add(Announcements.QuestMarkerHere(mark.Quests.Where(name => !this.output.SaidSince(name, this.since))));
            }

            if (pictures.RealName.Length > 0)
            {
                lines.Add(Announcements.MapMisnamed(pictures.RealName));
            }

            if (Announcements.MapArea(pictures.State) is { Length: > 0 } entered)
            {
                lines.Add(entered);
            }

            if (mark != null && Announcements.ClosestTeleport(mark) is { Length: > 0 } teleport)
            {
                lines.Add(teleport);
            }

            if (pictures.LastWaypoint)
            {
                lines.Add(Announcements.LastWaypointUsed);
            }

            if (heard)
            {
                lines.AddRange(pictures.Unvisited.Where(place => !this.output.SaidSince(place.Name, this.since)).Select(place => place.Line));
                lines.AddRange(Announcements.MapThings(
                    pictures.Pending.Where(thing => !this.output.SaidSince(thing.Name, this.since)).Select(thing => thing.Line).ToList(),
                    pictures.Done.Where(thing => !this.output.SaidSince(thing, this.since)).ToList()));
            }

            // Last, the shown areas it connects to, by name alone ("Connected to: Ziggurat Encampment, …"), in both paths.
            if (this.Connections() && Announcements.ConnectedTo(this.semantics.ConnectedAreas(worldScreen, hovered)) is { Length: > 0 } connected)
            {
                lines.Add(connected);
            }

            if (lines.Count > 0)
            {
                this.output.Speak(Announcements.Sentences(lines));
            }
        }
    }
}
