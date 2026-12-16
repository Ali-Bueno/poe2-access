namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>Path of Building's pure parts: the character file, the act's penalty, item text and slots, the helper's answer, the release found.</summary>
    public static class PathOfBuildingTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheFileHoldsTheTreeWeaponSetsAndAttributes), TheFileHoldsTheTreeWeaponSetsAndAttributes),
            (nameof(TheEnemyIsTheAreasLevelUnlessSet), TheEnemyIsTheAreasLevelUnlessSet),
            (nameof(AWhatIfChangesOnlyItsCopy), AWhatIfChangesOnlyItsCopy),
            (nameof(TheBiggestSkillHasTheMostSupports), TheBiggestSkillHasTheMostSupports),
            (nameof(ThePenaltyIsTheActsAndTheHideoutKeepsTheLast), ThePenaltyIsTheActsAndTheHideoutKeepsTheLast),
            (nameof(ItemTextCarriesItsRunes), ItemTextCarriesItsRunes),
            (nameof(SlotsFollowTheInventoryAndTheClass), SlotsFollowTheInventoryAndTheClass),
            (nameof(TheAnswerIsReadPerVersion), TheAnswerIsReadPerVersion),
            (nameof(ChangesAreTheNumbersThatMoved), ChangesAreTheNumbersThatMoved),
            (nameof(TheReleaseIsTakenOnlyFromItsRepository), TheReleaseIsTakenOnlyFromItsRepository),
            (nameof(ASkillLeftOutIsNotInAllSkillsDamage), ASkillLeftOutIsNotInAllSkillsDamage),
            (nameof(SkillsLeftOutAreRememberedPerCharacter), SkillsLeftOutAreRememberedPerCharacter),
            (nameof(TheMenuKeepsItsPlaceWhenAListChanges), TheMenuKeepsItsPlaceWhenAListChanges),
            (nameof(OptionsAreReadFromTheAnswer), OptionsAreReadFromTheAnswer),
            (nameof(OptionsStepAndComeBackToTheDefault), OptionsStepAndComeBackToTheDefault),
            (nameof(SkillPartsReadStepAndWrite), SkillPartsReadStepAndWrite),
            (nameof(StagesFlasksJewelsAndQuality), StagesFlasksJewelsAndQuality),
            (nameof(OptionsSetAreWrittenPerCharacter), OptionsSetAreWrittenPerCharacter),
        };

        private static PoBCharacter Mercenary(PoBEnemy? enemy = null, int areaLevel = 30) => new(
            "Mercenary",
            30,
            new HashSet<int> { 100, 200, 300, 26297 },
            new Dictionary<int, int> { [200] = 1, [300] = 2, [999] = 1 },
            new Dictionary<int, char> { [26297] = 's', [555] = 'd' },
            new Dictionary<string, string> { ["Gloves"] = "Rarity: RARE\nRope Cuffs\n" },
            new[]
            {
                new PoBSkill(new PoBGem("Metadata/Items/Gem/SkillGemExplosiveGrenade", 10), Array.Empty<PoBGem>()),
                new PoBSkill(new PoBGem("Metadata/Items/Gem/SkillGemGasGrenade", 8), new[] { new PoBGem("Metadata/Items/Gem/SupportGemA", 1) }),
            },
            2,
            -10,
            areaLevel,
            enemy ?? new PoBEnemy(0, PoBEnemy.NoBoss, false));

        private static void TheFileHoldsTheTreeWeaponSetsAndAttributes()
        {
            var xml = Mercenary().ToXml();
            Expect(true, xml.Contains("<Spec treeVersion=\"LATEST\" nodes=\"100,200,300,26297\">"), "nodes, sorted");
            Expect(true, xml.Contains("<WeaponSet1 nodes=\"200\"/><WeaponSet2 nodes=\"300\"/>"), "weapon sets of taken nodes only");
            Expect(true, xml.Contains("strNodes=\"26297\" dexNodes=\"\" intNodes=\"\""), "attribute choices of taken nodes only");
            Expect(true, xml.Contains("className=\"Mercenary\"") && xml.Contains("mainSocketGroup=\"2\""), "class and skill");
            Expect(true, xml.Contains("gemId=\"Metadata/Items/Gem/SkillGemGasGrenade\" level=\"8\""), "gem level");
            Expect(true, xml.Contains("<Slot name=\"Gloves\" itemId=\"1\"/>"), "item slot");
            Equal(2, xml.Split("includeInFullDPS=\"true\"").Length - 1, "every skill counts in all skills' damage");
            Expect(true, xml.Contains("<Input name=\"resistancePenalty\" number=\"-10\"/>"), "penalty");
        }

        private static void TheEnemyIsTheAreasLevelUnlessSet()
        {
            Expect(true, Mercenary().ToXml().Contains("<Input name=\"enemyLevel\" number=\"30\"/>"), "area level");
            var set = Mercenary(new PoBEnemy(75, PoBEnemy.PinnacleBoss, true)).ToXml();
            Expect(true, set.Contains("number=\"75\"") && set.Contains("string=\"Pinnacle\"") && set.Contains("conditionEnemyRareOrUnique"), "set enemy");
            Expect(false, Mercenary(areaLevel: 0).ToXml().Contains("enemyLevel"), "no level known: Path of Building's own");
        }

        private static void AWhatIfChangesOnlyItsCopy()
        {
            var character = Mercenary();
            var taken = character.WithNodes(new[] { 400 }, new[] { 200 }, 2);
            Expect(true, taken.Nodes.Contains(400) && !taken.Nodes.Contains(200) && taken.WeaponSets[400] == 2 && !taken.WeaponSets.ContainsKey(200), "taken and refunded");
            Expect(true, character.Nodes.Contains(200) && !character.Nodes.Contains(400), "the character is unchanged");
            var bare = character.Wearing("Gloves", string.Empty);
            Expect(false, bare.Items.ContainsKey("Gloves"), "empty text takes the item off");
            Expect(true, character.Items.ContainsKey("Gloves"), "still worn in the original");
        }

        private static void TheBiggestSkillHasTheMostSupports()
        {
            Equal(2, PoBCharacter.BiggestSkill(Mercenary().Skills), "the one with a support");
            Equal(0, PoBCharacter.BiggestSkill(Array.Empty<PoBSkill>()), "no skills");
        }

        private static void ThePenaltyIsTheActsAndTheHideoutKeepsTheLast()
        {
            Equal(0, PoBPenalty.Of("G1_1", false, null), "act 1");
            Equal(-20, PoBPenalty.Of("G3_town", false, null), "act 3 town");
            Equal(-30, PoBPenalty.Of("HideoutFelled", true, -30), "hideout keeps the last act's");
            Equal(-60, PoBPenalty.Of("HideoutFelled", true, null), "hideout with nothing before");
            Equal(-60, PoBPenalty.Of("MapCrypt", false, -10), "a map is the endgame's");
            Equal(0, PoBPenalty.ActOf("G10"), "not an act id");
        }

        private static void ItemTextCarriesItsRunes()
        {
            var text = PoBItems.Text("RARE", string.Empty, "Rope Cuffs", 0, Array.Empty<string>(), new[] { "+30 to maximum Life" }, false, new[] { "Desert Rune", null });
            Expect(true, text.Contains("Sockets: S S\nRune: Desert Rune\nRune: None\n"), "sockets and runes");
            Expect(true, text.Contains("+30 to maximum Life"), "mods");
            Expect(false, PoBItems.Text("NORMAL", string.Empty, "Rope Cuffs", 0, Array.Empty<string>(), Array.Empty<string>(), false).Contains("Sockets"), "no sockets");
        }

        private static void SlotsFollowTheInventoryAndTheClass()
        {
            Equal(PoBItems.MainHand, PoBItems.SlotOf("Weapon1", 0, "Crossbow"), "main hand");
            Equal("Helmet", PoBItems.SlotOf("Helm1", 0, "Helmet"), "helmet");
            Expect(true, PoBItems.SlotsFor("Ring").SequenceEqual(new[] { PoBItems.Ring1, PoBItems.Ring2 }), "a ring fits either");
            Expect(true, PoBItems.SlotsFor("One Hand Mace").SequenceEqual(new[] { PoBItems.MainHand, PoBItems.OffHand }), "a one-handed weapon either hand");
            Expect(true, PoBItems.SlotsFor("Crossbow").SequenceEqual(new[] { PoBItems.MainHand }), "a two-handed weapon the main hand");
            Expect(true, PoBItems.TakesBothHands("Bow") && PoBItems.KeepsOffHand("Bow", "Quiver") && !PoBItems.KeepsOffHand("Crossbow", "Quiver"), "a bow keeps its quiver");
            Equal(0, PoBItems.SlotsFor("SoulCore").Count, "a rune is not worn");
        }

        private static void TheAnswerIsReadPerVersion()
        {
            var (versions, error) = PoBResult.Read(new[] { "version=0.26.0", "v1.ok=1", "v1.Life=502", "v1.MainSkill=Explosive Grenade", "v2.error=^1bad | item", "ok=1" });
            Equal(null, error, "the run finished");
            Equal(2, versions.Count, "two versions");
            Expect(502.0, versions[0]["Life"], "life");
            Equal("Explosive Grenade", versions[0].MainSkill, "skill");
            Equal("bad: item", versions[1].Error, "colour codes out");
            Equal("no result", PoBResult.Read(new[] { "v1.ok=1" }).Error, "a run that never finished");
            Equal("lua says no", PoBResult.Read(new[] { "error=lua says no" }).Error, "the run's error");
        }

        private static void ChangesAreTheNumbersThatMoved()
        {
            var before = new PoBNumbers(new Dictionary<string, string> { ["ok"] = "1", ["CombinedDPS"] = "100", ["FullDPS"] = "150", ["Life"] = "500", ["FireResist"] = "20" });
            var after = new PoBNumbers(new Dictionary<string, string> { ["ok"] = "1", ["CombinedDPS"] = "112", ["FullDPS"] = "150", ["Life"] = "500.2", ["FireResist"] = "0" });
            var changes = PoBResult.Changes(before, after);
            Expect(true, changes.Select(change => change.Name).SequenceEqual(new[] { "CombinedDPS", "FireResist" }), "damage first, an unchanged total and a fraction of life are no change");
        }

        private static void TheReleaseIsTakenOnlyFromItsRepository()
        {
            const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
            string Answer(string url) =>
                $"{{\"tag_name\":\"v0.26.0\",\"assets\":[{{\"name\":\"{PoBInstall.PortableAsset}\",\"browser_download_url\":\"{url}\",\"digest\":\"sha256:{Hash}\"}}]}}";
            var found = PoBInstall.ParseLatest(Answer($"https://github.com/{PoBInstall.Repository}/releases/download/v0.26.0/{PoBInstall.PortableAsset}"));
            Equal("v0.26.0", found.Tag, "tag");
            Equal(Hash, found.Sha256, "hash");
            var refused = false;
            try
            {
                PoBInstall.ParseLatest(Answer($"https://example.com/{PoBInstall.PortableAsset}"));
            }
            catch (Exception error) when (error is InvalidOperationException or FormatException or System.IO.InvalidDataException)
            {
                refused = true;
            }

            Expect(true, refused, "an address elsewhere is refused");
        }
    
        private static void ASkillLeftOutIsNotInAllSkillsDamage()
        {
            var character = Mercenary();
            var xml = (character with { Skills = new[] { character.Skills[0] with { Counted = false }, character.Skills[1] } }).ToXml();
            Equal(1, xml.Split("includeInFullDPS=\"false\"").Length - 1, "the skill left out");
            Equal(1, xml.Split("includeInFullDPS=\"true\"").Length - 1, "the skill counted");
        }

        private static void SkillsLeftOutAreRememberedPerCharacter()
        {
            var lines = new List<string>();
            Equal(false, PoBSkillChoices.Toggle(lines, "kehgan", "Metadata/Items/Gem/SkillGemGasGrenade"), "left out");
            Equal(true, PoBSkillChoices.LeftOut(lines, "kehgan").Contains("Metadata/Items/Gem/SkillGemGasGrenade"), "remembered");
            Equal(0, PoBSkillChoices.LeftOut(lines, "hairin").Count, "another character counts it");
            Equal(true, PoBSkillChoices.Toggle(lines, "kehgan", "Metadata/Items/Gem/SkillGemGasGrenade"), "counted again");
            Equal(0, lines.Count, "nothing left");
        }

        private static void TheMenuKeepsItsPlaceWhenAListChanges()
        {
            SettingsCursor.Node List(int count) => new(Enumerable.Repeat(SettingsCursor.Node.Setting, count).ToArray());
            var cursor = new SettingsCursor(new SettingsCursor.Node(new[] { List(2), List(5) }));
            cursor.Move(1);
            cursor.Enter();
            cursor.Move(3);
            Equal("1,3", string.Join(",", cursor.Path), "on the fourth skill");
            cursor.Reshape(new SettingsCursor.Node(new[] { List(2), List(5) }));
            Equal("1,3", string.Join(",", cursor.Path), "same shape: same place");
            cursor.Reshape(new SettingsCursor.Node(new[] { List(2), List(2) }));
            Equal("1,1", string.Join(",", cursor.Path), "a shorter list: its last entry");
            Equal((2, 2), cursor.Place, "place in the shorter list");
        }
    
        private static readonly string[] Answer =
        {
            "v1.ok=1",
            "option=conditionEnemyShocked\tcheck\tFor Effective DPS\tIs the enemy Shocked?\t\t\tLets 'against Shocked Enemies' apply.",
            "option=questAct 1ClearfellBeira\tcheck\tQuest Rewards\tAct 1: Clearfell\ttrue\t\tBeira. +10% to Cold Resistance",
            "option=deliriousPercentage\tlist\tEnemy Stats\tDelirious Effect:\t0\t#0:None|20Percent:20% Delirious\t",
            "option=multiplierRage\tcount\tWhen In Combat\tRage:\t\t\t",
            "option=broken\tlist\tGeneral\tNo answers\tx\t\t",
            "ok=1",
        };

        private static void OptionsAreReadFromTheAnswer()
        {
            var options = PoBOptions.Read(Answer);
            Equal(4, options.Count, "a list without answers is left out");
            Equal("Delirious Effect", options[2].Name, "the colon left off");
            Expect(true, options[2].Choices[0].IsNumber && !options[2].Choices[1].IsNumber, "a number's answer");
            Equal("Beira. +10% to Cold Resistance", options[1].Tooltip, "tooltip");
        }

        private static void StagesFlasksJewelsAndQuality()
        {
            var stages = PoBStages.Read(new[] { "stages=Metadata/Items/Gems/SkillGemSuperchargedSlam\t3", "stages=x\t1", "stages=y\tz" });
            Equal(1, stages.Count, "a skill of one stage or no number is left out");
            Equal("2", PoBStages.Step(stages[0], null, 1), "a stage up");
            Equal("3", PoBStages.Step(stages[0], "3", 1), "held at the most");
            Equal(null, PoBStages.Step(stages[0], "2", -1), "back to 1, Path of Building's own");
            var skills = new[] { new PoBSkill(new PoBGem("Metadata/Items/Gems/SkillGemSuperchargedSlam", 6, 20), Array.Empty<PoBGem>()) };
            var staged = PoBStages.Apply(skills, stages, new Dictionary<string, string> { [PoBStages.Stored("Metadata/Items/Gems/SkillGemSuperchargedSlam")] = "9" });
            Equal(3, staged[0].Skill.Stages, "no more than the most");
            var character = Mercenary().Wearing("Charm 1", "Rarity: NORMAL\nTopaz Charm\nTopaz Charm").Wearing("Flask 1", "Rarity: NORMAL\nLesser Life Flask\nLesser Life Flask")
                .Wearing(PoBCharacter.JewelSlotPrefix + "11753", "Rarity: MAGIC\nEmerald\nEmerald\n+10 to Dexterity") with
            {
                Skills = staged,
                InUse = new HashSet<string> { "Charm 1" },
            };
            var xml = character.ToXml();
            Expect(true, xml.Contains("quality=\"20\""), "gem quality");
            Expect(true, xml.Contains("skillStageCount=\"3\""), "stages written");
            Expect(true, xml.Contains("<Slot name=\"Charm 1\" itemId=\"") && xml.Contains("\" active=\"true\"/>"), "a charm in use");
            Expect(false, xml.Contains("<Slot name=\"Flask 1\" itemId=\"2\" active"), "a flask not in use");
            var jewelId = character.Items.Keys.OrderBy(slot => slot, StringComparer.Ordinal).ToList().IndexOf(PoBCharacter.JewelSlotPrefix + "11753") + 1;
            Expect(true, xml.Contains($"<Sockets><Socket nodeId=\"11753\" itemId=\"{jewelId}\"/></Sockets></Spec>"), "a jewel in its socket, by its item's id");
            Expect(false, xml.Contains("<Slot name=\"Jewel"), "a jewel is no slot of the item set");
        }

        private static void SkillPartsReadStepAndWrite()
        {
            var parts = PoBParts.Read(new[] { "parts=Metadata/Items/Gems/SkillGemPerforate\tPerforatePlayer\tStrikes|Drill|Blood Waves", "parts=x\ty\tOne", "v1.Life=5" });
            Equal(1, parts.Count, "a skill of one part is left out");
            Equal("Blood Waves", parts[0].Labels[2], "label");
            Equal("2", PoBParts.Step(parts[0], null, 1), "the next part");
            Equal(null, PoBParts.Step(parts[0], "3", 1), "round to the first, the default");
            Equal("3", PoBParts.Step(parts[0], null, -1), "back round to the last");
            var skills = new[] { new PoBSkill(new PoBGem("Metadata/Items/Gems/SkillGemPerforate", 6), Array.Empty<PoBGem>()) };
            var chosen = PoBParts.Apply(skills, parts, new Dictionary<string, string> { ["Metadata/Items/Gems/SkillGemPerforate"] = "3" });
            Equal(3, chosen[0].Skill.Part, "part applied");
            var xml = (Mercenary() with { Skills = chosen }).ToXml();
            Expect(true, xml.Contains("<StatSetIndex grantedEffect=\"PerforatePlayer\" index=\"3\"/>"), "part written as Path of Building reads it");
            Expect(false, Mercenary().ToXml().Contains("StatSetIndex"), "no part, nothing written");
        }

        private static void OptionsStepAndComeBackToTheDefault()
        {
            var options = PoBOptions.Read(Answer);
            Equal("true", PoBOptions.Step(options[0], null, 1), "a switch on");
            Equal(null, PoBOptions.Step(options[0], "true", 1), "off again is the default");
            Equal("false", PoBOptions.Step(options[1], null, -1), "a quest reward not taken");
            Equal("20Percent", PoBOptions.Step(options[2], null, 1), "the next answer");
            Equal(null, PoBOptions.Step(options[2], "20Percent", 1), "round to the default");
            Equal("1", PoBOptions.Step(options[3], null, 1), "a count from nothing");
            Equal(null, PoBOptions.Step(options[3], "1", -1), "back to nothing");
            Equal(null, PoBOptions.Step(options[3], null, -1), "a count stays at 0");
            Equal("15", PoBOptions.Step(options[3], "10", 1), "a bigger step from 10");
            Equal("9", PoBOptions.Step(options[3], "10", -1), "the smaller step coming down");
        }

        private static void OptionsSetAreWrittenPerCharacter()
        {
            var options = PoBOptions.Read(Answer);
            var lines = new List<string>();
            PoBOptions.Set(lines, "kehgan", "questAct 1ClearfellBeira", "false");
            PoBOptions.Set(lines, "kehgan", "deliriousPercentage", "0");
            PoBOptions.Set(lines, "kehgan", "multiplierRage", "20");
            PoBOptions.Set(lines, "hairin", "conditionEnemyShocked", "true");
            var inputs = PoBOptions.Inputs(options, PoBOptions.Values(lines, "kehgan"));
            Expect(true, inputs.SequenceEqual(new[]
            {
                new PoBInput("questAct 1ClearfellBeira", "boolean", "false"),
                new PoBInput("deliriousPercentage", "number", "0"),
                new PoBInput("multiplierRage", "number", "20"),
            }), "this character's values, a number's answer as a number");
            var xml = (Mercenary() with { Inputs = inputs }).ToXml();
            Expect(true, xml.Contains("<Input name=\"questAct 1ClearfellBeira\" boolean=\"false\"/>"), "written");
            PoBOptions.Set(lines, "kehgan", "multiplierRage", null);
            Equal(false, PoBOptions.Values(lines, "kehgan").ContainsKey("multiplierRage"), "forgotten");
        }
    }
}
