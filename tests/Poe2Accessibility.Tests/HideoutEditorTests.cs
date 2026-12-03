namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The Hideout Editor read from its legend (issue #19: it opened unannounced and A moved NPCs unawares).</summary>
    public static class HideoutEditorTests
    {
        private const string Close = "Close Hideout Editor";
        private const string Place = "Place";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheEditorOpensPicksUpPutsDownAndCloses), TheEditorOpensPicksUpPutsDownAndCloses),
            (nameof(ALegendRedrawnForAFrameDoesNotCloseIt), ALegendRedrawnForAFrameDoesNotCloseIt),
            (nameof(PlaceOutsideTheEditorIsNoCarrying), PlaceOutsideTheEditorIsNoCarrying),
            (nameof(NoCatalogTextNeverOpensIt), NoCatalogTextNeverOpensIt),
        };

        private static void TheEditorOpensPicksUpPutsDownAndCloses()
        {
            var editor = new HideoutEditor();
            Equal(HideoutEditorNews.None, editor.Update(new[] { "Open Hideout Editor" }, Close, Place, 0), "closed: the HUD's open hint is no news");
            Equal(HideoutEditorNews.Opened, editor.Update(new[] { "Select Doodad", "Delete", " close hideout editor " }, Close, Place, 100), "the legend's close entry, any case and spacing");
            Equal(HideoutEditorNews.None, editor.Update(new[] { "Select Doodad", Close }, Close, Place, 200), "said once");
            Equal(HideoutEditorNews.PickedUp, editor.Update(new[] { Place, "Cancel" }, Close, Place, 300), "carrying, even with the close entry gone from the legend");
            Equal(HideoutEditorNews.PutDown, editor.Update(new[] { "Select Doodad", Close }, Close, Place, 400), "put down (placed or cancelled)");
            Equal(HideoutEditorNews.None, editor.Update(new[] { "Open Hideout Editor" }, Close, Place, 500), "gone, not yet for long");
            Equal(HideoutEditorNews.Closed, editor.Update(new[] { "Open Hideout Editor" }, Close, Place, 500 + HideoutEditor.CloseGraceMs), "gone for the grace: closed");
        }

        private static void ALegendRedrawnForAFrameDoesNotCloseIt()
        {
            var editor = new HideoutEditor();
            editor.Update(new[] { Close }, Close, Place, 0);
            Equal(HideoutEditorNews.None, editor.Update(Array.Empty<string>(), Close, Place, 50), "a frame without the legend");
            Equal(HideoutEditorNews.None, editor.Update(new[] { Close }, Close, Place, 100), "back: still open, nothing said");
            Equal(HideoutEditorNews.None, editor.Update(Array.Empty<string>(), Close, Place, 150 + HideoutEditor.CloseGraceMs - 1), "the grace starts again from the new gap");
        }

        private static void PlaceOutsideTheEditorIsNoCarrying()
        {
            var editor = new HideoutEditor();
            Equal(HideoutEditorNews.None, editor.Update(new[] { Place }, Close, Place, 0), "another screen's Place with the editor closed");
            Equal(HideoutEditorMode.Closed, editor.Mode, "still closed");
        }

        private static void NoCatalogTextNeverOpensIt()
        {
            var editor = new HideoutEditor();
            Equal(HideoutEditorNews.None, editor.Update(new[] { string.Empty, "Select Doodad" }, string.Empty, string.Empty, 0), "a language the catalog lacks: no label, no guess");
        }
    }
}
