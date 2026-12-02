namespace Poe2Accessibility.Services
{
    /// <summary>Whether an NPC dialogue's lines are read or only who speaks them is said: the game voices them in English.</summary>
    public static class DialogueLines
    {
        /// <summary>The default: read unless the game speaks the language the lines are written in.</summary>
        public const string UnlessEnglish = "unless_english";

        /// <summary>The same words as the culling cue's choices.</summary>
        public const string Always = CullThreshold.Always;

        public const string Never = CullThreshold.Never;

        public static readonly string[] Modes = { UnlessEnglish, Always, Never };

        /// <summary>Whether the lines are read under the setting and the language of the game's texts.</summary>
        public static bool Read(string mode, string language) => mode switch
        {
            Always => true,
            Never => false,
            _ => language != "en",
        };
    }
}
