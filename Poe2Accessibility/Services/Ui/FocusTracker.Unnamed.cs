namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Models;

    /// <summary>The log line of a focus read without a name, so a window nobody has seen can be fixed from a player's log.</summary>
    public sealed partial class FocusTracker
    {
        private readonly HashSet<IntPtr> loggedUnnamed = new();
        private (IntPtr Focused, AccessibleUiNode Node, long Since)? pendingIdName;

        private void NoteUnnamed(IntPtr focused, AccessibleUiNode node)
        {
            if (UnnamedFocus.Kind(node.Text, node.Value, node.Tooltip.Count, node.IsEmptyCell, node.Role, node.NamedByControlId && !UiSemantics.HasKnownName(node.Name), node.GuessedEmpty) is not { } kind)
            {
                return;
            }

            if (kind == UnnamedFocus.IdNameKind && !this.loggedUnnamed.Contains(focused))
            {
                // Kept only if the focus stays (SettleIdName): a control built and left in a frame is never read out.
                this.pendingIdName ??= (focused, node, Environment.TickCount64);
                return;
            }

            this.RecordUnnamed(focused, node, kind);
        }

        /// <summary>Keeps the pending id-named focus once it has held, drops it once the focus has left.</summary>
        private void SettleIdName()
        {
            if (this.pendingIdName is not { } pending)
            {
                return;
            }

            var stillFocused = this.Current?.Address == pending.Focused;
            if (!stillFocused)
            {
                this.pendingIdName = null;
            }
            else if (UnnamedFocus.IdNameSettled(true, Environment.TickCount64 - pending.Since))
            {
                this.pendingIdName = null;
                this.RecordUnnamed(pending.Focused, pending.Node, UnnamedFocus.IdNameKind);
            }
        }

        private void RecordUnnamed(IntPtr focused, AccessibleUiNode node, string kind)
        {
            if (this.loggedUnnamed.Count > UnnamedFocus.MaxLogged)
            {
                this.loggedUnnamed.Clear();
            }

            if (!this.loggedUnnamed.Add(focused))
            {
                return;
            }

            var details = this.semantics.UnnamedDetails(focused, node.Role, this.CurrentLayer);
            if (kind == UnnamedFocus.UnnamedKind)
            {
                this.log.Info($"{UnnamedFocus.FocusPrefix} 0x{focused.ToInt64():X} {details}");
            }

            this.semantics.Findings?.Record(kind, this.semantics.FindingSignature(focused, this.CurrentLayer), Announcements.Focused(node), details, () => this.semantics.Surroundings(focused));
        }
    }
}
