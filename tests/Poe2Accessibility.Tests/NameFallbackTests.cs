namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;

    /// <summary>Names made from an object's metadata path when the game's tables give none.</summary>
    public static class NameFallbackTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(CamelCaseFileBecomesWords), CamelCaseFileBecomesWords),
            (nameof(VariantSuffixAndUnderscoresAreDropped), VariantSuffixAndUnderscoresAreDropped),
            (nameof(AcronymsStayTogether), AcronymsStayTogether),
            (nameof(TheEngineWordDoodadIsDropped), TheEngineWordDoodadIsDropped),
            (nameof(AFileWordIsAnUnnamedObjectOutsideEnglish), AFileWordIsAnUnnamedObjectOutsideEnglish),
            (nameof(LeagueNameIsTheGameLabelFirst), LeagueNameIsTheGameLabelFirst),
            (nameof(LeagueNameFallsBackToItsFolder), LeagueNameFallsBackToItsFolder),
            (nameof(AHarmfulBuffIsNamedOnceWhenItBegins), AHarmfulBuffIsNamedOnceWhenItBegins),
            (nameof(BuffNamesFollowTheLanguageThenEnglish), BuffNamesFollowTheLanguageThenEnglish),
            (nameof(ACurrencyIconIsNamedByItsArtFile), ACurrencyIconIsNamedByItsArtFile),
            (nameof(ACosmeticIconIsNamedByItsArtFile), ACosmeticIconIsNamedByItsArtFile),
            (nameof(APasswordIsOnlyCounted), APasswordIsOnlyCounted),
        };

        private static void Expect(string expected, string actual)
        {
            if (expected != actual)
            {
                throw new Exception($"expected '{expected}', got '{actual}'");
            }
        }

        private static void CamelCaseFileBecomesWords() =>
            Expect("Ritual Altar", ObjectNames.FromPath("Metadata/Terrain/Leagues/Ritual/RitualAltar"));

        private static void VariantSuffixAndUnderscoresAreDropped() =>
            Expect("Sanctum Generic Lever2", ObjectNames.FromPath("Metadata/Terrain/Sanctum_GenericLever2@14"));

        private static void TheEngineWordDoodadIsDropped()
        {
            Expect("Chair", ObjectNames.FromPath("Metadata/MiscellaneousObjects/DoodadChair"));
            Expect("Doodad", ObjectNames.FromPath("Metadata/MiscellaneousObjects/Doodad"));
        }

        private static void AcronymsStayTogether() =>
            Expect("NPC Hideout Door", ObjectNames.FromPath("Metadata/NPCHideoutDoor"));

        private static void AFileWordIsAnUnnamedObjectOutsideEnglish()
        {
            Func<string, string> unnamed = word => $"Objeto sin nombre, {word}";
            Expect("Chair", ObjectNames.Spoken("Chair", "en", unnamed));
            Expect("Objeto sin nombre, Chair", ObjectNames.Spoken("Chair", "es", unnamed));
            Expect("Objeto sin nombre, Chair", ObjectNames.Spoken("Chair", "ja", unnamed));
            Expect(string.Empty, ObjectNames.Spoken(string.Empty, "es", unnamed)); // no word: still no name, as before

            Func<string, string?> known = word => word == "Chair" ? "Silla" : null;
            Expect("Silla", ObjectNames.Spoken("Chair", "es", unnamed, known));
            Expect("Objeto sin nombre, Gray Otter", ObjectNames.Spoken("Gray Otter", "es", unnamed, known));
            try
            {
                Localization.Detect("es");
                Expect("Silla", Announcements.UnnamedObjectWord("Chair") ?? string.Empty);
                Expect(string.Empty, Announcements.UnnamedObjectWord("Gray Otter") ?? string.Empty);
            }
            finally
            {
                Localization.Detect("en");
            }
        }

        private static void LeagueNameIsTheGameLabelFirst() =>
            Expect("Abismo", ObjectNames.LeagueName("Abismo", "Metadata/Terrain/Leagues/Delirium/Thing"));

        private static void LeagueNameFallsBackToItsFolder()
        {
            Expect("Delirium", ObjectNames.LeagueName(string.Empty, "Metadata/Terrain/Leagues/Delirium/Thing"));
            Expect(string.Empty, ObjectNames.LeagueName(string.Empty, "Metadata/Terrain/Other/Thing"));
        }

        private static HarmfulBuffs Buffs() => new(new()
        {
            ["en"] = new() { ["creeping_agony"] = "Creeping Agony" },
            ["es"] = new() { ["creeping_agony"] = "Agonía rastrera" },
        });

        private static void AHarmfulBuffIsNamedOnceWhenItBegins()
        {
            var buffs = Buffs();
            Func<string, bool> none = _ => false;
            Expect(string.Empty, string.Join(",", buffs.Begun(new[] { "creeping_agony" }, 0, "en", none))); // area entry is no news
            Expect(string.Empty, string.Join(",", buffs.Begun(new[] { "creeping_agony" }, 100, "en", none)));
            Expect(string.Empty, string.Join(",", buffs.Begun(new[] { "unknown_buff" }, 200, "en", none)));
            Expect(string.Empty, string.Join(",", buffs.Begun(Array.Empty<string>(), 1000, "en", none)));
            Expect(string.Empty, string.Join(",", buffs.Begun(new[] { "creeping_agony" }, 1100, "en", none))); // renewed by the next hit: the same one
            var later = 1100 + HarmfulBuffs.HoldMs;
            Expect(string.Empty, string.Join(",", buffs.Begun(Array.Empty<string>(), later, "en", none)));
            Expect("Creeping Agony", string.Join(",", buffs.Begun(new[] { "creeping_agony_1F" }, later + 100, "en", none)));
            Expect(string.Empty, string.Join(",", buffs.Begun(new[] { "creeping_agony_1F" }, later + 200, "en", none)));
            Expect(string.Empty, string.Join(",", buffs.Begun(Array.Empty<string>(), later + 1000, "en", none)));
            Expect(string.Empty, string.Join(",", buffs.Begun(new[] { "creeping_agony" }, later + HarmfulBuffs.HoldMs + 1000, "en", _ => true))); // covered by something else
        }

        private static void BuffNamesFollowTheLanguageThenEnglish()
        {
            var buffs = Buffs();
            Expect("Agonía rastrera", buffs.NameOf("creeping_agony", "es"));
            Expect("Creeping Agony", buffs.NameOf("creeping_agony", "de"));
            Expect(string.Empty, buffs.NameOf("sprinting", "en"));
        }

        private static void ACosmeticIconIsNamedByItsArtFile()
        {
            try
            {
                CosmeticIcons.Set(new() { ["en"] = new() { ["art/2ditems/pets/ghostdog.dds"] = "Ghost Dog Pet" } });
                Expect("Ghost Dog Pet", CosmeticIcons.FromTextureKey("Art/2DItems/Pets/GhostDog.dds|0,0,0,0|0") ?? "none");
                Expect("Ghost Dog Pet", CosmeticIcons.FromTextureKey("Art/2DItems/Pets/GhostDog.dds") ?? "none"); // no key details
                Expect("none", CosmeticIcons.FromTextureKey("Art/2DItems/Pets/Unknown.dds|0,0,0,0|0") ?? "none");
            }
            finally
            {
                CosmeticIcons.Set(new());
            }
        }

        private static void ACurrencyIconIsNamedByItsArtFile()
        {
            try
            {
                CurrencyIcons.Set(new() { ["en"] = new() { ["art/2ditems/currency/currencyidentification.dds"] = "Scroll of Wisdom" } });
                Expect("Scroll of Wisdom", CurrencyIcons.FromTextureKey("Art/2DItems/Currency/CurrencyIdentification.dds|0,0,0,0|0") ?? "none");
                Expect("none", CurrencyIcons.FromTextureKey("Art/2DItems/Currency/Unknown.dds|0,0,0,0|0") ?? "none");
                Expect("none", CurrencyIcons.FromTextureKey("Art/Other/Thing.dds") ?? "none");
                Expect(Announcements.Gold, CurrencyIcons.FromTextureKey("Art/2DItems/Currency/Ruthless/CoinPileTier1.dds|0,0,0,0|0") ?? "none");
                ItemNames.Set(new()
                {
                    ["en"] = new()
                    {
                        ["CurrencyUpgradeToRare"] = "Orb of Alchemy",
                        ["CurrencyUpgradeToMagic"] = "Orb of Transmutation",
                        ["CurrencyUpgradeToMagic2"] = "Greater Orb of Transmutation",
                        ["CurrencyUpgradeToMagic3"] = "Perfect Orb of Transmutation",
                    },
                });
                Expect("Orb of Alchemy", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToRare.dds|0,0,0,0|0", _ => false) ?? "none");
                Expect("Orb of Alchemy", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToRare.dds", _ => false) ?? "none"); // no key details
                Expect("Orb of Alchemy", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToRare|0,0,0,0|0", _ => false) ?? "none"); // no .dds
                Expect("Orb of Transmutation", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToMagic.dds|0,0,0,0|0", id => id == "CurrencyUpgradeToMagic") ?? "none"); // the tiers share this file: the one carried
                Expect("Perfect Orb of Transmutation", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToMagic.dds|0,0,0,0|0", id => id == "CurrencyUpgradeToMagic3") ?? "none");
                Expect(Announcements.TierUnknown("Orb of Transmutation"), CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToMagic.dds|0,0,0,0|0", _ => true) ?? "none"); // several carried: the icon tells none
                Expect(Announcements.TierUnknown("Orb of Transmutation"), CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToMagic.dds|0,0,0,0|0", _ => false) ?? "none"); // the backpack did not read
                Expect("Greater Orb of Transmutation", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyUpgradeToMagic2.dds|0,0,0,0|0", _ => false) ?? "none"); // a stem carrying its tier's number names that item
                Expect("none", CurrencyIcons.QuickUseName("Art/Other/CurrencyUpgradeToRare.dds|0,0,0,0|0", _ => false) ?? "none"); // art outside the currency folder names nothing, stem or not
                Expect("Scroll of Wisdom", CurrencyIcons.QuickUseName("Art/2DItems/Currency/CurrencyIdentification.dds|0,0,0,0|0", _ => false) ?? "none");
                Expect("none", CurrencyIcons.QuickUseName("Art/2DItems/Currency/Unknown.dds|0,0,0,0|0", _ => false) ?? "none");
            }
            finally
            {
                CurrencyIcons.Set(new());
                ItemNames.Set(new());
            }
        }

        private static void APasswordIsOnlyCounted()
        {
            Localization.Set("en", new());
            Expect(string.Empty, Announcements.PasswordLength(0));
            Expect("1 character", Announcements.PasswordLength(1));
            Expect("12 characters", Announcements.PasswordLength(12));
        }
    }
}
