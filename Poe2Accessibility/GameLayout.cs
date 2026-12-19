namespace Poe2Accessibility
{
    /// <summary>
    ///     Every memory offset this plugin derived itself, in one place, each with its provenance.
    ///     Offsets that GameHelper2 already publishes are used through its GameOffsets structs instead.
    ///     Validation method for all of them: UI tree dumps of the live game (docs/research/evidence/),
    ///     diffed across screens and across joystick focus moves. PoE2 0.5.5b, 2026-09-14.
    /// </summary>
    public static class GameLayout
    {
        // Properties with a setter are where they were measured until LayoutProbe or InGameFields finds them moved by a
        // game update (docs/compatibility.md); constants are checked only by the readings that use them.
        /// <summary>Fields of a UI element beyond what GameHelper2's UiElementBaseOffset covers.</summary>
        public static class Element
        {
            /// <summary>std::wstring, layout control name ("login_button", "textField"...). 888/4104 nodes on the login dump.</summary>
            public static int NameOffset { get; internal set; } = 0x98;

            /// <summary>std::wstring, font face; present on text-bearing elements only.</summary>
            public static int FontOffset { get; internal set; } = 0xC0;

            /// <summary>std::wstring, display text WITH markup ("save &lt;&lt;xbox_button_x&gt;&gt;"). Label/text-field subclass only (0x700-byte objects, no children).</summary>
            public static int TextWithTagsOffset { get; internal set; } = 0x358;

            /// <summary>std::wstring, display text with markup stripped (tags become spaces). This is what gets spoken.</summary>
            public static int TextOffset { get; internal set; } = 0x490;

            /// <summary>std::wstring, second copy of the stripped text; used as a consistency check.</summary>
            public static int TextCopyOffset { get; internal set; } = 0x538;

            /// <summary>
            ///     Packed ARGB colour of a label's text: an unaffordable vendor price FFE40000, "Buy Item" FFBDBD9A, stat
            ///     lines FFA0A0A0 (four labels of one item tooltip diffed, 2026-10-23).
            /// </summary>
            public static int TextColorOffset { get; internal set; } = 0x838;

            /// <summary>Flags bit set on every interactive widget (buttons, combo boxes, text fields) and nothing else.</summary>
            public static int InteractiveFlagBit { get; internal set; } = 0x1B;

            /// <summary>
            ///     In game, set on what the controller cursor can land on (in-game controls lack <see cref="InteractiveFlagBit"/>):
            ///     equipment slots, Skills rows, the spirit panel and the slots of the skill bind screen, and on nothing
            ///     else of those panels (bind screen dump, 2026-10-24).
            /// </summary>
            public static int NavigableFlagBit { get; internal set; } = 0x0E;

            /// <summary>Flags bit set on elements that accept typed text (combo boxes and text fields).</summary>
            public static int TextInputFlagBit { get; internal set; } = 0x10;

            /// <summary>Panel title ("Inventory", "Skills", "Passives", "Stash"…); the only strings found there in game dumps.</summary>
            public const int PanelTitleOffset = 0x2E8;

            /// <summary>
            ///     std::vector of entries (0x18 bytes, 0x20 from 1.0) whose first qword is a tooltip root element: its parent is the owner
            ///     but it is not among the owner's children; the game shows the focused element's tooltip (2026-10-23).
            /// </summary>
            public static int TooltipsOffset { get; internal set; } = 0x120;

            /// <summary>Every UI element points at its state's UI manager here (2026-10-23).</summary>
            public static int ManagerOffset { get; internal set; } = 0x90;

            /// <summary>Text-field placeholder ("Type your character name here..."), the only label some fields have (2026-10-23).</summary>
            public const int PlaceholderOffset = 0x8F8;

            /// <summary>Set while a control can be used: the terms window's Continue gained it when I Agree was ticked (2026-10-23).</summary>
            public static int EnabledFlagBit { get; internal set; } = 0x0D;

            /// <summary>Bytes of an element worth scanning for subclass strings (click sounds); labels are 0x700 bytes.</summary>
            public const int ProbeBytes = 0x800;

            /// <summary>
            ///     Check-box subclass: byte that is 1 while ticked, 0 otherwise. Found by diffing two research records of
            ///     the same options-menu check box taken before and after toggling it (2026-09-15 03:53); the two
            ///     bytes after it stayed 1 (other bool properties).
            /// </summary>
            public const int CheckBoxStateOffset = 0x612;
        }

        /// <summary>
        ///     Image elements: +0x240 points to a shared texture resource whose +0x8 std::wstring is the art key,
        ///     e.g. "Art/.../UIImages/Common/Gamepad/XboxOne/Button4.dds|0,0,58,58|0" (hint-bar glyphs and ~1700
        ///     in-game images, 2026-10-23). Some element classes keep two floats there, hence the key checks.
        /// </summary>
        public static class Image
        {
            /// <summary>
            ///     In a symbol button of the Atlas bookmark editor: the texture of the symbol it shows (MapPinsWindow/MapPinBreach.dds),
            ///     beside its popup art at +0x510 and its selection frame at +0x520 (live 2026-11-30, the 12 buttons read; the key is checked).
            /// </summary>
            public const int MapPinSymbolTextureOffset = 0x530;

            /// <summary>
            ///     In the Cosmetics panel's slot and tile icons: the texture of the cosmetic shown (Art/2DItems/Pets/GhostDog.dds),
            ///     where the common image classes' +0x240/+0x238 are empty (dump and peek 2026-12-03, the slot and its list tile; the key is checked).
            /// </summary>
            public const int CosmeticTextureOffset = 0x2D0;

            public static int TextureOffset { get; internal set; } = 0x240;

            /// <summary>Same pointer in the smaller image class of the skill bar's button glyphs (TriggerLeft.dds …, 2026-10-23).</summary>
            public static int AltTextureOffset { get; internal set; } = 0x238;
            public const int TextureKeyOffset = 0x8;
            public const string ArtPrefix = "Art/";
            public const string TextureMarker = ".dds|";

            /// <summary>Currency item icons; a vendor price is this icon beside the amount (2026-10-23).</summary>
            public const string CurrencyArtPrefix = "Art/2DItems/Currency/";

            /// <summary>
            ///     Quest reward icons, one per kind ("RewardSupportGem", "RewardGold"…; twelve in the 0.5.5e bundles, listed
            ///     with tools/Poe2UiExtract paths).
            /// </summary>
            public const string QuestRewardArtPrefix = "Art/2DItems/QuestItems/Reward";

            /// <summary>Gold's icon: "Art/2DItems/Currency/Ruthless/CoinPileTier1.dds" on prices and the inventory's gold counter.</summary>
            public const string GoldArtMarker = "/CoinPile";
        }

        /// <summary>
        ///     The Trial of the Sekhemas' floor in memory (measured live 2026-11-12 on 0.5.5f against a picture of the map: 45 links
        ///     of 45; docs/research/trials-and-campaign.md §1.5). Nothing here is believed alone: the links must fit the map on
        ///     screen (<see cref="Services.TrialMap.Fits"/>) and an effect's Id must be one the game's tables hold, so a field a
        ///     patch moves reads as nothing instead of as something else. These offsets are where the search starts, not
        ///     where it ends: when they no longer fit, the links are found again by their shape
        ///     (<see cref="Services.TrialFloorLocator.Find"/>) and what a run carries by the Ids its keys name, and the log
        ///     says where they stand now ("Trial floor: found…", "Trial effects: found…") so these can be brought up to date.
        /// </summary>
        public static class TrialFloor
        {
            /// <summary>On an ancestor of the room buttons (the window's content, three above the columns' container): the floor's pointer.</summary>
            public const int HolderOffset = 0x3A0;

            /// <summary>How far up from a room the holder is looked for.</summary>
            public const int HolderHops = 7;

            /// <summary>The floor's std::vector of columns, each a std::vector of rooms (at its start) followed by 8 bytes.</summary>
            public const int ColumnsOffset = 0x1F8;
            public const int ColumnSize = 0x20;
            public const int RoomsOffset = 0x0;

            /// <summary>A room: the begin and end of its ways at +0x0 and +0x8, a byte each, the row it leads to in the next column.</summary>
            public const int RoomSize = 0x38;
            public const int WaysOffset = 0x0;

            /// <summary>
            ///     A byte a column: the row of the room the player took there, <see cref="NoRoom"/> where none yet. At +0x230 of
            ///     the floor, kept as its distance from the columns it follows so that it moves with them.
            /// </summary>
            public const int PathAfterColumns = 0x38;
            public const int PathColumns = 8;
            public const byte NoRoom = 0xFF;

            /// <summary>
            ///     On the map's canvas (a child of the element holding it and the columns' container): a std::vector of the lines
            ///     drawn, one a link, 0x18 bytes each: two points of two floats, then how it is painted. Where the search for
            ///     them starts (<see cref="Services.TrialMapLines"/>).
            /// </summary>
            public const int LinesOffset = 0x2C8;
            public const int LineSize = 0x18;

            /// <summary>On a slot of what a run carries: a std::vector of keys, each a row of SanctumPersistentEffects then its table.</summary>
            public const int SlotEffectsOffset = 0x2F0;
            public const int KeySize = 0x10;
            public const int MaxEffects = 32;

            /// <summary>How much of a slot is searched for that vector once it is not where it was measured.</summary>
            public const int SlotWindow = 0x800;

            /// <summary>The most characters of a row's Id ("AfflictionHideRoomEncounter"), the string its first field points to.</summary>
            public const int EffectIdChars = 96;
        }

        /// <summary>
        ///     Slider subclass (0x410-byte objects). Validated across the options menu (2026-09-15): Sharpness
        ///     150 in [0,1000] is displayed "15%", Scene Brightness 500 in [0,1000] is "+ 0.0", volumes 100 in [0,100].
        /// </summary>
        public static class Slider
        {
            public const int ValueOffset = 0x37C;
            public const int MaxOffset = 0x388;
            public const int MinOffset = 0x38C;
        }

        /// <summary>
        ///     Combo-box subclass (0x800-byte objects). Validated across 16 options-menu combos (2026-09-15):
        ///     the selected index is always below the entry count (Item Filter 0 of 1, Input Method 2 of 3 =
        ///     controller). Entry layout inside the 16-byte records is probed live (ComboBoxReader).
        /// </summary>
        public static class ComboBox
        {
            /// <summary>std::vector of 16-byte entries (begin/end/capacity), capacities follow MSVC's growth series at this stride.</summary>
            public const int ItemsVectorOffset = 0x688;

            /// <summary>Second, parallel vector with the same element count (contents unknown, probed too).</summary>
            public const int ParallelVectorOffset = 0x6A0;

            public const int EntryStride = 16;

            /// <summary>int64 selected (committed) index; high dword always 0.</summary>
            public const int SelectedIndexOffset = 0x518;

            /// <summary>Second {index, tagged pointer} record right after the first; hypothesis: the entry highlighted while the list is open.</summary>
            public const int HighlightIndexOffset = 0x528;

            /// <summary>Byte, 1 while the combo is open (in-game options open in place: A, the D-pad steps, A or B); VSync and Mode, 2026-10-24.</summary>
            public const int OpenFlagOffset = 0x538;

            public const int MaxEntries = 256;
        }

        /// <summary>NPC component (2026-10-24, Clearfell).</summary>
        public static class NpcComponent
        {
            /// <summary>
            ///     Dat reference {row, file} to the MiscAnimated.dat row of the marker over the NPC's head: row +0 → the
            ///     id "NPCQuestMarker" (Quest_Indicator effect) on RenlyIntro, null on the seven other town NPCs. +0x50 on 0.5.5;
            ///     +0x60 since 1.0, where +0x50 holds another MiscAnimated row ("NonQuestMandatory" on the hideout's NPCs): the
            ///     search found it there with the "NPCQuestMarker" Id in two sessions on 2026-12-12, the hideout read +0x50 so
            ///     on build 27351993 (2026-12-13).
            /// </summary>
            public static int MarkerRowOffset { get; internal set; } = 0x60;

            public const string QuestMarkerId = "NPCQuestMarker";

            /// <summary>
            ///     Byte, 1 while A talks to it and it cannot be attacked, 0 while it is a foe: the server's "Friendly" (exe 0.5.5f:
            ///     debug dump 0x1DA4060, interact test 0x1A7CB5, attack test 0x1A78A9; docs/research/exe-layouts.md, talk or fight).
            /// </summary>
            public const int FriendlyOffset = 0x20;
        }

        /// <summary>
        ///     Entity Actor component: heavy stun buildup ("poise" in Stats.dat) is the first of three entries of 0x1C bytes
        ///     from 0x4D8 — {int 5, float 8.0, int 0, int threshold, int buildup, float, float seconds before it decays}. The
        ///     threshold (24 for a 13-life urchin, 40 for a 20-life wolf, 60 for a 36-life hag) and the buildup, which rises
        ///     with every hit, blocked ones too, decays and empties as the heavy stun lands (54 of 60, then a hit: stunned),
        ///     from the stun traces of 2026-10-26.
        /// </summary>
        public static class ActorComponent
        {
            public const int MeasuredPoiseHead = 0x4E8;

            public static int PoiseThresholdOffset { get; internal set; } = 0x4F4;

            public static int PoiseOffset { get; internal set; } = 0x4F8;

            /// <summary>std::vector of the actor's skills, 16-byte entries whose first pointer is an ActiveSkillDetails (GameHelper ActorOffsets.ActiveSkillsPtr).</summary>
            public const int MeasuredSkillsOffset = 0xB28;

            /// <summary>Where the skills stand in this build (<see cref="MeasuredSkillsOffset"/> plus what the struct sweep found).</summary>
            public static int SkillsOffset { get; internal set; } = MeasuredSkillsOffset;

            public static int SkillEntrySize { get; internal set; } = 0x10;

            /// <summary>
            ///     std::vector of the actor's skill cooldowns, 0x50-byte entries (GameHelper ActorOffsets.CooldownsPtr,
            ///     ActiveSkillCooldown; docs/research/skill-cooldowns.md).
            /// </summary>
            public const int MeasuredCooldownsOffset = 0xB40;

            /// <summary>Where the cooldowns stand in this build (<see cref="MeasuredCooldownsOffset"/> plus what the struct sweep found).</summary>
            public static int CooldownsOffset { get; internal set; } = MeasuredCooldownsOffset;

            public static int CooldownEntrySize { get; internal set; } = 0x50;

            /// <summary>Cooldown entry: std::vector of the uses now recharging, one 16-byte element each.</summary>
            public static int CooldownUsesOffset { get; internal set; } = 0x10;

            public const int CooldownUseSize = 0x10;

            /// <summary>Cooldown entry: int32 uses the skill holds; with that many recharging it cannot be used.</summary>
            public static int CooldownMaxUsesOffset { get; internal set; } = 0x30;

            /// <summary>Cooldown entry: int32 the cooldown's length, ms (research only).</summary>
            public static int CooldownTimeOffset { get; internal set; } = 0x34;

            /// <summary>Cooldown entry: uint32 id of its skill, the one at <see cref="SkillSlot.SkillIdOffset"/>.</summary>
            public static int CooldownSkillIdOffset { get; internal set; } = 0x3C;
        }

        /// <summary>Components told by their name alone: the reader has no class for them.</summary>
        public static class Components
        {
            /// <summary>
            ///     What a hideout's editor places. Its services carry it too (the waypoint does in every area, the stash, the
            ///     benches), each with a minimap icon; a decoration has none ("Piedrecitas costeras 1", "Mesa de campamento 5":
            ///     42 of them in the owner's hideout, entities dump of 2026-11-28).
            /// </summary>
            public const string HideoutDoodad = "HideoutDoodad";
        }

        /// <summary>Entity Render component.</summary>
        public static class RenderComponent
        {
            /// <summary>std::wstring display name ("Wounded Man"; for the player, the class: "Witch"), 2026-10-23.</summary>
            public static int NameOffset { get; internal set; } = 0x160;

            /// <summary>
            ///     On a Ritual's altar: how far the sacrifice has gone, the float the shader parameter RitualSacrificePercent is fed
            ///     from (0x170D90F: F3 0F 10 88 6C 04 00 00), eased toward the entity's variable <c>ritual_sacrifice_percent</c> by
            ///     the Render tick (0x16B2CB5 fetches it by its hash 0x460E6134, which the study reproduced); exe of 0.5.5f,
            ///     2026-11-14. Whether it runs to 1 or to 100 is not known: logged, nothing is said from it yet.
            /// </summary>
            public static int RitualSacrificeOffset { get; internal set; } = 0x46C;
        }

        /// <summary>
        ///     Entity Targetable component. GameHelper's flags (+0x51…) read zero for everything in 0.5.5e; in a
        ///     Clearfell dump (2026-10-23) +0x69 is 1 for what is in play (Renly, Una, stash, waypoint, bench, exit,
        ///     players) and 0 for story variants of the same NPC that are not (HoodedMentorInjured, UnaVisitedAct2).
        /// </summary>
        public static class TargetableComponent
        {
            public static int IsTargetableOffset { get; internal set; } = 0x69;

            /// <summary>
            ///     1 on the one entity A uses now, the one whose label shows the A glyph (GameHelper's
            ///     IsTargettedByPlayer +0x53, moved like the flag above): the waypoint the character stood on, then the
            ///     notice board walked up to (Clearfell Encampment, 2026-10-24).
            /// </summary>
            public static int IsTargetedOffset { get; internal set; } = 0x6B;

            /// <summary>
            ///     0 while the quest has not reached the thing: five bytes after the in-play flag, as in GameHelper's
            ///     TargetableOffsets (IsTargetable 0x51, MeetsQuestState 0x56), so it moves with it. In 47 entity dumps
            ///     (2026-11-05 to 11-11) 0 only on the Grelwood's rune seals before their step, a reforging bench and a
            ///     relic locker not yet unlocked; 1 on the other 823 targetable entities.
            /// </summary>
            public static int MeetsQuestStateOffset => IsTargetableOffset + 5;

            /// <summary>
            ///     1 when the player can attack it: the file's <c>attackable</c> (type data +0x17), copied by the constructor one byte
            ///     before the in-play flag (exe 0.5.5f, 2026-11-16: 0x17E843A; the attack test 0x1A7720 reads it). In 47 entity dumps
            ///     1 on all 313 living targetable monsters and players, 0 on all 186 NPCs and chests.
            /// </summary>
            public static int AttackableOffset => IsTargetableOffset - 1;
        }

        /// <summary>
        ///     Entity Transitionable component (pool of 0x128 bytes). The state is one byte counted from 1, the object as built, to the
        ///     <c>num_states</c> of its file, which the type data keeps as a byte. Read from the exe of 0.5.5f as a file (2026-11-14,
        ///     docs/research/exe-layouts.md): the constructor stores 1 there (0x1E0D33B: 41 C6 80 20 01 00 00 01) and the type data
        ///     beside it (0x1E0D334), the game's own script function GetTransitionState reads it (0x2073F11: 0F B6 80 20 01 00 00),
        ///     Transition compares it with the count (0x209D13D: 3A 81 B0 00 00 00) and its debug dump prints both after
        ///     "Transitionable state: ". Upstream had a short here. In a running game (Clearfell Encampment, 2026-11-14) six objects
        ///     read 1 or 2 of 2, the count of an empty block; <see cref="Services.Transitions.Judge"/> refuses a pair of bytes that
        ///     cannot be a state and its count.
        /// </summary>
        public static class TransitionableComponent
        {
            public static int StateOffset { get; internal set; } = 0x120;

            /// <summary>The pointer to the type's data, shared by every object of the file.</summary>
            public static int TypeOffset { get; internal set; } = 0x118;

            /// <summary>In the type's data: the file's <c>num_states</c>, 2 to 127.</summary>
            public static int TypeCountOffset { get; internal set; } = 0xB0;
        }

        /// <summary>
        ///     Entity Shrine component (pool of 0x68 bytes): the row of Shrines.dat the server sent, which is the shrine's kind (every
        ///     shrine is one object file). The network reader stores it (0x1DF981C: 48 89 56 28) with the table's handle after it
        ///     (+0x30, what upstream took for the row), and the shrine's popup reads the pair back (0xE74412: 48 8B 51 28); exe of
        ///     0.5.5f, 2026-11-14, docs/research/exe-layouts.md. Not yet seen in a running game: <see cref="Services.ShrineRow"/>
        ///     believes the row's Id only when the catalog of the game's files knows it.
        /// </summary>
        public static class ShrineComponent
        {
            public static int RowOffset { get; internal set; } = 0x28;
        }

        /// <summary>
        ///     The ground item's WorldItem component, which is the game's ClientWorldItem (pool of 0xB8 bytes, named at 0x3D630). It
        ///     keeps the loot filter's verdict for its item. The game's own test (vtable 0x33CE098 slot 0xC8, 0x17E2E60) hides the item
        ///     when the "hide all filtered ground items" option is on, <see cref="NeverHiddenOffset"/> and the item's
        ///     <see cref="ItemNeverHiddenOffset"/> are clear, and the cached verdict's Hide bit is set. The verdict is cached by
        ///     0x17E2EB0, which tests <see cref="FilterReadyOffset"/> first. Exe build 26744644 (2026-11-23), read as a file; live on
        ///     a helmet hidden by a one-line filter beside a shown spear, 2026-11-28 (docs/research/item-filter.md).
        /// </summary>
        public static class WorldItemComponent
        {
            /// <summary>The filter's verdict, copied from the evaluator's result (0x17E2F14); bit 0 is Hide (the Hide block's handler sets it, 0x21BD217).</summary>
            public static int FilterResultOffset { get; internal set; } = 0x70;

            /// <summary>Non-zero once the verdict above is computed for the current filter; a filter reload clears it (0xE4CF1F), and the verdict is stale until then.</summary>
            public static int FilterReadyOffset { get; internal set; } = 0xB0;

            /// <summary>Set by the item's setter (0x1E10829) for items the filter never hides, such as quest items.</summary>
            public static int NeverHiddenOffset { get; internal set; } = 0x54;

            /// <summary>
            ///     A byte of the item entity (WorldItem +0x28) that keeps the item shown (0x17E2E89: cmp byte ptr [rax+0x2E], 0 in the
            ///     game's own test). Its meaning is not known and only that one site reads it; the code catalog places it from that
            ///     site (two signatures over the one instruction), since a zero read in its place would let a hide through.
            /// </summary>
            public static int ItemNeverHiddenOffset { get; internal set; } = 0x2E;

            /// <summary>The Hide bit of <see cref="FilterResultOffset"/>.</summary>
            public const byte HideBit = 1;

            /// <summary>Bytes read from the component in one go, from <see cref="NeverHiddenOffset"/> through <see cref="FilterReadyOffset"/>.</summary>
            public static int SpanStart => System.Math.Min(NeverHiddenOffset, System.Math.Min(FilterResultOffset, FilterReadyOffset));

            public static int SpanLength => System.Math.Max(NeverHiddenOffset, System.Math.Max(FilterResultOffset, FilterReadyOffset)) + 1 - SpanStart;
        }

        /// <summary>
        ///     Entity ControlZone component (pool of 0xF0 bytes): the radius of the circle a script keeps the player in, a word the
        ///     game's SetControlZoneRadius writes (0x2093008: 66 89 47 26, on the component + 0x18) and the zone's update reads (exe of
        ///     0.5.5f, 2026-11-14). Logged for the Breach's ring, whose files set none; nothing is said from it yet.
        /// </summary>
        public static class ControlZoneComponent
        {
            public const string Name = "ControlZone";

            public static int RadiusOffset { get; internal set; } = 0x3E;
        }

        /// <summary>
        ///     The Delirium fog in its ruleset (AfflictionEncounterRules, row 40 of Rulesets.dat, 0x140 bytes), from the exe of 0.5.5f
        ///     read as a file (2026-11-14, docs/research/exe-layouts.md, "The Delirium fog"; the functions were ported line by
        ///     line into <see cref="Services.FogMath"/>). The front's and rear's clocks are set by the server's packets (0x1803E05:
        ///     89 4E 78; 0x1803E2B: 89 4E 7C; end 0x1803E51, pause 0x1803E7A) and advanced by the client each frame; the speeds come
        ///     from the AfflictionBalancePerLevel row at +0x58; the depth map is embedded at +0xA0 and the game's progress bar
        ///     reads all of it (0x3B74E0). Never seen in a running game: <see cref="Services.FogReader"/> checks each part for what
        ///     it must be and <see cref="Services.FogNews"/> speaks only once the result has agreed with the game's own stat.
        /// </summary>
        public static class Fog
        {
            public const string RulesName = Services.RulesetNames.Fog;

            /// <summary>The endgame variant, which has no clocks: its presence is logged, nothing is read from it.</summary>
            public const string MapRulesName = Services.RulesetNames.FogOnMaps;

            /// <summary>
            ///     The bar's marks at set depths (0x3B74E0, docs/research/league-bars.md §2), kept in the local player's server data (the
            ///     first of ServerData +0x48, which holds the area at +0x1A0): a vector at +0x8540 of 16-byte entries (u32 id, u32 kind,
            ///     i32 depth +0x8, u8 seen +0xC) and at +0x8598 a sorted vector of the u32 ids already taken. Each is drawn at depth / most.
            /// </summary>
            public static int Marks { get; internal set; } = 0x8838;

            public static int MarksTaken { get; internal set; } = 0x8890;

            public static int MarkDepth { get; internal set; } = 0x8;

            public static int MarkSeen { get; internal set; } = 0xC;

            public const int MarkBytes = 16;

            /// <summary>The area the player data holds, which proves it is this area's (0x2113037).</summary>
            public const int PlayerDataArea = 0x1A0;

            public const int MostMarks = 64;

            public const int RulesBytes = 0x140;
            public static int Balance { get; internal set; } = 0x58;
            public static int GainFactor { get; internal set; } = 0x70;
            public static int ExtraDelay { get; internal set; } = 0x74;
            public static int Time { get; internal set; } = 0x78;
            public static int RearTime { get; internal set; } = 0x7C;
            public static int End { get; internal set; } = 0x84;
            public static int PauseLeft { get; internal set; } = 0x88;
            public static int Active { get; internal set; } = 0x8C;
            public static int Finished { get; internal set; } = 0x8D;
            public static int Never { get; internal set; } = 0x8E;
            public static int Map { get; internal set; } = 0xA0;
            public static int Most { get; internal set; } = 0x128;
            public static int Hold { get; internal set; } = 0x130;

            /// <summary>In the depth map: the area it is of, its header (width, height and origin as four words), the regions' rows, the cells' regions, the distance grid.</summary>
            public const int MapArea = 0x08;
            public const int MapHeader = 0x10;
            public const int MapRegions = 0x18;
            public const int MapCells = 0x30;
            public const int MapGrid = 0x48;
            public const int GridData = 0x08;
            public const int GridStride = 0x20;
            public const int RegionBytes = 36;
            public const int RegionDepth = 0x20;

            /// <summary>The row of AfflictionBalancePerLevel as it is in the file: 0x50 bytes of plain numbers.</summary>
            public const int BalanceBytes = 0x50;
            public const int BalanceFrontSpeed = 0x04;
            public const int BalanceRearSpeed = 0x08;
            public const int BalanceRearDelay = 0x0C;
            public const int BalanceRearGain = 0x10;
            public const int BalanceRamp = 0x34;
            public const int BalanceFirstSpeed = 0x38;

            public const int DeepestBelievable = 20000;
            public const int WidestMap = 4096;

            /// <summary>How far into the ruleset the fields above reach, wherever the game's code put them (catalog/code-fields.txt): the reader's block holds this much.</summary>
            public static int Extent
            {
                get
                {
                    var last = RulesBytes;
                    foreach (var end in new[]
                    {
                        Balance + sizeof(long), GainFactor + sizeof(float), ExtraDelay + sizeof(float), Time + sizeof(float), RearTime + sizeof(float),
                        End + sizeof(float), PauseLeft + sizeof(float), Active + 1, Finished + 1, Never + 1, Map + MapGrid + sizeof(long), Most + sizeof(int), Hold + 1,
                    })
                    {
                        last = System.Math.Max(last, end);
                    }

                    return last;
                }
            }
        }

        /// <summary>
        ///     The area's stats, as the server sent them (docs/research/area-modifiers.md): two containers of int32 pairs (key =
        ///     Stats row + 1, value) sorted by key, each a vector at +8 of its base. All of them at +0x140 (GetMapStat, 0x207AF0F in 0.5.5), and
        ///     at +0x160 the keys the HUD's "Map Modifiers" panel lists (0xF0686C in 1.0 reads the begin at +0x168), each worth its value in the first.
        /// </summary>
        public static class RitualWindow
        {
            /// <summary>
            ///     The Ritual's reward window (0x51EF60, docs/research/league-bars.md §3): its reroll button at +0x358, the label of the
            ///     rerolls left at +0x368 (a bare number), and in the button a byte +0x2D5 set while the reroll costs nothing (the pulse).
            /// </summary>
            public const int RerollButton = 0x358;

            public const int RerollsLeftLabel = 0x368;

            public const int ButtonFreeFlag = 0x2D5;
        }

        public static class AreaStats
        {
            public static int AllContainer { get; internal set; } = 0x140;

            public static int ShownBegin { get; internal set; } = 0x168;

            /// <summary>The begin pointer within a container; the end follows it.</summary>
            public const int ContainerBegin = 0x8;

            public const int PairBytes = 8;
            public const int MostPairs = 512;
        }

        /// <summary>
        ///     The revives a map leaves (docs/research/area-modifiers.md, "Revives"): the session's first listener, the vector's first
        ///     element at session +0x48 (0x4FFEF3), holds the area at +0x1A0 and the session at +0x1A8 (0x2113037, 0x211303E), and a byte
        ///     at +0x7D7D (+0x7A7D before 1.0) every HUD reader shows as one less (0xFEDF53, the portal tooltip; 0x3B2B79, the death screen).
        /// </summary>
        public static class Revives
        {
            public static int SessionListeners { get; internal set; } = 0x48;

            public static int ListenerArea { get; internal set; } = 0x1A0;

            public static int ListenerSession { get; internal set; } = 0x1A8;

            public static int ListenerRevives { get; internal set; } = 0x7D7D;
        }

        /// <summary>
        ///     Entity Monolith component, an Essence's crystal (the client's class, pool of 0x108 bytes): its network reader
        ///     (0x16F75E0) fills a vector of Essences rows at +0xC8 and stores the row of the monster held at +0xE0 (0x16F76D6:
        ///     49 89 95 E0 00 00 00); exe of 0.5.5f, 2026-11-14. <see cref="Services.EssenceContents"/> believes a row only when it
        ///     leads to an item's file.
        /// </summary>
        public static class MonolithComponent
        {
            public const string Name = "Monolith";

            public static int EssencesOffset { get; internal set; } = 0xC8;
        }

        /// <summary>
        ///     The client's rulesets: one object per row of Rulesets.dat, kept in the session of the instance server and filled from
        ///     the server's packets. The league mechanics a sighted player sees drawn live here, not in entity components. Read from
        ///     the exe of 0.5.5f as a file (2026-11-14, docs/research/exe-layouts.md, "Rulesets"): the session's constructor (the one
        ///     that logs "Connecting to instance server") stores the area at +0x20F0 (0x212D805: 48 89 91 F0 20 00 00); the rulesets'
        ///     creator fills an array of pointers by row at +0x2400 (0x212F7FB: 4A 89 9C F6 00 24 00 00), read back by row below 0x66
        ///     (0x284BC5); every ruleset holds its row at +0x30 and its session at +0x48 (base constructor 0x1729A80). The session is
        ///     also stored at +0x340 of an object the study took for the game state without proving it; in a running game
        ///     (Clearfell Encampment, 2026-11-14, dev command "rulesets") it is not there but at +0x5B8 of the area, and it holds the
        ///     area at +0x20F0 as the exe says, with the town's one ruleset (row 79, AncestralOmenRules) pointing back to it.
        ///     <see cref="Services.RulesetReader"/> believes a session only when its own pointer to the area is the area the host
        ///     reads, and a ruleset only at the row the game's files give its name and with its pointer back to the session.
        /// </summary>
        public static class Rulesets
        {
            /// <summary>Where the area keeps the session (measured in play, 2026-11-14).</summary>
            public static int AreaSession { get; internal set; } = 0x5C8;

            public static int GameStateSession { get; internal set; } = 0x340;

            /// <summary>The rows of Rulesets.dat in 0.5.5f, for a catalog that does not list them yet (catalog/game-ids.txt does).</summary>
            public static readonly System.Collections.Generic.IReadOnlyDictionary<string, int> RowsOfThisBuild = new System.Collections.Generic.Dictionary<string, int>
            {
                [BreachName] = 92,
                [ExpeditionName] = 51,
                [UltimatumName] = 49,
                [Fog.RulesName] = 40,
                [Fog.MapRulesName] = 42,
            };

            /// <summary>How much of the game state is searched for the session when it is not where the exe had it.</summary>
            public const int GameStateSearchBytes = 0x1000;

            public static int SessionArea { get; internal set; } = 0x2270;

            public static int SessionRulesets { get; internal set; } = 0x2598;

            /// <summary>The rows the game's own getter allows (below 0x68, 0x66 before 1.0).</summary>
            public const int MostRows = 0x68;

            /// <summary>
            ///     In a ruleset: the number of its row of Rulesets.dat, an int32 the base constructor stores (89 59 30), which no
            ///     ruleset's own code reads; the slot of the session's array that holds the ruleset has the same number.
            /// </summary>
            public static int RulesetRow { get; internal set; } = 0x30;

            public static int RulesetSession { get; internal set; } = 0x48;

            /// <summary>No area's grid is this wide: a centre beyond it is not a place.</summary>
            public const int MostGridCells = 100000;

            /// <summary>
            ///     A Breach growing (Rulesets row 92; packet reader 0x172A8F0, per-frame update 0x172A3E0): a vector at +0x190 of
            ///     pointers to its encounters, each an object of 0x48 bytes of its own. The update walks it a pointer at a time
            ///     (48 8B 07, then add rdi,8) and the packet reader allocates each (B9 48 00 00 00 before operator new); read as
            ///     the encounters themselves until 2026-11-27, which no vector of fewer than nine ever fitted. Each: the size it
            ///     grows from and to (floats +0 and +4, 0 to 100), over a duration (+8) of which
            ///     +0xC has elapsed (0x172A4E7 adds each frame), its centre in grid cells (int32 pair, 0x172AA63: 48 89 48 24) and its
            ///     state (0x172AAD5: 89 4B 38; 2 plays BreachEnrageStinger, as encounter_state of BrequelInitiator). The ring is drawn
            ///     with a radius of 300 × (size / 100) ^ 0.6 grid cells (0x172A627).
            /// </summary>
            public const string BreachName = Services.RulesetNames.Breach;

            public static int BreachEncounters { get; internal set; } = 0x190;

            public const int BreachFrom = 0x0;
            public static int BreachTo { get; internal set; } = 0x4;
            public static int BreachDuration { get; internal set; } = 0x8;
            public static int BreachElapsed { get; internal set; } = 0xC;
            public static int BreachCentre { get; internal set; } = 0x24;
            public static int BreachState { get; internal set; } = 0x38;

            /// <summary>
            ///     The bar under the HUD (0x172A9E0, docs/research/league-bars.md §1): seconds left before the Breach collapses (+0x10,
            ///     drops by the frame's time, rewritten by each packet, so a kill's time shows as a jump), its full length (+0x14), and in
            ///     the ruleset the size the bar's 100 % stands for (+0x1A8, sent by the server).
            /// </summary>
            public static int BreachCountdown { get; internal set; } = 0x10;

            public static int BreachCountdownTotal { get; internal set; } = 0x14;

            public static int BreachMost { get; internal set; } = 0x1A8;
            public const int BreachLastState = 4;

            /// <summary>
            ///     Expedition (row 51): a vector of 0x70-byte records at +0x1E0, one per detonator. The byte at +0x68 is how many
            ///     charges it has and the vector at +0x40 the charges placed, 8 bytes each: the HUD's "Explosives Placed: {0}/{1}"
            ///     is formatted from exactly these (0x4F4280: 0F B6 74 01 68, then the vector's length). +0x60 is its grid place.
            /// </summary>
            public const string ExpeditionName = Services.RulesetNames.Expedition;

            public static int ExpeditionSites { get; internal set; } = 0x1E0;

            public static int ExpeditionStride { get; internal set; } = 0x70;
            public static int ExpeditionPlaced { get; internal set; } = 0x40;
            public const int ExpeditionChargeBytes = 8;
            public static int ExpeditionPlace { get; internal set; } = 0x60;
            public static int ExpeditionTotal { get; internal set; } = 0x68;
            public const int ExpeditionMostCharges = 60;

            /// <summary>
            ///     The Trial of Chaos (row 49): the round's index from 0 at +0x1A8 (set by the server, 0x181F9A2; one more on
            ///     UltimatumRoomCompleted, 0x181FE3E) and how many rounds at +0x1A9; the window's "Round {0}/{1}" is formatted from
            ///     them (0x5721A4 adds 1 to the first).
            /// </summary>
            public const string UltimatumName = Services.RulesetNames.Ultimatum;

            public static int UltimatumRound { get; internal set; } = 0x1A8;

            public static int UltimatumTotal { get; internal set; } = 0x1A9;

            public const int UltimatumMostRounds = 20;

            /// <summary>
            ///     The room being played, a row of UltimatumRooms (filled by packet type 5, 0x181FBF8, which loads that table by
            ///     name); its +0x10 is the row of UltimatumEncounterTypes whose +8 is the objective's text, exactly what the HUD's
            ///     label shows (0x572860: 48 8B 92 B0 01 00 00, then +0x10, then +8).
            /// </summary>
            public static int UltimatumRoom { get; internal set; } = 0x1B0;

            public const int UltimatumRoomType = 0x10;
            public const int UltimatumTypeText = 0x8;

            /// <summary>
            ///     In the session, not the ruleset: the float the bar "Challenge Progress" is drawn from (0x5787D2: F3 0F 10 B8 E0 23
            ///     00 00), 0 to 1, written by a game-state message (0x2117C0E).
            /// </summary>
            public static int SessionTrialProgress { get; internal set; } = SessionTrialProgressMeasured;

            public const int SessionTrialProgressMeasured = 0x2578;
        }

        /// <summary>Button bits of the pad state (each button held while sampling the field, 2026-10-23).</summary>
        public static class PadButtons
        {
            /// <summary>The left trigger's bit as measured; the check (PadButtonCheck) judges the order on it.</summary>
            public const int MeasuredLeftTriggerBit = 14;

            /// <summary>How far every bit moved from where it was measured (a renumbering of the buttons moves them all).</summary>
            public static int Shift { get; internal set; }

            public static uint DPadUp => Bit(0);
            public static uint DPadDown => Bit(1);
            public static uint DPadLeft => Bit(2);
            public static uint DPadRight => Bit(3);
            public static uint Start => Bit(4);
            public static uint Back => Bit(5);
            public static uint LeftStick => Bit(6);
            public static uint RightStick => Bit(7);
            public static uint LeftShoulder => Bit(8);
            public static uint RightShoulder => Bit(9);
            public static uint A => Bit(10);
            public static uint B => Bit(11);
            public static uint X => Bit(12);
            public static uint Y => Bit(13);
            public static uint LeftTrigger => Bit(MeasuredLeftTriggerBit);
            public static uint RightTrigger => Bit(15);

            private static uint Bit(int measured) => measured + Shift is >= 0 and < 32 ? 1u << (measured + Shift) : 0;
        }

        /// <summary>
        ///     The quest map (Misiones): "WorldScreen" holds the "map_control" widget, whose first child is the map canvas,
        ///     and the surface/underground toggle, a button known by its click sounds (DepthToggleDown.ogg /
        ///     DepthToggleUp.ogg). The canvas byte is 1 while the surface shows and 0 underground: it flipped with each of
        ///     four presses of the toggle in act 1, nothing else of the panel did (2026-10-25).
        /// </summary>
        public static class WorldMap
        {
            public const string ControlName = "map_control";

            public const string DepthToggleSound = "DepthToggle";

            /// <summary>On an act's canvas: 1 on the surface, 0 underground. Both WorldMap.SurfaceShown sites agree on 1.0.0c.</summary>
            public static int SurfaceShownOffset { get; internal set; } = 0x56F;

            /// <summary>
            ///     An act's canvas (a child of map_control) keeps dat keys into MapPins: the pin under the cursor, and the
            ///     current area's before it; both found by scanning the canvas while the cursor moved between pins (G2_town,
            ///     then G2_4_1 Keth, then G2_13 the Trial, 2026-11-07).
            ///     0x378 and 0x358 on 0.5.5, both 8 less on 1.0 (live 2026-12-12), 8 more again on 1.0.0c, as SurfaceShown: the
            ///     live search moved the hovered pin from 0x370 to 0x378 in every session from 2026-12-17 to 12-19, and the map's
            ///     own area read right after it. Read from the game's code at start (catalog/code-fields.txt WorldMap.HoveredPin,
            ///     WorldMap.CurrentPin); the live search still follows a move the code does not show.
            /// </summary>
            public static int HoveredPinOffset { get; internal set; } = 0x378;

            public static int CurrentPinOffset { get; internal set; } = 0x358;

            /// <summary>What holds the map's title and what holds its acts' buttons, children of "WorldScreen" beside map_control.</summary>
            public const string HeaderName = "header";

            public const string ActsName = "acts_button_background";

            public const string PinTable = "Data/Balance/MapPins.dat";

            public const string AreaTable = "Data/Balance/WorldAreas.dat";
        }

        /// <summary>
        ///     A node of the Atlas map (the WorldScreen's map_control, its canvas child 6 in the dump, node elements
        ///     flags 0x542EF3 — docs/research/atlas-navigator.md §6, live 2026-11-25). The node the cursor rests on is
        ///     kept by map_control and by the canvas; neither the focus nor the UI manager's hovered slot ever points
        ///     at a node there. Provenance: SelectedNodeOffset (and canvas +0x408, unused here) held the node whose
        ///     area is MapPit while its popup read "Pit"; the three keys are datkeys-proven on four nodes (the
        ///     EndgameMapAtlas row's first key names the catalog node, e.g. Pit = AtlasOutsideFortressPath5), and
        ///     the grid pair was sampled on the same four. The EndgameMapAtlas key is null on row-less nodes
        ///     (Rockpools, Oasis, Slash): always DatKey.Row-check AtlasKeyOffset before trusting it.
        /// </summary>
        public static class AtlasNode
        {
            /// <summary>
            ///     On map_control: the node element the cursor rests on. Found again when it moves by watching which pointer to a
            ///     node changes with the cursor (<see cref="Services.ControlGroup.AtlasSelectedNode"/>).
            /// </summary>
            public const int SelectedNodeOffset = 0x2E0;

            /// <summary>
            ///     On a node element: dat keys (row, file) to its EndgameMaps, WorldAreas and EndgameMapAtlas rows. Each is found
            ///     again by the table it names, and the grid and the status after them follow (<see cref="Services.AtlasNodeFields"/>).
            /// </summary>
            public const int EndgameMapsKeyOffset = 0x310;

            public const int AreaKeyOffset = 0x320;

            public const int AtlasKeyOffset = 0x338;

            /// <summary>On a node element: its place as two i32, read directly, never computed. It tracks the catalog place scaled by about 1/173 with y flipped (x exact on 3 of 4 as round(x/173)+16, y off by one once, §6) — descriptive only, not a conversion.</summary>
            public static int GridOffset { get; internal set; } = GridMeasured;

            /// <summary>Where the grid and the status were measured: one the game's code did not place follows the node's keys from here.</summary>
            public const int GridMeasured = 0x348;

            public const int StatusMeasured = 0x357;

            /// <summary>The grid's two i32.</summary>
            public const int GridBytes = 2 * sizeof(int);

            /// <summary>
            ///     On a node element: its state as bits — bit0 the node can be opened, bit1 its map is completed (live
            ///     2026-11-25, docs/research/atlas-navigator.md §6: locked 0, accessible 1 twice, and the Ancient Gateway
            ///     1 → 3 across its completion; higher bits occur on special nodes, so read the two bits, never equality). Bit1
            ///     alone (2) is a map attempted and not completed: failed, or open now (<see cref="InProgressOffset"/>; docs/research/map-marks.md §2).
            ///     Upstream GameHelper documented the same bits at its stale +0x2BF.
            /// </summary>
            public static int StatusOffset { get; internal set; } = StatusMeasured;

            /// <summary>On a node element: non-zero while the player is in its map and it is not completed (the game's in-progress art; map-marks.md §2).</summary>
            public static int InProgressOffset { get; internal set; } = InProgressMeasured;

            public const int InProgressMeasured = 0x35C;

            public const int StatusAccessibleBit = 1 << 0;

            public const int StatusCompletedBit = 1 << 1;

            public const string AtlasTable = "Data/Balance/EndgameMapAtlas.dat";

            public const string EndgameMapsTable = "Data/Balance/EndgameMaps.dat";
        }

        /// <summary>A MapPins row (dat columns followed by DatColumns): its area key, name and description, as its popup shows them.</summary>
        public static class MapPinRow
        {
            public static int AreaKeyOffset { get; internal set; } = 0x8;

            /// <summary>
            ///     The column after the area key: (count, pointer) to 16-byte keys into WorldAreas. The area key is empty on some pins
            ///     and the list names their area: The Riverbank's, Mud Burrow's and the Conquerors missions' (1.0, live 2026-12-12).
            /// </summary>
            public static int AreaListOffset => AreaKeyOffset + QuestList.KeySize;

            public static int NameOffset { get; internal set; } = 0x28;

            public static int DescriptionOffset { get; internal set; } = 0x30;

            /// <summary>
            ///     The words that replace the description once a quest flag (the key at +0xA4) is set, on 26 pins: +0xB4 on 1.0 (the table's
            ///     files, 2026-12-12; the popups heard that day show them). Followed with the description; read wrong it says nothing, as it
            ///     is only compared with what the popup showed.
            /// </summary>
            public static int ChangedDescriptionOffset => DescriptionOffset + 0x84;

            /// <summary>The content icon ("WorldMapContentBoss", "…Chest") of a pin that is something within its area.</summary>
            public static int ContentOffset { get; internal set; } = 0x7C;

            /// <summary>A pin element keeps its MapPins row (a dat key) here, and its area's WorldAreas row right after.</summary>
            public const int ElementPinOffset = 0x2D8;

            /// <summary>
            ///     What an area's pin draws (<see cref="Services.MapPinState"/>): eight bytes the game writes as one (WorldMapPage's
            ///     SetPinInfo, 1.0 0xCE8D25), known, entered, marked for a quest, one unknown, the player's own area, the ghost
            ///     marker, waypoint active and the page's kind (0.5.5: 0 on the quest and waypoint maps, 3 on a travel map; 1.0: 0 on the quest map). Placed by the
            ///     game's code (catalog/code-fields.txt). Measured 2026-11-25 on the 576 pins of every act at +0x318 (0.5.5) and
            ///     2026-12-12 on Act 1's at +0x328 (1.0), where the pin's key had moved 8 and they 16: they do not follow the key
            ///     (docs/research/map-marks.md §1).
            /// </summary>
            public static int StateOffset { get; internal set; } = StateMeasured;

            public const int StateMeasured = 0x328;

            /// <summary>A row of the map's list of points of interest keeps its pin's MapPins key here (two rows, 2026-11-25).</summary>
            public const int PointOfInterestOffset = 0x320;
        }

        /// <summary>
        ///     A GrantedEffectStatSetsPerLevel row's additional stats: (count, pointer) to 16-byte keys into Stats.dat, and (count,
        ///     pointer) to their int32 values. DatColumns follows these through Rapid Shot's maximum Heat, 25 + the gem's level.
        /// </summary>
        public static class StatSetLevelRow
        {
            public static int StatKeysOffset { get; internal set; } = 0x7C;

            public static int ValuesOffset { get; internal set; } = 0x2C;
        }

        /// <summary>A WorldAreas row's level and town flag (dat columns followed by DatColumns).</summary>
        public static class WorldAreaRow
        {
            public static int LevelOffset { get; internal set; } = 0x26;

            public static int IsTownOffset { get; internal set; } = 0x14;

            /// <summary>The area's name as the game shows it (WorldAreas.Name; the data step's anchor is G1_1, "The Riverbank").</summary>
            public static int NameOffset { get; internal set; } = 0x8;

            /// <summary>
            ///     The areas one exit away (WorldAreas.Connections): (count, pointer) to bare 8-byte pointers at rows of the same
            ///     table, no file beside them, so a neighbour is taken only when it is the area of a pin the map draws. Live
            ///     2026-11-27: G1_15's one item was G1_14's row (docs/research/quest-goals.md, the world map's quest marker).
            /// </summary>
            public static int ConnectionsOffset { get; internal set; } = 0x16;

            /// <summary>A list's items are row pointers here: one pointer each.</summary>
            public const int ConnectionSize = 0x8;
        }

        /// <summary>
        ///     A QuestStates row (a quest's step, the file's row layout kept in memory): (count, pointer) to 16-byte keys into
        ///     MapPins, the pins the world map marks with its "Quest Location" for the step. Found by content in the 0.5.x files
        ///     (every key a MapPins row, the pins' areas where the steps happen); live 2026-11-27 the Mad Wolf's step (order 7)
        ///     held one key, MapPins G1_15, the pin the map marked, and Grave Tidings' step none, as the map drew none.
        /// </summary>
        public static class QuestStateRow
        {
            public static int MapPinsOffset { get; internal set; } = 0x45;

            public const string Table = "Data/Balance/QuestStates.dat";
        }

        /// <summary>
        ///     The world map's list of quests (Square on the map: WorldScreen > "quest_selector"), built while the map is shown,
        ///     slid off screen while closed. Each quest is a button keeping dat keys to its Quest row and to the QuestStates row
        ///     of the step it is on; a finished quest's step key is empty (live 2026-11-27, 12 buttons: two active, ten done).
        /// </summary>
        public static class QuestList
        {
            public const string ControlName = "quest_selector";

            /// <summary>0x2C8 and the step's 0x2D8 on 0.5.5, both 8 more on 1.0 (live 2026-12-12).</summary>
            public const int QuestKeyOffset = 0x2D0;

            public const int StepKeyOffset = 0x2E0;

            public const string QuestTable = "Data/Balance/Quest.dat";

            /// <summary>
            ///     The crosshair at the list's top: its popup ("Active") is built and never drawn, and the screen reading said it
            ///     after the focused quest as "Active, unavailable", as if the quest were the active one (2026-11-27).
            /// </summary>
            public const string ToggleModeName = "gamepad_Toggle_mode_button";

            /// <summary>No quest step marks more pins than this (0.5.x: one to a few); a longer list is a column read wrong.</summary>
            public const int MaxStepPins = 16;

            /// <summary>A step's pins are dat keys, (row, file) each.</summary>
            public const int KeySize = 0x10;
        }

        /// <summary>
        ///     Fields of GameHelper's controller UiRootStruct element (G = InGameState+0x308; +0x318 before 1.0), whose children are the
        ///     in-game layers; measured 2026-10-23 (docs/research/ui-layers.md).
        /// </summary>
        public static class InGameUi
        {
            /// <summary>
            ///     A Challenges goal row: child 0 its text, child 1 a check mark shown only once the goal is done (dump and
            ///     flags +0x168 bit 0x800, 2026-12-03: El buscador de ritos 7/11, the seven done had it shown).
            /// </summary>
            public const string ChallengeGoalName = "achivement_item_layout";

            public const int ChallengeGoalCheckChild = 1;

            /// <summary>The Cosmetics panel's equipment slots; each slot's icon draws the equipped cosmetic's art (dump 2026-12-03).</summary>
            public const string CosmeticSlotsName = "slots_container";

            /// <summary>The Cosmetics panel's list of owned cosmetics A on a slot opens; its tiles take the free cursor (UI manager hovered slot).</summary>
            public const string CosmeticListName = "mtx_list_control";

            /// <summary>The chat layer (holds the chat filter regex); GameHelper zeroes its own ChatParent in controller mode.</summary>
            public const int ChatLayerOffset = 0xB50;

            /// <summary>
            ///     The objective / tutorial box above the skill bar ("Talk to the wounded man", "Press &lt;&lt;A&gt;&gt; to talk
            ///     to non-player characters."), child 14 of G (2026-10-23).
            /// </summary>
            public const int TutorialLayerOffset = 0xF50;

            /// <summary>
            ///     The game's tip box ("Presiona &lt;&lt;xbox_button_rt;0&gt;&gt; para usar tu nueva habilidad."), child 13 of G, 8
            ///     bytes past the objective box: unnamed, created when the tip shows and destroyed when the player does it;
            ///     its text is at [0,0,1,0,2] below it (2026-12-01, research/evidence/rt-tip-2026-12-01).
            /// </summary>
            public const int TipLayerOffset = 0xF58;

            /// <summary>
            ///     The inventory panel root (full-screen, unnamed; "panels_parent" below it). Its gold counter — an amount
            ///     text with the coin-pile image as its child — keeps the value while the panel is hidden (2026-10-23).
            /// </summary>
            public const int InventoryPanelOffset = 0x380;

            /// <summary>The inventory panel's container of panels (inventory, character, skills, quests…), each with its title.</summary>
            public const string PanelsParentName = "panels_parent";

            /// <summary>
            ///     The world map's own title ("Teletransporte" from a waypoint): WorldScreen > its fourth child > "title_label"
            ///     (UI dump 2026-11-10, 0.5.5f); the panel above WorldScreen is titled "Misiones" in either use.
            /// </summary>
            public const string WorldMapTitleName = "title_label";

            /// <summary>The microtransaction shop's page, one of panels_parent's panels (UI dump 2026-10-29).</summary>
            public const string ShopPageName = "EshopMainPage";

            /// <summary>A shop item's card: "name_label", "price_label" (points) and flags such as "new_flag_label" (¡NUEVO!).</summary>
            public const string ShopEntryName = "EShopItemEntry";

            public const string ShopEntryNameLabel = "name_label";

            /// <summary>
            ///     Who speaks in an NPC dialogue or the title of a sign: the first child of the dialogue's layer and its label
            ///     (UI dumps 2026-11-11 and 2026-11-23, above the line on screen).
            /// </summary>
            public const string DialogueNamePanel = "name_label_panel";

            public const string DialogueNameLabel = "name_label";

            /// <summary>A shop category's card ("Pestañas de alijo", "27/27"): its highlight frame's parent is its "item_frame".</summary>
            public const string ShopCategoryName = "eshop_category_item";

            public const string ShopCategoryFrameName = "item_frame";

            /// <summary>A featured banner of the shop's first tab (item_slot > "item" > "item_picture", a downloaded image).</summary>
            public const string ShopBannerName = "item";

            public const string ShopBannerPictureName = "item_picture";

            public const string ShopEntryPriceLabel = "price_label";

            /// <summary>A shop card's "- Ya lo tienes -" and the count of an item sold in variants ("x3"), seen live 2026-11-10.</summary>
            public const string ShopOwnedLabel = "owned_label";

            public const string ShopVariantCountLabel = "variant_count_label";

            // The shop's item page, opened with A on a card (memory walk 2026-11-10, docs/research/shop.md): the page's
            // frame, its title, description and flags, and the buy button with the lines it shows.
            public const string ShopItemPageName = "item_info_frame";

            public const string ShopItemTitleName = "introduction_title";

            public const string ShopItemTextName = "introduction_desc";

            public const string ShopItemNewName = "new_banner_label";

            public const string ShopItemDiscountName = "discount_frame";

            /// <summary>The page's card of an item sold alone; a bundle's page lists its contents' cards instead.</summary>
            public const string ShopSingleCardName = "single_item_entry";

            /// <summary>The buy button: its "price_frame" shows the price, or "Confirmar" once pressed, under a "confirm_tip" line.</summary>
            public const string ShopBuyButtonName = "buy_button_bottom";

            public const string ShopBuyCaptionName = "price_frame";

            public const string ShopOldPriceName = "origin_price_label";

            public const string ShopConfirmTipName = "confirm_tip";

            /// <summary>The buy button's line for too few points: seen hidden only, its text never read.</summary>
            public const string ShopPointsTipName = "requires_points_tip";

            /// <summary>The account's points, top right of every shop page ("300").</summary>
            public const string ShopBalanceName = "player_mtx_points_label";

            /// <summary>
            ///     The gamble's stock counter under a merchant's stock ("100/100" after a bag icon; Finn's "Comprar o vender
            ///     objetos", UI dump 2026-11-10, 0.5.5f): the window has no title, the control's name is what says it is the gamble.
            /// </summary>
            public const string GamblingStockLabelName = "gambling_stock_display_label";

            /// <summary>
            ///     Two buttons of the Ritual's favours window ("offer tribute to the King", confirming what is deferred), its only
            ///     named controls and nowhere else in the tree (UI dumps 2026-11-14 to 22, there while hidden too): they tell the window.
            /// </summary>
            public const string RitualTributeButtonName = "tribute_button";

            public const string RitualDeferButtonName = "layby_pay_button";

            /// <summary>The guild's points under the account's, on the shop's guild tab ("0"; UI dump 2026-11-10, docs/research/shop.md).</summary>
            public const string ShopGuildBalanceName = "player_guild_points_label";

            // The path from the shop's page to an open item page's frame (memory walk 2026-11-10): EshopMainPage >
            // subpage_area > (the tab's subpage, "AllItems") > EShopDetailPage > bottom_page > item_info_frame.
            public const string ShopSubpagesName = "subpage_area";

            public const string ShopDetailPageName = "EShopDetailPage";

            public const string ShopDetailBodyName = "bottom_page";

            /// <summary>
            ///     A tile of the shop's guild tab for a guild member ("Enviar" over "Puntos de hermandad", "Pestañas de alijo para
            ///     hermandad" over "16"): its caption and the line under it (UI dump 2026-12-12, docs/research/shop.md).
            /// </summary>
            public const string ShopTileNameLabel = "item_name";

            public const string ShopTileCountLabel = "item_num";

            /// <summary>
            ///     The chosen tile's marker on the guild tab: a "select" child shown with its "hover" sibling on that tile only (the
            ///     tab moves no game focus; UI dumps 2026-12-12 before and after a move).
            /// </summary>
            public const string ShopTileSelectMarker = "select";

            public const string ShopTileHoverMarker = "hover";

            /// <summary>
            ///     The shop's Points tab ("Puntos"): a list of unnamed cards ("50", "Puntos", "$5,00", "USD"), each a content child
            ///     and a frame shown on the chosen card only (UI dump 2026-12-12).
            /// </summary>
            public const string ShopPointsPageName = "Points";

            /// <summary>
            ///     The Packages tab's series ("Selecciona una serie"): pictures only, the series' name in its downloaded file
            ///     ("…/PaymentPackage/es_ES/poe2fullrelease_thumb_poe2.png", read through the alternate texture; UI dump and memory
            ///     reads 2026-12-12, <see cref="Services.PackImageName"/>).
            /// </summary>
            public const string ShopSeriesEntryName = "pack_set_entry";

            public const string ShopSeriesImageName = "series_image";

            /// <summary>
            ///     A series opened: each pack is an unnamed slot of "img_container" > "img" (its title picture,
            ///     "archonofrebirthpack_title_poe2.png"), "price_container" > "price_label" ("$60,00") and "cover_img_hover", shown
            ///     on the chosen pack only (the page moves no game focus; UI dump 2026-12-12).
            /// </summary>
            public const string ShopPackImageHolderName = "img_container";

            public const string ShopPackImageName = "img";

            public const string ShopPackPriceHolderName = "price_container";

            public const string ShopPackHoverMarker = "cover_img_hover";

            /// <summary>The Packages tab's page and, in a child of it, the opened series' title ("Lanzamiento completo de Path of Exile 2").</summary>
            public const string ShopPacksPageName = "Packs";

            public const string ShopPackSeriesTitleName = "title";

            /// <summary>The HUD ("HUD", child 12 of G): quest tracker, flask charges, ground-item tooltips (2026-10-23).</summary>
            public const int HudLayerOffset = 0x578;

            /// <summary>The large map over the world ("map_overlay", child 0 of G; dump 2026-10-24; +8 in 0.5.5f, found by name).</summary>
            public const int MapOverlayOffset = 0xCC8;

            /// <summary>
            ///     The death screen ("death_screen": title_text, respawn buttons), child 24 of G while shown; the same element
            ///     across deaths in an area (dumps and screen logs, 2026-10-24; +8 in 0.5.5f, found by name).
            /// </summary>
            public const int DeathScreenOffset = 0xE48;

            /// <summary>The HUD skill bar ("skill_bar"): children 1..12 are the slot frames in screen order (docs/research/skill-bar.md).</summary>
            public const int SkillBarOffset = 0x638;

            public const string SkillBarName = "skill_bar";

            /// <summary>
            ///     The HUD's quest tracker: pages under "quests_display_pages_root", each quest a "title_label" and its
            ///     "quest_info" lines, 5 to 8 levels down; only the shown page is drawn (UI dump 2026-10-27 22:53).
            /// </summary>
            public const string QuestPagesName = "quests_display_pages_root";

            public const string QuestTitleName = "title_label";

            public const string QuestLineName = "quest_info";

            /// <summary>"Página de misiones 2/5 LT + cruceta derecha" beside the tracker; absent with one page.</summary>
            public const string QuestLegendName = "page_cycling_legend";

            public const int QuestLineDepth = 8;

            /// <summary>
            ///     Local co-op: player 2's skill bar this far past player 1's field (+0x7B0 with player 1's at +0x610; both
            ///     named skill_bar, in two per_player_hud; Clearfell, 2026-10-25, docs/research/local-coop.md).
            /// </summary>
            public const int PartnerSkillBarShift = 0x1F8;

            /// <summary>
            ///     The centred line for refusals ("Ya tienes una gema de habilidad engarzada de este tipo."): a label that is
            ///     itself an in-game layer, hidden between messages (hud_console.ui `message_label`, 2026-10-24).
            /// </summary>
            public const string MessageLabelName = "message_label";

            /// <summary>
            ///     The ring a hint-bar icon fills while its button is held: only hold actions carry it ("Comprobar precio" and
            ///     "Enlazar al chat" beside "Tirar" on the same Y, inventory hint bar dump 2026-10-24).
            /// </summary>
            public const string HoldProgressName = "progress_frame";

            /// <summary>The skill picker's panel (A on a Bind Screen button), the control id above its cells (UI dump 2026-10-24).</summary>
            public const string SkillPickerName = "action_binding_display";

            /// <summary>The "Set Skill Bind" screen, kept hidden in game; its bars hold every binding's button glyph.</summary>
            public const int BindDisplayOffset = 0x7E8;

            public const string BindDisplayName = "bind_management_display";
        }

        /// <summary>
        ///     Passive tree (0.5.5e, measured 2026-10-23, docs/research/passive-tree.md): node element → PSG node record →
        ///     PassiveSkills row; the tree state object holds the graph file and the allocated ids; GameHelper's
        ///     SkillTreeNodeUiElement (+0x2A0) and its child path are stale.
        /// </summary>
        public static class PassiveTree
        {
            /// <summary>On a node element: its PassiveSkillGraph node record.</summary>
            public const int NodeRecordOffset = 0x2C8;

            /// <summary>
            ///     On a node element: byte 1 while the node is in the Build Planner's active build, 0 otherwise (the same
            ///     elements read with a build chosen and with none, 2026-10-31; nothing else of them changed).
            /// </summary>
            public static int NodeInBuildOffset { get; internal set; } = 0x704;

            /// <summary>Record +0x00: foreign key to the PassiveSkills row.</summary>
            public const int RecordSkillKeyOffset = 0x0;

            public const string SkillTable = "Data/Balance/PassiveSkills.dat";

            /// <summary>Node element → group → canvas; canvas +0x3E0 = the tree state object T.</summary>
            public const int CanvasStateOffset = 0x3E0;

            /// <summary>T +0x160 → the graph file (name at +8); file +0x28 → the graph content C.</summary>
            public static int StateGraphFileOffset { get; internal set; } = 0x160;

            /// <summary>The graph file's name up to its extension ("Metadata/PassiveSkillGraph.psg", 0.5.5f): the atlas trees' files lie under another folder.</summary>
            public const string GraphFileNamePrefix = "Metadata/PassiveSkillGraph";

            public static int GraphContentOffset { get; internal set; } = 0x28;

            /// <summary>
            ///     C +0x60 (+0x58 on 0.5.5): std::vector of edge pointers; edge +0 from record, +8 to record (out-edges only per
            ///     record). 1.0 moved it; on build 27351993 (2026-12-13) the links read there agree with the game files' on all
            ///     5571 nodes ("Passive tree catalog: … agree").
            /// </summary>
            public static int EdgeListOffset { get; internal set; } = 0x60;

            public const int EdgeToOffset = 0x8;

            /// <summary>
            ///     Node record +0x38: std::vector of the edges ending at it (edge +0 the other end); +0x50 the edges starting
            ///     at it (<see cref="EdgeToOffset"/> the other end; measured 2026-10-24, 5385/5386 edges). The stick step walks
            ///     the first then the second (RVA 0x9B9BA0 at 0x9B9DF0–0x9B9E4B, build 26476662); trusted only while every edge
            ///     names the record.
            /// </summary>
            public static int RecordInEdgesOffset { get; internal set; } = 0x38;

            public static int RecordOutEdgesOffset { get; internal set; } = 0x50;

            /// <summary>
            ///     PassiveSkills row +0x66: 8 bytes the stick step compares with 0 (0x9B9DE2); non-zero skips its linked stage
            ///     and shifts the node by the sub-canvas (0x9A1470, an ascendancy's?). Column unknown; main-tree nodes should
            ///     read 0 (dev command passivenear shows it).
            /// </summary>
            public static int RowNoLinkedStepOffset { get; internal set; } = 0x66;

            /// <summary>
            ///     T +0x1B8: std::vector of 4-byte entries whose low u16 is an allocated node's graph id. Measured at +0x1A8, it moved 8
            ///     bytes with each of the 1.0 patches (exe of 2026-12-12: +0x1B8, found by the search with every id known, docs/compatibility.md).
            /// </summary>
            public static int AllocatedOffset { get; internal set; } = 0x1B8;

            /// <summary>
            ///     Bytes per entry of that list; judged with the list: tried at 2 and 8 when 4 names no graph nodes (field
            ///     audit K9, PassiveTreeFields.JudgeAllocated).
            /// </summary>
            public static int AllocatedEntrySize { get; internal set; } = 4;

            /// <summary>
            ///     Two std::vectors after allocations (+0x30 on x64): +0x1E8 on build 27404403, +0x1D8 on 0.5.5g.
            ///     A vector of 4-byte entries {u16 an allocated node's graph id, u16 the graph id of the PassiveSkills
            ///     row chosen for it}, one per node with a choice: the eight attribute nodes of a Warrior read 26297
            ///     (generic_attribute_strength) on four and 14927 (generic_attribute_dexterity) on four, both rows of
            ///     PassiveSkillVariants in the game's files (0.5.5g, 2026-11-14, docs/research/passive-tree.md#attribute-choices).
            /// </summary>
            public static int ChoicesOffset { get; internal set; } = AllocatedOffset + 0x30;

            /// <summary>PassiveSkills row (unaligned): u16 graph id; each column is followed by DatColumns.</summary>
            public static int RowGraphIdOffset { get; internal set; } = 0x30;

            public static int RowNameOffset { get; internal set; } = 0x32;

            /// <summary>(count, pointer) to 16-byte keys into Characters.dat — set only on class start nodes.</summary>
            public static int RowCharactersOffset { get; internal set; } = 0x3A;

            public static int RowKeystoneOffset { get; internal set; } = 0x4A;

            public static int RowNotableOffset { get; internal set; } = 0x4B;

            /// <summary>"Mastery" decoration: drawn as a large icon, its links are not drawn.</summary>
            public static int RowIconOnlyOffset { get; internal set; } = 0x54;

            public static int RowJewelSocketOffset { get; internal set; } = 0x65;

            /// <summary>Bytes of the row read at once: up to the last column read.</summary>
            public static int RowBytes => System.Math.Max(System.Math.Max(System.Math.Max(RowNameOffset + 8, RowCharactersOffset + KeySize), System.Math.Max(RowGraphIdOffset + 2, RowNoLinkedStepOffset + sizeof(long))),
                System.Math.Max(System.Math.Max(RowKeystoneOffset, RowNotableOffset), System.Math.Max(RowIconOnlyOffset, RowJewelSocketOffset)) + 1);

            /// <summary>Characters row +0x00: its Id, the player's metadata path ("Metadata/Characters/StrDex/StrDexFourb").</summary>
            public static int CharacterIdOffset { get; internal set; } = 0x0;

            /// <summary>Characters row +0x08: the class's localized name ("Monje"; dat-strings characters, 2026-10-24).</summary>
            public static int CharacterNameOffset { get; internal set; } = 0x8;

            public const int KeySize = 0x10;
        }

        /// <summary>
        ///     A skill bar slot element (two per slot frame: primary and secondary set; same class in the bind screen)
        ///     and the dat chain from its skill icon to the skill's localized name; measured on 0.5.5e, 2026-10-23
        ///     (docs/research/skill-bar.md).
        /// </summary>
        public static class SkillSlot
        {
            /// <summary>int32 binding index: 0..11 primary set, 12..23 the same buttons in the secondary set.</summary>
            public const int BindingIndexOffset = 0x370;

            public const int ButtonsPerSet = 12;

            /// <summary>On the slot's icon child: the ActiveSkillDetails listed in the player's skills (Actor+0xB08).</summary>
            public const int SkillDetailsOffset = 0x2D8;

            /// <summary>ActiveSkillDetails: uint32 id of the skill (GameHelper UnknownIdAndEquipmentInfo, 0x80401040), its cooldown entry's key.</summary>
            public static int SkillIdOffset { get; internal set; } = 0x40;

            /// <summary>A dat foreign key is (row, file); the file's table name is a std::wstring at file+8.</summary>
            public const int KeyFileOffset = 0x8;

            public const int FileNameOffset = 0x8;

            /// <summary>ActiveSkillDetails → GrantedEffectsPerLevel (GameHelper's +0x48 reads ActionTypes in 0.5.5e).</summary>
            public const int MeasuredLevelKeyOffset = 0x58;

            public static int LevelKeyOffset { get; internal set; } = MeasuredLevelKeyOffset;

            public const string LevelTable = "Data/Balance/GrantedEffectsPerLevel.dat";

            /// <summary>
            ///     The skill's level in its GrantedEffectsPerLevel row, an int32 (the gem's level, given to Path of Building). From the
            ///     file (2026-12-16, 50,012 rows of 120 bytes): in every run of rows of one granted effect, 1,944 of 1,944 next rows
            ///     hold one more here, counting from 1.
            /// </summary>
            public const int LevelColumnOffset = 0x10;

            public static int EffectKeyOffset { get; internal set; } = 0x0;

            public const string EffectTable = "Data/Balance/GrantedEffects.dat";

            /// <summary>GrantedEffects row: pointer to the UTF-16 Id, its first column ("ParryPlayer", row 433; dat-strings 2026-10-28).</summary>
            public static int EffectIdOffset { get; internal set; } = 0x0;

            /// <summary>GrantedEffects → ActiveSkills, measured by dat-columns on 1.0.0c.</summary>
            public static int SkillKeyOffset { get; internal set; } = 0x50;

            public const string SkillTable = "Data/Balance/ActiveSkills.dat";

            /// <summary>ActiveSkills row: pointer to the NUL-terminated UTF-16 displayed name ("Saeta básica").</summary>
            public static int DisplayedNameOffset { get; internal set; } = 0x8;
        }

        /// <summary>
        ///     Tab button (FourTabButton click sound): byte set on the selected tab (options tabs UI → Sound; vendor stock
        ///     pages and stash tabs, 2026-10-23).
        /// </summary>
        public static class TabButton
        {
            public const int SelectedOffset = 0x391;

            /// <summary>Layout id of the child holding a tab container's pages (vendor TabContainer, stash top_level_tabs).</summary>
            public const string PagesContainerName = "pages_container";
        }

        /// <summary>
        ///     Selectable list widget that keeps the focus while its selection moves (character selection list):
        ///     int32 index of the selected entry among the entry holder's children (0 → 1 when moving from
        ///     "Create Character" to the character, 2026-10-23).
        /// </summary>
        public static class SelectableList
        {
            public const int SelectedIndexOffset = 0x388;
        }

        /// <summary>
        ///     A gamepad button menu that keeps the focus on itself (the menu A opens on another player: invite,
        ///     whisper, trade, add friend, report). int: the chosen button among its visible buttons, 1 → 3 as the
        ///     D-pad moved from "whisper" to "add as friend" (2026-10-24); the buttons' own memory does not change.
        /// </summary>
        public static class ButtonMenu
        {
            public static int SelectedIndexOffset { get; internal set; } = 0x348;
        }

        /// <summary>
        ///     A popup list the stick navigates while the game focuses nothing (the options' "Notificaciones emergentes", Edit
        ///     Settings): int, the highlighted row among the rows two levels down. Raw bytes of the popup diffed per stick step,
        ///     2026-11-08 (0.5.5f): 0 → 1 → 2 down, then 4 → 5 → 6 → 5 (down, down, up); no row element changed. Trusted only
        ///     once it moves between rows (<see cref="Services.MovingIndexWatch"/>).
        /// </summary>
        public static class HighlightList
        {
            public const int RowIndexOffset = 0x398;
        }

        /// <summary>
        ///     A section of an options page (a heading over a list of rows; Gráficos has four). The byte is set on the
        ///     page's active section, the qword is that section's highlighted row, disabled rows included, which the game
        ///     highlights but never focuses: Gráficos went 0 → 11 down the first section, the "Pantalla" (1),
        ///     "Resolución de la ventana" (5) and "HDR" (9) rows too, then the flag moved to the next section, whose row
        ///     started at 0 (2026-10-25). Row → list → page → section.
        /// </summary>
        public static class OptionsSection
        {
            public const int ActiveOffset = 0x368;
            public const int RowIndexOffset = 0x370;
        }

        /// <summary>Inventory grid element (focused while the cursor is anywhere in the grid).</summary>
        public static class InventoryGrid
        {
            /// <summary>float: cell size in layout units (80).</summary>
            public const int CellSizeOffset = 0x32C;

            /// <summary>Item element under the cursor; zero on an empty cell.</summary>
            public const int HoveredItemOffset = 0x340;

            /// <summary>Two int32: column, row of the cursor cell (zero-based).</summary>
            public const int CellOffset = 0x348;

            /// <summary>Server inventory object shown by the grid (GameHelper InventoryStruct: TotalBoxes at +0x150); 2026-10-23.</summary>
            public const int ServerInventoryOffset = 0x680;
        }

        /// <summary>
        ///     Mods.dat row (the ModsPtr of GameHelper's ModArrayStruct): +0 Id, +0x8 hash, +0xA ModType key, +0x1A
        ///     level, +0x1E four stat keys, +0x5E domain, +0x62 Name — the display name in the client language with
        ///     gender branches ("&lt;if:MS&gt;{de Rabia}&lt;elif:FS&gt;{de Rabia}…"). Row size 0x2B5; read from a live
        ///     table walk on 2026-10-23 (MonsterGainsFrenzyChargeAsKilled1, domain 3).
        /// </summary>
        public static class ModsDat
        {
            public static int NameOffset { get; internal set; } = 0x62;
        }

        /// <summary>
        ///     The words that name a rare or unique item, in its Mods component: at +0x18 a std::vector (begin, end) of
        ///     16-byte keys (row, file) into Words.dat — one for a unique, its name; two for a rare; none for a normal or
        ///     magic item. Words row, 0x40 bytes: +0x00 Wordlist (int: 1 and 2 a rare's words, 6 a unique's name), +0x04
        ///     Text (English), +0x30 the text in the client's language, with gender branches, +0x38 the inflection the row
        ///     gives the other word (the gender alone for a singular noun, "F" on "Estrella"; both letters for a plural, "FP" on "Cuentas"; empty on a masculine singular). Measured live on 2026-11-10 (0.5.5f, Spanish client) on five worn
        ///     items of yarkey: a unique ring → "Estallido repentino", a unique belt → "Trenza de medianoche", a rare spear
        ///     → the branches of " quimérico" and "Filo" (title "Filo quimérico"), a rare amulet → " de destino" and
        ///     "Cuentas", a magic spear → an empty vector; no host struct names the field. Validated at run time: each key
        ///     must name Data/Balance/Words.dat (<see cref="Services.DatKey"/>) and every tooltip title read is compared
        ///     with the name made (<see cref="Services.ItemNameTrust"/>).
        /// </summary>
        public static class ItemNameWords
        {
            public const string Table = "Data/Balance/Words.dat";

            /// <summary>The vector of keys in the Mods component.</summary>
            public const int VectorOffset = 0x18;

            public const int KeySize = 0x10;

            /// <summary>A rare's two words; a longer vector is not this field.</summary>
            public const int MaxWords = 2;

            public const int LocalTextOffset = 0x30;

            public const int InflectionOffset = 0x38;

            public const int MaxTextChars = 256;
        }

        /// <summary>
        ///     One entry of the ObjectMagicProperties mod vectors (GameHelper's ModArrayStruct): the Mods.dat row at +0x28, 0x40 bytes an
        ///     entry. The game's code places both (catalog/code-fields.txt and semantic-fields.txt: the dump that prints
        ///     <c>Implicit Mods: </c> reads the first entry's +0x28 and walks the rest by <c>index &lt;&lt; 6</c>).
        /// </summary>
        public static class ModArray
        {
            public static int RowOffset { get; internal set; } = 0x28;

            public static int EntrySize { get; internal set; } = 0x40;
        }

        /// <summary>
        ///     MinimapIcon component and its MinimapIcons.dat row (docs/research/minimap.md): +0x20 the row (GameHelper reads
        ///     the id at row +0); the row's label at +0x1A ("Corazón de la tumba" on WifeActive, 0.5.5e Spanish table).
        /// </summary>
        public static class MinimapIconRow
        {
            public static int ComponentRowOffset { get; internal set; } = 0x20;

            /// <summary>Row size of MinimapIcons.datc64 (1049 rows of 0x2A bytes, 0.5.5e); the rows sit back to back in memory.</summary>
            public static int RowSize { get; internal set; } = 0x2A;

            public static int LabelOffset { get; internal set; } = 0x1A;

            /// <summary>
            ///     The minimap's edge arrow reach, an int in grid cells (dat-schema MinimapIconPointerMaxDistance; read on the table
            ///     with LibBundle3: 400 Act 1 quest landmarks, 250 most, 150 shrines and essences; docs/research/minimap.md).
            /// </summary>
            public static int PointerDistanceOffset { get; internal set; } = 0x12;

            /// <summary>
            ///     A byte of the MinimapIcon component, 1 once the game stops drawing the icon (what was to do is done): the
            ///     Machinarium's used stone altar and an activated Matlan Waterways mechanism, 0 on every unused one beside them
            ///     (dev `entities` icon bytes, 0.5.5f, 2026-11-19; docs/research/minimap.md).
            /// </summary>
            public static int ComponentHiddenOffset { get; internal set; } = 0x38;
        }

        /// <summary>
        ///     The HUD's right-hand column ("tertiary_hud_layout", a direct child of the HUD layer): the league encounter
        ///     tracker ("Encuentro de ritual", "100 Tributo", "0 rituales restantes") above the quest tracker pages
        ///     (UI dump 2026-10-26, Clearfell after a ritual).
        /// </summary>
        public static class EncounterTracker
        {
            public const string ColumnName = "tertiary_hud_layout";

            /// <summary>The quest tracker and its page legend share the column: not the encounter.</summary>
            public static readonly string[] SkippedNames = { "quests_display_pages_root", InGameUi.QuestLegendName };

            /// <summary>The column sits this deep under the HUD layer (1) — a little slack for a game patch.</summary>
            public const int SearchDepth = 3;
        }

        /// <summary>
        ///     Character creation's class selector ("ClassVariationSelector"): no focus; the left stick moves a highlight
        ///     along the first row of its icon grid and wraps (live 2026-10-23: Exploradora 0, Guerrero 1, Druida 2,
        ///     Bruja 3, Mercenario 4, Monje 5; the class id beside it: 2, 6, 11, 1, 9, 10).
        /// </summary>
        public static class ClassSelector
        {
            public const string Name = "ClassVariationSelector";

            /// <summary>The class id (its Characters.dat row) at each place of the selector's first row, as measured (see above).</summary>
            public static readonly int[] FirstRowClassIds = { 2, 6, 11, 1, 9, 10 };
            public const int ClassIdOffset = 0x3A8;
            public const int IndexOffset = 0x3AC;
        }

        /// <summary>
        ///     Character creation's name step (createcharacterscreen.ui, live 2026-11-06). Only the text box takes typing; its
        ///     frame, the league and Continue hold the cursor once B has left it.
        /// </summary>
        public static class CreateCharacter
        {
            public const string NameBox = "name_textbox";
            public const string NameFrame = "name_frame";
            public const string League = "league_combobox";
            public const string Continue = "create_button";

            /// <summary>Layer, create_character_frame, create_button.</summary>
            public const int ContinueDepth = 2;

            /// <summary>The field drops every character past this many (26 typed, 23 kept).</summary>
            public const int MaxNameLength = 23;

            /// <summary>
            ///     Byte, 1 while Continue is grey: the stick skips it and Enter does nothing. Its flags stay the same. Found by
            ///     comparing the button at "ab" and "abc", then held on a rebuilt button for 7 names.
            /// </summary>
            public const int ContinueGreyOffset = 0x3FE;
        }

        /// <summary>
        ///     The area's tile grid (GameHelper's TerrainStruct.TileDetailsPtr: TileStructure records, row by row; each
        ///     points at a TgtFileStruct holding the tile's .tdt path), as measured with GameHelper's structs on 0.5.5e
        ///     (Act 1 town, 990 sub-tiles). Read raw: when a patch moves them, PlaceNarrator reads where TileGridSearch found them.
        /// </summary>
        public static class TileGrid
        {
            /// <summary>Record size (one per sub-tile).</summary>
            public const int Stride = 0x38;

            /// <summary>Pointer to the tile file (TileStructure.TgtFilePtr).</summary>
            public const int FileOffset = 0x8;

            /// <summary>std::wstring path in the tile file, after its vtable (TgtFileStruct.TgtPath).</summary>
            public const int PathOffset = 0x8;

            /// <summary>The sub-tile's x within its tile; y at +1, the rotation selector at +2 (tileIdX, tileIdY, RotationSelector).</summary>
            public const int IdsOffset = 0x34;
        }

        /// <summary>
        ///     The Sockets component of an item (named so by the host's component lookup): what is socketed, item entity
        ///     pointers back to back from +0x30, one a socket in order, zero for an empty one; a std::vector at +0x60 of
        ///     one byte a socket ends them and counts the sockets. Found 2026-11-10 (0.5.5f) on a skill gem by a memory
        ///     scan for the entity of the Martial Tempo socketed in Whirling Slash: the only hit inside a component of the
        ///     skill's own item; Twister's and Herald of Thunder's, with no support, hold zeros from +0x30 to +0x60.
        ///     Measured on gear 2026-11-16 (0.5.5f, peek): every worn piece has the component; the spear Chainsting, one
        ///     rune socket, holds the entity of its Lesser Iron Rune (`Metadata/Items/SoulCores/RuneEnhanceLesser`) at
        ///     +0x30 and a vector of one byte (1); seven pieces with no socket an empty vector and zeros; Frost Bomb, two
        ///     support sockets with one support, its gem at +0x30, zero at +0x38 and a vector of two bytes. Every entry is
        ///     checked as an item before it is believed (docs/research/item-mods.md#sockets-and-runes-055f-2026-11-16).
        /// </summary>
        /// <summary>
        ///     An item's Quality component: the quality (6 for "Quality: +6%") as a 4-byte int at +0x18, as in PoE 1's readers.
        ///     Measured 2026-12-16 (exe of 2026-12-12): a Superior Charred Shortsword whose tooltip said +6% read 6 there, and
        ///     the character's items of no quality 0.
        /// </summary>
        public static class Quality
        {
            public const string Component = "Quality";
            public const int ValueOffset = 0x18;
            public const int Most = 30;
        }

        public static class Sockets
        {
            public const string Component = "Sockets";
            public const int FirstOffset = 0x30;
            public const int EndOffset = 0x60;
            public const int KindsOffset = 0x60;
        }

        /// <summary>
        ///     The server inventories that hold a character's skills, by the id the host's list gives them: 47 the gems
        ///     engraved (x = the skill's slot), 75 the weapons' own skills (Spear Stab, Spear Throw, Punch), 76 the
        ///     ascendancy's skill gem (Hollow Focus, with its supports socketed; 2026-11-18: unread, its Magnified Area II read
        ///     as missing beside a tier I in the bag). Measured
        ///     2026-11-10 (0.5.5f) with the dev command "inventories". The
        ///     Skills panel's gem views tell them too, and the reader adds what it sees there. A stash tab seen this
        ///     session is an inventory of the same list (145, 146): its gems are no skills.
        /// </summary>
        public static class SkillGemInventories
        {
            public static readonly int[] Ids = { 47, 75, 76 };
        }

        /// <summary>Inventory item element (grid child or slot content).</summary>
        public static class InventoryItem
        {
            /// <summary>Item entity (GameHelper ItemStruct); validated by its Metadata/Items path.</summary>
            public const int EntityOffset = 0x4E0;

            /// <summary>
            ///     How the panel's search ("Resaltar objetos") draws the item: byte 0 with no search, 1 dimmed out, 2 lit as a
            ///     match; the byte <see cref="DimmedAfterHighlight"/> on is 1 only while dimmed, which is how a reading is told
            ///     from another field (21 stash items under three searches, 2026-11-10; docs/research/ui-layers.md).
            /// </summary>
            public const int HighlightOffset = 0x624;

            public const int DimmedAfterHighlight = 3;
        }

        public static class LoginScreen
        {
            /// <summary>The element that holds a whole pre-game screen: its children are the screen's parts, no list (login dump, 1.0).</summary>
            public const string RootName = "state_root_control";

            /// <summary>The clock to a launch: a picture with the launch's name and four bare numbers, days to seconds (login dump, 1.0).</summary>
            public const string CountdownName = "countdown";
        }

        public static class Cinematic
        {
            /// <summary>The "press A to skip" control over a pre-rendered video (F6 dump, 2026-11-06; docs/research/cinematic-subtitles.md).</summary>
            public const string SkipControlName = "Skip_Cutscene";

            /// <summary>The loading state's full-screen video element, null in a plain load (exe of 1.0: 0x17C5020 makes it, 0x17C56D0 clears it).</summary>
            public static int LoadingVideoOffset { get; internal set; } = 0xF58;

            /// <summary>The in-game layer container's, for a video inside an area (Act 5's "The Fall"; exe of 1.0: 0x1131C10).</summary>
            public static int InGameVideoOffset { get; internal set; } = 0xE78;

            /// <summary>In the element: the video being played, zero with none (exe of 1.0: 0x2C4F3F0 starts one, 0x2C4F830 stops it).</summary>
            public static int VideoHandleOffset { get; internal set; } = 0x340;

            /// <summary>In the element: std::wstring of the file ("Art/Videos/Act4_Transition.bk2"; exe of 1.0: 0x2C4EE80).</summary>
            public const int VideoPathOffset = 0x2E0;
        }

        public static class AreaLoadingState
        {
            /// <summary>Current WorldArea.dat row ("G1_1", "The Riverbank"); GameHelper's +0xF40 is null in 0.5.5e (2026-10-23).</summary>
            public const int CurrentAreaRowOffset = 0xFB0;
        }

        /// <summary>
        ///     Game-state objects (Core.States.AllStates). Each state points at the global UI manager from its own
        ///     slot; UiManagerLocator finds that slot at runtime by shape, this is only the one seen so far.
        /// </summary>
        public static class InGameState
        {
            /// <summary>Pointer to the in-game UI manager (inventory, panels, HUD focus); measured 2026-10-23.</summary>
            public const int UiManagerOffset = 0x2E8;
        }

        /// <summary>
        ///     The area's local players (couch co-op): a std::vector of entity pointers inside GameHelper's
        ///     LocalPlayerStruct whose inline storage is GameHelper's LocalPlayerPtr, so entry 0 is GameHelper's player.
        ///     Clearfell with two local players among online ones, 2026-10-25: begin +0x5D0, end +0x5E0, entries the two
        ///     characters' entities (peek.py `find` of both addresses, docs/research/local-coop.md).
        /// </summary>
        public static class LocalPlayers
        {
            /// <summary>The list's begin and end pointers, from the start of GameHelper's LocalPlayerStruct.</summary>
            public const int ListOffset = 0x08;

            /// <summary>Couch co-op seats: character selection shows J1 and J2 (2026-10-25).</summary>
            public const int MaxPlayers = 2;
        }

        /// <summary>How far into a state object the UI-manager pointer is looked for (LoginState's is at 0x2B8).</summary>
        public const int StateObjectScanBytes = 0x2000;

        /// <summary>
        ///     UI manager: one per state that owns UI (pre-game it sits inside a larger object at +0x240, which is
        ///     why older notes say +0x8C8/+0x988/+0x990). Found by diffing login dumps while the joystick moved and
        ///     confirmed by what the game activated (<see cref="CurrentOffset"/>, else <see cref="LastFocusedOffset"/>);
        ///     validated on login, inventory, skills and game menu (docs/research/ui-layers.md).
        /// </summary>
        public static class UiManager
        {
            /// <summary>Pointer to the state's UI root element (parentless).</summary>
            public static int RootOffset { get; internal set; } = 0x760;

            /// <summary>Element under the controller cursor — the activation target; null when nothing has focus.</summary>
            public static int CurrentOffset { get; internal set; } = 0x838;

            /// <summary>Previously focused element (kept, hidden, after a panel closes); lags one step behind.</summary>
            public static int LastFocusedOffset { get; internal set; } = 0x840;

            /// <summary>
            ///     Element under the free cursor while nothing has focus (passive tree: the hovered node, whose tooltip
            ///     the game builds right after; 2026-10-23).
            /// </summary>
            public static int HoveredOffset { get; internal set; } = 0x850;

            /// <summary>
            ///     The pad state the game received this frame: uint32 buttons (<see cref="PadButtons"/>), then floats
            ///     left x, left y, right x, right y (up and right positive), left and right trigger (0..1); +0x784 holds
            ///     the previous frame (virtual DualShock 4 through Steam Input, game shows "Xbox Controller #1",
            ///     2026-10-23).
            /// </summary>
            public static int PadStateOffset { get; internal set; } = 0x858;

            /// <summary>
            ///     Local co-op: player 2's focus, hover and pad state lie this far past player 1's (current +0x988, hovered
            ///     +0x9A0, pad +0x9A8). Measured 2026-10-25: at character selection only +0x9A0 moved with player 2's cursor
            ///     and +0x9AC was 1.0 while player 2's left stick was pushed right; in town +0x9A8 held A (0x400) while player
            ///     2 held A, and player 2's inventory slot was at +0x988 (docs/research/local-coop.md).
            /// </summary>
            public static int PlayerStride { get; internal set; } = 0x248;
        }
    }
}
