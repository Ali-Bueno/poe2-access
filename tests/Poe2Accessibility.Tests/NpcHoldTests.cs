namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;
    using static Poe2Accessibility.Tests.DatColumnSearchTests;
    using static Check;

    /// <summary>What a held interact does on an NPC: the NpcTalk columns and rows, the catalog lookup, the phrase and the once-an-area gate.</summary>
    public static class NpcHoldTests
    {
        private const int TalkRowSize = 0x130;
        private const int Renly = 0, Varek = 1, Balbala = 2;
        private const int Held = 0, Other = 1;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(ColumnsAreFoundWhereMeasured), ColumnsAreFoundWhereMeasured),
            (nameof(ColumnsFollowAShift), ColumnsFollowAShift),
            (nameof(OnlyTheHeldActionsRowsAreTaken), OnlyTheHeldActionsRowsAreTaken),
            (nameof(OptionsAreJoinedOncePerNpc), OptionsAreJoinedOncePerNpc),
            (nameof(AnActionTableWithoutTheHeldRowFailsTheStep), AnActionTableWithoutTheHeldRowFailsTheStep),
            (nameof(TheCatalogIsLookedUpByPathInTheLanguage), TheCatalogIsLookedUpByPathInTheLanguage),
            (nameof(ThePhraseNamesTheButtonAndTheAction), ThePhraseNamesTheButtonAndTheAction),
            (nameof(AnNpcIsSaidOnceAnArea), AnNpcIsSaidOnceAnArea),
        };

        private static DatTable Npcs() => new DatTableBuilder(0x20)
            .Row(w => w.Text(0, "Metadata/NPC/Four_Act1/Renly")).Row(w => w.Text(0, "Metadata/NPC/League/Conquerors/VarekTown")).Row(w => w.Text(0, "Metadata/NPC/Four_Act2/BalbalaReleased")).Build();

        private static DatTable Actions(string first = NpcHoldColumns.HeldAction) => new DatTableBuilder(0x20).Row(w => w.Text(0, first)).Row(w => w.Text(0, "QuickButtonY")).Build();

        /// <summary>Rows of NpcTalk as the game lays them out; <paramref name="shift"/> moves the label and the quick action.</summary>
        private static DatTable Talk(int shift = 0)
        {
            var builder = new DatTableBuilder(TalkRowSize + shift);
            void Add(int npc, string label, int quick) => builder.Row(w =>
            {
                if (shift != 0)
                {
                    // What a patch left where the key was: no zero bytes, which read as the key of row 0.
                    for (var at = NpcHoldColumns.QuickOffset - 0x20; at < NpcHoldColumns.QuickOffset + shift; at += sizeof(long))
                    {
                        w.Int(at, 123456);
                    }
                }

                w.WideKey(NpcHoldColumns.NpcOffset, npc).Text(NpcHoldColumns.LabelOffset + shift, label).WideKey(NpcHoldColumns.QuickOffset + shift, quick);
            });
            Add(Renly, "Buy or Sell items", Held);
            Add(Varek, "Mission Map", Held);
            Add(Varek, "Mission Map", Held);
            Add(Renly, "Purchase Items", Other);
            Add(Balbala, "Purchase Items", Held);
            Add(Balbala, "Identify Items", Held);
            Add(Renly, "Manage Shop", -1);
            return builder.Build();
        }

        private static void ColumnsAreFoundWhereMeasured()
        {
            var columns = NpcHoldColumns.Find(Talk(), Npcs(), Actions(), "test") ?? throw new Exception("not found");
            Expect(NpcHoldColumns.NpcOffset, columns.Npc, "npc");
            Expect(NpcHoldColumns.LabelOffset, columns.Label, "label");
            Expect(NpcHoldColumns.QuickOffset, columns.Quick, "quick action");
        }

        private static void ColumnsFollowAShift()
        {
            const int shift = 0x10;
            var columns = NpcHoldColumns.Find(Talk(shift), Npcs(), Actions(), "test") ?? throw new Exception("not found");
            Expect(NpcHoldColumns.LabelOffset + shift, columns.Label, "label");
            Expect(NpcHoldColumns.QuickOffset + shift, columns.Quick, "quick action");
        }

        private static void OnlyTheHeldActionsRowsAreTaken()
        {
            var talk = Talk();
            var held = (NpcHoldColumns.Find(talk, Npcs(), Actions(), "test") ?? throw new Exception("not found")).Held(talk);
            Expect("0:0,1:1,1:2,2:4,2:5", string.Join(",", held.Select(pair => $"{pair.Npc}:{pair.Row}")), "held rows");
        }

        private static void OptionsAreJoinedOncePerNpc()
        {
            var options = NpcHoldColumns.Options(new[]
            {
                ("Metadata/NPC/League/Conquerors/VarekTown", "Mission Map"), ("Metadata/NPC/League/Conquerors/VarekTown", "Mission Map"),
                ("Metadata/NPC/Four_Act2/BalbalaReleased", "Comprar objetos"), ("Metadata/NPC/Four_Act2/BalbalaReleased", "Identificar objetos"),
                ("Metadata/NPC/Four_Act1/Renly", string.Empty), (string.Empty, "Nobody"),
            });
            Expect(2, options.Count, "npcs");
            Expect("Mission Map", options["metadata/npc/league/conquerors/varektown"], "one option once");
            Expect("Comprar objetos, Identificar objetos", options["metadata/npc/four_act2/balbalareleased"], "two options");
        }

        private static void AnActionTableWithoutTheHeldRowFailsTheStep() =>
            Expect(true, NpcHoldColumns.Find(Talk(), Npcs(), Actions("QuickButtonY"), "test") == null, "a table that does not start with the held action");

        private static NpcHolds Catalog() => NpcHolds.FromJson(
            "{\"en\":{\"metadata/npc/league/conquerors/varektown\":\"Mission Map\"},\"es\":{\"metadata/npc/league/conquerors/varektown\":\"Mapa de la misión\"}}");

        private static void TheCatalogIsLookedUpByPathInTheLanguage()
        {
            var catalog = Catalog();
            Expect("Mapa de la misión", catalog.Option("Metadata/NPC/League/Conquerors/VarekTown@12", "es"), "Spanish, any case, instance suffix");
            Expect("Mission Map", catalog.Option("Metadata/NPC/League/Conquerors/VarekTown", "de"), "English without the language");
            Expect(string.Empty, catalog.Option("Metadata/NPC/Four_Act1/Nobody", "en"), "an NPC with none");
        }

        private static void ThePhraseNamesTheButtonAndTheAction()
        {
            Expect("hold A, Mission Map", Announcements.HoldTo("A", "Mission Map"), "English");
            Localization.Set("es", new());
            try
            {
                Expect("mantener A, Mapa de la misión", Announcements.HoldTo("A", "Mapa de la misión"), "Spanish");
            }
            finally
            {
                Localization.Set("en", new());
            }
        }

        private static void AnNpcIsSaidOnceAnArea()
        {
            var hints = new HoldHints();
            Expect(true, hints.First(7), "first time");
            Expect(false, hints.First(7), "second time");
            Expect(true, hints.First(8), "another NPC");
            hints.Reset();
            Expect(true, hints.First(7), "a new area");
        }
    }
}
