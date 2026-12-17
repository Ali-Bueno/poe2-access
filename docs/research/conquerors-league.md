# Conquerors of Wraeclast on a controller

Read from the files and the exe of 1.0 (builds 27308842 and 27312575) before the servers opened on 2026-12-11. Nothing here
has been seen in play; what needs it is at the end.

## December 16 rollout

[1.0.0c notes](https://pathofexile2.com/en/community/post/12865), Steam 27434897. Compared the refreshed catalog
with 27404403. All 7,181 checked references survived. No new area IDs, 18 English area names changed,
and all 11 added monster IDs are covered. The map pin row grew, see [exe layouts](exe-layouts.md).
Veteran and Elite troops, a gold cache for map owners and lower endgame costs are in the notes.
Retreat was not listed. The Act 5 [fire wave](boss-mechanics.md#act-5-harbor-boss-fire-wave-100c)
now has timed areas.

[GGG post 11223](https://pathofexile2.com/news/11223) describes staged changes. Steam 27404403 is the baseline,
not confirmation of deployment. Check-Patch passed 79/79 and 21/21. The 50 files from the play copy's GameData catalog
were copied and hash-checked under `D:\code\decompilers\projects\poe2-research\builds\27404403\catalog`.

- HireWindow now keeps split title text before the count and accepts numeric power and price rows. A synthetic rank
  before power previously displaced both values. HireAndPinTests covers split ranks, a percentage and a displayed total.
  Verify the actual outpost card, including whether rank is art only. Read prices and power from the game.
- Audit Retreat on army defeat even if the character lives. DeathWatch only covers character death. Check the focused
  action, any confirmation, and the reward cache with and without map ownership.
- After each data refresh use [catalogdiff](../../tools/research/gamedata/README.md) against that baseline.
  All ten map IDs already exist. MapGhetto through the announced set (Colony is MapBirdColony) include reused English
  names, e.g. MapGhetto = Blooming Field but Spanish Gueto. Check area names, actual destinations and Act 5 boss variants
  even if game-news finds no new key. HideoutPrison, HideoutFarmlands and HideoutEstate already have localized names.
- Check the Act 5 final boss's Cannon-Fire timing against the revised telegraph. Review new supports, item bases and
  Runeforging outcomes after extraction. Atlas choice changes were tentative.

## The battlefield
The window before a battle ("Campo de batalla"). Troops are moved like items: the slot's legend is the inventory's own
(`ItemActionLiftToCursor` "Recoger", `…PlaceFromCursor` "Colocar", `…Swap`, `…Unstack`, `…PlaceFromCursorStack` "Fusionar"), so A
on a troop picks it up and A on a position puts it down; a troop dropped on the reserves goes back ("Volver a las reservas").
Positions are front and back, centre and sides (`conquerorsunitlocation`). A big fort also asks for the catapult in its slot.
Starting without enough power, supplies or the catapult gives an error in words (`ConquerorsBattleWindowError…`). The tutorial
texts speak of the mouse only. With no text of their own: the bar of both powers (the mission's window says them as "Poder del
enemigo" and "Tu poder") and the marks of a troop strengthened or weakened.

## The other screens
- **Bastion:** by Varek ("Varric" in some texts) in town. Five picture buttons: leave, castle information, manage army, recruit, upgrades.
- **Recruiting:** minus all, minus one, plus one, plus the maximum, a slider and "Contratar"; the legend also has "Contratar
  tropas x100" and "(máx.)".
- **Mission map:** "Interactuar, mantén presionado: Mapa de la misión". Missions show what they require and give, and both powers.
- **Atlas:** X opens the side panel; its list has "Comandar a …" and "Verificar influencia de la facción". A commander is sent to
  a pin with a Waystone (A) and a Tablet.
- **Forgemark:** the reforging currency on an item, choose the modifier, then the bench ("Mesa de reforja") fractures it. The old
  Reforging Bench is now "Mesa del Maestro de la forja".

The mod names the picture buttons (`Announcements.PictureControl`) where nothing in the game does, and the supplies and army
power pictures inside a text (`InlineIcons`).

## In the world
- **Boss arenas:** `Battlefields/*/Objects/ArenaMinimapIcon`, twenty, all built on `BossRoomMinimapIcon`: listed as boss rooms.
- **Treasuries:** a minimap mark with a name of its own ("Tesoro de la cripta"), and a door "Sala del tesoro" that is a barrier
  with a target, so it reads and sounds as a closed door. The mark was listed nowhere until 2026-12-12 (below, "The treasury").
- **Travel supplies (2026-12-17)**. Town Varric is `Metadata/NPC/League/Conquerors/VarekTown`. In the
  Ziggurat Encampment the tracker named him with 68/275 for Azak Village. Match the complete localized
  `({0}/{1})` travel template in quest-goals.json. Keep him in Quest and announce the 207 shortfall,
  suppressing the repeated bell only while this objective shows insufficient supplies.
- **Supplies:** a chest that cannot be targeted until its `unlocked` state, so it is listed only from then on.
- **Reforging Bench in town:** icon `ConquerorsCraftingBench`, sounds as a bench.
- **Characters of the battle window** (`*BattleUI.ot`) turn off their own target and are left out.
- **Banners** ("Batalla completada", "Ejército derrotado", "Castillo tomado") are the same `CompletionNotifications` pop-up as
  "Mapa completado", which the mod already says.
- **Allied troops** are ordinary monsters; what makes one an ally is the side the game gives it, which the mod reads
  (`Positioned.IsFriendly`) as it does for minions. Their faction in the `.ot` is only the colour of their banner.

## To see in play
The recruiting buttons, that allied troops read as friends, how many sounds a battle
makes, and the modifier list of the reforging currency.

## Seen in play (2026-12-11, evening)
The mission map (hold A on Varric, or his dialogue's "Mapa de la misión") and the army (hold X, "Tu ejército"), read live with
`dump visible` and `focusinfo`:
- **Troop slots** (`EntityFrame.dds`; the enemy's `EntityFrameRed.dds`) hold only the count; the troop is the portrait child
  (`Portraits/Ezomyte/MediumPortraitMercenaryAxe.dds`), which owns the tooltip: title ("Hendidor ezomita"), the count again,
  "Poder: 6 (24)" (each, all), the coin and "Costo: 113", the description. The focus takes a child's tooltip when the frame
  has none, so a slot reads "Hendidor ezomita, 4, 1 de 8, Poder: 6 (24). Costo: 113 oro…"; the enemy's slots are focusable
  the same way. An empty slot reads "Vacío" (the army's heading named it before).
- **Numbers beside pictures**: gold (`Market/MarketIconGold.dds`), supplies (`Conquerors/ConquerorsSupplies.dds`) and army
  power (`Conquerors/IconPower.dds`) are separate pictures beside the number, not inline markup, so the inline-icon names
  did not reach them: the bottom bar now reads "107 oro, 6 suministros, 42 poder de ejército", the army bar's power (drawn
  on `PowerBgPlayerRightShort.dds`) "42 poder de ejército". A label that already says it ("Poder del enemigo:", "Tu poder:")
  keeps the number bare.
- **Requirements** ("Se requiere:") are two focusable boxes, a picture and a number, whose tooltip is the unit's name or
  "No tienes suministros suficientes" when short: "10 suministros, 1 de 2, No tienes suministros suficientes". They were
  taken for map markers (two siblings with one tooltip line each) and named by tooltip and direction.
- **The attack window** (`conquerors_unit_comp_parent`) is drawn inside the map's layer with the focus on the first slot;
  its texts were taken for rows scrolling under the focus. Now what it adds after the focus: "Tu poder: 42. Tropas de reserva.
  Volver a las reservas". "Atacar" is a bare frame over the caption and reads "Atacar" with its tooltip (why it cannot start).
- **The world label's held action** ("Interactuar / Mantén presionado: Mapa de la misión" beside Varric, "Abrir alijo /
  Mantener presionado: Ajustes de alijo" at the stash) is drawn a moment after the target settles and is not in the UI tree: a
  `dump visible`, the label element and its group hold no copy, and the only heap copy of the text has no pointer to it (a text
  layout cache). The mod reads it from data instead (next section). Live: "Varric, A; mantener A, Mapa de la misión", "Una, A;
  mantener A, Comprar o vender objetos", then plain "Varric, A" on the next target in the area.
- **A troop's tooltip pictures** (MEASURED, walked live from the portrait's tooltip root): the two before the name are its tags,
  `Conquerors/IconTagHuman` (the head) and `IconTagMelee` (the sword) for "Hendidor ezomita", the textures of
  `conquerorstrooptags` (seven rows: Ranged, Melee, Beast, Undead, Human, Lightweight, Gargantuan, each named in every language).
  The red flame on the portrait is `IconEnemyResistanceFireWeak`, a row of `conquerorstroopresistances` (fire, cold, lightning
  and physical (`IconEnemyArmour*`), each Strong or Weak; its texts are English only). The three arched boxes beside the
  portrait are drawn in the tooltip's background (`UnitPopupMainBg.dds`), no element, nothing in them. Said now (`TroopIcons`,
  in the tooltip's order): "Hendidor ezomita, 4, fila 1, 1 de 4, Humano. Cuerpo a cuerpo. Débil ante el fuego. Poder: 6 (24)…".
- **The "I" / "II" marks** number the grid's two rows of four; they, and the empty slots' silhouettes (an axe in row I, a bow in
  row II, matching `conquerorsunitlocation`'s Front and Back), are drawn in the grid's background `CompositionBg.dds`, not as
  elements, so no slot carries its row. The mod derives it from the slots' rects under that background
  (`UiSemantics.ArmyRowPlace`): "Vacío, fila 2, 3 de 4" instead of "7 de 8". Whether row I takes only melee troops was not
  tried (it would need recruiting).
- **Closing the army** with B is the game's own single close: it goes back to the mission map, with the focus on whatever
  had it ("Acto 1") or on nothing when the map opened from Varric (no mission chosen, its legends gone); a second B closes the
  map. The mod said nothing in the second case, so the army's layer stayed the "last focus layer" and its next opening was
  taken for a move inside it (its first troop said alone, then cut by the window's line). Now: "Misiones" when the focus is
  left for the map under it (`ScreenNarrator.TickFocusLeftForPanel`, which also forgets the closed layer), a focus whose layer
  the screen has not reported yet waits up to 600 ms for it (`AwaitsItsLayer`), and back in the world after a panel, focused
  or not, the target A uses is said again ("Varric, A", `ProximityNarrator.SayTargetAgain`).
- **Not offered yet:** recruiting and the Bastion (Varric's dialogue: La vanguardia, Renly, Mapa de la misión).

## The treasury (MEASURED 2026-12-12)

User `oasis1701` beat the commander of the Corrupted Hamlet (`Conquerors_Village_Offense`), picked up the Hutch Key and could not
find the treasury in the scanner. Read live with the game paused 34 cells from its door, and in the files of the same build.

- **The mark.** `Battlefields/*/Objects/TreasuryMinimapIcon` extends `MiscellaneousObjects/Conquerors/TreasuryRoomMinimapIcon`
  (the prison uses the shared one). Its components are Positioned, BaseEvents, StateMachine and MinimapIcon. It has no Render, and
  the scanner takes every place from Render, so it skipped the object. The boss rooms' marks are built the same way and are listed
  from the area's tiles.
- **When the minimap draws it.** The script hides the icon while `revealed` is 0, shows it at 1, and changes it to
  `ConquerorsOghamPrisonTreasuryInactive` when `secret_activated` is 1, the player's flag `ConquerorsMissionTreasuryKeyUsed`. With
  the key in the bag it read `revealed=1`, `secret_activated=0` and the component's hidden byte (+0x38) 0. The glyph inside the
  room, which its script hides, read 1. Whether the commander's death or the key sets `revealed` was not seen.
- **Its name.** The icon's row says "Treasury Vault" for all of them. Each battlefield sets its own over it with
  `SetMinimapIconText` ("Treasure Hutch", "Crypt's Bounty", sixteen in all). The component keeps a number for that text (+0x30),
  so the names come from the files, `world-titles.json` "mark:" entries.
- **Its place.** The cell in Positioned (`EntityPlaces`), which is inside the locked room. The walkable ground nearest to it was
  behind the hut, so a guide to the mark ended 114 cells from the door, both from the arena and from beside the hut (the mod's own
  route search on the terrain saved there). The entry stands at the shut door from the moment the game loads that door.
- **Its range.** The minimap's arrow points to it from 250 cells (the row's +0x12). The script puts it in the game's "player wake
  group" (`AddToPlayerWakeGroup`), and from 177 cells away it was still loaded when a gold pile of the same room, 168 cells away,
  was not. Nothing farther was measured, so the door is remembered too. It had left the list while the player fought the commander about 350 cells away, because objects were not
  remembered.
- **Inside.** One large and two medium chests, "War Provisions" (`ItemContainers/PickOne`, which the reader gives no entity type),
  a glyph and four gold piles (`Chests/Conquerors/GoldPileHighStacksSmall`, no render name). All have `unlocked=0` while the door
  is shut, and the chests, the container and the glyph cannot be targeted until it is 1.
- **Heard by the user (03:49-03:51).** "Treasure Hutch" among the points of interest and "Treasury" among the objects, the guide
  to the door, "Arrived at Treasury", and A with the key in the bag opening it ("Loot the Treasury", "Mission Complete"). Then
  "Chest, A" three times, "War Provisions, A" and its window ("Take 1 item"), and "Sign: Contract of Service, A". The gold piles
  gave their gold without being opened, so they need no name. Both entries were gone from the area's saved memory afterwards.
- **Open.** "Boss arena" was said at the hut. The battlefield's room file labelled `boss` is a block of 851 by 713 cells with the
  hut inside it, and `RoomTracker` takes the whole box for the room. Seven more battlefields and the Maraketh castle have such a
  file. The commander's arena is marked by `ArenaMinimapIcon`, whose own name ("Pillaged Town Square") is in the "mark:" entries
  and is not used yet.

## The castle's gateway (MEASURED 2026-12-12)

User `oasis1701`, in the Corrupted Hamlet and then the Crimson Cemetery (`Conquerors_NobleCemetery`), beat the enemy army,
walked into the castle with the exploring guide on, and was led back out to the bottom left of the map. Read from both logs,
from the terrain saved in both maps, and from the room files of the same build.

- **Two grounds and one gateway.** With the gateway's cells shut, the Cemetery's walkable ground splits into the battlefield
  (290,879 cells, x 170-845) and the castle (221,166 cells, x 879-2040). The Hamlet splits the same way at about x 927. The
  commander's arena, the treasury and every monster met after the battle are on the castle's side.
- **The force field.** `MiscellaneousObjects/Conquerors/CastleForceFieldDoor` holds the gateway. It is a `TriggerableBlockage`
  that starts blocked, drawn with the Riverbank tutorial's `force_wall.ao`, with no target. It opened 3 to 17 seconds after
  "Army Defeated", in three battles out of three. Its script has a third state that plays a second animation and returns to the
  shut one, so it may rise again. That was not seen.
- **Every battlefield has it.** A search of the league's room files found one `CastleForceFieldController` and one to three
  `CastleForceFieldDoor` in the entrance room of all nineteen battlefields and of the Ezomyte, Karui and Maraketh castles. The
  vampire castle's rooms hold none.
- **Other gates stand in the same room.** `CastleDoor` is in the entrance rooms of nine battlefields, all of them with
  catapults, and of those three castles. `CastleDoorInteractable` is the Cemetery's "Iron Gate", which can be opened with A once its state
  `destroyed` is 1, and `CastleDoorOpen` opens by script. Whether the catapult is what breaks `CastleDoor` was not seen. The
  arena's (`BossForceFieldDoorVisuals`) and the treasury's doors are in rooms further in.
- **The guide's mistake.** The battlefield is wide, and crossing it leaves unseen ground on both sides that counts as "goes on".
  In the Hamlet the castle had only small unexplored ground left, which ranks lower, so the guide chose the battlefield 113
  steps away. In the Cemetery it was already led to the battlefield's edge when the force field fell, and kept that target
  through the fights inside.
- **The rule now.** The ground the player can walk to while the force field is up is the battlefield (`Battlefield`). Once it
  falls, that ground is listed as "Unexplored ground on the battlefield", after everything of the castle's and after a gate
  still shut. The guide leaves it at once for the castle and says "Next: …", unless the player chose it by that name. Nothing
  in the rule depends on the other gates. The ground is kept with the area, so it survives a restart of the mod.
- **Checked** by running the new code on the terrain and explored ground saved in both maps. In the Hamlet the old order gave
  the battlefield at cell 907,531 (a walk of 1,084 cells) and the new one gives the castle at 1539,971 (277 cells). The change
  of target as the force field falls has unit tests only, and has not been heard in play.

## A mission's window (MEASURED 2026-12-12)
Read live, read-only, in the owner's game ("Puesto de avanzada forestal"), walking the tree from the focused slot:
- **Layout.** Requirements ("Se requiere:" supplies and power), "Poder del enemigo: 96", the enemy's grid
  (`CompositionEnemyBg2x2.dds`, red `EntityFrameRed.dds` slots; the slots the enemy does not use are hidden), "Tu poder: 0",
  the player's formation (`CompositionBg.dds`, eight `EntityFrame.dds` slots, two rows of four) and "Atacar" (RB). Beside it,
  in another layer, "Tropas de reserva" (`ReserveBg.dds`, a scrolling list of the same slots) and "Volver a las reservas".
- **Empty formation slots** have no text, tooltip nor heading, and read "Elemento sin nombre". Now "Vacío, fila delantera,
  1 de 4" (`UiSemantics.ArmyRowPlace`), the row by the grid's numeral: I front (axe silhouette), II back (bow).
- **The enemy's rows face the player's:** its top row is its back (a Guard Archer there, two Guard Swordsmen below). INFERRED
  from those troops; said "enemigo, fila trasera, 2 de 4", hidden slots counted so a troop keeps the column it is drawn in.
- **A troop on the cursor.** A on a reserve troop ("Recoger") lifts the whole stack: the reserve slot's count drops to "0",
  the focus moves to the formation's first slot and a screen layer of its own (layer 76 that day) holds the portrait with
  its count ("7") and a `FourTutorialArrow.dds`. No other layer held a portrait (all scanned). The mod says "Llevas Hendidor
  ezomita, 7" on the first slot read after the pick-up (`UiSemantics.TroopHeldNews`), the name learnt from the slot that
  showed the same portrait, else the portrait's file words. Placing it was already said: the slot and "Tu poder: 42".
- **Heard after v2026.12.12-5:** enemy troops with nothing held never said "Llevas"; empty slots and "Llevas Hendidor ezomita, 1"
  as written. Three findings, fixed: Y ("Mover rápido") on a reserve troop puts it in the formation at once and nothing was
  said: a bare number after its label ("Tu poder: " then "42") is now said when it changes within 3 s of A, X, Y or a shoulder
  (`ScreenNarrator.OnNumbersChanged`), from the window beside the focus too. While A was held to split a stack the cursor's
  layer was drawn anew and "Llevas…" came back every two seconds: a troop counts as put down after 1 s with nothing held. The
  slot whose stack is on the cursor draws its count "0" in red, read as "No puedes usarlo: 0": a red bare number is no
  requirement. The cost in a troop's tooltip ("Costo: 113 oro", enemies too) is what recruiting it costs, not a price here.

## The battlefield, deploying (MEASURED 2026-12-12)
Read live in the owner's game (Puesto de avanzada forestal, `dump visible` and `focusinfo 0x…` at 11:26), with the log of
what the mod said from 11:14:
- **What "Requerido" means.** "Tu ejército no tiene suficiente poder de ejército para iniciar la batalla. Actual: 24.
  Requerido: 42" (the tooltip of "iniciar batalla", RB). Actual is the power of the troops placed on the battlefield;
  Requerido is the mission's "Se requiere" power. The enemy's power (96) is only shown, it is no condition.
- **The army panel** (bottom left, eight `EntityFrame.dds` slots in two rows) lists every troop; a placed one carries a
  check, child `[k,1]` with `BuildSideLabelBgLeft.dds` + `BuildSideLabelCheck.dds`. That day seven Ezomite Cleavers of 1:
  front 1-3 and back 4 checked (4 × 6 = 24), back 1-3 not. The mod does not say the check.
- **Placing.** A on a panel troop ("Seleccionar"), then A on a battlefield position ("Colocar"); "Actual" drops by the
  troop while it is held (18) and comes back when it lands. A whole stack goes to one position (the first day a stack of 4
  gave 24 at once).
- **Battlefield positions** (focusable, no text, no art, no tooltip) are all said "Vacío, N de 12" (or "de 9" while a troop is
  held). An empty one's legend is "Seleccionar unidad [A]"; one with a troop "Recoger [A] | Seleccionar unidad [X] | Quitar
  [Y]", so the legend is the only sign it is taken. The mod should name the troop on it.
- **Four places, one squad each (INFERRED from the log of 11:44-11:59; superseded 2026-12-13: a bigger battlefield has eight places a side, see "The battlefield's positions").** Of the seven position boxes, four lie bottom left
  (the player's side) and three top right, where the enemy's three squads stand (Soldado ezomita 9 and 7, Tirador ezomita 8:
  96 power); the enemy's bar offers only "Cancelar batalla [B]", and while a troop is held only the four are shown ("N de 4").
  A place takes one stack: a stack of 4 Cleavers gave 24 at once, while seven Cleavers of 1 never passed 24 (four placed).
  Dropping a Cleaver on a place holding one offers "Reemplazar", not a merge, so stacks are joined in the army window (hold X
  on the mission map, "Fusionar"). Said now: "con tropa", "libre", "del enemigo", or the game's word for A while holding.
- **Noise heard:** every pick-up and drop repeats the whole requirement, once prefixed "set de armas I:" (the weapon-set
  legend leaking into layer 21), and the bare bar numbers "96, 18 poder de ejército" without their labels.

## The battlefield's positions (MEASURED 2026-12-13)
Read live on the Fortified Gate (Puerta fortificada, mission of 261 power and 125 supplies, enemy 409), Duelist `yarkey`,
with `dump visible`, screenshots and a read-only memory scan for a card's text:
- **Layout.** The battle window (`[0,1,21,2,19,0]`, layer 21) lists the positions first: small 27×27 boxes with no text,
  art nor child. Both armies stand on four parallel **lanes** that run diagonally across the screen (lane 1 the player's
  left, top left on screen); each lane has the player's back and front row, then the enemy's front and back row. The game
  lists them front row first, lane by lane, then the back row, and in one lane and row the enemy's position before the
  player's; an enemy position exists only where a squad stands (15 boxes here: the player's 8, the enemy's 7). The lanes
  narrow away from the camera, so pairwise directions spread a few degrees. `BattleGrid` reads lane, row and side from the
  boxes' centres and that order (tests: `BattleGridTests`), and falls back to "Posición, N de M" when the pattern does not
  hold. With a troop held the enemy's boxes are hidden but keep their place: the layout is read from every box, shown or
  not (picked from the army first, the field read "Posición, 1 de 7" until then, 2026-12-14).
- **The siege weapon's position.** One of the player's back-row places (lane 3 here) takes only the siege weapon: it is
  hidden while a troop is held and is the only one shown while the weapon is held. Its bar offers "Seleccionar unidad [A]"
  whether the weapon stands there or not; the weapon's item beside the army grid (`[…,21,1]`, `BuildSideLabelCheck.dds`
  when placed) tells. Without it the start button says "Esta misión requiere un arma de asedio para iniciar la batalla"
  (`ConquerorsBattleWindowErrorCatapultNotPlaced`). The item was reached once with dpad-up from the grid's bottom-left slot;
  with another camera the same press went to the slot above.
- **Cards.** With nothing held, focusing a position shows what stands there after about half a second: the player's troop
  on the left, an enemy squad on the right. That card is a **tooltip** of the window's child `[…,23]`, which lists no
  children (found by scanning memory for "Lancera faridun" and walking the parents: text → `root_container` → `main_stack`
  → card → `[…,23]` → window); the screen walk never sees it. With a troop held, the side panels `[…,19]` (left) and
  `[…,20]` (right) are filled instead: the left one lists the lane as it would stand with the troop put down, the right one
  the lane's enemy squads, front first. The left cards' order is **not** the lane's: over back lane 4 the held troop came
  first once and last a moment later (the owner's play, 2026-12-14). The held troop is the one A was pressed on (the army
  slot or the position read last), else the one card every lane visited showed (`UiSemantics.CarriedCard`). What stands on
  a position is drawn in the world: no UI element carries the field's portraits or their counts (dump of every layer,
  2026-12-14), so a taken position is named once its card has been seen, or from the held troop's lane preview: the left
  cards other than the troop held are what would stand on the lane's other position, the troop there now or, when the
  troop held was lifted from there, the one "Reemplazar" would send back (`LanePreview`; the preview of every lane in the
  owner's play matched the field). A card is the troop
  tooltip of the army window: title, count, tag and weakness pictures, "Poder: 5 (75)", "Costo: 97 oro", description,
  property lines with `FeatureIcon*.dds`.
- **Moves.** A on a troop's position picks it up ("Recoger"); A on a free one puts it down ("Colocar"); A on a taken one
  ("Reemplazar") **swaps**: the one standing there goes where the held troop came from (back to the army when it came from
  there). B puts the held troop back. X on a taken position jumps to its troop in the army grid; Y removes it. The hint
  bar's legends are said once per opening, so moving between two free or two taken positions said neither (the owner:
  "no dice cuando puedo reemplazar o no… o cuando está libre"); the position it was just lifted from keeps the pick-up's bar
  ("Recoger…") until the focus moves. The bar's words come from ClientStrings (`ItemActionLiftToCursor` "Recoger",
  `ItemActionPlaceFromCursor` "Colocar", `GamepadActionSelectUnit` "Seleccionar unidad", all in clientstrings2 beside the
  league's own; which row gives "Reemplazar" is not known: `ConsoleActionReplaceEquip`, `CraftingModReplace` and
  `EShopEquipMtxContextMenuReplace` all read so).
- **Power.** The bars (`[0,1,21,2,19,1]`: `PowerBgEnemyRightShort.dds` with the enemy's power, `PowerBgPlayerLeftShort.dds`
  with the power placed) are joined by the screen walk into one text ("409 poder del enemigo, 852 poder en el campo"), so
  their numbers are read from the bars themselves. The start button (`StartBattleButton*.dds`, `[…,18,0]`) has its caption,
  its RB glyph and, while the battle cannot start, a third text: the power refusal ("…Actual: 0 Requerido: 261", with the
  inline army-power icon) or another reason (the siege weapon, the supplies). No third text: the battle can start.
- **Said now.** A position: "Fila delantera, carril 2 de 4" (the enemy's "Enemigo, …"; the siege one "…, hueco del arma
  de asedio"), then the card: our troop ("Lanzadora de jabalina faridun, 28", with its matchup against the lane's squads met
  so far), the enemy squad in full (tags, weakness, power, description, properties; not the hire cost), "con tropa" when no
  card came, "libre", "con el arma de asedio". Holding a troop, each position says "Libre" or the bar's "Reemplazar" (told
  apart by the positions known free or taken, the one it was lifted from, and the game's "Colocar" of HideoutLegendPlace):
  "Llevas Taumaturgo de hierro, 15. Libre. Frente a Lanzadora de jabalina faridun, 15 y Atormentador faridun, 5. Junto a
  Serpiente hechizante, 8. Ventaja: haces 100% más daño a …", heard live 2026-12-14. The power, once it settles, on opening and after every move: "Poder en el campo: 0
  de 261. Poder del enemigo: 409", then "Poder en el campo: 852 de 261, suficiente. Listo: iniciar batalla, RB" or the
  start button's own reason.
- **Not checked live:** the siege refusal and the power refusal as spoken lines (the deployment was left ready, and the
  siege item could not be reached again with the pad to take the weapon off and back).

## Matchups (from the game's data, 2026-12-13)
`ConquerorsTroopProperties` (45 rows, `FeatureIcon*.dds`) and the keyword popups of `KeywordPopups` (rows 1142-1170) give
the rules `TroopMatchup` applies to the pictures of two cards (tests: `BattleGridTests`):
- "Effective against Beasts / Humans / Undead / Gargantuan / Lightweight" (`FeatureIconEffectiveAgainst*`,
  `FeatureIconEffective*`): 100% more damage to troops with that tag (`IconTag*.dds`).
- An element's damage (`FeatureIconDamageFire|Cold|Lightning`): 100% more to troops weak to it (`IconEnemyResistance*Weak`,
  `FeatureIconVulnerableTo*`), 50% less to troops resistant (`IconEnemyResistance*Strong`).
- "Blocks Ranged Attacks" (`FeatureIconBlocksRangedAttacks`): 75% less damage taken from ranged troops (`IconTagRanged`).
- Not applied (no damage rule to state): dazes, buffs of adjacent allies (adjacent = directly in front, behind, left or
  right), invigorated +100% damage, inspired +50%, siphoned −50% life, endurance +50% life, targets the back line.

## Held interact (MEASURED 2026-12-11)
What holding the interact button does on an NPC is in `data/balance/npctalk.datc64` (2650 rows of 0x1E3 bytes, localized per
language): +0x0 the NPC (key into `npcs`), +0x14 the option's label, +0x11c a key into `npctalkconsolequickactions` (14 rows,
row 0 `QuickButtonX`; null on most rows). **The rows whose key is row 0 are the option a held interact takes.** Evidence: they
match the game's gamepad hint strings in ClientStrings2: Renly, Una and the other vendors read "Buy or Sell items"
(`GamepadInteractInfoNPCBuySell`); the Hooded Mentor "Identify Items" (`GamepadInteractInfoNPCIdentify`); Varric
(`Metadata/NPC/League/Conquerors/VarekTown`, npcs row 1109) rows 2380 and 2437, both "Mission Map"
(`GamepadInteractConquerorsMap`). Rows keyed 1 or 4 (Purchase Items, Manage Shop, Disenchant, ...) are other dialogue quick
buttons and are not used. The mod says it once per NPC per area, the first time it takes the target: "Varric, A; hold A, Mission
Map" (`npc-holds.json`, `NpcHolds`, `ProximityNarrator.Label`; 98 NPCs, Balbala has two options).

## Beside the league
- **The squire:** its six slots are inventories 64 to 69, said "Escudero, casco" and so on; Prospero's coins are 97, said by slot,
  and the third weapon set 60 and 61 ([how the ids are known](game-data-sources.md)). Not heard yet: it needs a Knight.
- **Death summary:** the death screen's picture button `toggle_death_replay_button`, said "Resumen de muerte".
- **Passive tree:** the window's modes ("Modo de asignación rápida", "Reintegro activado") are said as they change.

## Recruiting and the map's pins (2026-12-13)
Read live in the Spanish client, build 27351993; the code below has not been heard in play yet.
- **The hire box** (`conquerors_hire_mission_modal` under `conquerors_unit_comp_parent`, opened with A on a "Tropas para contratar"
  pin): the pin's name; `main_stack` with the troop, the count of troops available, "Poder:" and its value ("5 <default>{(75)}"),
  and, inside a nested `unit_hiring_frame`, "Costo:" and its value, then the description and property lines; a sibling
  `unit_hiring_frame` of nine children: two buttons, the amount field ("15 unidades"), two buttons, a coin box, the total
  ("285"), the "contratar" button and a slider. The four buttons have no text and no art; the game's names for them come from
  their sounds only. RB hires.
- **Said now.** The panel's title of everything in the box is its own line (`HireWindow.Intro`, read from the texts by what each
  is, not by their words): "Arenas del cambio. Lanzadora de jabalina faridun: 15 disponibles, poder 5 cada una, 19 oro cada
  una", before the focused button. Once opened, "Contratar 15 unidades por 285 oro" and the description and properties; a
  changed amount or total is said once it holds for two reads (300 ms apart). The field is "Unidades a contratar"; the buttons
  by their place around it (two before, two after: "Quitar todas", "Quitar una", "Añadir una", "Añadir el máximo").
- **After hiring.** The box closing with the bar's gold lower than while it was open is a hire: "Contratadas 15 Lanzadora de
  jabalina faridun. Oro: 3.365" (read from the bar, so B, which leaves the gold alone, says nothing).
- **A pin's tooltip** on the map arrives as new texts with no focus: a mission's "Nivel de monstruos: 23 | description | Se
  requiere: | 125 suministros, 261 poder de ejército | Poder del enemigo: 409 | 7 | 7 | 18 | … | Puerta fortificada" (the bare
  numbers are the enemy squads), a recruitment pin's "El descanso de los huesos | 16". The name was said last. Said now
  (`MissionPinLine`): the name, the requirement with a verdict against the bar's supplies and army power ("tienes suficiente",
  "te faltan 30 suministros", "te falta poder (tienes 210)"), the enemy's power, the level, the description; a recruitment pin
  "El descanso de los huesos: 16 tropas para contratar" ("sin tropas para contratar" at 0).
