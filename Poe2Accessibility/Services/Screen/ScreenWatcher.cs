namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameReader.Plugin;
    using Poe2Accessibility.Models;

    /// <summary>
    ///     Snapshots the visible UI tree on a background task and queues the changes for the render thread.
    ///     Only visible subtrees are walked, so a snapshot costs a few hundred element reads.
    /// </summary>
    public sealed partial class ScreenWatcher : IDisposable
    {
        /// <summary>Two snapshots confirm a change, so speech follows a screen change by about twice this.</summary>
        private const int SnapshotIntervalMs = 150;

        private const int MaxNodes = 6000;

        /// <summary>
        ///     The elements the layers after a cut may still take, read from the top one down and kept only when whole: a popup
        ///     is the last layer, and the passive tree alone spends <see cref="MaxNodes"/> before it (1.0's one passive reset
        ///     offer went unread, 2026-12-13: 4 layers read of 77, the popup at 76, about 10 elements).
        /// </summary>
        private const int TailNodes = 1500;

        private const int SlowSnapshotMs = 60;
        private const int SlowReportIntervalMs = 60000;
        private const int MaxDepth = 48;

        /// <summary>A text this far below a control belongs to it (button caption, check box label).</summary>
        private const int ControlCaptionHops = 3;

        /// <summary>A glyph labels a text sharing an ancestor at most this far up (hint entry: icon and label meet two levels up).</summary>
        private const int GlyphPairHops = 3;

        /// <summary>A stat row: label and value cells sit two levels under the row (character panel, 2026-10-23).</summary>
        private const int RowHops = 2;

        /// <summary>Layout units two texts of one table row may differ vertically.</summary>
        private const float SameLineTolerance = 8;

        /// <summary>Control-id prefixes never read: the couch co-op "P2, Connect a Controller" prompt shows whenever a second pad is plugged in.</summary>
        /// <remarks>
        ///     World and map overlays draw labels over the game world (ground items, monsters); they are not UI to read.
        ///     The HUD's "Game Paused" banner (paused_frame) shows for a moment as a panel closes; the menu that pauses
        ///     the game is announced itself. The world map's quest list builds the popup of its crosshair toggle and never draws
        ///     it: its "Active" was said after the focused quest as "Active, unavailable", as if the quest were the active one
        ///     (2026-11-27, docs/research/quest-goals.md).
        /// </remarks>
        private static readonly string[] IgnoredControlPrefixes = { "couch_coop", "world_", "map_overlay", "paused_frame", GameLayout.QuestList.ToggleModeName };

        /// <summary>A text this tall (layout units) may be a long one scrolled in a frame; only those are checked for it.</summary>
        private const float LongTextMinHeight = 2000;

        /// <summary>More blocks than a walk holds at once (its stack: the siblings waiting at each depth).</summary>
        private const int MaxBlocksKept = 1024;

        private readonly UiElementReader elements;
        private readonly PluginLog log;

        /// <summary>
        ///     The element blocks of the walk, read some 6 000 times a second: an element's block goes back once the walk is done
        ///     with the element, and nothing the snapshot keeps (addresses, names, texts) points into one. The watcher's task only.
        /// </summary>
        private readonly BlockPool blocks = new(MaxBlocksKept);

        /// <summary>The children of the element being walked: read, pushed and done with before the next element's.</summary>
        private IntPtr[] walkChildren = new IntPtr[64];

        private readonly List<WalkNode> walkNodes = new();
        private readonly List<(int Node, ScreenText Text)> walkTexts = new();
        private readonly List<(int Node, string Button)> walkGlyphs = new();
        private readonly List<(int Node, string Unit, bool UnlessLabelled)> walkUnits = new();
        private readonly List<(int Node, int Set)> walkSetIcons = new();
        private readonly List<(int Node, string Art)> walkMapPictures = new();

        /// <summary>The parts of tab controls met in the layer being walked, by their control, and one entry per end button already given its legend.</summary>
        private readonly List<int> walkTabBars = new();
        private readonly List<int> walkTabBarEnds = new();

        /// <summary>Walk nodes that are Challenges goal rows (<see cref="GameLayout.InGameUi.ChallengeGoalName"/>).</summary>
        private readonly HashSet<int> walkGoalRows = new();

        /// <summary>The walk node of the clock to a launch (<see cref="GameLayout.LoginScreen.CountdownName"/>), -1 with none.</summary>
        private int walkCountdown;
        private readonly Stack<(UiElementReader.ElementInfo Info, int Parent, int Index, int Control)> walkStack = new();

        /// <summary>The layer being walked: its controls (nodes), and those holding another control, which are no widget to name.</summary>
        private readonly List<int> walkControls = new();
        private readonly HashSet<int> walkContainers = new();

        /// <summary>The walk nodes of the layer being walked that are check boxes, with their elements (pre-game only).</summary>
        private readonly Dictionary<int, IntPtr> walkCheckBoxes = new();

        /// <summary>The walk nodes of the layer being walked that caption a check box, with the box.</summary>
        private readonly Dictionary<int, IntPtr> walkCheckBoxCaptions = new();

        /// <summary>
        ///     Which controls are check boxes, by their click sound, for the state's generation the walk last saw: a pre-game
        ///     window nothing focuses is worked by its buttons, and its check box ("Accept" on the 1.0 terms of use, R3) says
        ///     its state only through its caption (2026-12-11).
        /// </summary>
        private readonly Dictionary<IntPtr, bool> checkBoxRoles = new();
        private int checkBoxGeneration = -1;

        private volatile bool preGame = true;

        /// <summary>Before the game (any state but play): check boxes' captions carry their state.</summary>
        public bool PreGame
        {
            set => this.preGame = value;
        }

        /// <summary>Where each ancestor of a snapshot is, emptied for the next: a table per snapshot was megabytes with the passive tree open.</summary>
        private readonly PluginUiElementReflection.RectCache rects = new();
        private readonly ScreenDiffer differ = new();
        private readonly ConcurrentQueue<(ScreenChange Change, int Generation)> changes = new();
        private readonly CancellationTokenSource stop = new();
        /// <summary>
        ///     A texture's key is read again this often: the game gives a freed texture's address to another, and one read
        ///     before it was loaded has no key yet.
        /// </summary>
        private const int TextureKeyKeepMs = 2000;

        private readonly Dictionary<IntPtr, (string? Key, long At)> textureKeys = new();

        /// <summary>Art in a control that looks like a button glyph but is not read as one, each logged once.</summary>
        private readonly HashSet<string> loggedGlyphLike = new(StringComparer.Ordinal);
        private readonly Stopwatch sinceSlowReport = Stopwatch.StartNew();

        /// <summary>When a snapshot that ran out of its element budget may next be logged (Environment.TickCount64): the first one at once.</summary>
        private long cutShortReportAt;
        private readonly object snapshotCostsLock = new();
        private int snapshots;
        private double snapshotsMs;
        private double slowestSnapshotMs;
        private volatile bool resetRequested;

        /// <summary>Counts resets: a capture or a change from before the last one belongs to the old screen and is dropped.</summary>
        private int generation;
        private IntPtr root;
        private IntPtr ignoredElement;

        public ScreenWatcher(UiElementReader elements, PluginLog log)
        {
            this.elements = elements;
            this.log = log;
            Task.Run(this.RunAsync);
        }

        /// <summary>The world map legend's word for a picture (<see cref="MapContentIcons"/>), empty for none.</summary>
        public Func<string, string> MapLegendWord { get; set; } = _ => string.Empty;

        /// <summary>Latest snapshot (render thread reads it to know which layer owns input).</summary>
        public ScreenSnapshot Current { get; private set; } = ScreenSnapshot.Empty;

        /// <summary>A text too long to say at once on screen now (the terms of use), read by <see cref="LongTextReader"/>.</summary>
        public IntPtr LongText => this.longText;

        private volatile IntPtr longText;

        /// <summary>The long text found by the capture under way.</summary>
        private IntPtr capturedLongText;

        /// <summary>Root of the current screen; zero pauses the watcher.</summary>
        public void SetRoot(IntPtr address) => this.root = address;

        /// <summary>New game state: the next screen becomes a silent baseline; in game its layers become base layers.</summary>
        public void Reset(bool inGame)
        {
            this.differ.FreezeBaseLayers = inGame;
            Interlocked.Increment(ref this.generation);
            this.resetRequested = true;
            this.Current = ScreenSnapshot.Empty;
        }

        /// <summary>The layer read even when it is already on screen as a state begins (the in-game tutorial box).</summary>
        public void SetArrivalLayers(params IntPtr[] layers) => this.differ.ArrivalLayers = layers.Where(layer => layer != IntPtr.Zero).ToArray();

        /// <summary>The layer holding this element is never read (the chat panel: its own feature, never automatic).</summary>
        public void SetIgnoredElement(IntPtr element) => this.ignoredElement = element;

        public bool TryDequeue(out ScreenChange change)
        {
            var current = Volatile.Read(ref this.generation);
            while (this.changes.TryDequeue(out var queued))
            {
                if (queued.Generation == current)
                {
                    change = queued.Change;
                    return true;
                }
            }

            change = null!;
            return false;
        }

        public void Dispose() => this.stop.Cancel();

        /// <summary>The snapshots taken since the last call (the dev command `costs`): how many, their average and slowest time.</summary>
        public string TakeSnapshotCosts()
        {
            lock (this.snapshotCostsLock)
            {
                var line = this.snapshots == 0
                    ? "Screen snapshots: none"
                    : $"Screen snapshots: {this.snapshots}, {this.snapshotsMs / this.snapshots:0.0} ms average, slowest {this.slowestSnapshotMs:0.0} ms";
                (this.snapshots, this.snapshotsMs, this.slowestSnapshotMs) = (0, 0, 0);
                return line;
            }
        }

        private async Task RunAsync()
        {
            while (!this.stop.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(SnapshotIntervalMs, this.stop.Token).ConfigureAwait(false);
                    // Taken before the reset flag is read: a Reset landing between the two would otherwise stamp this capture with
                    // the new generation while the differ still holds the old screen, and the stale pass would go through.
                    var started = Volatile.Read(ref this.generation);
                    if (this.resetRequested)
                    {
                        this.resetRequested = false;
                        this.differ.Reset();
                        this.textureKeys.Clear();
                    }

                    var began = Stopwatch.GetTimestamp();
                    var captured = this.Capture(this.root);
                    var took = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
                    this.CountSnapshot(took);
                    this.ReportSlowSnapshot((long)took, captured);
                    if (started != Volatile.Read(ref this.generation))
                    {
                        continue; // the screen changed state while it was captured: the next pass starts the new one
                    }

                    var applied = this.differ.Apply(captured);
                    if (started != Volatile.Read(ref this.generation))
                    {
                        continue; // a reset landed while the pass was applied: Current stays the reset's empty snapshot and nothing is queued
                    }

                    this.Current = this.differ.Last;
                    foreach (var change in applied)
                    {
                        this.changes.Enqueue((change, started));
                    }

                    foreach (var tick in this.differ.Ticks)
                    {
                        this.changes.Enqueue((tick, started));
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (Environment.TickCount64 >= this.failureReportAt)
                    {
                        this.failureReportAt = Environment.TickCount64 + SlowReportIntervalMs;
                        this.log.Error("Screen snapshot failed", ex);
                    }
                }
            }
        }

        private static bool IsIgnored(string controlName) =>
            controlName.Length > 0 && Array.Exists(IgnoredControlPrefixes, prefix => controlName.StartsWith(prefix, StringComparison.Ordinal));

        /// <summary>Why a visible layer is not read; both appear in the log line a developer greps for ("Screen layer skipped").</summary>
        private const string SkippedByPrefix = "ignored prefix";

        private const string SkippedByBudget = "element budget";

        /// <summary>Layer names remembered as logged before the memory starts over.</summary>
        private const int MaxSkippedLogged = 200;

        private readonly HashSet<string> loggedSkipped = new(StringComparer.Ordinal);

        /// <summary>A visible layer the screen reader never reads is logged once per name: a window that stays silent can be found from the log.</summary>
        private void NoteSkippedLayer(string name, string why)
        {
            if (this.loggedSkipped.Count > MaxSkippedLogged)
            {
                this.loggedSkipped.Clear();
            }

            if (this.loggedSkipped.Add($"{name}|{why}"))
            {
                this.log.Info($"Screen layer skipped ({why}): \"{name}\"");
            }
        }

        /// <summary>When the next snapshot failure may be logged (Environment.TickCount64).</summary>
        private long failureReportAt;

        private readonly HashSet<string> loggedLayerFailures = new(StringComparer.Ordinal);

        /// <summary>One layer that throws does not stop the snapshot: its previous capture stands in, so the differ never sees it close.</summary>
        private void CaptureLayerSafely(List<ScreenLayer> layers, UiElementReader.ElementInfo layerInfo, int index, RectangleF screen, PluginUiElementReflection.RectCache rects, ref int budget)
        {
            try
            {
                layers.Add(this.CaptureLayer(layerInfo, index, screen, rects, ref budget));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (this.loggedLayerFailures.Count > MaxSkippedLogged)
                {
                    this.loggedLayerFailures.Clear();
                }

                if (this.loggedLayerFailures.Add(layerInfo.Name))
                {
                    this.log.Error($"Screen layer read failed: \"{layerInfo.Name}\"", ex);
                }

                var previous = this.differ.Last.Layers.FirstOrDefault(layer => layer.Address == layerInfo.Address);
                if (previous != null)
                {
                    layers.Add(previous with { Index = index });
                }
            }
        }

        private void CountSnapshot(double ms)
        {
            lock (this.snapshotCostsLock)
            {
                this.snapshots++;
                this.snapshotsMs += ms;
                this.slowestSnapshotMs = Math.Max(this.slowestSnapshotMs, ms);
            }
        }

        /// <summary>A snapshot slower than SlowSnapshotMs is logged at most once per SlowReportIntervalMs (cost of walking big screens).</summary>
        private void ReportSlowSnapshot(long elapsedMs, ScreenSnapshot snapshot)
        {
            if (elapsedMs > SlowSnapshotMs && this.sinceSlowReport.ElapsedMilliseconds > SlowReportIntervalMs)
            {
                this.sinceSlowReport.Restart();
                this.log.Info($"Screen snapshot took {elapsedMs} ms ({snapshot.Layers.Count} layers, {snapshot.Layers.Sum(layer => layer.Texts.Count)} texts)");
            }
        }

        private ScreenSnapshot Capture(IntPtr rootAddress)
        {
            if (rootAddress == IntPtr.Zero || !this.elements.TryReadElement(rootAddress, out var rootInfo))
            {
                return ScreenSnapshot.Empty;
            }

            var layers = new List<ScreenLayer>();
            this.capturedLongText = IntPtr.Zero;
            var ignoredLayer = this.LayerOf(this.ignoredElement, rootAddress);
            var children = this.elements.ReadChildren(rootInfo);
            var budget = MaxNodes;
            var rects = this.rects; // one snapshot: each ancestor placed once
            rects.Clear();
            var screen = PluginUiElementReflection.TryGetAbsoluteRect(rootAddress, rects, out var screenPosition, out var screenSize)
                ? new RectangleF(screenPosition.X, screenPosition.Y, screenSize.X, screenSize.Y)
                : RectangleF.Empty;
            var index = 0;
            for (; index < children.Length && budget > 0; index++)
            {
                if (children[index] == ignoredLayer || !this.elements.TryReadElement(children[index], this.blocks, out var layerInfo))
                {
                    continue;
                }

                if (layerInfo.IsVisibleFlag && !IsIgnored(layerInfo.Name))
                {
                    this.CaptureLayerSafely(layers, layerInfo, index, screen, rects, ref budget); // gives the layer's block back
                }
                else
                {
                    if (layerInfo.IsVisibleFlag)
                    {
                        this.NoteSkippedLayer(layerInfo.Name, SkippedByPrefix);
                    }

                    this.blocks.Return(layerInfo.Block);
                }
            }

            if (budget <= 0)
            {
                this.CaptureTail(layers, children, index, ignoredLayer, screen, rects);
            }

            if (budget <= 0 && Environment.TickCount64 >= this.cutShortReportAt)
            {
                // Layers after the last one read are missing from this snapshot: a popup or the hint bar there goes unread.
                this.cutShortReportAt = Environment.TickCount64 + SlowReportIntervalMs;
                this.log.Warn($"Screen snapshot cut short at {MaxNodes} elements: {layers.Count} layers read of {children.Length} under the root, the last one whole or in part");
            }

            this.longText = this.capturedLongText;
            return new ScreenSnapshot(rootAddress, layers);
        }

        /// <summary>
        ///     The layers from <paramref name="first"/> on, past the snapshot's budget: read from the top one down with
        ///     <see cref="TailNodes"/> between them, each kept only when read whole (a part of a layer would come and go between
        ///     snapshots); the rest are noted as skipped. The kept ones join <paramref name="layers"/> in screen order.
        /// </summary>
        private void CaptureTail(List<ScreenLayer> layers, IntPtr[] children, int first, IntPtr ignoredLayer, RectangleF screen, PluginUiElementReflection.RectCache rects)
        {
            var tail = TailNodes;
            var kept = new List<ScreenLayer>();
            for (var index = children.Length - 1; index >= first; index--)
            {
                if (children[index] == ignoredLayer || !this.elements.TryReadElement(children[index], this.blocks, out var info))
                {
                    continue;
                }

                if (!info.IsVisibleFlag || IsIgnored(info.Name))
                {
                    this.blocks.Return(info.Block);
                    continue;
                }

                if (tail <= 0)
                {
                    this.NoteSkippedLayer(info.Name, SkippedByBudget);
                    this.blocks.Return(info.Block);
                    continue;
                }

                // The walk stops with the budget below zero when elements were left; one that ends at zero or above read it all.
                var read = kept.Count;
                var budget = tail;
                this.CaptureLayerSafely(kept, info, index, screen, rects, ref budget); // gives the layer's block back
                if (budget < 0)
                {
                    kept.RemoveRange(read, kept.Count - read);
                    this.NoteSkippedLayer(info.Name, SkippedByBudget);
                }

                tail = budget;
            }

            kept.Reverse();
            layers.AddRange(kept);
        }

        /// <summary>The child of <paramref name="rootAddress"/> that contains <paramref name="element"/>; zero when unrelated.</summary>
        private IntPtr LayerOf(IntPtr element, IntPtr rootAddress)
        {
            if (element == IntPtr.Zero || !this.elements.TryReadElement(element, out var info))
            {
                return IntPtr.Zero;
            }

            foreach (var ancestor in this.elements.ReadAncestors(info, MaxDepth))
            {
                if (ancestor.Raw.ParentPtr == rootAddress)
                {
                    return ancestor.Address;
                }
            }

            return info.Raw.ParentPtr == rootAddress ? element : IntPtr.Zero;
        }
    }
}
