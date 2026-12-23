# UI layers, roots and the UI manager (PoE2 0.5.5e, 2026-10-23)

Validated live with the virtual-pad loop (`tools/computer_use`), dumps in the plugin's `debug/` folder.
Confidence: **MEASURED** = read live and checked against the screen; **INFERRED** = consistent but not
proven on every screen; **OPEN** = unknown.

## 1.0.0c controller audit (Steam 27434897)

The login dropdown's child button belongs to the list identified by button, scrollbar and text field.
Use that list's label and value. A map pin can itself be the button. Read its MapPins name directly
and reserve the conversation wording for child buttons. The escape menu's shop button contains
an interactive child beside its caption, just like buttons in play. Audits after the changes found
no unnamed controls at login (12), character selection (8), the Act 3 waypoint map (12), the pause
menu (10) or its return confirmation (12). The local player list needs a loaded player and a control
layout probe needs its original sample to still fit before testing alternative offsets.

## UI manager (`M`)

- MEASURED: one manager class, **one instance per state that owns UI** (login/pre-game, in game, game
  menu = EscapeState). Every UI element points at its manager at **`element+0x90`**; in game
  `InGameState+0x310` holds it directly (`G+0x90` gives the same, G = `InGameState+0x318`).
- MEASURED: `M+0x688` = the state's root element (parentless), **`M+0x748` = element under the controller
  cursor** (0 when nothing has focus), `M+0x750` = previous focus (kept hidden after a panel closes;
  `M+0x978` is a copy). Pre-game M sits inside a larger object at +0x240, hence the older numbers
  +0x8C8 / +0x988 / +0x990 / +0xBB8 (that object is `LoginState+0x2B8`).
- MEASURED (Opus run, 2026-10-23): focus followed inventory slots (boots → belt → gloves → flask →
  grid → scroll), the skills panel rows and the game-menu buttons (resume_game, social_panel_button,
  challenges_panel_button, trade_market_button). No per-element "focused" flag exists.
- `UiManagerLocator`: InGameState+0x310, else the first element pointer in the state object → +0x90.

## Pre-game root (`root_control`)

- MEASURED: the root's children are layers in drawing order. Opening a popup **moves it up** to just
  below the controller hint bar: the terms window was child 12, the account window then became child 12
  and the terms window dropped to child 10 (hidden). A full-screen dimming layer sits under a modal.
- MEASURED: the hint bar is the layer whose entries carry a label named `entry_label`
  (`[bar,1,k,1,3]`); its button icon is an image `entry_icon` (`[bar,1,k,1,0,0]`) with no text.
  OPEN: which field identifies the glyph (research in progress).
- MEASURED: flag bit **0x0D = enabled**. The terms window's Continue went `0x8540EF1 → 0x8542EF1` when
  I Agree was ticked; the account window's Create stays without it while the name is empty.
- MEASURED: text fields keep their placeholder at **+0x798** ("Type your character name here...",
  "Type desired account name here..."), the only label some fields have.
- MEASURED: character creation keeps all its UI in one layer; picking a class changes the text of the
  same label elements (class name, quote), so it reads as "texts changed in the owning layer".
- MEASURED: the class-skill preview (video + text, D-pad "Cycle Class Info") is **not** in the UI tree
  (no element covers it, no string matches). OPEN: separate renderer.

## In-game root

- MEASURED: `InGameState+0x318` (GameHelper `GamepadUiRootStructPtr`) points to an element whose 65
  children are the in-game layers; `+0x2F0` (mouse variant) is null in controller mode. Its parent is
  an element named `root` (2 children).
- MEASURED: layers visible on arrival: `map_overlay`, `world_overlay`, `world_ui_layer_parent`,
  `HUD` (24 children, includes `tutorial_popup`), an unnamed 408×63 box (tutorial "L to Move / R to Aim")
  and the chat panel (unnamed, holds the chat filter regex). The full tree exceeds 20 000 nodes.
- INFERRED: GameHelper's `ImportantUiElements` (ChatParent, LeftPanel, RightPanel, LargeMap, MiniMap,
  Atlas, gem-cutting panels, skill-tree nodes) give typed addresses for classifying these layers.

## In-game panels (G = `InGameState+0x318`)

- MEASURED: `G+0x378` panels layer (visible while any panel is open), `G+0x398` inventory panel,
  `G+0x3A0` skills panel, `G+0x558` HUD (hidden while a panel is open), `G+0x680` item-action hint bar
  ("Pick Up | Unstack | Drop | Inspect"), `G+0xB88` map overlay. GameHelper's LeftPanel/RightPanel
  (0x6D0/0x6D8) do not toggle in controller mode. Child indexes move when panels open: never use paths.
- MEASURED: View opens the inventory; LB/RB switch the top tabs; Circle closes. In-game controls do
  **not** carry flag bit 0x1B, so "highest layer with controls" cannot find panels: in game the panel
  that owns input is the layer holding `M+0x748`.
- MEASURED: inventory grid keeps the focus on the grid element; **`grid+0x358` = (col, row) int32**,
  **`grid+0x350` = item element under the cursor** (0 on an empty cell), `grid+0x33C` = cell size
  (80.0). The D-pad snaps to items (cell (1,0) → (11,4) where the scroll stack lies).
- MEASURED: item element **+0x4E0 → item entity** (GameHelper `ItemStruct`; path `Metadata/Items/...` at
  details+0x08). GameHelper `Base`/`Mods`/`Stack` give base name, rarity, stack size (not display mod text).
- MEASURED: grid **+0x6F8 → server inventory object** (InventoryStruct, TotalBoxes at +0x150): main (12,5),
  flasks (5,2), helmet/gloves/boots (2,2), belt (2,1), rings/amulet (1,1). Its address equals a value of
  GameHelper's internal `ServerData.PlayerInventories` (InventoryName → address), which names the slot.
  Every equipment slot is its own grid element.
- MEASURED: panel title at **element+0x2E8** (only titles there: Inventory, Skills, Passives, Stash,
  Merchant, Cosmetics, Character).
