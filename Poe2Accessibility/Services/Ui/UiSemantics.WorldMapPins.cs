namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    ///     The world map's pins from the game's data (docs/research/endgame-ui.md): the act canvas keeps the MapPins row of
    ///     the pin under the cursor, each pin element its own row, and a row names its WorldAreas row. So a pin is told
    ///     whether or not the game builds its popup, which it does not for some pins in a 5:4 window (the Trial's).
    /// </summary>
    public sealed partial class UiSemantics
    {
        private const string WorldScreenName = "WorldScreen";

        /// <summary>The longest pin text read (the longest description is about 300 characters).</summary>
        private const int MaxPinTextChars = 1000;

        /// <summary>Elements looked at for the pin's popup, beside the map: the popup is a few levels under the panel.</summary>
        private const int MaxPopupNodes = 600;

        /// <summary>Until the hovered pin's place is proved, the canvas's keys are looked at this often (the cursor rests on a pin longer).</summary>
        private const int HoveredPinLookMs = 150;

        private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

        /// <summary>Where a pin element keeps its MapPins key, found again by the table its file names.</summary>
        private static readonly DatKeySite PinKey = new("map pin key", GameLayout.MapPinRow.ElementPinOffset, GameLayout.WorldMap.PinTable);

        private long nextHoveredPinLook;

        /// <summary>The game's "Monster Level: {0}" of a pin's popup in the client's language, empty without the table.</summary>
        public Func<string>? PinLevelLabel { get; set; }

        /// <summary>The game's "Town" of a town pin's popup, empty without the table.</summary>
        public Func<string>? PinTownLabel { get; set; }

        /// <summary>The map legend's word for a picture (<see cref="MapContentIcons"/>), empty without the table.</summary>
        public Func<string, string> MapLegendWord { get; set; } = _ => string.Empty;

        /// <summary>Where a row of the list of points of interest (R3 on the map) keeps its pin's MapPins key.</summary>
        private static readonly DatKeySite PointOfInterestKey = new("point of interest key", GameLayout.MapPinRow.PointOfInterestOffset, GameLayout.WorldMap.PinTable);

        /// <summary>The world map (panels_parent > a shown group > "WorldScreen") while it is shown, else zero.</summary>
        public IntPtr WorldScreen(IntPtr inventoryPanel)
        {
            foreach (var (panel, _) in this.ShownPanels(inventoryPanel))
            {
                if (panel.Name == WorldScreenName)
                {
                    return panel.Address;
                }
            }

            return IntPtr.Zero;
        }

        /// <summary>The MapPins row of the pin under the cursor on the shown act's canvas, zero for none.</summary>
        public IntPtr HoveredPin(IntPtr worldScreen) => this.ShownCanvas(worldScreen) is { } canvas
            ? this.PinKeyRow(canvas, this.HoveredPinAt(canvas)) ?? IntPtr.Zero
            : IntPtr.Zero;

        /// <summary>The MapPins row of the player's own area on the shown act's canvas, zero when it has none there.</summary>
        private IntPtr CurrentPin(IntPtr worldScreen) => this.ShownCanvas(worldScreen) is { } canvas
            ? this.PinKeyRow(canvas, (this.elements.Controls?.Current(ControlGroup.HoveredPin) ?? 0) + GameLayout.WorldMap.CurrentPinOffset - GameLayout.WorldMap.HoveredPinOffset) ?? IntPtr.Zero
            : IntPtr.Zero;

        /// <summary>Whether the map's cursor rests on another place than the player's own area.</summary>
        public bool CursorElsewhere(IntPtr worldScreen) => this.HoveredPin(worldScreen) is var hovered && hovered != IntPtr.Zero &&
            this.CurrentPin(worldScreen) is var here && hovered != here && (here == IntPtr.Zero || this.AreaOfPin(hovered) is not { } area || area != this.AreaOfPin(here));

        /// <summary>Whether the map shown is an act's own (the waypoint's, the quest map), not one to travel by (the ship's, the caravan's) nor the Atlas.</summary>
        public bool ShowsActMap(IntPtr worldScreen) => this.ShownCanvas(worldScreen) is { } canvas && !this.IsTravelMap(this.PinsOf(canvas).ToList());

        /// <summary>Where the player is on the shown map and what it draws there as left and as done, in map order.</summary>
        /// <param name="area">The area's name, for a place the map does not show (a hideout, a battlefield).</param>
        public MapHere MapHereOf(IntPtr worldScreen, string area)
        {
            var here = this.CurrentPin(worldScreen);
            if (here == IntPtr.Zero || this.ShownCanvas(worldScreen) is not { } canvas || this.AreaOfPin(here) is not { } areaRow)
            {
                return new MapHere(area, Array.Empty<string>(), Array.Empty<string>());
            }

            var things = this.ThingsOf(this.PinsOf(canvas), areaRow, here).ToLookup(thing => MapContentIcons.Read(thing.Art)?.Done == true, thing => thing.Name);
            var name = this.PinText(areaRow, GameLayout.WorldAreaRow.NameOffset);
            return new MapHere(name.Length > 0 ? name : area, things[false].ToList(), things[true].ToList());
        }

        /// <summary>The hops from a text up to the panel: an inscription is seven below it (its pin, the pins' layer, the canvas, map_control).</summary>
        private const int MapTextHops = 9;

        /// <summary>What a text of the shown world map is, by the holder it lies in (UI tree of 1.0, 2026-12-12).</summary>
        public MapTextKind MapTextKindOf(IntPtr text)
        {
            if (!this.elements.TryReadElement(text, out var info))
            {
                return MapTextKind.Other;
            }

            var chain = this.elements.ReadAncestors(info, MapTextHops);
            var top = chain.FindIndex(ancestor => ancestor.Name == WorldScreenName);
            return top < 1 ? MapTextKind.Other : chain[top - 1].Name switch
            {
                GameLayout.WorldMap.HeaderName => MapTextKind.Title,
                GameLayout.WorldMap.ActsName => MapTextKind.Act,

                // A pin with words of its own and no area is one of the map's decorations.
                GameLayout.WorldMap.ControlName when chain.Take(top).Any(pin => PinKey.RowAt(this.reader, this.elements, pin.Address) is { } row && this.AreaOfPin(row) == null) => MapTextKind.Inscription,
                _ => MapTextKind.Other,
            };
        }

        /// <summary>
        ///     A pin as its popup tells it, from its data: "Prueba de las sekhemas. Nivel de monstruos: 22. Quienes querían ser
        ///     sekhemas… Prueba de ascendencia" (name, level or "Town", words, then what else the map shows of that area).
        /// </summary>
        public string DescribePin(IntPtr worldScreen, IntPtr row)
        {
            var (name, kind, words, contents) = this.PinParts(worldScreen, row);
            return name.Length == 0 ? string.Empty : Announcements.Sentences(new[] { name, kind, words }.Where(part => part.Length > 0).Concat(contents).Distinct());
        }

        /// <summary>
        ///     A pin's popup from its data, part by part: its name, its kind (the monster level, or "Town"), its words and the
        ///     area's other shown pins; empty name for no pin.
        /// </summary>
        public (string Name, string Kind, string Words, IReadOnlyList<string> Contents) PinParts(IntPtr worldScreen, IntPtr row)
        {
            var name = this.PinText(row, GameLayout.MapPinRow.NameOffset);
            if (name.Length == 0)
            {
                return (string.Empty, string.Empty, string.Empty, Array.Empty<string>());
            }

            var kind = string.Empty;
            var area = DatKey.Row(this.reader, this.elements, row + GameLayout.MapPinRow.AreaKeyOffset, GameLayout.WorldMap.AreaTable);
            if (area is { } areaRow && this.reader.TryRead<byte>(areaRow + GameLayout.WorldAreaRow.IsTownOffset, out var town) && town != 0)
            {
                // A stop of the caravan ("Keth", pin G2_town_marker_keth) is a pin of the town's area that is not the town:
                // "Pueblo" followed every destination of the desert map (measured 2026-11-12; docs/research/ui-layers.md).
                kind = this.PinText(areaRow, GameLayout.WorldAreaRow.NameOffset) != name ? string.Empty
                    : this.PinTownLabel?.Invoke() is { Length: > 0 } townWord ? townWord : Announcements.PinTown;
            }
            else if (area is { } levelRow && this.reader.TryRead<int>(levelRow + GameLayout.WorldAreaRow.LevelOffset, out var level) && level is > 0 and <= 100)
            {
                kind = this.PopupLevel(worldScreen) is { Length: > 0 } shownLevel ? shownLevel
                    : this.PinLevelLabel?.Invoke() is { Length: > 0 } format && format.Contains("{0}", StringComparison.Ordinal)
                    ? format.Replace("{0}", level.ToString(System.Globalization.CultureInfo.CurrentCulture), StringComparison.Ordinal)
                    : Announcements.PinLevel(level);
            }

            var words = this.PinWords(row).Shown(changed => this.PopupText(worldScreen, text => text == changed) != null);
            var contents = area is { } sameArea && this.ShownCanvas(worldScreen) is { } canvas
                ? this.ThingsByState(this.ThingsOf(this.PinsOf(canvas), sameArea, row).Where(thing => thing.Name != name))
                : Array.Empty<string>();
            return (name, kind, words, contents);
        }

        /// <summary>Things within an area as they are said, those left and those done.</summary>
        private IReadOnlyList<string> ThingsByState(IEnumerable<(string Name, string Art)> things)
        {
            var known = things.Select(thing => MapContentIcons.Thing(thing.Name, thing.Art, this.MapLegendWord)).OfType<(string Label, bool Done)>().ToLookup(thing => thing.Done, thing => thing.Label);
            return Announcements.MapThings(known[false].ToList(), known[true].ToList());
        }

        /// <summary>The areas behind one on its own side, walking (<see cref="QuestGoalCatalog.Behind"/>): area id and the towns' ids to area ids.</summary>
        public Func<string, IReadOnlySet<string>, IReadOnlyList<string>> AreasBehind { get; set; } = (_, _) => Array.Empty<string>();

        /// <summary>
        ///     What the world map's pictures say of a pin's area: whether it was entered, and each thing within it with its state.
        ///     A travel map (the ship's, the caravan's) draws its own marker over the area and a popup without rows, so the
        ///     area's own pin and the pins within it are read, and those of the areas behind it: an island's caverns, the Lost
        ///     City under Keth (docs/research/endgame-ui.md §7).
        /// </summary>
        public MapAreaPictures PinArea(IntPtr worldScreen, IntPtr row)
        {
            var name = this.PinText(row, GameLayout.MapPinRow.NameOffset);
            if (name.Length == 0 || this.ShownCanvas(worldScreen) is not { } canvas)
            {
                return MapAreaPictures.Empty;
            }

            var pins = this.PinsOf(canvas).ToList();
            var area = this.AreaOfPin(row);
            if (area is { } town && this.IsTown(town))
            {
                // A pin of a town's area that is not the town is a stop of the caravan: its area is the one whose pin, or the
                // area itself, has that name (the tables write some apart: "El acorazado" and "El Acorazado").
                area = this.PinText(town, GameLayout.WorldAreaRow.NameOffset) == name ? null
                    : pins.Where(pin => !this.IsTown(pin.Area) && (SameName(this.PinText(pin.Row, GameLayout.MapPinRow.NameOffset), name) ||
                        SameName(this.PinText(pin.Area, GameLayout.WorldAreaRow.NameOffset), name))).Select(pin => (IntPtr?)pin.Area).FirstOrDefault();
            }

            if (area is not { } areaRow)
            {
                return MapAreaPictures.Empty;
            }

            // A name that is another area's, on the marker of this one, is the tables' mistake: in Spanish the ship's marker of
            // "Isla del clan" reads "Marca del rey", the town's (0.5.5f; the only one in the ten languages, docs/research/endgame-ui.md §7).
            var areaName = this.PinText(areaRow, GameLayout.WorldAreaRow.NameOffset);
            var misnamed = areaName.Length > 0 && !SameName(areaName, name) && MapContentIcons.Read(this.PinText(row, GameLayout.MapPinRow.ContentOffset)) == null &&
                pins.Any(pin => pin.Area != areaRow && SameName(this.PinText(pin.Area, GameLayout.WorldAreaRow.NameOffset), name));

            var areaId = this.PinRowId(areaRow);
            var areas = new List<IntPtr> { areaRow };
            if (!this.IsAreaPin(row, areaRow) && MapContentIcons.Read(this.PinText(row, GameLayout.MapPinRow.ContentOffset)) == null)
            {
                var byId = new Dictionary<string, IntPtr>();
                foreach (var pin in pins)
                {
                    byId.TryAdd(this.PinRowId(pin.Area), pin.Area);
                }

                var towns = byId.Where(pair => this.IsTown(pair.Value)).Select(pair => pair.Key).ToHashSet();
                areas.AddRange(this.AreasBehind(areaId, towns).Where(byId.ContainsKey).Select(id => byId[id]));
            }

            var (unvisited, pending, done) = (new List<(string Name, string Line)>(), new List<(string Name, string Line)>(), new List<string>());
            foreach (var each in areas)
            {
                var place = each == areaRow ? string.Empty : this.PinText(each, GameLayout.WorldAreaRow.NameOffset);
                if (place.Length > 0 && this.AreaPinState(pins, each) == MapAreaState.Unknown)
                {
                    unvisited.Add((place, Announcements.MapAreaOf(place, MapAreaState.Unknown)));
                }

                foreach (var (thing, art) in this.ThingsOf(pins, each, row).Where(thing => thing.Name != name))
                {
                    if (MapContentIcons.Read(art) is { Done: true })
                    {
                        done.Add(thing);
                    }
                    else
                    {
                        var named = place.Length > 0 ? thing + ", " + place : thing;
                        pending.Add((thing, MapContentIcons.Thing(named, art, this.MapLegendWord)?.Label ?? named));
                    }
                }
            }

            return new MapAreaPictures(misnamed ? areaName : string.Empty, this.AreaPinState(pins, areaRow), unvisited, pending, done, this.AreaPinGhost(pins, areaRow));
        }

        /// <summary>The picture a row of the list of points of interest shows, as its area and state; empty for any other control.</summary>
        private string MapPointOfInterest(UiElementReader.ElementInfo info)
        {
            foreach (var child in this.elements.ReadChildren(info))
            {
                if (this.elements.TryReadElement(child, out var picture) && picture.IsVisibleFlag &&
                    this.elements.ReadTextureKey(picture) is { } art && MapContentIcons.Read(art) is { } content)
                {
                    var area = PointOfInterestKey.Row(this.reader, this.elements, info.Address) is { } pin
                        ? DatKey.Row(this.reader, this.elements, pin + GameLayout.MapPinRow.AreaKeyOffset, GameLayout.WorldMap.AreaTable)
                        : null;
                    var place = area is { } areaRow ? this.PinText(areaRow, GameLayout.WorldAreaRow.NameOffset) : string.Empty;
                    return place + Announcements.MapContentState(content.Done, this.MapLegendWord(content.Icon))[(place.Length > 0 ? 0 : 2)..];
                }
            }

            return string.Empty;
        }

        private static bool SameName(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        private bool IsTown(IntPtr area) => this.reader.TryRead<byte>(area + GameLayout.WorldAreaRow.IsTownOffset, out var town) && town != 0;

        /// <summary>Every pin element of a canvas with its MapPins row and its area's.</summary>
        private IEnumerable<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> PinsOf(IntPtr canvas)
        {
            if (!this.elements.TryReadElement(canvas, out var canvasInfo))
            {
                yield break;
            }

            foreach (var layer in this.elements.ReadChildren(canvasInfo))
            {
                if (!this.elements.TryReadElement(layer, out var layerInfo) || !layerInfo.IsVisibleFlag)
                {
                    continue;
                }

                foreach (var pin in this.elements.ReadChildren(layerInfo))
                {
                    if (this.elements.TryReadElement(pin, out var info) && PinKey.Row(this.reader, this.elements, pin) is { } row && this.AreaOfPin(row) is { } area)
                    {
                        yield return (info, row, area);
                    }
                }
            }
        }

        /// <summary>
        ///     The state of an area by its own pin (<see cref="IsAreaPin"/>): the pin keeps bytes for known, entered and
        ///     waypoint active. Taken only when all three read as flags and agree (nothing is entered unknown), so a patch that
        ///     moves them says nothing instead of something false.
        /// </summary>
        private MapAreaState AreaPinState(IReadOnlyList<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> pins, IntPtr area)
        {
            foreach (var (pin, row, pinArea) in pins)
            {
                if (pinArea != area || !pin.IsVisibleFlag || !this.IsAreaPin(row, area))
                {
                    continue;
                }

                // On a travel map every stop's area is drawn as entered, the one never entered too: what it draws within
                // the area tells, its things are drawn from the first visit on.
                return this.PinState(pin.Address) is not { } state ? MapAreaState.None
                    : state.OnTravelMap ? this.AreaStateByThings(pins, area) : state.Area;
            }

            return MapAreaState.None;
        }

        private const string PinStatePart = "map pin states";

        /// <summary>Shown areas that must all fail to read before their states are said lost: one or two may be pins of another kind.</summary>
        private const int PinStatesToJudge = 3;

        /// <summary>
        ///     The state bytes of a shown pin: where the game's code puts them, else as far from where measured as the pin's key
        ///     moved; null when neither place holds a state, so a patch that moves them is silent and not wrong.
        /// </summary>
        private MapPinState? PinState(IntPtr pin)
        {
            var placed = GameLayout.MapPinRow.StateOffset;
            var followed = GameLayout.MapPinRow.StateMeasured + PinKey.Offset - GameLayout.MapPinRow.ElementPinOffset;
            return this.PinStateAt(pin + placed) ?? (followed == placed ? null : this.PinStateAt(pin + followed));
        }

        private MapPinState? PinStateAt(IntPtr at) => MapPinState.Read(this.reader.ReadBytes(at, MapPinState.Length));

        /// <summary>Says the pins' states lost when none of the areas the map shows reads one, which would otherwise only be silent.</summary>
        private void JudgePinStates(IReadOnlyCollection<IntPtr> areaPins)
        {
            if (areaPins.Any(pin => this.PinState(pin) != null))
            {
                CompatibilityReport.Current?.Found(PinStatePart);
            }
            else if (areaPins.Count >= PinStatesToJudge)
            {
                CompatibilityReport.Current?.Missing(PinStatePart);
            }
        }

        /// <summary>Whether the area's own pin draws the player's ghost marker (a byte 0 or 1, on a quest or waypoint map only).</summary>
        private bool AreaPinGhost(IReadOnlyList<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> pins, IntPtr area)
        {
            foreach (var (pin, row, pinArea) in pins)
            {
                if (pinArea == area && pin.IsVisibleFlag && this.IsAreaPin(row, area))
                {
                    return this.PinState(pin.Address) is { OnTravelMap: false, Ghost: true };
                }
            }

            return false;
        }

        /// <summary>Entered when something within the area is drawn, not when it has things and none is, nothing to say when it has none.</summary>
        private MapAreaState AreaStateByThings(IReadOnlyList<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> pins, IntPtr area)
        {
            var things = pins.Where(pin => pin.Area == area && MapContentIcons.Read(this.PinText(pin.Row, GameLayout.MapPinRow.ContentOffset)) != null).ToList();
            return things.Count == 0 ? MapAreaState.None : things.Any(thing => thing.Pin.IsVisibleFlag) ? MapAreaState.Entered : MapAreaState.Unknown;
        }

        /// <summary>A dat row's Id, its first column.</summary>
        private string PinRowId(IntPtr row) => this.reader.TryRead<IntPtr>(row, out var text) && text != IntPtr.Zero
            ? this.elements.ReadUtf16BufferAt(text, 64) ?? string.Empty
            : string.Empty;

        /// <summary>
        ///     The monster level the pin's popup shows, empty for none: Act 4's islands take the level of the order they are
        ///     played in, so the table's is not theirs ("Nivel de monstruos: 50" was followed by 46, 2026-11-25).
        /// </summary>
        private string PopupLevel(IntPtr worldScreen)
        {
            var start = this.PinLevelStart;
            return start.Length == 0 ? string.Empty : this.PopupText(worldScreen, text => text.StartsWith(start, StringComparison.Ordinal)) ?? string.Empty;
        }

        /// <summary>What a pin's monster level starts with ("Nivel de monstruos:"), empty without the table.</summary>
        public string PinLevelStart => this.PinLevelLabel?.Invoke() is { } label && label.IndexOf("{0}", StringComparison.Ordinal) is > 0 and var hole
            ? Plain(label[..hole])
            : string.Empty;

        /// <summary>How far above a control its pin is looked for: the caravan map's button is a child of a child of its pin.</summary>
        private const int PinAboveHops = 2;

        /// <summary>A map pin names itself. Its child button on the caravan map starts a conversation.</summary>
        private string PinButtonLabel(UiElementReader.ElementInfo control)
        {
            if (PinKey.RowAt(this.reader, this.elements, control.Address) is { } own)
            {
                return this.PinText(own, GameLayout.MapPinRow.NameOffset);
            }

            var above = control.Raw.ParentPtr;
            for (var hop = 0; hop < PinAboveHops && this.elements.TryReadElement(above, out var parent); hop++)
            {
                if (PinKey.RowAt(this.reader, this.elements, parent.Address) is { } row)
                {
                    var name = this.PinText(row, GameLayout.MapPinRow.NameOffset);
                    return name.Length > 0 ? Announcements.PinTalk(name) : string.Empty;
                }

                above = parent.Raw.ParentPtr;
            }

            return string.Empty;
        }

        /// <summary>Whether the game shows the pin's popup: a text beside the map with the pin's words (or its name, without words).</summary>
        public bool ShowsPinPopup(IntPtr worldScreen, IntPtr row)
        {
            var words = this.PinWords(row).Shown(changed => this.PopupText(worldScreen, text => text == changed) != null);
            var marker = words.Length > 0 ? words : this.PinText(row, GameLayout.MapPinRow.NameOffset);
            return marker.Length > 0 && this.PopupText(worldScreen, text => text == marker) != null;
        }

        /// <summary>The first shown text of the world map, beside its canvases, that fits: the pin's popup; null for none.</summary>
        private string? PopupText(IntPtr worldScreen, Func<string, bool> fits)
        {
            if (!this.elements.TryReadElement(worldScreen, out var screen))
            {
                return null;
            }

            var pending = new Stack<UiElementReader.ElementInfo>();
            pending.Push(screen);
            for (var seen = 0; pending.Count > 0 && seen < MaxPopupNodes; seen++)
            {
                var info = pending.Pop();
                if (this.elements.TryReadText(info.Address, out var text) && Plain(text) is var plain && fits(plain))
                {
                    return plain;
                }

                foreach (var child in this.elements.ReadChildren(info))
                {
                    if (this.elements.TryReadElement(child, out var childInfo) && childInfo.IsVisibleFlag && childInfo.Name != GameLayout.WorldMap.ControlName)
                    {
                        pending.Push(childInfo);
                    }
                }
            }

            return null;
        }

        /// <summary>What a pin's popup can say of it, to tell whether it was heard and which of its words it shows.</summary>
        public MapPinWords PinWords(IntPtr row) => new(this.PinText(row, GameLayout.MapPinRow.NameOffset), this.RawPinText(row, GameLayout.MapPinRow.DescriptionOffset),
            this.RawPinText(row, GameLayout.MapPinRow.ChangedDescriptionOffset));

        /// <summary>Research (dev command "mappin"): the hovered pin's row, its description from data, and whether the game shows its popup.</summary>
        public string PinReport(IntPtr worldScreen)
        {
            var row = this.HoveredPin(worldScreen);
            var id = row != IntPtr.Zero && this.reader.TryRead<IntPtr>(row, out var text) ? this.elements.ReadUtf16BufferAt(text, 64) : null;
            return (row == IntPtr.Zero ? $"no hovered pin (world screen @{worldScreen:X})" : $"{id}: \"{this.DescribePin(worldScreen, row)}\", popup shown {this.ShowsPinPopup(worldScreen, row)}") +
                $"; {this.MarkReport(worldScreen)}";
        }

        /// <summary>A MapPins row's Id for the log ("G3_4_Underground"), "none" for no row.</summary>
        public string PinIdOf(IntPtr row) => row == IntPtr.Zero ? "none" : this.PinRowId(row);

        /// <summary>
        ///     Research (dev command "mappins"): each area's own pin of the shown canvas, drawn or not, with its state bytes. In The
        ///     Venom Crypts' underground view (2026-12-19) the surface's pins were drawn with their states, and the pins of areas not
        ///     revealed yet were hidden with no state.
        /// </summary>
        public string PinsReport(IntPtr worldScreen)
        {
            if (this.ShownCanvas(worldScreen) is not { } canvas)
            {
                return "no canvas";
            }

            var lines = this.PinsOf(canvas).Where(pin => this.IsAreaPin(pin.Row, pin.Area)).Select(pin =>
                $"{this.PinRowId(pin.Row)}/{this.PinRowId(pin.Area)} {(pin.Pin.IsVisibleFlag ? "drawn" : "hidden")} {this.PinState(pin.Pin.Address)?.ToString() ?? "no state"}");
            return string.Join(" | ", lines);
        }

        /// <summary>The state byte that is the game's own quest mark: after known and entered (docs/research/map-marks.md §1).</summary>
        private const int QuestMarkByte = 2;

        /// <summary>
        ///     Research: the shown pins whose state bytes carry the game's quest mark, by MapPins Id, beside the places the mod says
        ///     marked, to check the one against the other on a map (the caravan's desert map, 2026-12-17).
        /// </summary>
        private string MarkReport(IntPtr worldScreen)
        {
            if (this.ShownCanvas(worldScreen) is not { } canvas)
            {
                return "no canvas";
            }

            var game = this.PinsOf(canvas).Where(pin => pin.Pin.IsVisibleFlag &&
                this.reader.ReadBytes(pin.Pin.Address + GameLayout.MapPinRow.StateOffset, MapPinState.Length) is { Length: MapPinState.Length } bytes && bytes[QuestMarkByte] == 1)
                .Select(pin => this.PinRowId(pin.Row)).Distinct();
            return $"game marks: {string.Join(", ", game)}; mod marks: {string.Join(", ", this.QuestMarks(worldScreen).Marks.Select(mark => mark.Place))}";
        }

        private static string Plain(string text) => Spaces.Replace(text, " ").Trim();

        private string PinText(IntPtr row, int offset) => Plain(this.RawPinText(row, offset));

        private string RawPinText(IntPtr row, int offset) =>
            row != IntPtr.Zero && this.reader.TryRead<IntPtr>(row + offset, out var text) && text != IntPtr.Zero
                ? this.elements.ReadUtf16BufferAt(text, MaxPinTextChars) ?? string.Empty
                : string.Empty;

        /// <summary>
        ///     The shown act's canvas: map_control's shown child that keeps a key into MapPins where the hovered pin is read, or
        ///     where the current area's is (always set, so a canvas is found with no pin hovered and before the hovered place is
        ///     proved; both move with the canvas's fields).
        /// </summary>
        private IntPtr? ShownCanvas(IntPtr worldScreen)
        {
            if (!this.elements.TryReadElement(worldScreen, out var screen))
            {
                return null;
            }

            var shift = this.elements.Controls?.Current(ControlGroup.HoveredPin) ?? 0;
            var current = shift + GameLayout.WorldMap.CurrentPinOffset - GameLayout.WorldMap.HoveredPinOffset;
            foreach (var child in this.elements.ReadChildren(screen))
            {
                if (!this.elements.TryReadElement(child, out var control) || control.Name != GameLayout.WorldMap.ControlName)
                {
                    continue;
                }

                foreach (var canvas in this.elements.ReadChildren(control))
                {
                    if (this.elements.TryReadElement(canvas, out var info) && info.IsVisibleFlag && this.HoldsPinKey(canvas, shift, current))
                    {
                        return canvas;
                    }
                }
            }

            return null;
        }

        /// <summary>
        ///     Where the canvas keeps the hovered pin, as a shift from where it was measured: of its keys into MapPins, the one that
        ///     changes as the cursor moves over pins (<see cref="ControlFields.ChangingAt"/>), looked at a few times a second until proved.
        /// </summary>
        private int HoveredPinAt(IntPtr canvas)
        {
            if (this.elements.Controls is not { } controls)
            {
                return 0;
            }

            if (controls.IsKnown(ControlGroup.HoveredPin) || Environment.TickCount64 < this.nextHoveredPinLook)
            {
                return controls.Current(ControlGroup.HoveredPin);
            }

            this.nextHoveredPinLook = Environment.TickCount64 + HoveredPinLookMs;
            return controls.ChangingAt(ControlGroup.HoveredPin, canvas, shift => this.PinKeyRow(canvas, shift)?.ToInt64() ?? 0);
        }

        /// <summary>
        ///     Whether the canvas keeps a key into MapPins at the hovered or the current pin's place, as known or, before the
        ///     hovered pin is proved, anywhere within the search's reach: with both fields moved the canvas was never found, so
        ///     the hovered pin's search never ran and no pin was read (the gap pass's simulation, +8, 2026-11-08).
        /// </summary>
        private bool HoldsPinKey(IntPtr canvas, int shift, int current)
        {
            if (this.PinKeyRow(canvas, shift) != null || this.PinKeyRow(canvas, current) != null)
            {
                return true;
            }

            if (this.elements.Controls is not { } controls || controls.IsKnown(ControlGroup.HoveredPin))
            {
                return false;
            }

            var toCurrent = current - shift;
            return OffsetSearch.First(shift, ControlFields.Radius, ControlFields.Step, moved => this.PinKeyRow(canvas, moved + toCurrent) != null, shift - ControlFields.Radius) != null;
        }

        /// <summary>The MapPins row of the key the canvas keeps at the hovered pin's place moved by <paramref name="shift"/>; null when none.</summary>
        private IntPtr? PinKeyRow(IntPtr canvas, int shift) =>
            DatKey.Row(this.reader, this.elements, canvas + GameLayout.WorldMap.HoveredPinOffset + shift, GameLayout.WorldMap.PinTable);

        /// <summary>The other shown pins of an area (its bosses, its trial), in map order: the name and its picture.</summary>
        private IEnumerable<(string Name, string Art)> ThingsOf(IEnumerable<(UiElementReader.ElementInfo Pin, IntPtr Row, IntPtr Area)> pins, IntPtr area, IntPtr except)
        {
            var named = new HashSet<(string, string)>();
            foreach (var (pin, row, pinArea) in pins)
            {
                if (pin.IsVisibleFlag && row != except && pinArea == area &&
                    this.PinText(row, GameLayout.MapPinRow.ContentOffset) is { Length: > 0 } art && MapContentIcons.Read(art) != null &&
                    this.PinText(row, GameLayout.MapPinRow.NameOffset) is { Length: > 0 } name && named.Add((name, art)))
                {
                    yield return (name, art);
                }
            }
        }
    }
}
