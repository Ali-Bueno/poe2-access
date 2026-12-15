namespace Poe2Accessibility.Services
{
    using System;
    using Poe2Accessibility.Models;

    /// <summary>Providers and switches the plugin wires into <see cref="ScreenNarrator"/>: focus, panel and selector lookups, input timing and reading options.</summary>
    public sealed partial class ScreenNarrator
    {
        /// <summary>The layer holding the focus (FocusTracker), to notice a focus that moved into a popup.</summary>
        public Func<IntPtr>? FocusLayer { get; set; }

        /// <summary>What a text of the support engraving window is (UiSemantics.EngravePartOf): the choice's description, the game's skill list on a skill's tab, or else.</summary>
        public Func<IntPtr, EngravePart>? EngravePartOf { get; set; }

        /// <summary>The focused node described again (its panel may have been built since); null when gone.</summary>
        public Func<AccessibleUiNode, AccessibleUiNode?>? Refresh { get; set; }

        /// <summary>
        ///     The texts of a panel without focus that are still the screen reading's to say: an act's map says the rest in its
        ///     own line (<see cref="MapOpening.Keep"/>).
        /// </summary>
        public Func<System.Collections.Generic.IReadOnlyList<ScreenText>, System.Collections.Generic.IReadOnlyList<ScreenText>>? WordedOpening { get; set; }

        /// <summary>Whether that line is still to come: the panel's buttons are said after it.</summary>
        public Func<bool>? OpeningWaits { get; set; }

        /// <summary>Who speaks in a dialogue layer (the name drawn over the line), empty when the layer is none.</summary>
        public Func<IntPtr, string>? SpeakerIn { get; set; }

        /// <summary>Whether an NPC dialogue's lines are read (<see cref="DialogueLines"/>); false says only who speaks them.</summary>
        public Func<bool>? ReadsDialogueLines { get; set; }

        /// <summary>Whether a text lies inside the panel with the given title; null reads every text.</summary>
        public Func<IntPtr, string, bool>? InPanel { get; set; }

        /// <summary>Whether a text (first) belongs to another group of controls than the focus (second).</summary>
        public Func<IntPtr, IntPtr, bool>? InOtherControlGroup { get; set; }

        /// <summary>The title of the panel open beside the inventory (salvage bench, stash), empty when none.</summary>
        public Func<string>? SidePanel { get; set; }

        /// <summary>Back to play from a panel (the focus gone, the HUD on top): says what A uses now, where the player landed.</summary>
        public Action? BackToPlay { get; set; }

        /// <summary>Whether a text is the tribute left in the Ritual's favours window.</summary>
        public Func<IntPtr, bool>? IsTributeLabel { get; set; }

        /// <summary>The Ritual's favours window shows.</summary>
        public bool FavoursShown { get; private set; }

        /// <summary>Whether a text lies in another row of the list the focus is a row of (text, focus).</summary>
        public Func<IntPtr, IntPtr, bool>? InSiblingRow { get; set; }

        /// <summary>Whether a text is part of the focused control itself (text, focus).</summary>
        public Func<IntPtr, IntPtr, bool>? InsideFocus { get; set; }

        /// <summary>Whether a text lies in another card of the shop's list than the focused card (text, focus).</summary>
        public Func<IntPtr, IntPtr, bool>? InAnotherShopCard { get; set; }

        /// <summary>Whether a text is in a row the focus's marker does not choose (Challenges rows scrolled into view).</summary>
        public Func<IntPtr, IntPtr, bool>? InUnmarkedRow { get; set; }

        /// <summary>Whether a text lies in a card of inspect mode. Set by the plugin.</summary>
        public Func<IntPtr, bool>? InInspectCard { get; set; }

        /// <summary>Whether the inspect card of a focus shows the advanced details; null when it has no modifiers. Set by the plugin.</summary>
        public Func<IntPtr, bool?>? InspectAdvanced { get; set; }

        /// <summary>What a layer of inspect mode says when nothing in it takes the cursor; empty for another layer. Set by the plugin.</summary>
        public Func<IntPtr, string>? InspectOpening { get; set; }

        /// <summary>Whether a layer is the one Inspect Mode's table reads. Set by the plugin.</summary>
        public Func<IntPtr, bool>? IsInspectLayer { get; set; }

        private bool? inspectAdvanced;

        /// <summary>Whether the microtransaction shop is the panel shown. Set by the plugin.</summary>
        public Func<bool>? ShopShown { get; set; }

        /// <summary>Whether a control lies in the Ritual's favours window. Set by the plugin.</summary>
        public Func<IntPtr, bool>? InFavoursWindow { get; set; }

        /// <summary>The gold to say with a focus in the panel of this title: the inventory's, nothing open beside it; empty elsewhere. Set by the plugin.</summary>
        public Func<string, string>? GoldOf { get; set; }

        /// <summary>Read a screen's message with its first focus (delete character); off for the game menu.</summary>
        public bool ReadScreenMessages { get; set; } = true;

        /// <summary>An area is loading: the HUD and the chat can stay in the tree, so only the loading screen's own lines are news.</summary>
        public bool LoadingArea { get; set; }

        /// <summary>A video covers the screen: its skip prompt is said by <see cref="CinematicWatch"/> and the loading screen under it is not seen.</summary>
        public bool CinematicPlaying { get; set; }

        /// <summary>The screen's title as the state announcement already said it ("Menú del juego."); empty for none.</summary>
        public string SaidTitle { get; set; } = string.Empty;

        /// <summary>Milliseconds since the confirm button (A) was last pressed.</summary>
        public Func<long>? SinceConfirm { get; set; }

        /// <summary>When A was last pressed on the world (a character, a stash), no panel in front; null before the first.</summary>
        public Func<DateTime?>? WorldPressedAt { get; set; }

        /// <summary>Milliseconds since A, X, Y or a shoulder last went down.</summary>
        public Func<long>? SinceAction { get; set; }

        /// <summary>Milliseconds since a direction (d-pad or a stick) was last held.</summary>
        public Func<long>? SinceDirection { get; set; }

        /// <summary>Read long tooltips with the focus (setting); short ones always are.</summary>
        public bool ReadTooltips { get; set; }

        /// <summary>"4 de 6" for a selector without focus in a layer (the class choice), else null.</summary>
        public Func<IntPtr, string?>? SelectorPosition { get; set; }

        /// <summary>The choice a selector without focus holds in a layer (the class id), else null.</summary>
        public Func<IntPtr, int?>? SelectorChoice { get; set; }

        /// <summary>Puts a text in the Windows clipboard; false when it could not (the account window's link, see ScreenNarrator.Account).</summary>
        public Func<string, bool>? CopyToClipboard { get; set; }
    }
}
