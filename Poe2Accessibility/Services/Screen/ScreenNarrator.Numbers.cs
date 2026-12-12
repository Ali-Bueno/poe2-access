namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>A price or count of the focused window that the player's own press changed (<see cref="NumberChanges"/>).</summary>
    public sealed partial class ScreenNarrator
    {
        private long numberSaidAt = long.MinValue / 2;

        private void OnNumbersChanged(ScreenChange change, AccessibleUiNode? focus, IntPtr focusLayer)
        {
            if (!this.inGame || focusLayer == IntPtr.Zero || change.Layer.Address == this.HudLayer)
            {
                return;
            }

            var now = Environment.TickCount64;
            var sinceInput = Math.Min(this.SinceConfirm?.Invoke() ?? long.MaxValue, this.SinceAction?.Invoke() ?? long.MaxValue);
            for (var i = 0; i < change.Texts.Count && i < change.Before.Count; i++)
            {
                var text = change.Texts[i].Text;
                if ((focus != null && (text == focus.Text || text == focus.Value)) || this.IsBattlefieldReadout(change.Texts[i], otherBars: false, note: false))
                {
                    continue; // the focused control's own value is the focus tracker's to say; the battlefield's, TickFieldPower's
                }

                // A bare number drawn after its label ("Tu poder: " then "42", the Conquerors' mission window) is said with it,
                // even from a window beside the focus's: Y on a reserve troop moves it into the formation, and the power it
                // gives was not said (2026-12-12).
                var label = LabelBefore(change.Layer, change.Texts[i]);
                if (label.Length == 0 && change.Layer.Address != focusLayer)
                {
                    continue;
                }

                if (NumberChanges.Said(label + change.Before[i], label + text, sinceInput, now - this.numberSaidAt) is { } line)
                {
                    this.numberSaidAt = now;
                    this.Speak("number changed after a press", line, false);
                    return;
                }
            }
        }

        /// <summary>The label just before a bare number in its layer ("Tu poder: "), or empty when the number is not labelled so.</summary>
        private static string LabelBefore(ScreenLayer layer, ScreenText number)
        {
            if (!number.Text.Trim().All(char.IsDigit))
            {
                return string.Empty;
            }

            var index = layer.Texts.ToList().FindIndex(text => text.Address == number.Address);
            return index > 0 && layer.Texts[index - 1].Text is var label && label.TrimEnd().EndsWith(':') && label.Any(char.IsLetter)
                ? label.TrimEnd() + " "
                : string.Empty;
        }
    }
}
