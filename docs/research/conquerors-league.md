# Conquerors of Wraeclast on a controller

Read from the files and the exe of 1.0 (builds 27308842 and 27312575) before the servers opened on 2026-12-11. Nothing here
has been seen in play; what needs it is at the end.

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
- **Treasuries:** `TreasuryMinimapIcon` with a name of its own ("Tesoro de la cripta"), and a door "Sala del tesoro" that is a barrier
  with a target, so it reads and sounds as a closed door.
- **Supplies:** a chest that cannot be targeted until its `unlocked` state, so it is listed only from then on.
- **Reforging Bench in town:** icon `ConquerorsCraftingBench`, sounds as a bench.
- **Characters of the battle window** (`*BattleUI.ot`) turn off their own target and are left out.
- **Banners** ("Batalla completada", "Ejército derrotado", "Castillo tomado") are the same `CompletionNotifications` pop-up as
  "Mapa completado", which the mod already says.
- **Allied troops** are ordinary monsters; what makes one an ally is the side the game gives it, which the mod reads
  (`Positioned.IsFriendly`) as it does for minions. Their faction in the `.ot` is only the colour of their banner.

## To see in play
The troop slots' names as the cursor moves, the recruiting buttons, that allied troops read as friends, how many sounds a battle
makes, the entity type of the treasure to choose from (`ItemContainers/PickOne`), and the modifier list of the reforging currency.

## Beside the league
- **The squire:** its slots' rows in `Inventories` are 84 to 89 (body, helmet, gloves, boots, weapon, off hand), but the ids in
  memory are not the rows (SkillSlots1 is row 63 and id 47), so they cannot be named before a Knight is seen with the dev command
  `inventories`. The same holds for Prospero's coins (row 133).
- **Death summary:** the death screen's picture button `toggle_death_replay_button`, said "Resumen de muerte".
- **Passive tree:** the window's modes ("Modo de asignación rápida", "Reintegro activado") are said as they change.
