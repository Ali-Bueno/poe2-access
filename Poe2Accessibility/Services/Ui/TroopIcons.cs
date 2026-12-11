namespace Poe2Accessibility.Services
{
    /// <summary>
    ///     The pictures a Conquerors troop's tooltip draws with no text beside them (2026-12-11): the two before its name are its
    ///     tags (ConquerorsTroopTags: a head IconTagHuman, a sword IconTagMelee for "Hendidor ezomita"), the one on its portrait a
    ///     resistance or weakness (ConquerorsTroopResistances: a red flame IconEnemyResistanceFireWeak). The words are the
    ///     tags' own names in the game's tables. Pure.
    /// </summary>
    public static class TroopIcons
    {
        /// <summary>What the picture of art key <paramref name="artKey"/> says, or null for any other picture.</summary>
        public static string? Word(string artKey) => ArtWords.Stem(artKey) switch
        {
            "icontagranged" => Announcements.TroopRanged,
            "icontagmelee" => Announcements.TroopMelee,
            "icontagbeast" => Announcements.TroopBeast,
            "icontagundead" => Announcements.TroopUndead,
            "icontaghuman" => Announcements.TroopHuman,
            "icontaglightweight" => Announcements.TroopLightweight,
            "icontaggargantuan" => Announcements.TroopGargantuan,
            "iconenemyresistancefirestrong" => Announcements.TroopResists(Announcements.TroopFire),
            "iconenemyresistancecoldstrong" => Announcements.TroopResists(Announcements.TroopCold),
            "iconenemyresistancelightningstrong" => Announcements.TroopResists(Announcements.TroopLightning),
            "iconenemyarmourstrong" => Announcements.TroopResists(Announcements.TroopPhysical),
            "iconenemyresistancefireweak" => Announcements.TroopWeakTo(Announcements.TroopFire),
            "iconenemyresistancecoldweak" => Announcements.TroopWeakTo(Announcements.TroopCold),
            "iconenemyresistancelightningweak" => Announcements.TroopWeakTo(Announcements.TroopLightning),
            "iconenemyarmourweak" => Announcements.TroopWeakTo(Announcements.TroopPhysical),
            _ => null,
        };
    }
}