- **Open.** The title is told from the others by its font face (the one text in a face of its own); the faces are logged at
  debug level ("Map tooltip: faces [...]") so the first play shows whether that holds. Failing it, the last text is the title
  when a monster level text is present, and a pin of one text and one number is a recruitment pin.

## Heard in play (2026-12-14, the Serpent Clan's fortress)
Read live in yarkey's game with the virtual pad; the owner asleep. What the code above did not hold, and what it says now:
- **The hire box.** The power and cost labels lie twelve levels below `conquerors_hire_mission_modal` (modal, four frames,
  the troop's frame, `main_stack`, `root_container`, `stats_bounds_container`, `stat_descriptions_stack`, the row, the label):
  the reading stopped at ten and the opening line had neither. The cost's row is an unnamed frame (its string at +0x658
  reads `unit_hiring_frame`, its name is empty), and the amount's `unit_hiring_frame` lies inside `main_stack` too, so the
  amount frame is told by the text input it holds (two frames below its slot), and the cost by coming after the power. The
  box found above the focus is kept for the offer, whose bounded search from the layer ran out among the map's pins. Said
  now: "El descanso de los huesos. Fanático de los perdidos: 16 disponibles, poder 7 cada una, 27 oro cada una. Contratar,
  botón", then "Atrás, B. Contratar, RB", then "Contratar 16 unidades por 432 oro. Un lanzador de hechizos…" (one poll later:
  said at once, the focus line cut it off); opened again it says its opening line again. The D-pad reaches the properties,
  the field ("Unidades a contratar, 16 unidades, campo de texto") and "contratar" only; the four buttons and the bar under
  them (324×36, the frame's last child: "Barra de cantidad") are for the mouse.
- **A field's junk text.** The field's input read a string-shaped field over other data, "\u000e\0\0\0֔\0\0\0﷣…", and
  spoke it: the wide-string decoder now refuses control characters (but line breaks and tabs), lone surrogates and
  noncharacters, for every reader.
- **The mission map.** Pins by D-pad (spatial, not reversible): "El descanso de los huesos: 16 tropas para contratar",
  "En la estela de Og: sin tropas para contratar", "Caravana de bandidos. Se requiere: 100 suministros, 157 poder de
  ejército: tienes suficiente. Poder del enemigo: 346. Nivel de monstruos: 20. …". The twelve hire pins draw
  `worldmaphirebutton(done|normal)` alike, so the pick by art dropped it and the audit said "Vacío, botón": a picture the mod
  names now names its control before any guess. The army strip's first control, the general's tall card
  (`conquerors_unit_comp_w_manage_button`'s first child, `CoWSquadButtonDown.ogg`), is "Gestionar ejército". "Mostrar
  misiones" (X) lists the quests, not the missions.
- **The mission window** said nothing but its slot after the host started with the map open: a never-set panel text threw
  in the narrator (fixed). Varric's remark in it is in English in the Spanish client ("Zarka claims…"): the game's.
- **The power.** The start button lies three levels below the window, past the sixteen positions and the troop strip: the
  search of 96 elements ran out, and with no troop placed it said "Listo: iniciar batalla". Its picture is the button's
  frame; the caption and the refusal are one level further, and the power refusal is one text: "Tu ejército no tiene
  suficiente poder<<conquerors_army_power>> para iniciar la batalla\r\nActual: 0\r\nRequerido: 288". A refusal going away is no
  screen change (the siege weapon put down: nothing said), so the open battlefield's power is read again each second and said
  when it changed. Heard: "Poder en el campo: 0 de 288. Poder del enemigo: 509", "88 de 288", "366 de 288, suficiente. Esta
  misión requiere un arma de asedio para iniciar la batalla", "366 de 288, suficiente. Listo: iniciar batalla, RB". With the
  start button not read the line now says neither.
- **Deploying from the army.** A troop put down from the army sends the focus back to its army slot ("…, en el campo"),
  not to its position; the troop stayed "held", the next one picked was not said and the taken position it went over was
  said "Libre". B with a troop held also sends the focus to the strip, the troop still held ("Colocar [A]"), so only the
  placement seen in the strip ends it. A on a free position opens the strip on the first troop not placed ("Seleccionar
  [A]"); A there puts it on that position at once. The army strip has the focus when the battlefield opens, before the
  window is known: the troop focused there is kept for the one picked.
- **The lane preview, corrected.** Lifted from back lane 2 and held over front lane 2 (the Infantry there), the left panel
  showed the Cleaver alone: lifted from the lane's other position, an empty panel does not mean an empty position (it was
  said "Libre"); only a card there is taken for this position's troop. Heard right: over back lane 1, "Libre. Frente a … Junto
  a Serpiente hechizante, 8"; then "Fila delantera, carril 1 de 4, Serpiente hechizante, 8. Reemplazar" with the mod started
  after the Serpent was placed.
- **A's words.** "Libre" is said when the bar's word is the game's own "Colocar" (`HideoutLegendPlace`, trials.json); learnt
  from a position wrongly thought free it had become another word and a free position said "Colocar". Any word A has with
  nothing held ("Recoger", "Seleccionar unidad", the strip's "Seleccionar") is a stale bar with a troop held.
- **Not solved: the siege weapon's position.** The sixteen position boxes are alike (27×27, same flags, no children), so its
  position is known only once the weapon is held (one box shown). With the mod started after it was put down, its position
  reads "Libre", and A there does nothing. Its world position (the catapults' entity) is the way to it.
- **Leaving.** The game menu does not open on the battlefield and B cancels the battle: the game was closed from outside
  (WM_CLOSE) with the deployment ready, 810 against 509 (front lanes 1-4 Serpiente hechizante 8, Infantería pesada 14,
  Oseodonte 8, Hendidor 30; back Tirador 34, Taumaturgo 15, the siege weapon, Horror alado 23; the Lanzadora, melee, kept
  out). Alt+F4 through the pad tool did not close it.
