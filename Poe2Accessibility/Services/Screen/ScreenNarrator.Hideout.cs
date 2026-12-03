namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>The game's Hideout Editor: L3 opens it with no word of its own, and A then moves what it is on.</summary>
    public sealed partial class ScreenNarrator
    {
        private readonly HideoutEditor hideoutEditor = new();

        /// <summary>Says the editor opening, closing, and a thing picked up or put down; quiet outside a hideout.</summary>
        public void CheckHideoutEditor(ScreenSnapshot snapshot, bool inHideout, bool triggerIsModButton)
        {
            if (!this.inGame || !inHideout)
            {
                this.hideoutEditor.Reset();
                return;
            }

            var shown = snapshot.Layers.SelectMany(layer => layer.Texts).Select(text => text.Text);
            var close = this.Trials.Text(TrialCatalog.HideoutCloseLabel);
            var place = this.Trials.Text(TrialCatalog.HideoutPlaceLabel);
            var (line, interrupt) = this.hideoutEditor.Update(shown, close, place, Environment.TickCount64) switch
            {
                HideoutEditorNews.Opened => (Announcements.HideoutEditorOpened(triggerIsModButton), true),
                HideoutEditorNews.Closed => (Announcements.HideoutEditorClosed, true),
                HideoutEditorNews.PickedUp => (Announcements.HideoutCarrying, false),
                HideoutEditorNews.PutDown => (Announcements.HideoutPutDown, false),
                _ => (string.Empty, false),
            };
            this.Speak("hideout editor", line, interrupt);
        }
    }
}
