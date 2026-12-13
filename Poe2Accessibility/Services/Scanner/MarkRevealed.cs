namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     Whether the game has revealed an object to the player from afar, by its StateMachine: a character's words uncover a
    ///     place, and the object's client script clears the minimap around it (<c>RevealMinimapInRadius(80)</c>), so a sighted
    ///     player sees it on the map before reaching it. The Mausoleum's Blood Basin (<c>landmark_revealed</c>, "El cuenco de
    ///     sangre eterno se ha revelado", ClientStrings2 <c>G1_8BloodBasinRevealed</c>) was listed only beside it, and Act 3's
    ///     exits a character reveals (<c>entrance_revealed</c>, <c>ChaosTempleEntranceRevealed</c> and its siblings) only once
    ///     walked near (the owner, 2026-12-13; 1.0's object files <c>bloodbasinlandmark.ot</c>, <c>chaostempletransition.ot</c>). Pure.
    /// </summary>
    public static class MarkRevealed
    {
        /// <summary>State names that, once set, mean the game has shown the object on the map: as the game's files name them.</summary>
        private static readonly string[] RevealedStates = { "landmark_revealed", "entrance_revealed" };

        public static bool Is(IEnumerable<(string Name, long Value)> states) =>
            states.Any(state => state.Value != 0 && Array.Exists(RevealedStates, revealed => string.Equals(revealed, state.Name, StringComparison.OrdinalIgnoreCase)));
    }
}
