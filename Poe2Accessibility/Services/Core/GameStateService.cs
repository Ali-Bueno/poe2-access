namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOffsets.Natives;
    using GameReader;
    using GameReader.RemoteEnums;
    using GameReader.Utils;

    /// <summary>
    ///     Diff-gated view of the host's game state. GameHelper2 keeps its StateChanged event internal, so we
    ///     poll Core.States once per frame and raise our own events only on real changes.
    /// </summary>
    public sealed class GameStateService
    {
        /// <summary>Area names are short ("The Riverbank"); a longer read is not a name.</summary>
        private const int MaxAreaNameChars = 128;

        private const int MaxAreaIdChars = 64;
        private const int AreaSearchRadius = 0x400;
        private const int AreaSearchStep = 8;
        private const int AreaSearchRetryMs = 5000;
        private const int AreaMissesToReport = 3;
        private const string AreaRowPart = "area name";

        private const string StatesPart = "game states";

        private readonly PluginLog log;
        private readonly HostMemoryReader reader;
        private readonly UiElementReader elements;
        private IntPtr lastAreaRow;
        private readonly AreaInstanceGate instances = new();
        private int areaRowOffset = GameLayout.AreaLoadingState.CurrentAreaRowOffset;
        private bool areaRowChecked;
        private int areaMisses;
        private long areaSearchedAt = long.MinValue / 2;

        /// <summary>No loading screen or login seen yet: the host (re)started with the game already in an area.</summary>
        private bool resuming = true;

        private long attachedAt;
        private bool stateRead;

        /// <summary>The states were said lost for this game process: taken back if one is read after all.</summary>
        private bool statesSaidLost;
        private IReadOnlyList<StructOutcome>? layoutNoted;
        private StructOutcome cullNoted;

        public GameStateService(PluginLog log, HostMemoryReader reader, UiElementReader elements)
        {
            this.reader = reader;
            this.elements = elements;
            this.log = log;
        }

        /// <summary>Where layout outcomes go (the area row found again after a game update).</summary>
        public CompatibilityReport? Report { get; set; }

        /// <summary>
        ///     The WorldAreas Ids of the game's files (<see cref="AreaKind.LoadIds"/>); null when unknown. A search for a moved area row
        ///     takes only a row whose Id is one of them: on 1.0 (build 27351993) the loading state holds rows of another table
        ///     with the same Id-and-name shape 0x240 to 0x3D0 past the area (Stun, LightStun, HeavyStun, HeavyStunPlayer,
        ///     Electrocute, Pinned), within the search's reach.
        /// </summary>
        public IReadOnlySet<string>? AreaIds { get; set; }

        /// <summary>A row a search may take for the area: one that reads as an area row, and is a world area when the Ids are known.</summary>
        private bool IsAreaRowAt(IntPtr loading, int offset) =>
            this.AreaRowAt(loading, offset) is { } row && (this.AreaIds is not { } ids || ids.Contains(row.Id));

        public event Action<GameStateTypes, GameStateTypes>? StateChanged;

        /// <summary>The area's name, and whether the host just started inside it (no loading screen: nothing is news).</summary>
        public event Action<string, bool>? AreaChanged;

        /// <summary>
        ///     The game loaded another instance of the area it was already in, by its hash (<see cref="AreaInstanceGate"/>):
        ///     no new area to name, but every entity id and address of the old one is void.
        /// </summary>
        public event Action<string>? InstanceChanged;

        /// <summary>GameHelper opened (true) or lost (false) the game process.</summary>
        public event Action<bool>? AttachedChanged;

        public GameStateTypes CurrentState { get; private set; } = GameStateTypes.GameNotLoaded;

        public string CurrentAreaName { get; private set; } = string.Empty;

        /// <summary>World-area id ("G1_1" is The Riverbank); keys the landmark tables.</summary>
        public string CurrentAreaId { get; private set; } = string.Empty;

        /// <summary>Whether the current area is a town or a hideout, from its own row (<see cref="AreaKind"/>).</summary>
        public bool InTownOrHideout { get; private set; }

        /// <summary>Whether the current area is a hideout, where L3 is the game's editor toggle (<see cref="AreaKind.IsHideout"/>).</summary>
        public bool IsHideout { get; private set; }

        /// <summary>
        ///     The game was entered from character creation, not the selection list: the character in play was just made,
        ///     though a deleted one may have had its name (the tutorial's record, the owner 2026-12-01).
        /// </summary>
        public bool FromCreation { get; private set; }

        public uint AttachedPid { get; private set; }

        public bool IsAttached => this.AttachedPid != 0;

        public static bool IsInGame(GameStateTypes state) =>
            state is GameStateTypes.InGameState or GameStateTypes.EscapeState;

        /// <summary>
        ///     The world-area row the loading state points at (GameLayout.AreaLoadingState); a new row is a new area.
        ///     GameHelper's own CurrentAreaName reads a stale offset in 0.5.5e.
        /// </summary>
        private void TrackArea()
        {
            var loading = LoadingStateAddress();
            if (loading == IntPtr.Zero)
            {
                return;
            }

            var offset = this.AreaRowOffset(loading);
            if (!this.reader.TryRead<IntPtr>(loading + offset, out var held))
            {
                return;
            }

            if (held == this.lastAreaRow)
            {
                // The same area after a loading screen (a login loads its area twice): the flag cleared there returns.
                this.IsHideout = held != IntPtr.Zero && AreaKind.IsHideout(this.CurrentAreaId);
                return;
            }

            if (this.AreaRowAt(loading, offset) is not var (row, name, id))
            {
                return;
            }

            this.lastAreaRow = row;
            this.CurrentAreaName = name;
            this.CurrentAreaId = id;
            this.InTownOrHideout = AreaKind.IsTownOrHideout(id, this.reader.TryRead<byte>(row + GameLayout.WorldAreaRow.IsTownOffset, out var town) && town != 0);
            this.IsHideout = AreaKind.IsHideout(id);
            this.log.Info($"Area: {name} ({this.CurrentAreaId}){(this.resuming ? " resumed" : string.Empty)}");
            this.instances.AreaEntered(Core.States.InGameStateObject.CurrentAreaInstance.AreaHash);
            this.AreaChanged?.Invoke(name, this.resuming);
            this.resuming = false;
        }

        /// <summary>The instance the host holds: another one under the same area row is told once (a row that changed told it already).</summary>
        private void TrackInstance()
        {
            var hash = Core.States.InGameStateObject.CurrentAreaInstance.AreaHash;
            if (this.instances.Changed(hash))
            {
                this.log.Info($"Instance: {hash} of {this.CurrentAreaName} ({this.CurrentAreaId}), another than the one entered");
                this.InstanceChanged?.Invoke(hash);
            }
        }

        /// <summary>A new game process (perhaps a patched one): the area row is checked again.</summary>
        public void ResetLayout()
        {
            (this.areaRowChecked, this.areaMisses, this.areaSearchedAt) = (false, 0, long.MinValue / 2);
        }

        /// <summary>
        ///     Research (dev command "layout"): every other offset of the loading state within reach that also holds a world-area
        ///     row; any of them could be taken for the area after an update moves the field. Rows of the same shape whose Id is
        ///     no world area are listed apart: the search passes over them (<see cref="AreaIds"/>).
        /// </summary>
        public string SelfTestAreaRow()
        {
            var loading = LoadingStateAddress();
            if (loading == IntPtr.Zero || this.AreaRowAt(loading, this.areaRowOffset) is null)
            {
                return "area name not readable";
            }

            var shaped = OffsetSearch.Outward(this.areaRowOffset, AreaSearchRadius, AreaSearchStep)
                .Where(at => at != this.areaRowOffset).Select(at => (At: at, Row: this.AreaRowAt(loading, at))).Where(other => other.Row != null)
                .OrderBy(other => other.At).Select(other => (other.At, Text: $"+0x{other.At:X} {other.Row!.Value.Id}")).ToList();
            var others = shaped.Where(other => this.IsAreaRowAt(loading, other.At)).Select(other => other.Text).ToList();
            var passed = shaped.Where(other => !this.IsAreaRowAt(loading, other.At)).Select(other => other.Text).ToList();
            var note = passed.Count == 0 ? string.Empty : $" (no world area, passed over: {string.Join(", ", passed)})";
            return (others.Count == 0 ? "area name ok" : $"area name FAIL (also fits at {string.Join(", ", others)})") + note;
        }

        /// <summary>
        ///     Where the loading state keeps the current area row: as measured, else (only in game, when it must hold the
        ///     area just entered) the nearest offset that holds one.
        /// </summary>
        private int AreaRowOffset(IntPtr loading)
        {
            if (this.areaRowChecked || !IsInGame(Core.States.GameCurrentState))
            {
                return this.areaRowOffset;
            }

            if (this.AreaRowAt(loading, this.areaRowOffset) != null)
            {
                this.areaRowChecked = true;
                this.Report?.Found(AreaRowPart);
                return this.areaRowOffset;
            }

            var now = Environment.TickCount64;
            if (now - this.areaSearchedAt < AreaSearchRetryMs)
            {
                return this.areaRowOffset;
            }

            this.areaSearchedAt = now;
            var measured = GameLayout.AreaLoadingState.CurrentAreaRowOffset;
            if (OffsetSearch.First(measured, AreaSearchRadius, AreaSearchStep, at => this.IsAreaRowAt(loading, at)) is { } found)
            {
                (this.areaRowOffset, this.areaRowChecked) = (found, true);
                this.Report?.Moved(AreaRowPart, measured, found);
            }
            else if (++this.areaMisses == AreaMissesToReport)
            {
                this.Report?.Missing(AreaRowPart);
            }

            return this.areaRowOffset;
        }

        /// <summary>The world-area row held at the offset: a readable name and an id shaped like one ("G1_1", "Abyss_Boss1").</summary>
        private (IntPtr Row, string Name, string Id)? AreaRowAt(IntPtr loading, int offset)
        {
            if (!this.reader.TryRead<IntPtr>(loading + offset, out var row) || !this.reader.IsValidAddress(row) ||
                !this.reader.TryRead<GameOffsets.Objects.FilesStructures.WorldAreaDatOffsets>(row, out var area))
            {
                return null;
            }

            var id = this.elements.ReadUtf16BufferAt(area.IdPtr, MaxAreaNameChars);
            var name = this.elements.ReadUtf16BufferAt(area.NamePtr, MaxAreaNameChars);
            return !string.IsNullOrEmpty(name) && id is { Length: >= 2 and <= MaxAreaIdChars } && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
                ? (row, name, id)
                : null;
        }

        /// <summary>The id of the area row the loading state holds now; null when it holds none that reads.</summary>
        public string? LoadingAreaId() =>
            LoadingStateAddress() is var loading && loading != IntPtr.Zero ? this.AreaRowAt(loading, this.areaRowOffset)?.Id : null;

        /// <summary>The full-screen video: the loading state's during a load, the in-game screen's in play.</summary>
        /// <param name="layerContainer">The in-game screen's layer container.</param>
        public PlayingVideo VideoOnScreen(IntPtr layerContainer) => this.CurrentState switch
        {
            GameStateTypes.AreaLoadingState => this.VideoIn(LoadingStateAddress(), GameLayout.Cinematic.LoadingVideoOffset),
            GameStateTypes.InGameState => this.VideoIn(layerContainer, GameLayout.Cinematic.InGameVideoOffset),
            _ => default,
        };

        /// <summary>What plays in the video element <paramref name="holder"/> points at.</summary>
        private PlayingVideo VideoIn(IntPtr holder, int offset)
        {
            if (holder == IntPtr.Zero || !this.reader.TryRead<IntPtr>(holder + offset, out var video))
            {
                return default;
            }

            if (video == IntPtr.Zero)
            {
                return new PlayingVideo(true, null);
            }

            if (!this.elements.TryReadElement(video, out _) || !this.reader.TryRead<long>(video + GameLayout.Cinematic.VideoHandleOffset, out var handle))
            {
                return default;
            }

            return new PlayingVideo(true, handle != 0 && this.reader.TryRead<StdWString>(video + GameLayout.Cinematic.VideoPathOffset, out var path)
                ? PlayingVideo.NameOf(this.reader.ReadStdWString(path))
                : null);
        }

        private static IntPtr LoadingStateAddress()
        {
            var loading = IntPtr.Zero;
            foreach (var (address, type) in Core.States.AllStates)
            {
                if (type == GameStateTypes.AreaLoadingState)
                {
                    loading = address;
                }
            }

            return loading;
        }

        /// <summary>Address of the game's state object for the current state (needed to find its UI root).</summary>
        public static IntPtr CurrentStateObjectAddress()
        {
            // The host reads it off the state stack; looking a name up comes second, since several states can share
            // "unknown" and a state a patch added has no name at all.
            if (Core.States.CurrentStateAddress != IntPtr.Zero)
            {
                return Core.States.CurrentStateAddress;
            }

            var current = Core.States.GameCurrentState;
            foreach (var pair in Core.States.AllStates)
            {
                if (pair.Value == current)
                {
                    return pair.Key;
                }
            }

            return IntPtr.Zero;
        }

        public void Tick()
        {
            var pid = Core.Process.Pid;
            if (pid != this.AttachedPid)
            {
                this.AttachedPid = pid;
                this.attachedAt = Environment.TickCount64;
                this.stateRead = false;
                this.statesSaidLost = false;
                this.log.Info(pid == 0 ? "Game process lost" : $"Attached to game process {pid}");
                foreach (var (address, type) in Core.States.AllStates)
                {
                    this.log.Debug($"State object {type} at 0x{address.ToInt64():X}");
                }

                this.AttachedChanged?.Invoke(pid != 0);
            }

            this.NoteLayout();
            var state = Core.States.GameCurrentState;
            if (state != GameStateTypes.GameNotLoaded)
            {
                this.stateRead = true;
                if (this.statesSaidLost)
                {
                    // A client that took longer than the limit to patch itself: the part is not left recorded as lost.
                    this.statesSaidLost = false;
                    this.Report?.Found(StatesPart);
                }
            }
            else if (this.IsAttached && !this.stateRead && StatesWait.Overdue(Environment.TickCount64 - this.attachedAt, Core.States.AwaitsStateObject))
            {
                this.stateRead = true; // said once per game process
                this.statesSaidLost = true;
                this.Report?.Missing(StatesPart);
            }

            if (state != this.CurrentState)
            {
                var previous = this.CurrentState;
                this.CurrentState = state;
                this.log.Info($"State {previous} -> {state}");
                this.StateChanged?.Invoke(previous, state);
            }

            if (IsInGame(state))
            {
                this.TrackArea();
                this.TrackInstance();
            }
            else
            {
                // A loading screen or login before the game: the next area is entered, not resumed.
                // The hideout flag is of the area in play: it must not outlive it through the loading screen
                // (nor into an area whose row then fails to read), so the trigger scheme falls back to L3.
                this.IsHideout = false;
                this.resuming &= state == GameStateTypes.GameNotLoaded;
                if (state is GameStateTypes.SelectCharacterState or GameStateTypes.CreateCharacterState or GameStateTypes.LoginState)
                {
                    // Entering the game again (maybe with another character in the same area) names the area again.
                    this.lastAreaRow = IntPtr.Zero;
                    this.FromCreation = state == GameStateTypes.CreateCharacterState;
                }
            }
        }

        /// <summary>What the host found of the state object (its stack, its list, the states in play and loading), each once.</summary>
        private void NoteLayout()
        {
            var outcomes = Core.States.LayoutOutcomes;
            var cull = Core.GameCull.Judged;
            if ((ReferenceEquals(outcomes, this.layoutNoted) && cull == this.cullNoted) || this.Report == null)
            {
                return;
            }

            if (cull != this.cullNoted && cull.Health == StructHealth.Lost)
            {
                this.log.Info($"Window cull: the pattern read {cull.From}, {cull.Detail}");
            }

            (this.layoutNoted, this.cullNoted) = (outcomes, cull);
            foreach (var outcome in outcomes.Append(cull))
            {
                this.Report.Record(outcome);
            }
        }
    }
}

