namespace Poe2Accessibility.Services
{
    using System.Text.RegularExpressions;

    /// <summary>The video the game plays over the whole screen, read from the element that draws it (docs/research/cinematic-subtitles.md).</summary>
    /// <param name="Readable">The field holds the element or nothing: with no <paramref name="Name"/>, no video is playing.</param>
    /// <param name="Name">The file's name ("Act4_Transition"), null with none.</param>
    public readonly record struct PlayingVideo(bool Readable, string? Name)
    {
        /// <summary>The loading screen's own animation, which every load plays.</summary>
        private const string LoadingLoop = "Loading";

        private static readonly Regex VideoPath = new(@"Videos[/\\](?:[^/\\]+[/\\])*([^/\\.]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>The name in a path such as "Art/Videos/Act4_Transition.bk2"; null for anything else and for the loading screen's loop.</summary>
        public static string? NameOf(string path) =>
            VideoPath.Match(path) is { Success: true } match && match.Groups[1].Value != LoadingLoop ? match.Groups[1].Value : null;
    }
}
