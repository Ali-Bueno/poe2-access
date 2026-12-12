namespace Poe2Accessibility.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     One visible text of a layer, in tree (reading) order; control texts carry the control's enabled state,
    ///     and <paramref name="Button"/> names the controller button shown next to it (hint bars, popups).
    /// </summary>
    public sealed record ScreenText(IntPtr Address, string Text, string Name, bool IsControl, bool IsEnabled, string Button = "")
    {
        /// <summary>A line of the area loading screen itself (loading_screen_tip_label, loading_screen_area_name).</summary>
        public bool IsLoadingScreen => this.Name.StartsWith("loading_screen_", StringComparison.Ordinal);

        /// <summary>
        ///     A thing the world map draws within an area: what it is, without its state, and whether it is done. Said with the others
        ///     of its state after one "Pending:" or "Completed:"; <see cref="Text"/> has the state after the name, for one read alone.
        /// </summary>
        public (string Label, bool Done)? MapThing { get; init; }
    }

    /// <summary>
    ///     A visible top-level child of the UI root: a screen, panel, popup or the controller hint bar.
    ///     <paramref name="IsBase"/> marks in-game layers present on arrival (HUD, minimap), which never own input;
    ///     <paramref name="SkipsCinematic"/> the one that shows a video's skip prompt.
    /// </summary>
    public sealed record ScreenLayer(IntPtr Address, int Index, IReadOnlyList<ScreenText> Texts, bool HasControls, bool IsHintBar, bool IsBase = false, string Name = "", int UnnamedControls = 0, bool SkipsCinematic = false);

    /// <summary>The visible layers of the UI root at one moment, in root-child (drawing) order.</summary>
    public sealed record ScreenSnapshot(IntPtr Root, IReadOnlyList<ScreenLayer> Layers)
    {
        public static readonly ScreenSnapshot Empty = new(IntPtr.Zero, Array.Empty<ScreenLayer>());

        /// <summary>The game moves an opened popup above the screen it covers, so the highest layer with controls owns input.</summary>
        public ScreenLayer? TopInteractive => this.Layers.Where(layer => layer.HasControls && !layer.IsHintBar && !layer.IsBase).MaxBy(layer => layer.Index);

        /// <summary>The panel covering the game: the top layer with controls, unless it is the HUD or the tutorial box; none while the HUD is unknown.</summary>
        public ScreenLayer? PanelOver(IntPtr hud, IntPtr tutorial) =>
            hud != IntPtr.Zero && this.TopInteractive is { } top && top.Address != hud && top.Address != tutorial ? top : null;

        public ScreenSnapshot WithBase(IReadOnlySet<IntPtr> baseLayers) => baseLayers.Count == 0
            ? this
            : this with { Layers = this.Layers.Select(layer => layer with { IsBase = baseLayers.Contains(layer.Address) }).ToList() };

        public ScreenLayer? Find(IntPtr address) => this.Layers.FirstOrDefault(layer => layer.Address == address);
    }

    public enum ScreenChangeKind
    {
        /// <summary>A layer became visible (popup, panel, new screen part).</summary>
        LayerOpened,

        /// <summary>Texts appeared or changed inside a layer that was already visible.</summary>
        TextsAppeared,

        /// <summary>Another layer now owns input (popup opened or closed, new screen); also reported for the first screen after a reset.</summary>
        TopLayerChanged,

        /// <summary>Texts of a visible layer whose digits alone changed (a price, a count): news only to <see cref="NumberChanges"/>.</summary>
        NumbersChanged,
    }

    public sealed record ScreenChange(ScreenChangeKind Kind, ScreenLayer Layer, IReadOnlyList<ScreenText> Texts)
    {
        /// <summary>
        ///     Texts appeared while others of the same layer had just gone: a list scrolled (an options page moving
        ///     under the focus), not something the focus brought.
        /// </summary>
        public bool Scrolled { get; init; }

        /// <summary>For <see cref="ScreenChangeKind.NumbersChanged"/>: each text as it read before, in the order of <see cref="Texts"/>.</summary>
        public IReadOnlyList<string> Before { get; init; } = Array.Empty<string>();
    }
}
