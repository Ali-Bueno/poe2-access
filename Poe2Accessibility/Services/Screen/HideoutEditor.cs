namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>What the game's Hideout Editor is doing, as its legend shows it.</summary>
    public enum HideoutEditorMode
    {
        Closed,
        Open,
        Carrying,
    }

    /// <summary>What changed in the editor since the last reading.</summary>
    public enum HideoutEditorNews
    {
        None,
        Opened,
        Closed,
        PickedUp,
        PutDown,
    }

    /// <summary>
    ///     The Hideout Editor read from the legends on screen, in the game's words (catalog/trials.json): open while
    ///     "Close Hideout Editor" is shown, carrying while it is open and "Place" is. Pure; diff-gated.
    /// </summary>
    public sealed class HideoutEditor
    {
        /// <summary>How long the legend must stay gone before the editor counts as closed: a legend redrawn between two frames is not.</summary>
        public const int CloseGraceMs = 400;

        private long goneSince = -1;

        public HideoutEditorMode Mode { get; private set; }

        /// <summary>Reads the texts on screen and tells what changed.</summary>
        public HideoutEditorNews Update(IEnumerable<string> shown, string closeLabel, string placeLabel, long now)
        {
            var texts = shown.Select(text => text.Trim()).ToList();
            bool Shows(string label) => label.Length > 0 && texts.Any(text => string.Equals(text, label.Trim(), StringComparison.OrdinalIgnoreCase));
            var carrying = this.Mode != HideoutEditorMode.Closed && Shows(placeLabel);
            HideoutEditorMode next;
            if (carrying || Shows(closeLabel))
            {
                this.goneSince = -1;
                next = carrying ? HideoutEditorMode.Carrying : HideoutEditorMode.Open;
            }
            else if (this.Mode == HideoutEditorMode.Closed)
            {
                return HideoutEditorNews.None;
            }
            else
            {
                this.goneSince = this.goneSince < 0 ? now : this.goneSince;
                if (now - this.goneSince < CloseGraceMs)
                {
                    return HideoutEditorNews.None;
                }

                next = HideoutEditorMode.Closed;
            }

            var was = this.Mode;
            this.Mode = next;
            return (was, next) switch
            {
                _ when was == next => HideoutEditorNews.None,
                (_, HideoutEditorMode.Closed) => HideoutEditorNews.Closed,
                (_, HideoutEditorMode.Carrying) => HideoutEditorNews.PickedUp,
                (HideoutEditorMode.Carrying, _) => HideoutEditorNews.PutDown,
                _ => HideoutEditorNews.Opened,
            };
        }

        /// <summary>Forgets the editor (another area): its next opening is news.</summary>
        public void Reset() => (this.Mode, this.goneSince) = (HideoutEditorMode.Closed, -1);
    }
}
