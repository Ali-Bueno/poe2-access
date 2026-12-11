namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The fields of <see cref="LayoutProbe"/> that outlive the session (<see cref="LayoutMemory"/>).</summary>
    public sealed partial class LayoutProbe
    {
        private IEnumerable<(string Name, bool Known, int Measured, Func<int> Get, Action<int> Set)> Remembered() => new (string, bool, int, Func<int>, Action<int>)[]
        {
            ("Element.Name", this.namesKnown, this.measuredName, () => GameLayout.Element.NameOffset, value => GameLayout.Element.NameOffset = value),
            ("Element.Font", this.namesKnown, this.measuredFont, () => GameLayout.Element.FontOffset, value => GameLayout.Element.FontOffset = value),
            ("Element.Manager", this.namesKnown, this.measuredManager, () => GameLayout.Element.ManagerOffset, value => GameLayout.Element.ManagerOffset = value),
            ("Element.Tooltips", this.namesKnown, this.measuredTooltips, () => GameLayout.Element.TooltipsOffset, value => GameLayout.Element.TooltipsOffset = value),
            ("Element.TextWithTags", this.textKnown, this.measuredTagged, () => GameLayout.Element.TextWithTagsOffset, value => GameLayout.Element.TextWithTagsOffset = value),
            ("Element.Text", this.textKnown, this.measuredText, () => GameLayout.Element.TextOffset, value => GameLayout.Element.TextOffset = value),
            ("Element.TextCopy", this.textKnown, this.measuredCopy, () => GameLayout.Element.TextCopyOffset, value => GameLayout.Element.TextCopyOffset = value),
            ("Element.TextColor", this.textKnown, this.measuredColor, () => GameLayout.Element.TextColorOffset, value => GameLayout.Element.TextColorOffset = value),
            ("Image.Texture", this.texturesKnown, this.measuredTexture, () => GameLayout.Image.TextureOffset, value => GameLayout.Image.TextureOffset = value),
            ("Image.AltTexture", this.texturesKnown, this.measuredAltTexture, () => GameLayout.Image.AltTextureOffset, value => GameLayout.Image.AltTextureOffset = value),
            ("UiManager.Root", this.managerKnown, this.measuredRoot, () => GameLayout.UiManager.RootOffset, value => GameLayout.UiManager.RootOffset = value),
            ("UiManager.PadState", this.managerKnown, this.measuredPad, () => GameLayout.UiManager.PadStateOffset, value => GameLayout.UiManager.PadStateOffset = value),
            ("UiManager.Current", this.focusKnown, this.measuredCurrent, () => GameLayout.UiManager.CurrentOffset, value => GameLayout.UiManager.CurrentOffset = value),
            ("UiManager.LastFocused", this.focusKnown, this.measuredLastFocused, () => GameLayout.UiManager.LastFocusedOffset, value => GameLayout.UiManager.LastFocusedOffset = value),
            ("UiManager.Hovered", this.focusKnown, this.measuredHovered, () => GameLayout.UiManager.HoveredOffset, value => GameLayout.UiManager.HoveredOffset = value),
            ("Render.Name", this.renderKnown, this.measuredRenderName, () => GameLayout.RenderComponent.NameOffset, value => GameLayout.RenderComponent.NameOffset = value),
        };

        /// <summary>The fields proved this session: where each is, null for where it was measured.</summary>
        public Dictionary<string, int?> Proved() =>
            this.Remembered().Where(field => field.Known).ToDictionary(field => field.Name, field => field.Get() is var at && at != field.Measured ? at : (int?)null);

        /// <summary>Starts from what an earlier session of this build found; every check still runs.</summary>
        public void Recall(IReadOnlyDictionary<string, int> fields)
        {
            foreach (var field in this.Remembered())
            {
                if (fields.TryGetValue(field.Name, out var value))
                {
                    field.Set(value);
                }
            }
        }
    }
}
