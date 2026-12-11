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
The recruiting buttons, that allied troops read as friends, how many sounds a battle
makes, the entity type of the treasure to choose from (`ItemContainers/PickOne`), and the modifier list of the reforging currency.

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
- **Not said**: the world label's hold action over Varric ("Mantén presionado: Mapa de la misión"; the world labels' layer is
  not read); his dialogue offers the same map. The two pictures at the top of a troop's tooltip and the "I"/"II" row marks.
  Recruiting and the Bastion were not offered yet (Varric's dialogue: La vanguardia, Renly, Mapa de la misión).

## Beside the league
- **The squire:** its six slots are inventories 64 to 69, said "Escudero, casco" and so on; Prospero's coins are 97, said by slot,
  and the third weapon set 60 and 61 ([how the ids are known](game-data-sources.md)). Not heard yet: it needs a Knight.
- **Death summary:** the death screen's picture button `toggle_death_replay_button`, said "Resumen de muerte".
- **Passive tree:** the window's modes ("Modo de asignación rápida", "Reintegro activado") are said as they change.
