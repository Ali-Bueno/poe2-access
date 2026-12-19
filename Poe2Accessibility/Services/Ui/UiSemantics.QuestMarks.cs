namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The world map's quest marks, from the game's own rows: each quest button of the map's list keeps its step, the step
    ///     keeps the pins the map marks with "Quest Location", and each area keeps the areas next to it. Nothing is matched by
    ///     a quest's words, so a patch that rewrites quests is read as it is (docs/research/quest-goals.md, the world map's
    ///     quest marker). Every read is checked and a doubtful one says nothing.
    /// </summary>
    public sealed partial class UiSemantics
    {
        /// <summary>Where a quest button keeps its Quest row; its step's key follows it (<see cref="GameLayout.QuestList"/>).</summary>
        private static readonly DatKeySite QuestKey = new("quest list quest key", GameLayout.QuestList.QuestKeyOffset, GameLayout.QuestList.QuestTable);

        /// <summary>The list is a child of the map panel (WorldScreen > quest_selector, 2026-11-27).</summary>
        private const int QuestListDepth = 2;

        /// <summary>Its buttons: quest_selector > frame > list > button.</summary>
        private const int QuestButtonDepth = 3;

        /// <summary>A button's title is its first text, two levels down.</summary>
        private const int QuestTitleDepth = 4;

        /// <summary>An area lists a few areas next to it (0.5.5f: four at most); more is a column read wrong.</summary>
        private const int MaxConnections = 16;

        /// <summary>A pin lists one area (Act 1 on 1.0); more than this is a column read wrong.</summary>
        private const int MaxPinAreas = 16;

        /// <summary>
        ///     The places the shown act's map marks for the quests of its list, each with its nearest active waypoints, in the
        ///     list's order; and the canvas they are drawn on (zero without one). A mark on another act's map is not this one's.
        /// </summary>
        public (IntPtr Canvas, IReadOnlyList<QuestMark> Marks) QuestMarks(IntPtr worldScreen)
        {
            if (this.ShownCanvas(worldScreen) is not { } canvas)
            {
                return (IntPtr.Zero, Array.Empty<QuestMark>());
            }

            var now = Environment.TickCount64;
            if (this.questMarksKept is { } kept && kept.Screen == worldScreen && kept.Canvas == canvas && now - kept.At < QuestMarksKeptMs)
            {
                return (canvas, kept.Marks);
            }

            var read = this.ReadQuestMarks(worldScreen, canvas);
            this.questMarksKept = (worldScreen, canvas, now, read);
            return (canvas, read);
        }

        /// <summary>
        ///     How long one reading of a canvas's marks, or of the areas it shows, serves the next: the focused quest of the list
        ///     is asked every 150 ms and each pin the cursor rests on asks again, each a walk of the canvas's pins (about a
        ///     hundred, two keys each) and of the ways between areas. A mark changes with a quest step, an area with a visit.
        /// </summary>
        private const int QuestMarksKeptMs = 1000;

        private (IntPtr Screen, IntPtr Canvas, long At, IReadOnlyList<QuestMark> Marks)? questMarksKept;
        private (IntPtr Canvas, long At, HashSet<IntPtr> Areas)? shownAreasKept;

        /// <summary>The areas the canvas shows, read at most once in <see cref="QuestMarksKeptMs"/>.</summary>
        private HashSet<IntPtr> ShownAreasOf(IntPtr canvas)
        {
            var now = Environment.TickCount64;
            if (this.shownAreasKept is { } kept && kept.Canvas == canvas && now - kept.At < QuestMarksKeptMs)
            {
                return kept.Areas;
            }

            var areas = this.ShownAreas(this.PinsOf(canvas).ToList());
            this.shownAreasKept = (canvas, now, areas);
            return areas;
        }

        private IReadOnlyList<QuestMark> ReadQuestMarks(IntPtr worldScreen, IntPtr canvas)
        {

            var known = QuestKey.ProvedMove != null;
            var quests = this.QuestSteps(worldScreen);
            if (!known && QuestKey.ProvedMove != null)
            {
                // The first buttons taught where the key is and went unread themselves: the first quest was left out of the
                // first map of a session (live 2026-12-12).
                quests = this.QuestSteps(worldScreen);
            }

            if (quests.Count == 0)
            {
                return Array.Empty<QuestMark>();
            }

            var pins = this.PinsOf(canvas).ToList();
            var shown = this.ShownAreas(pins);
            // A stop's MapPins row is a valid mark key, but never a WorldAreas connection.
            var areas = pins.Select(pin => pin.Area).Where(shown.Contains).ToHashSet();
            var named = quests.SelectMany(quest => quest.Pins.Select(this.MarkPlaceOf).OfType<(IntPtr Key, bool Stop)>().Select(place => (quest.Title, place.Key, place.Stop)));
            var travel = this.IsTravelMap(pins);
            var marks = new List<QuestMark>();
            foreach (var (key, stop, titles) in QuestMarkPlaces.Group(named, shown.Contains))
            {
                if (stop)
                {
                    // A stop is travelled to from the caravan: it has no waypoint of its own, nor a way to walk to one.
                    marks.Add(new QuestMark(titles, this.MarkPlaceName(key, stop), MapAreaState.None, key, Array.Empty<string>(), QuestMark.NotKnown) { Stop = true });
                    continue;
                }

                var area = key;
                var state = this.AreaPinState(pins, area);
                var (steps, names) = (QuestMark.NotKnown, new List<string>());
                if (!travel && state == MapAreaState.Waypoint)
                {
                    steps = 0;
                }
                else if (!travel && this.Neighbours(area, areas, out _) is { Count: > 0 })
                {
                    // Only a list that reads, and leads to a place the map shows, is walked. "No waypoint near" is said only
                    // of a walk that lost nothing: an area between that the map does not show yet, or a list that did not
                    // read, may hide the waypoint a sighted player sees two areas on (a second reader, 2026-11-28).
                    var whole = true;
                    IEnumerable<IntPtr> Next(IntPtr each)
                    {
                        var next = this.Neighbours(each, areas, out var all);
                        whole &= all;
                        return next ?? new List<IntPtr>();
                    }

                    var (found, goals) = QuestMarkRoutes.Nearest(area, Next, each => this.AreaPinState(pins, each) == MapAreaState.Waypoint);
                    names = goals.Select(goal => this.PinText(goal, GameLayout.WorldAreaRow.NameOffset)).Where(name => name.Length > 0).ToList();
                    steps = found == QuestMark.NoneNear ? (whole ? found : QuestMark.NotKnown) : names.Count == goals.Count ? found : QuestMark.NotKnown;
                }

                marks.Add(new QuestMark(titles, this.PinText(area, GameLayout.WorldAreaRow.NameOffset), state, area, names, steps));
            }

            return marks;
        }

        /// <summary>
        ///     The areas whose own pin the map shows: the only places a mark, a way or a waypoint is said of. A pin that only lists
        ///     its area is that area's too, under another Id (a Conquerors mission, marked for "A Call to Arms"); its state is not
        ///     told, as a mission won stays "never entered". Also the caravan's stops the desert map draws, by their own MapPins
        ///     rows, as their marks are kept (<see cref="QuestMarkPlaces"/>).
        /// </summary>
        private HashSet<IntPtr> ShownAreas(IReadOnlyList<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> pins)
        {
            var own = pins.Where(pin => pin.Pin.IsVisibleFlag && this.IsAreaPin(pin.Row, pin.Area)).ToList();
            this.JudgePinStates(own.Select(pin => pin.Pin.Address).ToList());
            return own.Select(pin => pin.Area).Distinct().Where(area => this.AreaPinState(pins, area) != MapAreaState.None)
                .Concat(pins.Where(pin => pin.Pin.IsVisibleFlag && this.AreaKeyOf(pin.Row) == null).Select(pin => pin.Area))
                .Concat(pins.Where(pin => pin.Pin.IsVisibleFlag && this.IsStop(pin.Row, pin.Area)).Select(pin => pin.Row)).ToHashSet();
        }

        /// <summary>
        ///     The MapPins row of the mission under the cursor, zero for none. The canvas keeps no hovered pin for a Conquerors
        ///     mission (Fortified Gate, 1.0, 2026-12-17), so it is the shown pin with no area key that is not its area's own, whose
        ///     name the map's popup shows as its title (<see cref="MapPinPopups.ByTitle{T}"/>).
        /// </summary>
        public IntPtr MissionInPopup(IntPtr worldScreen)
        {
            if (this.ShownCanvas(worldScreen) is not { } canvas)
            {
                return IntPtr.Zero;
            }

            var missions = this.PinsOf(canvas).Where(pin => pin.Pin.IsVisibleFlag && this.AreaKeyOf(pin.Row) == null && !this.IsAreaPin(pin.Row, pin.Area))
                .Select(pin => (pin.Row, Name: this.PinText(pin.Row, GameLayout.MapPinRow.NameOffset))).Where(pin => pin.Name.Length > 0).ToList();
            if (missions.Count == 0)
            {
                return IntPtr.Zero;
            }

            var names = missions.Select(pin => pin.Name).ToHashSet(StringComparer.Ordinal);
            return MapPinPopups.ByTitle(missions, this.PopupText(worldScreen, names.Contains)) ?? IntPtr.Zero;
        }

        /// <summary>Whether a pin is its area's own, whose bytes are the area's state (<see cref="MapAreaStates.IsAreaPin"/>).</summary>
        private bool IsAreaPin(IntPtr pinRow, IntPtr area) =>
            MapAreaStates.IsAreaPin(this.PinRowId(pinRow), this.PinRowId(area), this.AreaKeyOf(pinRow) == area, this.ListsArea(pinRow, area));

        /// <summary>Whether a pin's row lists the area among those it stands for (the column after its area key).</summary>
        private bool ListsArea(IntPtr pinRow, IntPtr area)
        {
            var at = pinRow + GameLayout.MapPinRow.AreaListOffset;
            if (!this.reader.TryRead<long>(at, out var count) || count is < 1 or > MaxPinAreas ||
                !this.reader.TryRead<IntPtr>(at + sizeof(long), out var keys) || !this.reader.IsValidAddress(keys))
            {
                return false;
            }

            for (var i = 0; i < count; i++)
            {
                if (DatKey.Row(this.reader, this.elements, keys + (i * GameLayout.QuestList.KeySize), GameLayout.WorldMap.AreaTable) == area)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a pin is a stop of the caravan's desert map (<see cref="QuestMarkPlaces.IsStop"/>).</summary>
        private bool IsStop(IntPtr pinRow, IntPtr area) => QuestMarkPlaces.IsStop(
            this.PinText(pinRow, GameLayout.MapPinRow.NameOffset), this.PinText(area, GameLayout.WorldAreaRow.NameOffset), this.IsTown(area));

        /// <summary>What a pin's mark is kept by and whether it is a stop (<see cref="QuestMarkPlaces.KeyOf{T}"/>); null for a pin without an area.</summary>
        private (IntPtr Key, bool Stop)? MarkPlaceOf(IntPtr pinRow) => this.AreaOfPin(pinRow) is { } area && this.IsStop(pinRow, area) is var stop
            ? (QuestMarkPlaces.KeyOf(pinRow, area, stop), stop)
            : null;

        /// <summary>A marked place's name: its area's, or a stop's own, the destination it travels to.</summary>
        private string MarkPlaceName(IntPtr key, bool stop) => this.PinText(key, stop ? GameLayout.MapPinRow.NameOffset : GameLayout.WorldAreaRow.NameOffset);

        /// <summary>A travel map (the ship's, the caravan's) draws no waypoints: its pins say so (<see cref="MapPinState.OnTravelMap"/>).</summary>
        private bool IsTravelMap(IReadOnlyList<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> pins) =>
            pins.Any(pin => pin.Pin.IsVisibleFlag && this.PinState(pin.Pin.Address) is { OnTravelMap: true });

        /// <summary>
        ///     The names of the areas an area's own pin connects to, those of the area's WorldAreas connections whose own pin the
        ///     shown canvas draws, as a sighted player sees them joined (Jungle Ruins, 2026-12-19). None on a travel map, on a pin
        ///     that is not its area's own (a thing, a mission), or when the list does not read.
        /// </summary>
        public IReadOnlyList<string> ConnectedAreas(IntPtr worldScreen, IntPtr pinRow)
        {
            if (pinRow == IntPtr.Zero || this.ShownCanvas(worldScreen) is not { } canvas || this.AreaOfPin(pinRow) is not { } area || !this.StandsForArea(pinRow, area))
            {
                return Array.Empty<string>();
            }

            var pins = this.PinsOf(canvas).ToList();
            if (this.IsTravelMap(pins))
            {
                return Array.Empty<string>();
            }

            // A stop's MapPins row is among the shown places too, never a WorldAreas connection (as ReadQuestMarks keeps them).
            var shown = this.ShownAreasOf(canvas);
            var areas = pins.Select(pin => pin.Area).Where(shown.Contains).ToHashSet();
            return MapConnections.Names(area, this.Neighbours(area, areas, out _), row => this.PinText(row, GameLayout.WorldAreaRow.NameOffset));
        }

        /// <summary>Whether a pin stands for its area (<see cref="MapAreaStates.StandsForArea"/>): its own, or its marker on another layer.</summary>
        private bool StandsForArea(IntPtr pinRow, IntPtr area) => MapAreaStates.StandsForArea(
            this.IsAreaPin(pinRow, area),
            this.AreaKeyOf(pinRow) == area,
            MapContentIcons.Read(this.PinText(pinRow, GameLayout.MapPinRow.ContentOffset)) != null,
            this.IsStop(pinRow, area));

        /// <summary>The area a pin stands for (<see cref="StandsForArea"/>), null for a thing within one, a mission or no pin.</summary>
        public IntPtr? PlaceOfPin(IntPtr pinRow) =>
            pinRow != IntPtr.Zero && this.AreaOfPin(pinRow) is { } area && this.StandsForArea(pinRow, area) ? area : null;

        /// <summary><see cref="ConnectedAreas"/> of the player's own area's pin, for the map's opening line.</summary>
        public IReadOnlyList<string> ConnectedAreasHere(IntPtr worldScreen) => this.ConnectedAreas(worldScreen, this.CurrentPin(worldScreen));

        /// <summary>The kinds of page the shown map's pins say they are on, for the log: on 1.0 only 0 has been seen (docs/research/map-marks.md §1).</summary>
        public string MapPageKinds(IntPtr worldScreen) => this.ShownCanvas(worldScreen) is { } canvas
            ? string.Join(",", this.PinsOf(canvas).Where(pin => pin.Pin.IsVisibleFlag).Select(pin => this.PinState(pin.Pin.Address)?.Page).OfType<byte>().Distinct().Order())
            : string.Empty;

        /// <summary>Whether a quest of the map's list says where it is marked (setting AnnounceQuestMarks).</summary>
        public Func<bool> QuestMarksShown { get; set; } = () => true;

        /// <summary>The act's canvas the map shows, zero for none: it changes when another act's map is shown.</summary>
        public IntPtr MapCanvas(IntPtr worldScreen) => this.ShownCanvas(worldScreen) ?? IntPtr.Zero;

        /// <summary>
        ///     The mark on the place of the pin under the cursor (a MapPins row), with that of a marked stop over its area
        ///     (<see cref="QuestMarkPlaces.MarkOn"/>); null when the map marks none there.
        /// </summary>
        public QuestMark? QuestMarkOf(IntPtr worldScreen, IntPtr pinRow) => this.MarkPlaceOf(pinRow) is { } place
            ? QuestMarkPlaces.MarkOn(this.QuestMarks(worldScreen).Marks, place.Key, place.Stop,
                new[] { this.PinText(pinRow, GameLayout.MapPinRow.NameOffset), place.Stop ? string.Empty : this.PinText(place.Key, GameLayout.WorldAreaRow.NameOffset) })
            : null;

        /// <summary>
        ///     The places a quest button of the map's list marks on the act the map shows, as their areas' names; empty for any
        ///     other control, a finished quest, or a step the shown map marks nowhere (a sighted player sees no ring there).
        /// </summary>
        public IReadOnlyList<string> QuestPlaces(in UiElementReader.ElementInfo button)
        {
            var ancestors = this.elements.ReadAncestors(button, QuestButtonDepth + 1);
            var list = ancestors.FindIndex(ancestor => ancestor.Name == GameLayout.QuestList.ControlName);
            // Only a button where the list keeps them (quest_selector > frame > list > button) is asked for its key by the
            // search that learns where the key is: the crosshair and the quick-travel buttons sit under the same control.
            if (list != QuestButtonDepth - 1 || list + 1 >= ancestors.Count || this.ShownCanvas(ancestors[list + 1].Address) is not { } canvas ||
                QuestKey.Row(this.reader, this.elements, button.Address) == null || this.StepOf(button.Address) is not { } step)
            {
                return Array.Empty<string>();
            }

            var shown = this.ShownAreasOf(canvas);
            return this.StepPins(step).Select(this.MarkPlaceOf).OfType<(IntPtr Key, bool Stop)>().Where(place => shown.Contains(place.Key))
                .Select(place => this.MarkPlaceName(place.Key, place.Stop)).Where(name => name.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>Each quest of the map's list on a step that marks pins: its title and the MapPins rows of those pins.</summary>
        private List<(string Title, IReadOnlyList<IntPtr> Pins)> QuestSteps(IntPtr worldScreen)
        {
            var found = new List<(string, IReadOnlyList<IntPtr>)>();
            if (!this.elements.TryReadElement(worldScreen, out var screen))
            {
                return found;
            }

            var list = this.Descendants(screen, QuestListDepth).Select(each => each.Info).FirstOrDefault(info => info.Name == GameLayout.QuestList.ControlName);
            if (list.Address == IntPtr.Zero)
            {
                return found;
            }

            // The quests in hand come first, then a separator that holds nothing, then the finished ones (0.5.5h, the
            // Interlude's list: four, the separator, five). A quest in hand is on a step: when a list has some before its
            // separator and none reads a step, the step's key is not where it was.
            var buttons = new List<(IntPtr Parent, IntPtr Quest, bool OnStep, bool Marks)>();
            var separators = new Dictionary<IntPtr, int>();
            foreach (var (button, depth, parent) in this.Descendants(list, QuestButtonDepth))
            {
                if (depth != QuestButtonDepth)
                {
                    continue;
                }

                // A button holds its title and texts; the separator between active and finished quests holds nothing.
                if (this.elements.ReadChildren(button).Length == 0)
                {
                    separators.TryAdd(parent, buttons.Count(seen => seen.Parent == parent));
                    continue;
                }

                if (QuestKey.Row(this.reader, this.elements, button.Address) is not { } quest)
                {
                    continue;
                }

                var step = this.StepOf(button.Address);
                var pins = step is { } on ? this.StepPins(on) : Array.Empty<IntPtr>();
                buttons.Add((parent, quest, step != null, pins.Count > 0));
                if (pins.Count > 0)
                {
                    found.Add((this.FindDescendantText(button, QuestTitleDepth, null), pins));
                }
            }

            foreach (var (parent, before) in separators)
            {
                this.JudgeQuestSteps(buttons.Where(seen => seen.Parent == parent).Take(before).ToList());
            }

            return found;
        }

        private readonly LossWitnesses questStepLoss = new();
        private readonly HashSet<long> questStepsLogged = new();

        /// <summary>Different lists whose reading is logged in a session: one line each.</summary>
        private const int MaxQuestListsLogged = 16;

        /// <summary>The log, for one line a list: how many of its quests in hand read a step, and how many steps mark a place.</summary>
        public Action<string>? QuestMarksLog { get; set; }

        /// <summary>
        ///     The quests in hand of one list: any on a step and the key reads; none on two different lists and it is said lost
        ///     (<see cref="LossWitnesses"/>), as every quest then looks finished and the map marks nothing with nothing said.
        /// </summary>
        private void JudgeQuestSteps(IReadOnlyList<(IntPtr Parent, IntPtr Quest, bool OnStep, bool Marks)> inHand)
        {
            if (inHand.Count == 0)
            {
                return;
            }

            var witness = LossWitnesses.KeyOf(inHand.Select(quest => quest.Quest.ToInt64()));
            if (this.questStepsLogged.Count < MaxQuestListsLogged && this.questStepsLogged.Add(witness))
            {
                this.QuestMarksLog?.Invoke(
                    $"Quest marks: {inHand.Count} quests in hand of a list, {inHand.Count(quest => quest.OnStep)} on a step, {inHand.Count(quest => quest.Marks)} marking a place");
            }

            if (inHand.Any(quest => quest.OnStep))
            {
                this.questStepLoss.Clear();
                CompatibilityReport.Current?.Found(QuestMark.StepsPart);
            }
            else if (this.questStepLoss.Against(witness))
            {
                CompatibilityReport.Current?.Missing(QuestMark.StepsPart);
            }
        }

        /// <summary>
        ///     Every element under <paramref name="root"/> down to <paramref name="maxDepth"/> levels, in the order drawn, with the
        ///     element it is a child of; visible or not (the list is built off screen).
        /// </summary>
        private IEnumerable<(UiElementReader.ElementInfo Info, int Depth, IntPtr Parent)> Descendants(UiElementReader.ElementInfo root, int maxDepth)
        {
            var stack = new Stack<(UiElementReader.ElementInfo, int, IntPtr)>();
            stack.Push((root, 0, IntPtr.Zero));
            while (stack.Count > 0)
            {
                var (info, depth, parent) = stack.Pop();
                if (depth > 0)
                {
                    yield return (info, depth, parent);
                }

                if (depth >= maxDepth)
                {
                    continue;
                }

                var children = this.elements.ReadChildren(info);
                for (var i = children.Length - 1; i >= 0; i--)
                {
                    if (this.elements.TryReadElement(children[i], out var child))
                    {
                        stack.Push((child, depth + 1, info.Address));
                    }
                }
            }
        }

        /// <summary>The step a quest button is on: the key after its Quest key; null for a finished quest, whose key is empty.</summary>
        private IntPtr? StepOf(IntPtr button) => QuestKey.ProvedMove is not { } moved ? null
            : DatKey.Row(this.reader, this.elements, button + GameLayout.QuestList.StepKeyOffset + moved, GameLayout.QuestStateRow.Table);

        /// <summary>The MapPins rows a step marks; none when any of its keys does not read as one (the column read wrong).</summary>
        private IReadOnlyList<IntPtr> StepPins(IntPtr step)
        {
            var at = step + GameLayout.QuestStateRow.MapPinsOffset;
            if (!this.reader.TryRead<long>(at, out var count) || count is < 1 or > GameLayout.QuestList.MaxStepPins ||
                !this.reader.TryRead<IntPtr>(at + sizeof(long), out var keys) || !this.reader.IsValidAddress(keys))
            {
                return Array.Empty<IntPtr>();
            }

            var pins = new List<IntPtr>((int)count);
            for (var i = 0; i < count; i++)
            {
                if (DatKey.Row(this.reader, this.elements, keys + (i * GameLayout.QuestList.KeySize), GameLayout.WorldMap.PinTable) is not { } pin)
                {
                    return Array.Empty<IntPtr>();
                }

                pins.Add(pin);
            }

            return pins;
        }

        /// <summary>The area of a pin: its area key's, else the first its list names.</summary>
        private IntPtr? AreaOfPin(IntPtr pinRow) => this.AreaKeyOf(pinRow) ??
            (this.reader.TryRead<long>(pinRow + GameLayout.MapPinRow.AreaListOffset, out var count) && count is > 0 and <= MaxPinAreas &&
                this.reader.TryRead<IntPtr>(pinRow + GameLayout.MapPinRow.AreaListOffset + sizeof(long), out var keys) && this.reader.IsValidAddress(keys)
                ? DatKey.Row(this.reader, this.elements, keys, GameLayout.WorldMap.AreaTable)
                : null);

        private IntPtr? AreaKeyOf(IntPtr pinRow) =>
            DatKey.Row(this.reader, this.elements, pinRow + GameLayout.MapPinRow.AreaKeyOffset, GameLayout.WorldMap.AreaTable);

        /// <summary>
        ///     The areas next to one that the map shows; null when the list does not read as one (a column read wrong). Its items
        ///     are bare row pointers, taken only when a shown pin's area is one.
        /// </summary>
        /// <param name="whole">Whether the list read and every area of it is one the map shows: nothing was left out of the walk.</param>
        private List<IntPtr>? Neighbours(IntPtr area, IReadOnlySet<IntPtr> shown, out bool whole)
        {
            whole = false;
            var at = area + GameLayout.WorldAreaRow.ConnectionsOffset;
            if (!this.reader.TryRead<long>(at, out var count) || count is < 1 or > MaxConnections ||
                !this.reader.TryRead<IntPtr>(at + sizeof(long), out var items) || !this.reader.IsValidAddress(items))
            {
                return null;
            }

            var next = new List<IntPtr>((int)count);
            for (var i = 0; i < count; i++)
            {
                if (this.reader.TryRead<IntPtr>(items + (i * GameLayout.WorldAreaRow.ConnectionSize), out var item) && shown.Contains(item))
                {
                    next.Add(item);
                }
            }

            whole = next.Count == count;
            return next;
        }
    }
}
