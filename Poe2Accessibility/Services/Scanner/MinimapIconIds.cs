namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The MinimapIcons Ids the scanner's rules match by their text (<see cref="MinimapMarks"/>); the data step "game
    ///     names" checks each is still an Id of the table (<see cref="GameNames"/>). Pure.
    /// </summary>
    public static class MinimapIconIds
    {
        public const string StoryGlyph = "StoryGlyph";

        public const string Ritual = "RitualRune";

        public const string RitualDone = "RitualRuneFinished";

        public const string Essence = "Essence";

        /// <summary>
        ///     Icons the game draws on what the quest wants used or picked up (rows 5, 6, 15), the Death Crystal's, and those
        ///     of what moves a Trial on: the Relic Altar, its map and the floor doors, then each reward's own
        ///     (docs/research/minimap.md, "The Trial's rewards"), and the Trial of Chaos' reward chest once it can be taken.
        /// </summary>
        public static readonly string[] Quest =
        {
            "QuestObject", "QuestItem", "MissionTarget", "SanctumFountain", "MarakethSanctumRoomSelector",
            "MarakethSanctumFountain", "MarakethSanctumKey", "MarakethSanctumKeyConverterActive", "SanctumPact", "UltimatumRewardChestActive",
        };

        /// <summary>
        ///     The Reforging Bench, a town service (Act1/1_town_ExileEncampment/Objects/CraftingBenchVaalHammer.ot, the hideout's
        ///     ReforgingBench.ot: the only two scripts with it): "Active" by its name, never what a quest asks for.
        /// </summary>
        public const string ReforgingBench = "TreasureVaultHammerActive";

        /// <summary>The Conquerors league's bench, also "Mesa de reforja" (Act1/1_town_ExileEncampment/Objects/CraftingBenchConquerors.ot).</summary>
        public const string ConquerorsBench = "ConquerorsCraftingBench";

        /// <summary>The Verisium Anvil (CraftingBenchExpedition.ot in Act 1 and Act 4 towns, the hideout's VerisiumCraftingBench.ot).</summary>
        public const string VerisiumAnvil = "ExpeditionCraftingBenchAct1";

        /// <summary>
        ///     The benches of Atziri's Temple ("Mesa de trabajo regia", IncursionBenchCampaignCurrency): no `CraftingBench*` either, so
        ///     they sounded nothing (the owner, 2026-11-27). The icon the entity carries reads "IncursionCraft" (entity dump
        ///     2026-11-27 12:42), not the table's "IncursionCraftingBench…" (game-keys): the prefix covers both.
        /// </summary>
        public const string TempleBenchPrefix = "IncursionCraft";

        /// <summary>
        ///     The Map Device that opens the Atlas: the Ziggurat's MapDeviceSunTown.ot, the hideouts' StrDexIntMappingDevice.ot and the
        ///     cosmetic devices built on it (`ot-with`, 2026-11-28); the base MapDevice.ot's QuestObject is overridden in all of them.
        /// </summary>
        public const string MapDevice = "MapDevice";

        public static IEnumerable<string> All => Quest.Concat(new[] { StoryGlyph, Ritual, RitualDone, Essence, ReforgingBench, ConquerorsBench, VerisiumAnvil, MapDevice });
    }
}
