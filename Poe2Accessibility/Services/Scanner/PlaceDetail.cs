namespace Poe2Accessibility.Services
{
    /// <summary>How much the place lines tell: brief keeps the ways still to explore, full every way (setting PlaceLines, docs/radar.md).</summary>
    public static class PlaceDetail
    {
        public const string Brief = "brief";
        public const string Full = "full";

        /// <summary>The choices in the settings menu's order.</summary>
        public static readonly string[] Levels = { Brief, Full };
    }
}
