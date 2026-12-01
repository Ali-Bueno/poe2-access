namespace Poe2Accessibility.Services
{
    using System;
    using System.Linq;
    using Poe2Accessibility.Models;

    /// <summary>The Atlas bookmark editor (hold Y on a map): its title, the symbol list's pictures and the symbol picker (live 2026-11-30).</summary>
    public sealed partial class UiSemantics
    {
        private const string MapPinEditorName = "endgame_map_pin_editor";
        private const string MapPinArtFolder = "MapPinsWindow/MapPin";
        private const int MapPinEditorHops = 8;
        private const string MapPinRowArt = "PopUp";

        /// <summary>How deep under a bookmark row its symbol's picture sits (warp_button, frame, picture: live 2026-11-30).</summary>
        private const int MapPinRowArtDepth = 3;

        /// <summary>The bookmark editor holding a control, or null.</summary>
        private UiElementReader.ElementInfo? MapPinEditorOf(in UiElementReader.ElementInfo info) =>
            this.elements.ReadAncestors(info, MapPinEditorHops).Where(ancestor => ancestor.Name == MapPinEditorName).Select(ancestor => (UiElementReader.ElementInfo?)ancestor).FirstOrDefault();

        /// <summary>The editor's title ("Marcador"): the first text of its frame.</summary>
        private string MapPinEditorTitle(in UiElementReader.ElementInfo editor)
        {
            foreach (var frame in this.elements.ReadChildren(editor))
            {
                foreach (var child in this.elements.TryReadElement(frame, out var frameInfo) ? this.elements.ReadChildren(frameInfo) : Array.Empty<IntPtr>())
                {
                    if (this.elements.TryReadSpokenText(child, out var text) && text.Length > 0)
                    {
                        return text;
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>A symbol button's picture as words ("Brecha"); empty when it shows none of the editor's symbols.</summary>
        private string MapPinSymbol(in UiElementReader.ElementInfo info)
        {
            if (!this.reader.TryRead<IntPtr>(info.Address + GameLayout.Image.MapPinSymbolTextureOffset, out var texture) ||
                this.elements.ReadTextureKey(texture) is not { } key)
            {
                return string.Empty;
            }

            var at = key.IndexOf(MapPinArtFolder, StringComparison.Ordinal);
            if (at < 0)
            {
                return string.Empty;
            }

            return SymbolOf(key[(at + MapPinArtFolder.Length)..]);
        }

        /// <summary>A row of the Bookmarks panel: the symbol its picture shows ("Torre"); empty for any other row.</summary>
        private string MapPinRowSymbol(in UiElementReader.ElementInfo info, int depth = MapPinRowArtDepth)
        {
            if (this.elements.ReadTextureKey(info) is { } key && key.IndexOf(MapPinArtFolder + MapPinRowArt, StringComparison.Ordinal) is var at && at >= 0)
            {
                return SymbolOf(key[(at + MapPinArtFolder.Length + MapPinRowArt.Length)..]);
            }

            if (depth == 0)
            {
                return string.Empty;
            }

            // The row's frames carry no visible flag of their own, so the picture is looked for under each child.
            foreach (var child in this.elements.ReadChildren(info))
            {
                if (this.elements.TryReadElement(child, out var childInfo) && this.MapPinRowSymbol(childInfo, depth - 1) is { Length: > 0 } symbol)
                {
                    return symbol;
                }
            }

            return string.Empty;
        }

        /// <summary>A row of the Bookmarks panel says its symbol before its name ("Torre: mi mapa"); any other node is left as it is.</summary>
        private AccessibleUiNode WithMapPinSymbol(AccessibleUiNode node, in UiElementReader.ElementInfo info) =>
            this.InGame && node.Role == UiRole.ListItem && node.Text.Length > 0 && this.MapPinRowSymbol(info) is { Length: > 0 } symbol
                ? node.With(Announcements.MapPinEntry(symbol, node.Text), node.Tooltip, node.PanelNotes)
                : node;

        /// <summary>A symbol's words from the rest of its picture's file name ("Breach.dds|0,0,50,50|0").</summary>
        private static string SymbolOf(string rest) => Announcements.MapPinSymbol(rest[..Math.Max(0, rest.IndexOf('.', StringComparison.Ordinal))]);
    }
}