- MEASURED: chat layer = **G+0xA60** (GameHelper zeroes ChatParent in controller mode).
- MEASURED: **inspect mode** (R3 on an item) opens a tooltip layer whose texts are ordinary labels (some
  with link-highlight children): name, "Flask: Item Level 1", stats, help text with keyword links
  `[Flask|Flasks]`, "Equipped", legend "Unequip" (X). The focus moves to the keyword link boxes (empty
  children of the text; k-th box = k-th link); A expands a definition into the same layer, B goes back. The whole
  layer, item against worn item: [Item Inspect Mode](#item-inspect-mode-055h-2026-11-24).
- MEASURED (2026-11-25, dumps at Shambrin's and Zarka's, `UiSemantics.InspectCards`): **Compare view.** The layer holds the
  text "Modo inspección" and a holder → row → cards: the inspected item's first, then each worn one (both rings; stacked
  on screen, siblings in the tree). A worn item inspected, or one with nothing to compare, is one card. Card: child 0 holds
  the title, in two lines ("Cuerno de armagedón, Gorro de fieltro"), the child named `layout` the lines: the kind ("Casco: Nivel de
  objeto 21"), defences or damage, the requirements (their markup nests values), `granted-skills-from-item`, the modifiers,
  `cost`, "Equipado" / "Equipado: Set de armas I" last, `gamepad_popup_button_legend_layout`.
- MEASURED: the view opens with the **advanced details** on each time; R3 held switches them. On: groups
  `prefix-`/`suffix-`/`implicit-mods-with-reminders`, rows of [text with ranges, holder of the tier chip "T8" / "I"], last
  row the group's label ("Prefijo") alone. One text a modifier, its stats by line ("Evasión aumentada un 20(14-20)%" over "+18(11-19)
  a la vida máxima"). Off: one `explicit-stats` group with the stats added up. The cursor stops on links, chips and a granted
  skill's box; an item without any gets no focus. The hovered item's own tooltip is redrawn with the ranges as the view opens.
- MEASURED: in-game legends use glyph markup with a variant suffix (`<<xbox_button_lt;0>>`), sometimes
  combined (`<<rt;0>>+<<lstick;0>>`), in their own text element next to the label.

## Area name

- MEASURED (2026-11-22, 0.5.5f-era, UI dump `ui-tree-InGameState-20261122-000026.txt`): the arrival banner is in HUD
  layer 12, a container that hides after it fades but keeps its texts. One child holds exactly two text children: the
  area's name and its tagline ("Isla de los alcaudones" / "Aquí los karui recogen huevos para mostrar su valía"); a
  sibling says "Entrando a <name>...". Found by shape, not path: a HUD text equal to the current area's name whose parent
  holds exactly two texts (`AreaBanner`); the minimap label and entity labels equal the name but have no such parent. A
  banner of another area never matches the name; said once per area id per session, after the level in the area line.

- MEASURED: **AreaLoadingState+0xEA0 → current WorldArea.dat row** (+0x00 id "G1_1", +0x08 name
  "The Riverbank"; GameHelper `WorldAreaDatOffsets`). GameHelper reads +0xF40, which is null in 0.5.5e,
  so its `CurrentAreaName` stays empty; the plugin tracks the row pointer itself.

## In-game menus and tooltips

- MEASURED: in-game list items carry no interactive flag; the items of one list are visible siblings of
  the same class (same vtable at +0x00): skill context menu "Manage Sockets / Advanced Info / Set Skill
  Bind / Back" (title "Punch" above them). Position and "other items" come from that.
- MEASURED: skills panel rows read "LVL: 1, Punch"; R3 inspects the skill gem (same inspect layer as
  items); A opens the skill's context menu; Manage Sockets moves the focus over `skillgem socket` and
  `new_support_gem_entry` elements (control ids only).
- MEASURED: hover tooltips beside the panels ("Support Gem Slot …") are **not** among their owner's
  children. The owner keeps them in a `std::vector` at **element+0x120** of 0x18-byte entries (0x20 from 1.0, so
  `UiSemantics.Tooltips` tries every pointer of the vector instead of stepping by a size); the first
  qword of an entry is the tooltip root, whose parent pointer is the owner (`new_support_gem_entry`,
  skill gem rows, 2026-10-23). The tooltip's texts are ordinary labels: a one-label tooltip carries the
  layout's wrapping as `
` ("Support Gem Slot
Socket a Support Gem of any
colour to apply …"), so the
  first line is the title and the rest one paragraph. Rich tooltips (skill gem) are several labels: tags,
  level, cost, damage, description. `UiSemantics.Tooltips`.
- OPEN: the class-skill video popup at character creation (not checked against +0x120).

## Item Inspect Mode (0.5.5h, 2026-11-24)

R3 ("Compare") on an item in the bag, a stash, a merchant's stock or an equipment slot opens it. MEASURED with
`dump visible` on eleven items in one session, each opened by the user. They were body armours, gloves, a ring, an
amulet, a belt, a flask, two bows and a staff, magic to unique, identified and not, with advanced info on and off. The
tooltip subtrees are in `tests/Poe2Accessibility.Tests/Fixtures/inspect-layers.txt`, and what the mod said and saw is
in `evidence/inspect-mode-2026-11-24.txt`. No new memory field. The texts are the label fields already read (+0x490
plain, +0x360 tagged), and the element names are the ones `UiElementReader` already reads.

- MEASURED: **the layer** is an unnamed top layer (index 62 in that session) with two children. Child 0 is the text
  "Inspect Mode", in the game's language. Child 1 holds one element, the tooltip container, whose children are the
  tooltips. The inspected item's tooltip is always the first child and a worn one follows. Where the game draws them
  varies (the worn robe sat left of a bag robe and right of a merchant's vest), so tree order is the only order to trust.
- MEASURED: **two tooltips** when the inspected item would replace a worn one (from the bag, a stash or a merchant's
  stock): the worn item in its slot, for a weapon the one in weapon set I ("Equipped: Weapon Set I"). **One tooltip**
  when the inspected item is the worn one (from an equipment slot), so a worn ring is not set beside the other ring.
  OPEN, nothing was at hand: an item against two worn rings, and an item for an empty slot.
- MEASURED: **a tooltip** has the title text in child 0. A rare's or a unique's base type is a second line of the same
  text ("Eagle Hold\nFirm Bracers"), and an unidentified rare shows only the base. Child 1 is named `layout` and holds
  the rows in order, among them unnamed 245x9 separators with no text.
- MEASURED: **the rows** are told apart by element names that are the same in every language.
  - Unnamed text rows hold the class line (`Body Armour: <valuedefault>{Item Level 7}`, or only "Body Armour", another
    child, with advanced info off), the properties (`[EnergyShield|Energy Shield]: <augmented>{43}`, a weapon's damage,
    critical chance and attacks per second, a flask's recovery and charges), the requirements (with `<unmet>{}` as in
    the bag), a unique's story line, a flask's help paragraph and "Equipped". "Currently has 65 Charges" changes with
    the flask's charges. "Equipped" is the last text row of every worn tooltip seen, and on a weapon it reads
    `Equipped: [WeaponSets|Weapon Set]<<weapon_set_1>>`.
  - `implicit-mods-with-reminders`, `prefix-mods-with-reminders` and `suffix-mods-with-reminders` appear with advanced
    info on. Each holds one element a modifier line and then one label text ("Implicit", "Prefix", "Suffix", or "Unique"
    for a unique's modifiers, which sit in a group named `suffix-...`). A line element holds the modifier's text in
    child 0 and its tier badge in child 1 ("T13", "I", "U" in the badge's child 0). The label is shown once for the group.
  - **1.0 renamed two of them** to `prefix-mods` and `suffix-mods` (`dump visible`, 2026-12-12, two helmets:
    Fixtures/inspect-layers.txt, "helmets-1.0"). What they hold is laid out as before. The exe still has
    `implicit-mods-with-reminders`, and implicits were read a line each on 1.0. Until the new names were known, each
    renamed group was one row of the table, and the Compare view counted its tiers and labels as stats ("T53, the worn
    one 14"). OPEN: the 1.0 exe also names a group `enchant-advanced-mods`, not seen on an item, so it is not read as
    one of these.
  - `explicit-stats` appears with advanced info off, and for "Unidentified" either way. It holds one text a modifier
    line, with no tier and no label. The implicits are not in it: with advanced info off they are one unnamed text row
    holding a line each, "25% increased Mana Recovery from Flasks\nHas 1 Charm Slot" on a Linen Belt (2026-11-25,
    Fixtures/inspect-layers.txt, "belt-advanced-off").
  - `granted-skills-from-item` holds "Grants Skill: <underline>{Level 3 Firebolt}".
  - `cost` holds the price (merchant's stock) or the sell value, as a currency picture and a number.
  - `gamepad_popup_button_legend_layout` holds the item's buttons ("Equip", "Buy Item", "Identify 1x…", "Unstash",
    "Unequip").
- MEASURED: **the focus** starts on the first keyword link of one tooltip (the worn robe's for a bag item, the inspected
  item's for a merchant's or a stash's item), and the D-pad walks the links and tier badges of both. A tier badge is
  focusable (flags 0x546EF1). Its own tooltip holds the modifier's name, tier and tags ("Suffix Modifier "of the
  Cloud" (Tier: 8)", "Elemental, Lightning, Resistance"). Holding R3 toggles advanced info and sends the focus back to
  the first link.
- MEASURED: **what the mod said** before the comparison table. R3 gave `Narrate (tooltip of focus)`, the bag cell's
  tooltip lines not said yet and without the name. Then `focus in a new layer` or `opened with focus` gave
  "Inspect Mode." with the focused link's row, which is the whole tooltip the link is in, and `objective after focus`
  gave the legend. A D-pad move read the link with its group, the text above it ("Energy Shield: 28. +6(5-8) to
  Intelligence, T8. Intelligence, link"), and a tier badge as a panel with a position ("…, column 2, row 1, —
  Elemental, Lightning, Resistance"). When the focus started in the inspected item, the worn item was never read (a
  stash staff against the worn bow).
- MEASURED: **the right stick** is free there. The legend binds its press ("Close") and its hold ("Toggle Advanced
  Info"), not its directions. Pushed in every direction with a merchant open, with the bag alone and with a stash open,
  it moved no focus and changed nothing on screen (`Pad:` lines with no `Focus ->` or screen change after them), and the
  user heard nothing. Pressing the stick in also registered as a push upwards (right stick 0,1 past the trace's 0.2).

## In-game panels (tabs, cursor modes)

- MEASURED: LB/RB cycle the panel tabs Inventory → Quests → Cosmetics → Character → Passives → Skills
  (wraps). All panels share one layer under G; the tab's name is the `label_tab_title` text.
- MEASURED: **M+0x760 = element under the free cursor** while M+0x748 (focus) is null: the hovered
  passive-tree node (tracks the left stick; searched M for the hovered node's address). The game builds
  the node's +0x120 tooltip a frame later and **keeps it** after the cursor leaves (vector stays
  non-empty, root keeps its visible flag), so "has a tooltip" does not mean "hovered". Node tooltip:
  title, stat lines, "Unallocated" (the last text starts with a line break).
- MEASURED: passive tree container: ~1372 group children, nodes are 39×39 elements without text; the
  skill-points icon has its own tooltip (the passive-point rules).
- MEASURED: Quests tab = act world map: no focus and no hover; the tooltip of the area under the cursor
  ("The Riverbank / Monster level: 1 / … / The Bloated Miller") is ordinary texts in the panel layer.
  X opens the quest list (empty at the start of Act 1). The map legend is one label with `\r\n` wraps.
- MEASURED: Cosmetics has no focus until the d-pad is pressed; then ordinary buttons ("Weapon Effect").
- MEASURED: Character tab, inspect mode (R3) moves the focus over the stat widgets: the attribute circles
  hold only "STR" while the "7" is a **sibling drawn inside the circle**; a resistance icon has no text
  and its "0%" sibling sits **just above it**; each widget's +0x120 tooltip explains it. At 1280x1024 in
  English (2026-11-07) the game **hides the captions** ("STR", "Life", the "Resistances" heading: flag 0x5026F1,
  text still there) and the "0%" no longer falls in the icon's rect: a tester's report reproduced as "1 Strength = +2 Life"
  with no number. So nothing is matched by place any more: `SheetStats` tells a widget by the English keys of its tooltip's
  markup (`[Cold]`, `[UncappedResist|…]`, `[Strength|…]` + `[SupportGem|…]`, the same in every language, ClientStrings
  `CharacterPanelFireResistDesc`…), and `PlayerStats` reads the number from the Stats component (`strength` 563,
  `fire_damage_resistance_%` 299…, keys in `catalog/game-ids.txt`; dev command `playerstats`). A stat missing from Stats
  is 0 (chaos resistance at 0% is absent). A number left bare by a hidden caption is named by the tooltip's title. In the stat
  list the cursor lands on keyword links only; the link's own +0x120 tooltip is the definition, and its
  row is text → cell → row (label cell + value cell: "Evasion Rating" | "7").
- MEASURED: Skills panel rows: "LVL: 1, Punch, DPS: 6,1"; empty skill rows have no text (their gem
  socket holds a 1-cell `skillgem_inventory_view`).
- MEASURED: Set Skill Bind / skill-bar management: each slot has no text; the button glyph is an image
  of a smaller class whose texture pointer is at **+0x238** (not +0x240): TriggerLeft.dds … TriggerRight.dds
  in bar order. The bound skill's icon (`…/SkillIcons/…`) carries the skill tooltip, built only after
  the first hover ("Dodge Roll/Sprint" yes, Punch on RB not yet → icon name `UnarmedDefaultSkill`).
- MEASURED: inventory: the hovered **item element** (grid+0x350) owns the full item tooltip at +0x120
  (name, "Stack Size: 3/40", description, usage line with glyph markup `<<…>>` in the tagged text,
  hidden "Account-bound"/"Amount in inventory" lines). Built when the cursor lands, so read it fresh.
- MEASURED: in-game options: control → cell → label/control pair (2 same-class siblings, one captioned)
  → row (rows of one section are same-class siblings: "Device / Channel Count / Audio Mix") → section
  ("Hardware / Volume / Customise"). Rows own +0x120 tooltips with the setting's description.
- MEASURED: when the game window loses the foreground, M+0x748 is cleared (focus comes back on input).

## Gameplay layers (children of G)

- MEASURED (G field → layer, 2026-10-23): +0x558 `HUD` (child 12: quest tracker "Reaching Clearfell /
  Search for the Miller …", flask charges, ground-item tooltip "Withered Wand / Wand / Grants Skill …",
  "Game Paused"), +0xA60 chat (child 13), +0xDD8 objective / tutorial box (child 14: "Talk to the
  wounded man", "Press <<xbox_button_a>> to talk to non-player characters."), +0xB90
  `world_ui_layer_parent` (child 11: NPC and item labels; an NPC label's control id is its metadata
  path), +0x798 NPC dialogue box (child 57 while open).
- MEASURED (2026-12-19, contributor's client, English, dev build; `dump visible` beside a targeted ground item, file
  `ui-tree-InGameState-20261219-131800.txt` in the dev build's `debug/`): the ground item's tooltip is the HUD's child 22
  (`[0,1,16,22]`, an unnamed box at the screen's right, 554x180) and nothing else is under it. Inside, one unnamed element
  holds the item's picture (child 0) and the text column (child 1): a header with the title ("Cultist Crown"), then an
  element named `layout` with the class, the properties, the requirements line (tagged
  `Requires: <valuedefault>{<valuedefault>{15} …}`) and an `explicit-stats` element. The quest tracker's texts sit in
  child 8, so the L3 hold's rule (`GroundItemTooltip.Members`: the title's highest parent with no quest line, gauge or skill
  bar alert under it) takes exactly child 22. Heard live the same day: the hold beside Spiral Wraps logged
  `Ground item tooltip: Spiral Wraps | Gloves | … | Unidentified` and nothing from elsewhere on the HUD. The item's label
  in the world is another layer (`world_ui_layer_parent`, child 15, named by the item's metadata path). The game can keep
  a ground tooltip's text elements from one item to the next, so a screen change lists only the lines that changed (play
  log 2026-12-17 22:07, "Bone Raiment | Energy Shield: 54 | Requires: Level 16, 28 Int" without its class line); the hold
  reads the HUD as it stands.
- MEASURED (2026-12-01, tutoBrujapfcw, level 2, Riverbank, re-entered; evidence `evidence/rt-tip-2026-12-01/`): the game's tip
  "Presiona RT para usar tu nueva habilidad." stood on screen from the entry (paused: "Juego pausado") and is **not** in the HUD's
  `tutorial_popup` (that one is `vis=-`, its label holds only "Presiona <<xbox_button_menu>> para saltar todos los tutoriales"),
  nor in the objective box (+0xDD8, `state+0x318->+0xDD8`, no text). It is a G field **+0xDE0** (child 13 of G's 66; the chat is
  child 14 now, the HUD child 12): unnamed, 513x58 at (1023,1120), flags 0x542EF1, 3 kids, path
  `[0,1,13,0,0,1,0,2]` = a text, no name, font "Fontin", rect 486x32, raw string `Presiona <<xbox_button_rt;0>> para usar tu
  nueva habilidad.` (+0x360; +0x490/+0x538 are the rendered form with the glyph as spaces). A frame element sits beside it
  (`[0,1,13,0,0,0,*]`, 571x102 and 513x58). After RT the layer is gone from `dump visible` (it is created when the tip shows,
  not hidden), so the mod reads it only while it exists. The mod's screen watcher never named this layer (its log shows only
  layer 12 events), so nothing was spoken: add G+0xDE0 to the watched layers like +0xDD8, read its texts once on appearance
  and speak the +0x490 form ("Presiona RT ..." with the glyph token resolved by the existing button-token reader).
- IMPLEMENTED (2026-12-01): `InGameField.Tip` (G+0xDE0, no name: follows the nearest found layer like +0xDD8, looked for every 0.4 s as it exists only while shown); its texts go through `OnTutorialChange` (objective lines: lesson hold, per-area dedupe, noted as a game line so the mod tutorial yields). Awaiting a live listen.
- MEASURED: the HUD's texts reappear whenever a panel closes (the quest tracker hides under panels).
- MEASURED: NPC dialogue: the focus is the dialogue box (its row text is the line plus "Continue"); the
  layer holds speaker name, line, Continue [A], Skip Dialogue [Y]. Voiced lines auto-advance; each new
  line replaces the speaker and line texts (the focus keeps its address, only its text changes).
- MEASURED: chat message list = the chat layer's descendant with most children (~200 lines); each line
  is one text "Name: message". Channels: `#` global, `$` trade (other players); NPC shouts
  ("Wounded Man: Reach... Clearfell..."), the character's own remarks ("Yarkidius: The dead rise
  again?…") and system notices ("AFK mode is now ON…") have no prefix.
- MEASURED (2026-10-25, 0.5.5e): chat channel list = the chat layer's child 2, unnamed, parts `button`, `scrollbar`,
  `textField` like the gateway combo, button click sounds. Its combo fields sit 0xC8 past the options combos'
  (selected int64 +0x5E0, highlight +0x5F0, open byte +0x600, entries +0x750, entry qword 0 → std::wstring):
  Local, Global, Grupo, Susurros, Comercio, Hermandad. The field (child 3) holds the channel prefix: "" Local,
  `#` Global, `%` party, `@` whisper, `&` guild. Filter check boxes (X in typing mode; +0x60A checked) show or
  hide a channel; Global's tooltip says "Conectado al canal 1 Español del chat Global" and Y on it writes
  "/global 1" into the field. In typing mode A opens the system keyboard (Client.txt `OpenVirtualKeyboard`), Y
  sends from the panel. The panel's focus labels came from a hidden "Modo inspección" text in another layer
  until label searches stopped at the layer container.
- MEASURED: pickup = A on the ground item; equip = X on the item in the inventory (tutorial prompts).

## Controller input as the game sees it

- MEASURED (2026-10-23, virtual DualShock 4 through Steam Input, game reports "Xbox Controller #1"): the
  UI manager holds the pad state: **M+0x768** `uint32 buttons; float lx, ly, rx, ry, lt, rt` (0x1C bytes;
  stick up = +y, right = +x, triggers 0..1), **M+0x784** the same layout (previous frame). Copies also live
  in other objects (0x...1110, 0x...E460) not yet tied to a stable owner.
- MEASURED button bits: d-pad up 0x1, down 0x2, left 0x4, right 0x8, Options/Start 0x10, Create/View 0x20,
  L3 0x40, R3 0x80, LB 0x100, RB 0x200, A/Cross 0x400, B/Circle 0x800, X/Square 0x1000, Y/Triangle 0x2000,
  LT 0x4000, RT 0x8000. The touchpad click never reaches the game (0).
- MEASURED: XInput polled from another process sees no pad at all while Steam Input is on (Steam's virtual
  pad exists only inside the game), so reading the game's own state is the controller-agnostic path.
- MEASURED in gameplay: R3 opens a HUD inspect mode (focus on the XP bar: "Level 1 (0%), Current Exp: 0 /
  Next Level: 525"); L3 did nothing visible; the right stick aims ("R to Aim"). Options → Input lists
  device, glyph art, deadzone, item snapping, navigation speed, vibrations — no button remapping.

## Menus and lists (pre-game and game menu)

- MEASURED: game menu (EscapeState) has its own manager; its buttons are siblings (10), so "x of n" comes
  from counting sibling controls. Its hint bar (`entry_label`) lives inside the same layer as the buttons.
- MEASURED: popups built inside the focused layer (exit confirmation) appear as texts of that layer right
  after the focus moves to their button.
- MEASURED: character selection list keeps the focus on the list widget; **list+0x388 = selected index**
  among the entry holder's children (0 Create Character, 1 the character). Entries hold `name_label`,
  `desc_label` ("Level 1 Witch"), `location_label` ("Act 1: The Riverbank"), hidden `league_label`.
- MEASURED: options tabs are buttons with the FourTabButton click sound; **tab+0x391 (byte) = selected**
  (moved UI → Sound on R1). In game, panel tabs show their name in `label_tab_title`.
- MEASURED: glyph variant `;1` = second controller ("Press <<xbox_button_a;1>> to join", "P2"). With the
  real DualSense connected, a virtual pad reconnected later is player 2: it navigates but A on the
  character list did not start the game (Enter did).

## Character creation (0.5.5f, 2026-11-06)

- MEASURED: the screen opens with no class highlighted: A does nothing until the left stick has moved.
- MEASURED: the name step has two states. `name_textbox` focused takes keys; `name_frame` (after B or the stick,
  hint "Entrada [A]"), the league and Continue drop them with no sound or text. X on the frame swaps the variant
  and goes back to `name_textbox`; in `name_textbox` X, the stick and A do nothing.
- MEASURED: the field keeps letters (accents included) and `_`; digits, space, `-`, `'` and `.` are dropped in silence.
  26 letters typed left 23.
- MEASURED: Continue is grey under 3 characters ("", "a", "ab", "aé"; lit on "abc", "___", "aéé", "yarkey"). Grey, the
  stick skips it, Enter does nothing, B lands on `name_frame`. Lit, B lands on Continue. Its flags do not change
  (`0x8542EF1` in both): **button +0x3FA is 1 while grey** (also +0x177 0 and a pointer at +0x128 differ). Found by
  comparing the button at "ab" and "abc", held on a second, rebuilt button.
- MEASURED: `Core::OpenVirtualKeyboard called with mode '0', default text '' and title 'Nombre'` (Client.txt) when the
  field opens. Nothing showed on this desktop. The local Client.txt still records the request for “Nombre” (2026-12-14
  11:08:46). A request alone does not identify the active keyboard. [Steamworks](https://partner.steamgames.com/doc/api/ISteamUtils)
  distinguishes a Big Picture dialog returning submitted text from a floating keyboard sending individual keys.
- Reported with Big Picture (2026-12-23), not reproduced. Offline tests cover losing the foreground with a key pending:
  discard the pending 250 ms edit check and prior typing state. An overlay keeping the game in front would not trigger this.
  Two reports match the guide's A/short-name and unchanged/invalid-letter branches. Neither proves PoE received the
  press. While typing, give conditional Steam help once per unchanged short name on A or a stalled edit. Preserve
  Enter and leaving-field checks. Returning to class selection and reading Steam's controls remain unverified.
  Next live comparison: check focus, foreground and when the name value changes with and without Big Picture. Stop before creation.
- MEASURED: a name in use goes Loading and back to the screen with the `message` label ("Ya existe un personaje con
  este nombre."), which stays after the name changes. The league combo is disabled from then on (`0x8554EF1`, bit 0x0D off).
- MEASURED: leaving and entering the screen rebuilds its controls under the same root, so highlight markers kept by root
  went stale: `FocusTracker` forgets them on a state change.

## Other pre-game findings (0.5.5f, 2026-11-06)

- MEASURED: the login's `motd_frame` banner is a picture; its only text is the tooltip "Se abre en un navegador web".
- MEASURED: LB at login (`patch_notes_button`) opens the patch notes in the browser as a child of the game: Steam keeps
  the app "Running" and refuses a new launch (AppError_16) until that browser closes.
- MEASURED: the selection's filter opens with L3, a glyph beside it and not in the hint bar.
- MEASURED: the notice corner's `> ` lines hold news as well as connection progress: "> No hay ninguna liga disponible
  desde la cual migrar el progreso." (hold Y), "> Se ha producido una desconexión inesperada.".
- MEASURED: a short stick push moves the terms up to 8 paragraphs over 2-3 polls of 150 ms.

## Area level on a new character (0.5.5f, 2026-11-06)

- MEASURED: live on the user's new character in the Riverbank: `+0xC4` holds `01 01 00 00`, the level byte and a flag beside it,
  with the empty vectors at `+0xD0`, `+0xE8`, a full one at `+0x100` and the hash at `+0x11C`. Read as 32 bits it was 257, over
  the limit of 100, so the search refused the level and kept the stale offsets: "Area level 0", instance "47F" (the top of a
  pointer) and the compatibility warning. `AreaLayoutSearch.IsHeader` now reads one byte, as `Compose` always did.
- OPEN: what the flag means.

## The caravan's desert map ("Viajar", 0.5.5f, MEASURED live 2026-11-12, yarkey in G2_town)

- Opened at the "Mapa del desierto" beside Sekhema Asala. The act's canvas holds 39 pin buttons; the D-pad moves between them.
- A pin can draw a button of its own: `canvas > pins > pin [10] > container > button` (72 x 72 under the pin; the pin keeps its
  address at pin+0x300). The button has no text, art, tooltip or pin key (+0x2D0 is 0; +0x2D8 and +0x2F8 are its click sounds):
  it read "Vacío, botón, 21 de 39" (21 times in the user's logs). It is named by the pin above it, within two parents:
  "Keth, botón, 21 de 39" (`UiSemantics.PinNameAbove`, the pin's MapPins row through `DatKey.Row`).
- The hovered pin of this map is a stop of the caravan: MapPins Ids `G2_town_marker_keth`, `…_gates`, `…_badlands`, with a
  name, no words, and the town's own area (WorldAreas `IsTown`). So "Pueblo" followed every destination (46 times in a
  session). A pin of a town's area is the town only when it carries the area's name (`GameLayout.WorldAreaRow.NameOffset`,
  dat column `WorldAreas.Name`); a stop has no kind. Heard after: "Páramo de los mastodontes. Nivel de monstruos: 22. …" and no more.
- What the pin's own button does (the owner on Makoru's sailing map, Act 4, 2026-11-22): D-pad down from a pin reaches it,
  "Seleccionar, A", and A has the captain talk about the place, said line by line from layer 17 ("Makoru. Whakapanu es
  una de las islas más hermosas de Ngamakanui…"); A on the pin itself is "Viajar". Only places with such a talk draw one
  (likely the `worldscreenmappindialogue` rows, not read). So the button reads "Isla Whakapanu, charla sobre el lugar,
  botón, 11 de 19" (`Announcements.PinTalk`). The D-pad's button and the pin the cursor rests on can differ ("Isla de los
  alcaudones, botón" then the popup of Bahía de las anclas): the popup said last is what "Viajar, A" travels to.

## HUD during an area load (0.5.5f, 2026-11-06)

- MEASURED: on an area change or a respawn, `AreaLoadingState` can still show the in-game layers: a `TopLayerChanged` with the
  whole HUD and the chat (1875 characters on a death). 7 such lines in the logs, 3 of them on 2026-11-06. The state's own lines
  are `loading_screen_tip_label` and `loading_screen_area_name`.

## Account flow seen (new Steam account)

Log In → Terms of Use window (I Agree on R3, Continue on A, Back on B) → Account window (Create
Account: name field on Y + Create on LB; Link Account on RB) → character creation (class on the left
stick, class info on the D-pad, Select on A) → name field + league combo + Continue (Enter submits) →
Loading → Waiting → AreaLoading → InGameState (beach, Act 1).

## A first start of the game (0.5.5g, 2026-11-14)

Asked by the owner after a friend's first start: he could not accept the terms of use with the controller (he used the
mouse) and could not link his Steam account (he used OCR). Replayed with `poe2_production_Config.ini` moved aside, the
owner's Steam account, the virtual Xbox pad plugged in before the game:

- MEASURED: the game starts in English whatever language Steam has, with the login screen drawn for the keyboard and
  mouse: no hint bar, "Log In. Sao Paulo (BR) (Auto-selected). PoE2 0.5.5g". Nothing on screen names the controller.
  The mod now says, 2.5 s after the screen and once a session, "The game is waiting for the keyboard and mouse. Press a
  button on the controller to play with it." (`ControllerPrompt`; heard live).
- MEASURED: A on the controller switches the input ("Input method set to Controller") and logs in with the same press.
- MEASURED: **an account that agreed before goes straight to character selection**: no terms window, no account
  window. Both are the server's answer to a Steam account with no Path of Exile account, not a first start's; no file
  of the settings folder brings them back.
- MEASURED: "Terms of Use, RB" on the login screen opens the same text with "Back, B" alone: no "I Agree", no Continue.
- MEASURED: the language is changed blind from the login screen: D-pad up from Options to "Language, English, combo
  box", A, "Choosing: English, 1 of 10", the D-pad through the ten names (each said in its own script), A, "Debes
  reiniciar Path of Exile… Ok, button". The game restarts in that language and the mod follows it.
- MEASURED: character creation reads as before on the fresh settings ("Choose your class: move the left stick, then
  press A"); the fresh file differs from a played one in graphics, volume, `disable_tutorials=false` and the tutorial
  flags, nothing the mod reads.
- Replayed on 2026-12-11 (1.0): see [the account window](#the-terms-and-the-account-window-10-2026-12-11).

## The terms and the account window (1.0, 2026-12-11)

New players said both were not accessible. Nothing on the PC brings them back: no command-line switch
(`command_line.txt` holds the same switches), no ini or registry key, no Steam Cloud data for app 2694490; neither window
is in the bundled `.ui` files (both are built by code: `link_account_prompt_window`, `TermsOfUseWindow`, `tos_notification`
are UTF-16 names in the exe). The login server shows them to a Steam account with no Path of Exile account, at every log
in until one exists. Replayed live with a second Steam account of the test PC that had never started the game (free to
play since 2026-12-11), the virtual Xbox pad and the mod.

- MEASURED: the terms come at once after "Autenticando usuario...": layer `[0,12]` (no name), the button row
  `[0,12,0,0,1]` held before the title `[0,12,2,0]` and the message `[0,12,4]`. "Aceptar" is a check box (click sound
  `FourCheckBoxPress.ogg`) with the glyph `RightStickButton` beside it; "continuar {A}" is greyed until it is ticked; "Atrás
  [B]" leaves. R3 toggles the box (measured three times: Continue usable, grey, usable). The text is a long text of 152
  paragraphs; the left stick scrolls it, the right one does nothing.
- MEASURED: A on Continue opens `link_account_prompt_window` (layer, 1440x778): title "Cuenta", then two sides. Create:
  heading "Crear cuenta", button "crear" (greyed while the name is empty), the row "Nombre de cuenta" with an unnamed text
  box (placeholder "Escribe el nombre de cuenta deseado aquí..."), message "Para poder iniciar sesión con Steam, primero
  debes crear una cuenta de Path of Exile de Steam.". Link: heading "Vincular cuenta", button "vincular", message "Inicia
  sesión vinculando una cuenta de Path of Exile existente con Steam.". Each side's button is held before its field and
  message. No control takes the focus and no glyph is drawn; the D-pad and both sticks do nothing.
- MEASURED: Y focuses the text box (`Core::OpenVirtualKeyboard ... title 'Escribe el nombre de cuenta deseado aquí...'`
  in Client.txt; nothing shows on a desktop); the keyboard types into it and "crear" turns usable. B, in the box or not,
  closes the whole window back to the login. RB (Link) turns the window into one side: heading "Vincular cuenta", a web
  address `https://www.pathofexile.com/login/link/<token>?theme=poe2` (an interactive label) and "finalizado"; no
  e-mail or password field any more (the old `createsteamaccountwindow.ui` had them). A there is Finished: back to the
  login. X, Y, LB and the D-pad do nothing on the link.
- MEASURED: **LB creates the account, from inside the name box too**. Typed with the name of an existing account
  (expected to be refused), it created a new account at once and the game went to character creation: the second Steam
  account now has a Path of Exile account, so this window cannot be replayed with it. Never press LB or Enter on a typed
  name in a test.
- The mod: `ScreenNarrator.Account` reads the window side by side with the buttons it draws no glyph for ("Nombre de
  cuenta, campo de texto, Y para escribirlo. Crear, LB, no disponible ... Vincular, RB. Cerrar, B"), says a button that
  turns usable with its button, adds the keyboard help to the box's focus, and on the link puts the address in the
  clipboard (`ClipboardText`) and says what to do ("ya copiado al portapapeles... Finalizado, A"; the address is read out
  only when the clipboard fails). The terms: title and message before the buttons, the box's state in its caption
  (`ScreenWatcher.SayCheckBoxStates`: a check box worked by its own glyph, before the game), "stick izquierdo" for long
  texts before the game, the login's button bar not said again after them. The login greying out while it connects says
  only what it is doing ("Autenticando usuario..."). Heard live: the terms by RB, the long text, the login; the account
  window, the link and the ticked box by unit tests on the texts measured (`AccountWindowTests`).
- Heard in the same test: B on the terms said the focus underneath twice in 70 ms (the tracker, then the long text's
  close): the close no longer repeats a focus that just moved (`FocusAfterLongText`). Character selection in 1.0 writes the
  second player's prompt as two plain labels of one box, "J2" and "Conecta un mando", said before the character with a
  single pad: that pair is dropped before the game (`ScreenWatcher.DropOtherPlayerPrompt`; a lone "J2" heading a list stays).

## A popup list with no focus: the options' popup notifications (0.5.5f, 2026-11-08)

Options > Interfaz > Chat > "Notificaciones emergentes, editar ajustes" opens "Ventanas emergentes de notificaciones": 31 rows of a
label and a check box. The stick moves a highlight ("L Navegar", "R Navegación rápida" jumps to the end) while the UI
manager's focus (+0x748) and hover (+0x760) stay null and no row element changes. Raw bytes of the popup subtree (0xC00 per
element, `snap.py`-style scratch diff) changed in one place per step: an int at +0x398 of the popup's panel (two levels above
the rows' holder), 0 → 1 → 2 down, 4 → 5 → 6 → 5 down, down, up (`GameLayout.HighlightList`). `NoFocusList` watches the lists
under the last focus's layer once the focus is gone and takes the one whose index moves between rows; its row's check box is
then read as a focus: "Se ha invitado a un compañero al grupo, marcado, casilla de verificación, 8 de 31", A reads "desmarcado".

## Vendor, stash and waypoint map (2026-10-23, 0.5.5e, Clearfell Encampment)

- **Controller images at high resolution (2026-12-17, offline).** `Poe2UiExtract paths <gameDir> /gamepad/`
  lists both `<family>/button4.dds` and `<family>/4k/button4.dds` for Xbox One, DualSense, DualShock 4 and Steam Deck.
  `ControllerGlyphs.Split` takes the family after `Gamepad/` and the file after the last slash. Keeping the nested
  directory produced the spoken name `4K/Button4` and failed the confirm check in `UiSemantics.IsConfirmGlyph`.
  The same reader names the shop button. `AccessibleUiNode.ReviewLines` lets L3 recover the shortcuts on lists
  without a tooltip after moving cuts off the opening announcement.

- MEASURED: vendor window `NPCBuyWindow` (Renly, "Buy or Sell items" on X): stock in a `TabContainer` with
  `buttons_container` (tabs "-1-" "-2-" "-3-", FourTabButton) and `pages_container`; each page has its own
  12×11 grid element. The selected tab is drawn after `fade_bar` and has **tab+0x391 = 1** like options tabs.
- MEASURED: stash panel (title "Stash" at +0x2E8): `top_level_tabs` holds a vertical tab list ("1".."4",
  plus "Buy Stash" with the same click sound but +0x393 set instead), a title label with the tab name, and
  `pages_container` with a 12×12 grid. +0x391 marks the selected tab. GameHelper's PlayerInventories map
  named stash tab 1's inventory `BereksTamingExchangeOutput`: unknown inventories must not be read as slots.
- MEASURED: an item tooltip's price is a child named `cost`: an image with key
  `Art/2DItems/Currency/Ruthless/CoinPileTier1.dds` then a label "128". The inventory's gold counter is a
  label "0" whose child is the same coin image. Sell value appears in the same `cost` block on own items.
- MEASURED: **label+0x6D0 = packed ARGB text colour**: unaffordable price FFE40000, "Buy Item" FFBDBD9A,
  stat lines FFA0A0A0 (four labels of one tooltip). Unmet requirements should use the same red (not seen yet).
- MEASURED: the waypoint "Teleport" map keeps the quest list panel visible-flagged but off screen
  (x = 2596 on a 2560-wide root): snapshots drop texts whose absolute rect misses the root rect. The D-pad
  moves the map cursor between areas; the hint bar's A action ("Instance Manager" on the town) appears only
  where A does something. Clearfell (no waypoint taken) showed no A action.

## A side panel with no name: the Trial's relic locker (0.5.5g, 2026-11-14)

- MEASURED (dump with the locker open, in the Sekhemas' last room): the panel opened at "Cofre de reliquias"
  (`Metadata/MiscellaneousObjects/Sanctum/SanctumLocker`) sits with the other side panels (`panels_parent` > group >
  panel) and has no framed title and no title label: an image where the title would be, the grid, and a search box whose
  caption "Resaltar objetos" was its only label. `FirstLabel` took that caption for the panel ("Movido a Resaltar
  objetos"), and the grid's cells came with no panel named.
- A label with a text field among its siblings is that field's caption, never a title (`UiSemantics.CaptionsField`).
- An untitled side panel with no label is named by the object it was opened at: the last object named with its button
  that the player still stands at (`ProximityNarrator.UsedObject`; not a character, an item or an exit), taken when
  the panel is first seen (`UiSemantics.OpenedAt`). Used for item moves and as the focus context inside the panel.
- A Trial reward chest's name carries a colour tag ("<rgb(157,157,157)>{Arcón del arcanista de plata}", the key's
  metal): dropped by `ControllerGlyphs.InName`.

## Items in a grid: search highlight, unmet requirements (0.5.5f, 2026-11-10)

Measured on yarkey's stash and inventory in G2_town (UI dumps `ui-tree-InGameState-20261110-07*.txt`, read-only memory
snapshots of the item elements under three searches).

- **A merchant's search** (Shambrin, 2026-11-10) works as the stash's: "4 resaltados: Sandalias de red, columna 1, fila 3. …".
  A tab changed with a search typed keeps the search: the watch drops the grid no longer drawn and takes the one drawn in
  its place (it said "Búsqueda borrada" and nothing more before). A merchant's page changed from the inventory's side is
  said by its tab ("pestaña 2"; Risu's are named: "Armaduras").
- **Search highlight.** A stash's field "Resaltar objetos" (L3 "Editar búsqueda", hold L3 "Borrar búsqueda") lights the
  items that match and dims the rest; the player's own inventory beside it is not touched. Each item element (the grid's
  children, entity at `+0x4E0`) holds the state in the byte at **`+0x624`**: 0 with no search, 1 dimmed, 2 lit; the byte at
  `+0x627` is 1 only while dimmed, and its drawn alpha (`+0x16F`) falls from FF to 8C. Validation: all 21 items of the tab
  read 0 with the field empty, 1 with "cetro" (no match), and with "guante" the three gloves read 2 and the other 18 read 1,
  as the screen showed. `InventoryReader.HighlightOf` trusts only the pairs (2, 0) and (1, 1); anything else reads as no
  search. The offset rides on the inventory controls' measured shift (`ControlGroup.Inventory`), like the entity pointer.
  An item's cell is its `RelativePosition` over the grid's cell size (`+0x33C`, 80 units).
- **An item the character cannot use.** The game paints its cell red, but nothing in the item element tells (four red
  items against nineteen others: no byte in 0x1000 separates them). The tooltip does: the requirement line colours only
  the unmet value inline, `Requiere: <valuedefault>{Nivel <valuedefault>{19}, <augmented>{10} Fue, <unmet>{21} Int}`
  (`+0x360`, the text with markup). `UnmetRequirements.Of` names each part holding an `<unmet>` tag ("21 Int"). An
  unidentified item is red too and says so on a line of its own ("Sin identificar").
- **Equipped line.** `Equipado: [WeaponSets|Set de armas]<<weapon_set_2>>`: the picture's name repeats the words before
  it, so the picture adds only its numeral (`InlineIcons.WithoutEcho`).
- **A grid on arrival and on leaving.** A grid's hovered item (`+0x350`) is filled up to 170 ms after the cursor arrives,
  and emptied a moment before the focus moves to another grid: an empty cell is said on its second reading only. While
  a currency is being applied (X on an orb, then the right stick's quick navigation) an equipment slot's grid names no
  hovered item at all: the item lying over the cursor's cell is then read from the grid's children
  (`InventoryReader.ItemAt`). A on the slot applied nothing in two tries with an Orb of Augmentation on a one-modifier
  magic spear, and the legend offered no apply button there: how the pad applies a currency to a worn item is not known.

## A merchant's search and its tabs (1.0.0, 2026-12-13)

Measured on a town merchant with three tabs ("-1-", "-2-", "-3-") in two sessions, the owner driving the game while a
research line logged every page of the stock and the tab buttons (the mod read only).

- **The game searches a tab only once it is drawn, then keeps the verdict.** The grid > page > `pages_container` chain
  holds one page per tab, each with its items whether drawn or not (a hidden page's visible flag is off). Typing
  "talisman" with tab 1 shown said "Nothing highlighted" (no item lit on any page, some dimmed) and nothing more for five
  seconds, while the talisman lay on tab 2; retyped, the field said "1 Result Found" and still no page lit it until tab 2
  was turned to, after which the watch read it lit within 400 ms, and lit again once hidden. Clearing the field said
  "Search cleared", so every page, hidden ones too, read no search. Inferred from the speech lines of that session: no
  per-page bytes were logged in it, so the hidden page's own state (unsearched or dimmed) is not known. The first session looked as if hidden tabs were searched because
  each had been turned to after its search. The full result the field counts is kept elsewhere, not found.
- So a search is said for the tab shown ("3 highlighted: …", as before), and a tab is said to hold lit items as it is
  named on arrival (`SearchHighlightWatch.ShownPageLit`, read then, not from a poll: a poll 300 ms old missed tab 2).
- **The note read as the tab is said holds (third session, logged).** Each of 27 reads of the shown page, LB/RB from
  the field, the grid and the inventory beside it, and a merchant reopened with "sword" still typed, found the page
  already searched (0 items unsearched), the first arrival after a new search included: "tab 2 has highlighted items"
  for "rare" (5 lit), "tab 1 has highlighted items" for "sword" (7 lit), "Buy or Sell, tab 1 has highlighted items" on
  reopening. Una's stock, which shows no tab bar to a sighted player, still has one tab button and one page ("-1-").
- **Two old faults heard in that session.** Leaving a merchant with its search still typed said "Search cleared": the
  inventory beside it, never searched, was all the watch had left in view. Now only a grid seen with a search on it
  reading none is a clear. And a lit item's name filled in from its tooltip once the cursor passed ("Sanctuary Sword",
  then "Chilled Sanctuary Sword of the Lynx") said the whole list again; a set of matches is now told by its cells.
- **A third old fault, the search line cut by the focus (heard in a later live check the same day).** A cursor coming to
  a tab can wait about 300 ms for its panel (`NewLayerFocusDelayMs`), and that focus is said with an interruption. On one
  of four tab arrivals the watch queued "1 highlighted: Simple Dagger" 248 ms into the wait, and "tab 3 has 1
  highlighted item. Lush Rawhide Belt…" cut it 70 ms later. The watch now speaks through `ScreenNarrator.SayBesideFocus`,
  which holds its line until that focus is said and drops it if the cursor moves to another element first, so a line
  for a tab already left is never said over the next.
- **The note rides on every crossing from the inventory, and is meant to.** Scrolling right past a merchant's column 11
  lands on the inventory's column 1, and scrolling left lands on the stock again, so the context said with the focus went
  "tab 2", "Inventory", "tab 2" six times in ten seconds, each "tab 2" with its note ("tab 2 has 5 highlighted
  items"). The tab's name on each crossing is older ("tab 1. Impala's Quilted Vest…, column 11" in a log of 2026-11-24).
  Leaving the note out on coming back with the same items lit was built and then undone at the user's word, because the
  reminder on each crossing is wanted (2026-12-13).
- **Tabs pair with pages by their place, not by the tree.** The three buttons share one parent and sit at x 351.5,
  440.5 and 529.5 (`RelativePosition`, read with `peek.py`), left to right "-1-", "-2-", "-3-", the order of the pages.
  Their order among the parent's children changes on every switch: the selected button is moved last.
- **A fourth control with the tab click sound** (children `button_up`, `button_down`, `button_end`, another parent) has
  its visible flag off; it is no tab.

## Quest tracker rows (0.5.5f, 2026-11-10)

Each `quest_display` of the HUD holds a `title_layout` with one `title_label` (the quest's name) and a
`quest_info_layout` of `quest_info_entry` rows, each a `bullet_point` and a `quest_info` (an objective). Only objectives
name what to look for: the title "El pozo de las almas" made every town's well the quest's target (`QuestTexts` leaves
`title_label` texts out).

## Build Planner gems (0.5.5f, 2026-11-10)

Measured on yarkey (level 23 Mercenary, "Campaign Progression - [0.5.5] Twister G" active) in G2_town: screenshots of the
tree's planner, the Skills panel and the inventory, a UI dump with the Skills panel open, read-only memory scans.

- **Where the game shows the build's gems.** Nowhere on the Skills panel: its rows carry no build mark (screenshot and
  dump). The tree's planner is one list ("Active Build"). The game shows the build's gems only in the engraving window
  (a first category of the build's gems) and the build's equipment as a small planner icon on each slot the file names,
  whose note is read on a held R3 ("Mostrar notas del Planificador de build": the file's `additional_text`, read by the
  screen narration as it appears). So the mod sets the file's gems against the character's own.
- **The file.** `skills` = `[{id, level_interval [from, to], support_skills: [{id, level_interval}]}]`, ids are
  BaseItemTypes ids under `Metadata/Items/Gem/` **or** `Metadata/Items/Gems/` (595 and 641 rows): a gem is told by its
  id's last part. `inventory_slots` = `{inventory_id, additional_text, level_interval, slot_x, slot_y}`.
- **The active build without the tree.** The game's settings (`Documents\My Games\Path of Exile 2\poe2_production_Config.ini`)
  hold `active_builds=[{"character":"yarkey","path":"file:C:/…/x.build"}]`. `BuildPlanFolder.Active` reads the file
  it names for the character; what the tree's marks matched after the settings were last written wins (the game may write
  them late), and marks that read "none" then mean none. A build followed on the website has no `file:` path: no gems read.
- **Gem names.** A gem not owned has no item to read its name from: `GemNames` takes it from the game files' `gems.json`
  (`GemIndex.ByBaseItem`, by the last part of the id, case ignored), made again at every start, since 2026-11-10; the
  hand-made `gem-names.json` is gone. Over the 101 gems yarkey's seven build files name, both gave the same name in all ten
  languages. A gem newer than the catalog, or one the files mark unused (`[DNT-UNUSED] …`), is named by its id's words; a
  name the game fills in play ("Espectro: {0}") is said without the hole. A Skills row without a gem is matched by the
  names of the skills the gem grants (`GemNames.RowNames`), not only by the gem's.
- **The character's gems.** Every server inventory of the player (`ServerData.PlayerInventories`, read on demand with
  the host's `InventoryStruct`/`InventoryItemStruct`: `ServerInventory`) is looked through for gem items: those of the
  main inventory are "in your inventory", those elsewhere are skills. Seen with the dev command `inventories`: inventory
  47 holds the skill gems (x = the skill's slot: Attrition 1, Whirling Slash 3, Twister 5, Herald of Thunder 8; the
  panel's row is x + 5), inventory 75 the weapon's own skills (Spear Stab, Spear Throw, Punch); the host's enum names for
  those ids are PoE1's and mean nothing here.
- **Socketed supports: the skill gem item's `Sockets` component** (the host's component lookup names it). MEASURED: a
  scan of the game's memory for the entity of the Martial Tempo socketed in Whirling Slash found it inside one component
  of the skill's own item, at **+0x30**; the component is {vtable, owner entity +0x08, …, entity pointers from +0x30,
  a std::vector at +0x60 two bytes long (the panel shows two sockets), …, 0x90 bytes}. Twister's and Herald of Thunder's,
  with no support, hold zeros from +0x30 to +0x60. Only one support per skill was there to see, so the second socket's
  place (+0x38 by the layout) is not measured: every pointer from +0x30 up to the vector is read and believed only when
  it is an item entity whose id is a support gem's (`GameLayout.Sockets`). The support socket elements
  (`new_support_gem_entry`) hold no entity: a socketed gem's tooltip names it, and that name tells which socketed gem it is.
- **Skills panel elements** (dump): each row = `skillgem_socket_frame` → `skillgem_inventory_view` (an inventory view
  whose child item element holds the skill gem at `+0x4E0`), `skill_title_layout` (NIVEL:, number, name), `dps_frame`,
  `support_gem_container` → one `new_support_gem_entry` per socket. An empty row has no item element.
- Support focus uses the last visible title text (play copy `ui-findings.log`, “NIVEL:”, “7”, “Espadazo”).
  `SocketSkill` prefixes speech only, keeping the support label intact for tooltip deduplication and build matching.
  If the title is missing, use the row's active or meta gem name from the catalog. In the play copy's
  `accessibility.log.old` (2026-12-15 17:59:28–35), picking up Ataques rápidos I went straight to
  `new_support_gem_entry` and alternated between two different “1 de 2” sockets without focusing a skill.
  The hand interrupted the first destination 111 ms later. Queue it behind a named socket.
- **What is said** (`UiSemantics.BuildGems`, pure `BuildGems`): on entering the panel "Build: 2 de 9 habilidades, 0 de 20
  asistencias. Siguiente habilidad: Colmillos de escarcha. Siguiente asistencia: Furia II para Corte giratorio"; on a
  skill's row "en la build. Asistencias de la build: Furia II, falta; Ataques rápidos II, tienes Ataques rápidos I; Empuje,
  falta" or "fuera de la build"; on an empty row the build's skills still to get ("…; Frenesí de combate, desde el nivel
  26"); on a socketed support "en la build" / "la build pide Ataques rápidos II" / "fuera de la build"; on an empty socket
  "La build pone aquí: …"; on a cut gem anywhere (inventory, stash, vendor) "en la build, para Torbellino" or "fuera de la
  build"; on an engraving choice the same, told by its name. A gem the build uses only below the character's level is
  left out; one it takes later says from which level.
- **`InventoryReader.IsGem` took only `/Gems/`:** Twister, Attrition and 593 other gems under `/Gem/` were no gems to the
  move news and the loot filter. Both now ask `BuildGems.IsGemId`.
- **A skill a weapon grants** (Parry from a buckler, Spear Stab, Spear Throw) has a row but no gem view: its
  `skillgem_socket_frame` holds a bare element, and Parry has no item in any server inventory (dev command `inventories`
  with a Ridged Buckler equipped). Such a row is told by the name in its title (`skill_title_layout`), and the names of
  all the rows are kept so that Parry counts as owned ("Build: 3 de 9 habilidades" once the buckler was on). An empty
  row's title keeps a bare "NIVEL:": the row is empty when nothing names it.
- **Stash tabs are server inventories too** once seen (145 and 146 here): only the main inventory and the skill
  inventories are looked at (`GameLayout.SkillGemInventories`: 47 and 75 measured, plus whatever a gem view of the panel
  shows through `InventoryReader.InventoryOf`).
- Not read: which gems are Spirit gems before they are owned (BaseItemTypes only tells skill from support; an owned one's
  tooltip says "Reserva: 30 Espíritu").

### A meta gem's skills

From the files on 2026-11-28; not seen live.

- **The game's files:** 44 gems are `MetaSkillGem` (`catalog/gems.json`): Cast on Critical, the Invocations, Mirage
  Archer, Ancestral Warrior Totem (tags `totem`, `meta`, Str 100), Hollow Form… Their sockets take skill gems and
  supports alike, and the supports there support the skills held too (poe2wiki "Meta gem", read 2026-11-28).
- **The build files** in the owner's BuildPlanner folder list a meta gem's skill among its `support_skills`, then the
  supports: Raxx's Oracle "Act 4+" has `SkillGemCastOnCritical` [58-100] ← Thunderstorm, Conduction, Magnified Effect II,
  and Thunderstorm [14-100] on its own with the same two supports; the Grenades and Whirling builds do the same with
  Mirage Archer ← Cluster Grenade and Hollow Form ← Whirling Assault.
- **What the mod reads:** the slot's gem with every gem of its `Sockets` component (skills too, not only supports),
  and each skill read there gets its own sockets read once more. `BuildGems.Owned` makes the skills of it: the meta gem
  with all it holds (so the file's Thunderstorm under Cast on Critical is "socketed"), then each skill held that no
  slot holds, owned, with its own sockets plus the meta's supports (so the file's Thunderstorm entry is owned and its
  supports socketed). A meta gem's line says "Gemas de la build: …" instead of "Asistencias de la build: …", the panel's
  count of supports leaves its skills out, and the next one to socket is "Siguiente: Tormenta en Lanzar al crítico".
- **Unverified:** that the held skill gem's entity is in the meta gem's `Sockets` component like a support's (the
  layout was measured on supports and runes only), and whether a held skill has sockets of its own. Check with any meta
  gem a character can socket (a Monk: Cast on Dodge, the Invocations): open its Manage Sockets and hear the build lines.

## Build Planner gear (0.5.5f, 2026-11-10)

Code and unit tests only (the game was in use): what a live session must check is listed last.

- **The file.** `inventory_slots` holds one entry per piece: `{inventory_id, slot_x, slot_y, level_interval [from, to],
  additional_text}` where the text's first line is the base in the author's English and the next are the wanted
  modifiers, numbered, most important first (0 to 8 in yarkey's ten files); or `{inventory_id, slot_x, slot_y,
  unique_name}` with no levels, the name sometimes followed by a note in brackets ("Darkness Enthroned (body armour)").
  `inventory_id` is the game's inventory name: `Weapon1/2`, `Offhand1/2`, `Helm1`, `BodyArmour1`, `Gloves1`, `Boots1`,
  `Amulet1`, `Belt1`, `Ring1/2`, `Flask1` (`slot_x` 0 life, 1 mana), `Charm1` (`slot_x` 0..2). Pure `BuildGear.Parse`,
  `EntryFor` (the latest piece that applies at the level, else the first to come).
- **Which slot a control is.** An equipment slot is a one-cell inventory grid (`role=GridCell`, play log 2026-11-10:
  `text="Casco, Halo de cólera, raro" context="Inventario"`); `InventoryReader.InventoryOf` names its server inventory,
  and the host's `InventoryName` uses the file's very ids (`Helm1`…), so the slot is `InventoryName.ToString()` and, for
  `Flask1`, the cell's column. A stash tab the host names after a slot is told apart: the slot's own cell holds the
  entity its server inventory holds. `Charm1` is not in the host's enum: charms are not compared.
- **Where an item goes.** By its id's folder, read live (`InventoryReader.ItemBaseId`; ids seen in the play logs
  2026-11-08..10): `/Armours/Helmets/`, `/BodyArmours/`, `/Gloves/`, `/Boots/`, `/Armours/Shields/` (bucklers too:
  `FourShieldDex`) → both off-hands, `/Weapons/` → both main hands, `/Rings/` → both rings, `/Amulets/`, `/Belts/`,
  `/Flasks/FourFlaskLife…` and `…FourFlaskMana…`. Charms (`/Flasks/FourCharm…`) go nowhere: the files say
  `Charm1`, which 1.0's Inventories and BuildPlannerInventories do not have. Quivers (`/Quivers/`) and foci (`/Armours/Focii/`)
  go in the off hands, a one-hand weapon too where the build has one of its class there (2026-12-11). Of two slots that take it, one whose base is of the item's class silences one that asks another class
  (`BuildGear.OfItsKind`; yarkey 2026-11-15, "ACT 1 … Grenades": a talisman was set against the first set's Tense
  Crossbow before the second set's Changeling Talisman); a class not known (a unique, a base the files lack) stays.
- **Weapon sets in the file.** Gear is per set (`Weapon1`/`Offhand1`, `Weapon2`/`Offhand2`) and a passive may carry
  `weapon_set`; a skill carries none (28 files, 2026-11-15: `id`, `level_interval`, `support_skills` only), so which set
  a skill goes with is not in the build.
- **What is compared, and from what.** The worn item per slot and its base id come from the server inventories without
  any tooltip (`ServerInventory`); its base name from the item (`ItemBaseName`), its rarity from `ItemKind`. Its modifier
  lines exist only in its tooltip, which the game builds when the cursor rests on it: the lines of each worn item are
  kept from the last time its slot was focused (dropped when the item leaves the slot). So the summary counts bases for
  every slot and modifiers only on the pieces read. Reading them without the cursor needs a measurement: whether a slot's
  item element keeps a tooltip root (`GameLayout.Element.TooltipsOffset`) before it was ever hovered, or where the item's
  `Mods` component keeps its explicit modifiers and their values.
- **Names and texts.** `GearCatalogs.cs` is the contract with the game files' catalogs: `IItemBases` (a base by name in
  any language or by id, with its armour, evasion and energy shield) and `IModTexts` (a modifier line in any language →
  template and numbers, and back). `BuildGear.Bases` / `BuildGear.Texts` are the seam, empty until the plugin sets them.
  A wanted line and an item's line are the same modifier when their templates are, else when they are the same words
  around other numbers (the author's line, or the game's own text of it); they compare by the first number. A wanted
  line the texts do not know is "not compared", never missing, and is left out of the counts; a base the files do not
  name is said in the author's words and judged only by an equal name; a unique only by its own name.
- **Speech.** `DescribeInventory` puts the short line before the item's lines and the modifiers after them (the tooltip's
  own lines: read on focus, tap and hold); nothing is said of an item until its tooltip is read, so no modifier is
  called missing from a tooltip still being built. The summary rides the panel notes of the player's own grids, kept off
  when the focus comes from another grid (stash, merchant). A worn piece whose slot was not focused yet is compared by
  the lines made from its modifiers in memory ([item mods](item-mods.md)); the item under the cursor always by its tooltip.
- **To check live.** (1) Inventory open, cursor on the helmet: the log's `Speech` line ends with "Build: …" and one line
  per wanted modifier; with the catalogs loaded the base and the lines are Spanish. (2) Cursor on a helmet in the bag or
  a merchant's stock: "Build, Casco: n de m modificadores, …" right after the name. (3) Open the inventory: `Focus ->`
  shows `notes="Build: … piezas con su base…"`. (4) Flasks: that the grid's column and the server item's X are 0 for
  life and 1 for mana. (5) A two-handed weapon and the off-hand entry; a ring against both ring slots.
