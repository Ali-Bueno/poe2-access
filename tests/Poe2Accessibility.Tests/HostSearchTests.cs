namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using GameReader.RemoteEnums;
    using GameReader.Utils;
    using static Check;
    using static LayoutSearchTests;

    /// <summary>The host's searches added for the field-protection gaps, on synthetic memory (docs/research/field-protection-audit.md).</summary>
    public static class HostSearchTests
    {
        private const long Heap = 0x20_0000_0000;
        private const long Image = 0x7FF6_0000_0000;
        private const long ImageSize = 0x4C0_0000;
        private const int EntityStride = 0x10000;
        private static readonly string[] ComponentNames = { "Positioned", "Render", "Life", "Actor", "Player" };

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(EntityFieldsWhereMeasuredStayThere), EntityFieldsWhereMeasuredStayThere),
            (nameof(AnEntityListingAnothersComponentsDoesNotLoseTheField), AnEntityListingAnothersComponentsDoesNotLoseTheField),
            (nameof(EntityFieldsAreFoundWhereAPatchMovedThem), EntityFieldsAreFoundWhereAPatchMovedThem),
            (nameof(WhatIsNoEntityGivesNoEntityLayout), WhatIsNoEntityGivesNoEntityLayout),
            (nameof(AMapOfOtherNamesIsNoComponentMap), AMapOfOtherNamesIsNoComponentMap),
            (nameof(TheStateListAndStackAreFoundWhereverTheyMoved), TheStateListAndStackAreFoundWhereverTheyMoved),
            (nameof(PointersThatRepeatAreNoStateList), PointersThatRepeatAreNoStateList),
            (nameof(AValidListStaysWhereMeasured), AValidListStaysWhereMeasured),
            (nameof(AStateAPatchAddedIsCounted), AStateAPatchAddedIsCounted),
            (nameof(AListThatLostAStateStillFits), AListThatLostAStateStillFits),
            (nameof(TheStateObjectIsToldByItsListAndStack), TheStateObjectIsToldByItsListAndStack),
            (nameof(AStackTheGameChangesWhileItIsJudgedBreaksNothing), AStackTheGameChangesWhileItIsJudgedBreaksNothing),
            (nameof(AStateObjectAtTheEndOfItsMemoryIsStillRead), AStateObjectAtTheEndOfItsMemoryIsStillRead),
            (nameof(TheCurrentStateTakesTheNameItsTableGivesNow), TheCurrentStateTakesTheNameItsTableGivesNow),
            (nameof(TooFewBytesAreNoStruct), TooFewBytesAreNoStruct),
            (nameof(TheStateInPlayIsTheOneThatLeadsToAnArea), TheStateInPlayIsTheOneThatLeadsToAnArea),
            (nameof(TheLoadingStateIsWhatCameBeforeTwoNewAreas), TheLoadingStateIsWhatCameBeforeTwoNewAreas),
            (nameof(ElementBaseFieldsWhereMeasuredStayThere), ElementBaseFieldsWhereMeasuredStayThere),
            (nameof(ElementBaseGroupsFollowTheShiftThatFits), ElementBaseGroupsFollowTheShiftThatFits),
            (nameof(AnElementOfAnotherSizeIsNoRoot), AnElementOfAnotherSizeIsNoRoot),
            (nameof(TheRootIsReachedFromAnyElementWhateverItsLayout), TheRootIsReachedFromAnyElementWhateverItsLayout),
            (nameof(TheFocusIsTheSlotThatTakesEachElementFirst), TheFocusIsTheSlotThatTakesEachElementFirst),
            (nameof(AVitalThatGrewInsideIsReadAgain), AVitalThatGrewInsideIsReadAgain),
            (nameof(AGroundItemLeadsToAnItem), AGroundItemLeadsToAnItem),
            (nameof(InventoriesAreFoundByTheItemsInThem), InventoriesAreFoundByTheItemsInThem),
            (nameof(AnInventoryEntryThatChangedIsReadAgain), AnInventoryEntryThatChangedIsReadAgain),
            (nameof(ANameEntryThatChangedIsReadAgain), ANameEntryThatChangedIsReadAgain),
            (nameof(TheInventoryIsNotItsBase), TheInventoryIsNotItsBase),
            (nameof(TheGameMenuIsOpenedAndClosedInPlay), TheGameMenuIsOpenedAndClosedInPlay),
            (nameof(StatesAreNamedFromTheRolesAroundThem), StatesAreNamedFromTheRolesAroundThem),
            (nameof(OnlyABuffIdIsKeptAsABuffName), OnlyABuffIdIsKeptAsABuffName),
        };

        private static void OnlyABuffIdIsKeptAsABuffName()
        {
            foreach (var id in new[] { "herald_of_thunder", "AoD_beam_degen", "hidden_monster", "PoEM_Act1Boss_void_debuff" })
            {
                Expect(true, StructShapes.IsBuffId(id), id);
            }

            foreach (var junk in new[] { string.Empty, "中文字", "flask effect", "a\u0001b", "buff�" })
            {
                Expect(false, StructShapes.IsBuffId(junk), $"'{junk}'");
            }
        }

        private static void TheGameMenuIsOpenedAndClosedInPlay()
        {
            var states = Slots();
            var roles = new GameStateRoles(states);
            var (a, b) = (Heap + 0x9000, Heap + 0xA000);
            roles.See(states[4], a, a);
            roles.See(states[0], 0, a);
            roles.See(states[4], b, b);
            Equal(-1, roles.Escape, "a load from play changes the area");
            roles.See(states[3], 0, b);
            roles.See(states[4], b, b);
            Equal(-1, roles.Escape, "one opening is not proof yet");
            roles.See(states[3], 0, b);
            roles.See(states[4], b, b);
            Equal(3, roles.Escape, "opened in play and closed back to it over the same area, twice");
        }

        private static void StatesAreNamedFromTheRolesAroundThem()
        {
            static string Named(int slots, params (int, int)[] roles) => string.Join(",", GameStateRoles.Names(slots, 13, roles));
            Equal(string.Join(",", Enumerable.Range(0, 13)), Named(13, (0, 0), (3, 3), (4, 4)), "roles where measured");
            Equal(string.Join(",", Enumerable.Range(0, 13)), Named(13), "no role seen yet");
            Equal("0,1,2,-1,3,4,5,6,7,8,9,10,11,12", Named(14, (0, 0), (3, 4), (4, 5)), "a state inserted before the game menu");
            Equal("0,1,2,3,-1,4,5,6,7,8,9,10,11,12", Named(14, (0, 0), (4, 5)), "between roles that disagree, by slot");
            Equal("0,1,2,4,5,6,7,8,9,10,11,12,-1", Named(13, (0, -1), (4, 3)), "after the only role, its shift; before it, by slot");
            Equal("0,1,3,4,5,6,7,8,9,10,11,12,-1", Named(13, (0, -1), (3, 2), (4, 3)), "every state one slot earlier: those before every role stay, until loading is proven");
        }

        private static void AnInventoryEntryThatChangedIsReadAgain()
        {
            var measured = InventoryFields.Measured;
            var game = measured.Entries;
            foreach (var host in new[] { game with { Stride = 0x20, Id = 8, Inventory = 0x10 }, game with { Id = 8, Inventory = 0 }, game with { Stride = 0x30, Id = 0x18, Inventory = 0x20 } })
            {
                var (memory, server) = Inventories(measured, "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1");
                Equal(measured, new InventoryLayoutSearch(memory).Find(server, measured with { Entries = host }), $"an entry the host reads as {host}");
            }

            foreach (var moved in new[] { game with { Stride = 0x20, Id = 8, Inventory = 0x10, Item = 8 }, game with { Stride = 0x28, Item = 0x18 } })
            {
                var at = measured with { Entries = moved };
                var (memory, server) = Inventories(at, "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1");
                Equal(at, new InventoryLayoutSearch(memory).Find(server, measured), $"an entry the game lays out as {moved}");
            }
        }

        private static void ANameEntryThatChangedIsReadAgain()
        {
            var measured = EntityLayout.Measured;
            var game = measured.Entry;
            foreach (var host in new[] { new NameEntryLayout(0x18, 8, 0x10), new NameEntryLayout(0x10, 8, 0), new NameEntryLayout(0x28, 0x10, 0x20) })
            {
                var memory = new FakeMemory();
                var entities = new[] { Entity(memory, 0, measured), Entity(memory, 1, measured) };
                Equal(measured, new EntityLayoutSearch(memory).Find(entities, measured with { Entry = host }), $"a name entry the host reads as {host}");
            }

            foreach (var moved in new[] { new NameEntryLayout(0x18, 8, 0), new NameEntryLayout(0x20, 0, 0x18) })
            {
                var memory = new FakeMemory();
                var at = measured with { Entry = moved };
                var entities = new[] { Entity(memory, 0, at), Entity(memory, 1, at) };
                Equal(at, new EntityLayoutSearch(memory).Find(entities, measured), $"a name entry the game lays out as {moved}");
            }

            Equal(game, new EntityLayoutSearch(new FakeMemory()).Find(Array.Empty<long>(), measured).Entry, "nothing to judge it on");
        }

        private static void TheInventoryIsNotItsBase()
        {
            // Read from its second pointer, 0x10 before the inventory, an inventory still fits with every field 0x10 later.
            var measured = InventoryFields.Measured;
            var (memory, server) = Inventories(measured, "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1");
            var host = measured with { Entries = measured.Entries with { Inventory = measured.Entries.Inventory + 8 } };
            Equal(measured, new InventoryLayoutSearch(memory).Find(server, host), "the pointer the base pointer sits beside");
        }

        private static void InventoriesAreFoundByTheItemsInThem()
        {
            var measured = InventoryFields.Measured;
            foreach (var shift in new[] { 0, 8, -0x18 })
            {
                var at = new InventoryFields(measured.Players + shift, measured.Inventories - shift, measured.Boxes + shift, measured.Cells + shift);
                var (memory, server) = Inventories(at, "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1");
                Equal(at, new InventoryLayoutSearch(memory).Find(server, measured), $"inventory fields moved by {shift:X}");
            }

            var (monsters, address) = Inventories(measured, "Metadata/Monsters/FungusZombie/FungusZombieFungalmancer");
            Equal(new InventoryFields(-1, -1, -1, -1), new InventoryLayoutSearch(monsters).Find(address, measured), "cells that hold no item");
        }

        /// <summary>Server data with one player and three inventories (12 x 5 with an item, 5 x 1 empty, 2 x 4 with the same item twice).</summary>
        private static (FakeMemory Memory, long Server) Inventories(InventoryFields at, string itemPath)
        {
            var memory = new FakeMemory();
            var (server, players, player, entries, item, entity) = (Heap + 0x300000, Heap + 0x301000, Heap + 0x302000, Heap + 0x303000, Heap + 0x304000, Heap + 0x305000);
            var serverBody = new byte[InventoryFields.Measured.Players + InventoryLayoutSearch.Reach];
            Put(serverBody, at.Players, players, players + 8, players + 8);
            memory.Blocks[server] = serverBody;
            memory.Blocks[players] = BitConverter.GetBytes(player);
            var playerBody = new byte[InventoryFields.Measured.Inventories + InventoryLayoutSearch.Reach];
            var sizes = new[] { (12, 5), (5, 1), (2, 4) };
            var stride = at.Entries.Stride;
            Put(playerBody, at.Inventories, entries, entries + (sizes.Length * stride), entries + (sizes.Length * stride));
            memory.Blocks[player] = playerBody;
            var entryBytes = new byte[sizes.Length * stride];
            for (var i = 0; i < sizes.Length; i++)
            {
                var inventory = Heap + 0x310000 + (i * 0x1000);
                var cells = inventory + 0x800;
                BitConverter.TryWriteBytes(entryBytes.AsSpan((i * stride) + at.Entries.Id), i + 1);
                Put(entryBytes, (i * stride) + at.Entries.Inventory, inventory, inventory - 0x10);
                var body = new byte[InventoryFields.Measured.Cells + InventoryLayoutSearch.Reach];
                BitConverter.TryWriteBytes(body.AsSpan(at.Boxes), sizes[i].Item1);
                BitConverter.TryWriteBytes(body.AsSpan(at.Boxes + 4), sizes[i].Item2);
                var count = sizes[i].Item1 * sizes[i].Item2;
                Put(body, at.Cells, cells, cells + (count * 8), cells + (count * 8));
                memory.Blocks[inventory] = body;
                var slots = new byte[count * 8];
                if (i != 1)
                {
                    Put(slots, 0, item, item);
                }

                memory.Blocks[cells] = slots;
            }

            memory.Blocks[entries] = entryBytes;
            var cell = new byte[InventoryLayoutSearch.CellBytes];
            Put(cell, at.Entries.Item, entity);
            memory.Blocks[item] = cell;
            memory.Paths[entity] = itemPath;
            return (memory, server);
        }

        private static void AGroundItemLeadsToAnItem()
        {
            var memory = new FakeMemory();
            memory.Paths[Heap + 0x100] = "Metadata/Items/Currency/CurrencyRerollRare";
            memory.Paths[Heap + 0x200] = "Metadata/Monsters/FungusZombie/FungusZombieFungalmancer";
            var block = new byte[0x80];
            Put(block, 0x8, Heap + 0x200, 0, 0, 0, Heap + 0x100);
            Equal(0x28, StructShapes.Nearest(0x30, 8, block.Length - 8, at => StructShapes.IsItemEntity(block, at, memory)), "the item, not the monster beside it");
            Equal(false, StructShapes.IsItemEntity(block, 0x8, memory), "a monster is no item");
        }

        private static void AVitalThatGrewInsideIsReadAgain()
        {
            const long component = Heap + 0x7000;
            foreach (var (back, total) in new[] { (8, 0x2C), (0x10, 0x34), (8, 0x1C) })
            {
                var block = new byte[0x600];
                foreach (var (at, life) in new[] { (0x1B0, 812), (0x208, 120), (0x248, 0), (0x2E8, 0), (0x338, 30) })
                {
                    Put(block, at + back, component);
                    BitConverter.TryWriteBytes(block.AsSpan(at + total), life + 100);
                    BitConverter.TryWriteBytes(block.AsSpan(at + total + 4), life);
                }

                // A start 8 bytes later with the measured pair reads the same bytes: only the gap between the two says the layout.
                var found = StructShapes.VitalLayout(block, component, 8, 0x2C, 4, 3);
                Equal((int?)(total - back), found?.Total - found?.BackPointer, $"vitals with the back-pointer at {back:X} and the total at {total:X}");
            }

            Equal(((int, int)?)null, StructShapes.VitalLayout(new byte[0x600], component, 8, 0x2C, 4, 3), "no vital at all");

            // Full vitals with the total 4 bytes early: the measured places read each current as a total and a 0 after it.
            var early = new byte[0x600];
            foreach (var (at, pool) in new[] { (0x1B0, 500), (0x208, 120), (0x248, 30) })
            {
                Put(early, at + 8, component);
                BitConverter.TryWriteBytes(early.AsSpan(at + 0x28), pool);
                BitConverter.TryWriteBytes(early.AsSpan(at + 0x2C), pool);
            }

            var measuredReads = StructShapes.Vitals(early, component, 8, 0x2C, 0x30);
            Equal(0, StructShapes.Full(early, measuredReads, 0x2C, 4), "no vital reads full one field late");
            Equal(((int, int)?)(8, 0x28), StructShapes.VitalLayout(early, component, 8, 0x2C, 4, 3, true), "full vitals place the total");

            // 0.5.5f, a hurt player with mana spent: no vital is full where measured, and each opens with one equal pair.
            const int opening = 27300;
            var hurt = new byte[0x600];
            foreach (var (at, total, current) in new[] { (0x1B0, 504, 361), (0x208, 302, 105), (0x248, 0, 0), (0x2A0, 30, 0), (0x2E8, 0, 0), (0x338, 0, 0) })
            {
                BitConverter.TryWriteBytes(hurt.AsSpan(at), opening);
                BitConverter.TryWriteBytes(hurt.AsSpan(at + 4), opening);
                Put(hurt, at + 8, component);
                BitConverter.TryWriteBytes(hurt.AsSpan(at + 0x2C), total);
                BitConverter.TryWriteBytes(hurt.AsSpan(at + 0x30), current);
            }

            Equal(((int, int)?)null, StructShapes.VitalLayout(hurt, component, 8, 0x2C, 4, 3, true), "the pair every vital opens with is no full vital");
        }

        private static void TheFocusIsTheSlotThatTakesEachElementFirst()
        {
            const int measured = 0x748;
            const int lag = 8;
            const int hovered = 0x18;
            foreach (var shift in new[] { 0, 8, -0x18 })
            {
                var check = new Poe2Accessibility.Services.FocusSlotCheck(measured, lag, hovered);
                var focus = measured + shift;
                int? judged = null;
                long previous = 0;

                // A root-like element that never changes sits out of the way; the previous-focus slot lags one step behind.
                foreach (var element in new long[] { 0x1000, 0x2000, 0x3000, 0x4000, 0x5000, 0x6000 })
                {
                    var slots = new Dictionary<int, long> { [measured + 0x38] = 0x9000, [focus] = element, [focus + lag] = previous, [focus + hovered] = 0 };
                    slots.TryAdd(measured, 0);
                    judged = check.See(slots);
                    previous = element;
                }

                Equal((int?)focus, judged, $"focus moved by {shift:X}");
            }

            var still = new Poe2Accessibility.Services.FocusSlotCheck(measured, lag, hovered);
            for (var look = 0; look < 10; look++)
            {
                still.See(new Dictionary<int, long> { [measured] = 0x1000, [measured + lag] = 0x2000 });
            }

            Equal((int?)null, still.Judged, "a focus that never moves proves nothing");

            // The passive tree: a free cursor fills the hovered slot with new elements while nothing has the focus.
            var tree = new Poe2Accessibility.Services.FocusSlotCheck(measured, lag, hovered);
            for (var node = 1; node <= 20; node++)
            {
                tree.See(new Dictionary<int, long> { [measured] = 0, [measured + lag] = 0x2000, [measured + hovered] = 0x10000 + (node * 0x100) });
            }

            Equal((int?)null, tree.Judged, "the hovered slot is no focus");
        }

        private static void ElementBaseFieldsWhereMeasuredStayThere()
        {
            var measured = UiElementFields.Measured;
            var (memory, root) = UiTree(measured);
            Equal(measured, new UiElementLayoutSearch(memory).Find(root, measured), "element fields that did not move");
        }

        private static void ElementBaseGroupsFollowTheShiftThatFits()
        {
            var measured = UiElementFields.Measured;
            foreach (var (tree, rest) in new[] { (8, 8), (8, 0x18), (-8, 0x10), (0, -0x18) })
            {
                var moved = new UiElementFields(measured.Self + tree, measured.Children + tree, measured.Parent + tree, measured.Position + rest, measured.Flags + rest, measured.Size + rest);
                var (memory, root) = UiTree(moved);
                Equal(moved, new UiElementLayoutSearch(memory).Find(root, measured), $"tree moved {tree:X}, the rest {rest:X}");
            }
        }

        private static void AnElementOfAnotherSizeIsNoRoot()
        {
            var measured = UiElementFields.Measured;
            var (memory, root) = UiTree(measured, 1920);
            Equal(-1, new UiElementLayoutSearch(memory).Find(root, measured).Size, "an element 1920 wide is no root");
        }

        private static void TheRootIsReachedFromAnyElementWhateverItsLayout()
        {
            var measured = UiElementFields.Measured;
            foreach (var shift in new[] { 0, 8, 0x18 })
            {
                // Self, children and parent all moved: nothing reads as an element where measured.
                var moved = new UiElementFields(measured.Self + shift, measured.Children + shift, measured.Parent + shift, measured.Position + shift, measured.Flags + shift, measured.Size + shift);
                var (memory, root) = UiTree(moved);
                var search = new UiElementLayoutSearch(memory);
                Equal(root, search.RootAbove(root + 0x4000), $"from a grandchild, fields moved {shift:X}");
                Equal(root, search.RootAbove(root + 0x2000), "from a layer");
                Equal(root, search.RootAbove(root), "the root is its own top");
                Equal(moved, search.Find(search.RootAbove(root + 0x4000), measured), "and the fields are judged on the root found");
            }

            var (plain, top) = UiTree(measured);
            plain.Blocks[Heap + 0x900000] = new byte[UiElementLayoutSearch.BlockBytes];
            Equal(0L, new UiElementLayoutSearch(plain).RootAbove(Heap + 0x900000), "an object that does not hold its own address is no element");
            Equal(0L, new UiElementLayoutSearch(plain).RootAbove(Heap + 0x123450), "memory that cannot be read");

            // The head of an empty list or map points at itself, where an element has its virtual table: a state holds many,
            // and each taken for an element would use up one of the few climbs a search is given.
            var head = Heap + 0x910000;
            plain.Blocks[head] = new byte[UiElementLayoutSearch.BlockBytes];
            Put(plain.Blocks[head], 0, head, head, head);
            Equal(0L, new UiElementLayoutSearch(plain).RootAbove(head), "an empty container's head is no element");

            // An element that points at another one which does not list it: no parent, so it is its own top.
            var orphan = top + 0x9000;
            Element(plain, measured, orphan, top, Array.Empty<long>(), true, 100);
            Equal(orphan, new UiElementLayoutSearch(plain).RootAbove(orphan), "a parent is one that lists the element among its children");
        }

        /// <summary>A UI root laid out as <paramref name="at"/> says, with three layers (one hidden) and a grandchild.</summary>
        private static (FakeMemory Memory, long Root) UiTree(UiElementFields at, float width = 2560)
        {
            var memory = new FakeMemory();
            var root = Heap + 0x200000;
            var layers = new[] { root + 0x1000, root + 0x2000, root + 0x3000 };
            Element(memory, at, root, 0, layers, true, width);
            Element(memory, at, layers[0], root, new[] { root + 0x4000 }, true, 800);
            Element(memory, at, layers[1], root, Array.Empty<long>(), false, 800);
            Element(memory, at, layers[2], root, Array.Empty<long>(), true, 800);
            Element(memory, at, root + 0x4000, layers[0], Array.Empty<long>(), true, 100);
            return (memory, root);
        }

        private static void Element(FakeMemory memory, UiElementFields at, long address, long parent, long[] children, bool visible, float width)
        {
            var body = new byte[UiElementLayoutSearch.BlockBytes];
            Put(body, 0, Heap + 0x900000); // the vtable
            Put(body, at.Self, address);
            var storage = address + 0x800;
            Put(body, at.Children, storage, storage + (children.Length * 8), storage + (children.Length * 8));
            Put(body, at.Parent, parent);
            Put(body, at.Position, 0, 0);
            BitConverter.TryWriteBytes(body.AsSpan(at.Position + 0x18), 1f);
            BitConverter.TryWriteBytes(body.AsSpan(at.Flags), visible ? 0x00502EF4u : 0x00502EF4u & ~(1u << 0x0B));
            body[at.Flags + 0xA] = parent == 0 ? (byte)3 : (byte)2;
            BitConverter.TryWriteBytes(body.AsSpan(at.Size), width);
            BitConverter.TryWriteBytes(body.AsSpan(at.Size + 4), 1600f);
            memory.Blocks[address] = body;
            if (children.Length > 0)
            {
                var vector = new byte[children.Length * 8];
                for (var i = 0; i < children.Length; i++)
                {
                    Put(vector, i * 8, children[i]);
                }

                memory.Blocks[storage] = vector;
            }
        }

        private static void TheStateListAndStackAreFoundWhereverTheyMoved()
        {
            var measured = GameStateFields.Measured;
            foreach (var shift in new[] { 0, 8, -8, 0x18 })
            {
                var (memory, block, _) = StateObject(measured.Stack + shift, measured.States + shift);
                Equal(new GameStateFields(measured.Stack + shift, measured.States + shift), GameStateLayout.Locate(block, measured, memory), $"state fields moved by {shift:X}");
            }
        }

        private static void PointersThatRepeatAreNoStateList()
        {
            var (memory, block, _) = StateObject(GameStateFields.Measured.Stack, GameStateFields.Measured.States);
            for (var slot = 0; slot < 13; slot++)
            {
                Put(block, GameStateFields.Measured.States + (slot * 0x10), Heap + 0x500, Heap + 0x600);
            }

            Equal(new GameStateFields(-1, -1), GameStateLayout.Locate(block, GameStateFields.Measured, memory), "one state thirteen times");
        }

        private static void TheStateInPlayIsTheOneThatLeadsToAnArea()
        {
            var states = Slots();
            var roles = new GameStateRoles(states);
            roles.See(states[6], 0, 0);
            Equal((-1, -1), (roles.InGame, roles.AreaLoading), "a login screen says nothing");
            roles.See(states[5], Heap + 0x9000, Heap + 0x9000);
            Equal((5, -1), (roles.InGame, roles.AreaLoading), "the state that leads to an area is in play");
        }

        private static void TheLoadingStateIsWhatCameBeforeTwoNewAreas()
        {
            var states = Slots();
            var roles = new GameStateRoles(states);
            var (a, b, c) = (Heap + 0x9000, Heap + 0xA000, Heap + 0xB000);
            roles.See(states[4], a, a);
            roles.See(states[3], 0, a);
            roles.See(states[4], a, a);
            Equal(-1, roles.AreaLoading, "a menu over the same area loads nothing");

            // Loading, then a wait that already holds the new area: the area pointer changed while the loading state was current.
            roles.See(states[0], 0, a);
            roles.See(states[7], 0, b);
            roles.See(states[4], b, b);
            Equal(-1, roles.AreaLoading, "one new area is not proof yet");
            roles.See(states[0], 0, 0);
            roles.See(states[7], 0, c);
            roles.See(states[4], c, c);
            Equal((4, 0), (roles.InGame, roles.AreaLoading), "the state current while the area changed, not the wait after it");
            Equal((int?)null, roles.WholeShift, "both roles where measured");

            // Every state three slots later: both roles say so.
            var shifted = new GameStateRoles(states);
            foreach (var area in new[] { a, b, c })
            {
                shifted.See(states[3], 0, 0);
                shifted.See(states[7], area, area);
            }

            Equal(((int, int))(7, 3), (shifted.InGame, shifted.AreaLoading), "roles three slots later");
            Equal((int?)3, shifted.WholeShift, "the whole list reads three slots off");
        }

        private static void TooFewBytesAreNoStruct()
        {
            var size = System.Runtime.CompilerServices.Unsafe.SizeOf<GameOffsets.Objects.UiElement.UiElementBaseOffset>();
            Equal(size, HostStructs.Size<GameOffsets.Objects.UiElement.UiElementBaseOffset>(), "a struct no patch moved takes its own size");
            Equal(false, HostStructs.TryRead<GameOffsets.Objects.UiElement.UiElementBaseOffset>(new byte[size - 1], out _), "a byte short");
            var block = new byte[size];
            Put(block, 8, Heap);
            Equal((true, new IntPtr(Heap)), (HostStructs.TryRead<GameOffsets.Objects.UiElement.UiElementBaseOffset>(block, out var element), element.Self), "read as laid out");
        }

        private static void AValidListStaysWhereMeasured()
        {
            var measured = GameStateFields.Measured;
            var (memory, block, states) = StateObject(measured.Stack, measured.States);

            // The last slot not used yet and an aligned pointer pair before the list: a slot earlier reads one state more.
            Put(block, measured.States + (12 * 0x10), 0, 0);
            Put(block, measured.States - 0x10, Heap + 0x7000, Heap + 0x7800);
            Equal(measured, GameStateLayout.Locate(block, measured, memory), "the measured list, not the longer one a slot off");
        }

        private static void AStateAPatchAddedIsCounted()
        {
            var measured = GameStateFields.Measured;
            var (memory, block, states) = StateObject(measured.Stack, measured.States);
            Equal(13, GameStateLayout.States(block, measured.States)!.Length, "thirteen as measured: what follows the list is no state");

            // Two more states after the thirteen, and the game is in the last one.
            var (added, last) = (Heap + 0x60000, Heap + 0x61000);
            Put(block, measured.States + (13 * 0x10), added, added + 0x800, last, last + 0x800);
            memory.Pointers[Heap + 0x30000 + 0x10] = last;
            Equal(measured, GameStateLayout.Locate(block, measured, memory), "found though the current state is a new one");
            var counted = GameStateLayout.States(block, measured.States)!;
            Equal((15, last), (counted.Length, counted[14]), "every state the game has, the new ones last");
            Equal(states[4], counted[4], "the old ones where they were");
        }

        private static void AListThatLostAStateStillFits()
        {
            var measured = GameStateFields.Measured;
            var (memory, block, _) = StateObject(measured.Stack, measured.States);

            // The thirteenth slot now belongs to whatever follows the list: a counter, not a pointer.
            Put(block, measured.States + (12 * 0x10), 7, 0);
            Equal(measured, GameStateLayout.Locate(block, measured, memory), "twelve states are a list");
            Equal(12, GameStateLayout.States(block, measured.States)!.Length, "the list ends where the states do");
        }

        private static void TheStateObjectIsToldByItsListAndStack()
        {
            var measured = GameStateFields.Measured;
            bool Is(byte[] block, FakeMemory memory) => GameStateLayout.IsStateObject(block, memory, Image, Image + ImageSize);
            foreach (var shift in new[] { 0, 0x40, 0x98 })
            {
                var (memory, block, _) = StateObject(measured.Stack + shift, measured.States + shift);
                Equal(true, Is(block, memory), $"a state object with its fields {shift:X} from where measured");
            }

            var (other, bytes, states) = StateObject(measured.Stack, measured.States);
            other.Pointers[Heap + 0x30000 + 0x10] = Heap + 0x999990;
            Equal(false, Is(bytes, other), "a list whose stack leads to none of its states");
            Equal(false, Is(new byte[GameStateLayout.BlockBytes], other), "an empty object");
            var noise = new byte[GameStateLayout.BlockBytes];
            for (var at = 0; at < noise.Length; at += 8)
            {
                Put(noise, at, Heap + 0x500000 + (at * 0x20));
            }

            Equal(false, Is(noise, other), "a table of distinct pointers with no stack that leads into it");

            // What a search took for it while the game was starting (2026-11-10): an allocator's table, the right shape
            // and nothing virtual in it.
            var (heap, table, _) = StateObject(measured.Stack, measured.States);
            Put(table, 0, 0);
            Equal(false, Is(table, heap), "an object with no virtual table of its own");
            var (plain, list, slots) = StateObject(measured.Stack, measured.States);
            plain.Pointers[slots[6]] = plain.Pointers[slots[7]];
            Equal(false, Is(list, plain), "two states of one class");
            plain.Pointers[slots[6]] = Heap + 0x10;
            Equal(true, Is(list, plain), "one slot that is no state leaves ten that are");
            plain.Pointers[slots[4]] = Heap + 0x20;
            Equal(false, Is(list, plain), "the current state is not virtual");
            var (few, sparse, some) = StateObject(measured.Stack, measured.States);
            foreach (var slot in new[] { 0, 3, 5, 6 })
            {
                few.Pointers.Remove(some[slot]);
            }

            Equal(false, Is(sparse, few), "seven virtual objects are too few for the states");
            Equal(true, states.Length == 13 && Is(StateObject(measured.Stack, measured.States).Block, StateObject(measured.Stack, measured.States).Memory), "and the real thing still passes");
        }

        private static void AStackTheGameChangesWhileItIsJudgedBreaksNothing()
        {
            // A list that moved is judged at several places, each against the stack's top, which is read from the game: the
            // game may free the stack between two of those reads. Read once, every place is judged against the same top.
            var measured = GameStateFields.Measured;
            var moved = new GameStateFields(measured.Stack + 0x18, measured.States + 0x18);
            var top = Heap + 0x30000 + 0x10;
            for (var good = 0; good < 8; good++)
            {
                var (memory, block, _) = StateObject(moved.Stack, moved.States);
                var found = GameStateLayout.Locate(block, measured, new ReadsThatStop(memory, top, good));
                Equal(good == 0 ? new GameStateFields(-1, -1) : moved, found, $"the top readable {good} time(s), then gone");
                Equal(good >= 2, GameStateLayout.IsStateObject(block, new ReadsThatStop(memory, top, good), Image, Image + ImageSize), $"told as the state object only with its top still there ({good})");
            }
        }

        private static void AStateObjectAtTheEndOfItsMemoryIsStillRead()
        {
            // A read fails whole. The object is shorter than the block judged (0x148 bytes: the allocation in its pattern)
            // and can be the last thing before memory that cannot be read.
            const int ObjectBytes = 0x148;
            var measured = GameStateFields.Measured;
            var (memory, block, _) = StateObject(measured.Stack, measured.States);
            var last = Heap + 0x71000 - ObjectBytes;
            memory.Blocks[last] = block[..ObjectBytes];
            var read = GameStateLayout.ReadBlock(memory, last);
            Equal(ObjectBytes, read.Length, "read as far as its page goes");
            Equal(measured, GameStateLayout.Locate(read, measured, memory), "its fields found in what was read");
            Equal(true, GameStateLayout.IsStateObject(read, memory, Image, Image + ImageSize), "and told as the state object");

            memory.Blocks[Heap + 0x72000] = block;
            Equal(GameStateLayout.BlockBytes, GameStateLayout.ReadBlock(memory, Heap + 0x72000).Length, "an object with memory after it is read whole");
            memory.Blocks[Heap + 0x74000 - 0x100] = new byte[0x1000];
            Equal(GameStateLayout.BlockBytes, GameStateLayout.ReadBlock(memory, Heap + 0x74000 - 0x100).Length, "across two pages that both read");
            Equal(0, GameStateLayout.ReadBlock(memory, Heap + 0x80000).Length, "nothing there");
            Equal(0, GameStateLayout.ReadBlock(memory, Heap + 0x81000 - 0x40).Length, "nothing there, near the end of a page");
        }

        private static void TheCurrentStateTakesTheNameItsTableGivesNow()
        {
            // A patch put a state before the one in play: it comes named by its slot, the game menu's, and a second later its
            // role names it, with no change of state in between.
            var (menu, play) = (new IntPtr(Heap + 0x44000), new IntPtr(Heap + 0x45000));
            var names = new Dictionary<IntPtr, GameStateTypes> { [IntPtr.Zero] = GameStateTypes.CreditsState, [menu] = GameStateTypes.InGameState, [play] = GameStateTypes.EscapeState };
            Equal(GameStateTypes.EscapeState, GameStateRoles.CurrentName(names, play, true, GameStateTypes.LoadingState), "named by its slot as it comes");
            (names[menu], names[play]) = (GameStateTypes.EscapeState, GameStateTypes.InGameState);
            Equal(GameStateTypes.InGameState, GameStateRoles.CurrentName(names, play, false, GameStateTypes.EscapeState), "and by its role once that is seen");

            Equal(GameStateTypes.GameNotLoaded, GameStateRoles.CurrentName(names, new IntPtr(Heap + 0x99000), true, GameStateTypes.InGameState), "a new state the table lacks has no name");
            names.Remove(play);
            Equal(GameStateTypes.InGameState, GameStateRoles.CurrentName(names, play, false, GameStateTypes.InGameState), "a table read short takes no name away");
            names[play] = GameStateTypes.InGameState;
            Equal(GameStateTypes.InGameState, GameStateRoles.CurrentName(names, play, false, GameStateTypes.GameNotLoaded), "a state that came before its list was read is named when the list is");
            Equal(GameStateTypes.GameNotLoaded, GameStateRoles.CurrentName(names, IntPtr.Zero, false, GameStateTypes.GameNotLoaded), "no state yet is not the unused slots' name");
        }

        /// <summary>Memory in which one address reads only the first few times.</summary>
        private sealed class ReadsThatStop : GameReader.RemoteObjects.States.InGameStateObjects.IAreaMemory
        {
            private readonly FakeMemory memory;
            private readonly long address;
            private int left;

            public ReadsThatStop(FakeMemory memory, long address, int good)
            {
                (this.memory, this.address, this.left) = (memory, address, good);
            }

            public byte[] Read(long address, int size) =>
                address == this.address && this.left-- <= 0 ? Array.Empty<byte>() : this.memory.Read(address, size);

            public string EntityPath(long entity) => this.memory.EntityPath(entity);

            public string WideText(long address) => this.memory.WideText(address);
        }

        private static long[] Slots()
        {
            var states = new long[13];
            for (var slot = 0; slot < states.Length; slot++)
            {
                states[slot] = slot is 1 or 2 ? 0 : Heap + 0x40000 + (slot * 0x1000); // 0.5.5f: two unused slots after the first
            }

            return states;
        }

        /// <summary>A game state object with its stack at <paramref name="stack"/> (current: slot 4) and its list at <paramref name="list"/>.</summary>
        private static (FakeMemory Memory, byte[] Block, long[] States) StateObject(int stack, int list)
        {
            var memory = new FakeMemory();
            var block = new byte[GameStateLayout.BlockBytes];
            var states = Slots();
            for (var slot = 0; slot < states.Length; slot++)
            {
                Put(block, list + (slot * 0x10), states[slot], states[slot] == 0 ? 0 : states[slot] + 0x800);
            }

            var entries = Heap + 0x30000;
            Put(block, stack, entries, entries + 0x20, entries + 0x40);
            memory.Pointers[entries + 0x10] = states[4];

            // The object and each state begin with a virtual table in the image, each state its own (0.5.5f, live).
            Put(block, 0, Image + 0x2F884D0);
            for (var slot = 0; slot < states.Length; slot++)
            {
                if (states[slot] != 0)
                {
                    memory.Pointers[states[slot]] = Image + 0x3160000 + (slot * 0x600);
                }
            }

            // After the list a pointer with no control block (0.5.5f); before the stack, a vector whose last entry is no state.
            Put(block, list + 0xD0, Heap + 0x700, 0);
            Put(block, stack + 0x18, entries + 0x100, entries + 0x120, entries + 0x120);
            return (memory, block, states);
        }

        private static void EntityFieldsWhereMeasuredStayThere()
        {
            var memory = new FakeMemory();
            var measured = EntityLayout.Measured;
            var entities = new[] { Entity(memory, 0, measured), Entity(memory, 1, measured) };
            Equal(measured, new EntityLayoutSearch(memory).Find(entities, measured), "entity fields that did not move");
            Equal(true, new EntityLayoutSearch(memory).ReadsPath(entities[0], measured), "the path read where measured");
        }

        private static void AnEntityListingAnothersComponentsDoesNotLoseTheField()
        {
            // Vastiri Outskirts, 2026-11-11: corpses 870-872 listed one Transitionable; "no encuentro qué es cada cosa a tu alrededor".
            var memory = new FakeMemory();
            var measured = EntityLayout.Measured;
            var entities = new[] { Entity(memory, 0, measured), Entity(memory, 1, measured), Entity(memory, 2, measured) };
            for (var i = 0; i < ComponentNames.Length; i++)
            {
                memory.Pointers[entities[2] + 0x7000 + (i * 0x100) + 8] = entities[1]; // its components point back at another entity
            }

            Equal(measured, new EntityLayoutSearch(memory).Find(entities, measured), "the others hold the field where measured");
            for (var i = 0; i < ComponentNames.Length; i++)
            {
                memory.Pointers[entities[0] + 0x7000 + (i * 0x100) + 8] = entities[2];
                memory.Pointers[entities[1] + 0x7000 + (i * 0x100) + 8] = entities[2];
            }

            Equal(-1, new EntityLayoutSearch(memory).Find(entities, measured).Components, "no entity holds its own: the field is not where measured");
        }

        private static void EntityFieldsAreFoundWhereAPatchMovedThem()
        {
            var measured = EntityLayout.Measured;
            foreach (var shift in new[] { 8, 0x18, -8 })
            {
                var memory = new FakeMemory();
                var moved = new EntityLayout(measured.Details + 8, measured.Path + shift, measured.Components + 0x18, measured.LookUp + shift, measured.NameMap - 0x18);
                var entities = new[] { Entity(memory, 0, moved), Entity(memory, 1, moved) };
                Equal(moved, new EntityLayoutSearch(memory).Find(entities, measured), $"entity fields moved by {shift:X}");
                Equal(false, new EntityLayoutSearch(memory).ReadsPath(entities[0], measured), "the path no longer read where measured");
            }
        }

        private static void WhatIsNoEntityGivesNoEntityLayout()
        {
            var memory = new FakeMemory();
            memory.Blocks[Heap] = new byte[EntityLayoutSearch.BlockBytes];
            Put(memory.Blocks[Heap], 0, Heap + 0x100, Heap + 0x200, Heap + 0x300, Heap + 0x300);
            var found = new EntityLayoutSearch(memory).Find(new[] { Heap, 0L }, EntityLayout.Measured);
            Equal(new EntityLayout(-1, -1, -1, -1, -1), found, "a block of pointers that lead nowhere");
        }

        private static void AMapOfOtherNamesIsNoComponentMap()
        {
            var memory = new FakeMemory();
            var measured = EntityLayout.Measured;
            var entity = Entity(memory, 0, measured, new[] { "Unheard", "Whatever", "Nothing" });
            var found = new EntityLayoutSearch(memory).Find(new[] { entity }, measured);
            Equal((measured.Details, measured.Components, -1), (found.Details, found.Components, found.LookUp), "component names none of which is known");
            var odd = new FakeMemory();
            var shaped = Entity(odd, 0, measured, new[] { "abc_def", "x", "Render" });
            Equal(-1, new EntityLayoutSearch(odd).Find(new[] { shaped }, measured).LookUp, "a known name among names that are no components");
        }

        /// <summary>Entity <paramref name="index"/> laid out as <paramref name="at"/> says, with its details, path, lookup and components.</summary>
        private static long Entity(FakeMemory memory, int index, EntityLayout at, string[]? names = null)
        {
            names ??= ComponentNames;
            var entity = Heap + 0x100000 + (index * EntityStride);
            var (details, text, lookUp, entries, vector) = (entity + 0x1000, entity + 0x2000, entity + 0x3000, entity + 0x4000, entity + 0x5000);
            var body = new byte[EntityLayoutSearch.BlockBytes];
            Put(body, 0, entity + 0x8000); // the vtable, a pointer that leads nowhere readable
            Put(body, at.Details, details);
            Put(body, at.Components, vector, vector + (names.Length * 8), vector + (names.Length * 8));
            memory.Blocks[entity] = body;

            var path = "Metadata/Monsters/FungusZombie/FungusZombieFungalmancer";
            var detailsBody = new byte[EntityLayoutSearch.BlockBytes];
            Put(detailsBody, at.Path, text, 0, path.Length, 0x3F);
            Put(detailsBody, at.LookUp, lookUp);
            memory.Blocks[details] = detailsBody;
            memory.Texts[text] = path;

            var stride = at.Entry.Stride;
            var lookUpBody = new byte[EntityLayoutSearch.BlockBytes];
            Put(lookUpBody, at.NameMap, entries, entries + (names.Length * stride), entries + (names.Length * stride));
            memory.Blocks[lookUp] = lookUpBody;

            var map = new byte[names.Length * stride];
            var components = new byte[names.Length * 8];
            for (var i = 0; i < names.Length; i++)
            {
                var name = entity + 0x6000 + (i * 0x40);
                var bytes = new byte[0x40];
                Encoding.ASCII.GetBytes(names[i]).CopyTo(bytes, 0);
                memory.Blocks[name] = bytes;
                Put(map, (i * stride) + at.Entry.Name, name);
                BitConverter.TryWriteBytes(map.AsSpan((i * stride) + at.Entry.Index), names.Length - 1 - i);
                var component = entity + 0x7000 + (i * 0x100);
                Put(components, i * 8, component);
                memory.Pointers[component + 8] = entity;
            }

            memory.Blocks[entries] = map;
            memory.Blocks[vector] = components;
            return entity;
        }
    }
}
