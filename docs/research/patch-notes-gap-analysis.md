# Patch notes 0.1.0 → 0.5.5h against the plugin (web research, 2026-11-30)

What every PoE2 patch note added that a sighted player sees, checked against the plugin's code and docs. The owner asked
for it after reading the 0.5.5 notes ("en las trial rooms dice que la sala tiene un valor de equipo que puede caer por
predeterminado"). Generic UI (a panel of text buttons, tooltips, popups, HUD lines that appear) is read by the shared
pipeline and is not listed unless something in it is drawn rather than written.

## Sources read

Official forum threads (`https://www.pathofexile.com/forum/view-thread/<id>`): 3621299 (0.1.0d), 3686378 (0.1.0f), 3696353
(0.1.1), 3740562 (0.2.0, first ~100k characters), 3754474 (0.2.0e), 3764539 (0.2.0f), 3787044 (0.2.1), 3826682 (0.3.0),
3883495 (0.4.0), 3905934 (0.4.0d), 3932540 (0.5.0), 3960375 (0.5.2), 3968601 (0.5.3), 3975218 (0.5.4), 4000864 (0.5.5),
4004106 (0.5.5b), 4006357 (0.5.5c), 4008534 (0.5.5d), 4009785 (0.5.5e), 4012719 (0.5.5f), 4016665 (0.5.5h, latest,
2026-11-17); maxroll's 0.5.5 notes; poe-vault's 0.2.0 notes. Not read: 0.1.0 launch notes (launcher only), 0.3.1, 0.5.1,
0.5.4b-f, most hotfix threads. poe2wiki.net blocks automated fetches (Anubis); the forum blocks curl (Cloudflare).

## The owner's line: the trials' inherent bonuses (0.5.5, thread 4000864, "Endgame Changes")

"The Trial of Sekhemas now has inherent bonuses starting at Area Level 65." The bonuses are area modifiers: chance of
Magic or Rare monsters and their pack size, the number of modifiers Rare monsters can have, "Quality and Quantity of items
dropped from Bosses" and "the ability for the area to drop Exceptional items"; they replace the Atlas passives, which do
not apply inside the trial. The Trial of Chaos got the same bullet, scaled by "the level of the Area". Also in 0.5.5's
Trial of Chaos: "The Modifiers applied between rooms ... that add difficulty now always also increase the quality of drops
from slain monsters", modifiers "display actual values", a reward chest after every room, runs can be left and resumed,
two continuations per Inscribed Ultimatum with an optional double-or-nothing wager.

**Plugin:** the modifier choice is the generic reader's (three cards, [trial-of-chaos.md](trial-of-chaos.md) §8.6); the
reward chest per room is a round piece (§9). **The area's own modifiers are never spoken** (gap 1).

## Gaps, by value to a blind player

| # | What the sighted player sees | Patch | Plugin today | Evidence |
|---|---|---|---|---|
| 1 | **The area's modifiers**: a map's waystone mods, Ancient modifiers, "Area contains a Deadly Map Boss", the trials' inherent bonuses, the Simulacrum's/Wildwood's own | 0.1.0 on; trials 0.5.5 | read from memory and **only logged** once an area; the read itself looks wrong (campaign areas log `map_disable_shrines_from_chance = 1036`, `is_essence_monster_from_corrupted_monolith = 56048`: names or offset drifted) | `RulesetWatch.cs:151`, `RulesetReader.AreaStats`; [endgame.md](endgame.md) §5 "Map's modifiers on arrival: UNSURE" |
| 2 | **Revives left in a map** (portal icons by the minimap; fewer with more waystone mods; the party respawns together at a boss) | 0.2.0 | the icon is named inside texts ("resurrecciones") and the waystone tooltip says "Revives Available"; nothing says the count on arrival or after a death | `InlineIcons`, [ui-unseen-panels.md](ui-unseen-panels.md):68 |
| 3 | ~~Druid's animal form~~ — not needed (the owner, 2026-11-30: the talisman sets the form and each skill needs its own animal, e.g. Devour turns the character into a dragon, so the skill said is the form) | 0.4.0 | — | — |
| 4 | **Breach bar**: time left, time added per kill, 100 % starts a Stabilised Breach | 0.5.0 | Stabilised said; time left not | `LeaguePieces.cs:375` |
| 5 | **Delirium bar**: depth, time left, mirror shards at set depths with a distance, the fog pointing to the boss | 0.5.0, 0.5.3 | fog alarm and shards by kind; no depth or time | `LeagueWatch.cs:354-382`, [league-mechanics.md](league-mechanics.md):509 |
| 6 | **Rare monsters on the minimap at all times in maps** (and a "locate rares" UI in Unique/Tower/Hideout maps) | 0.2.0e, 0.2.0f | the scanner lists the loaded ones; whether far rares are loaded is unchecked | `EntityCatalog.Classify.cs:190` |
| 7 | **Buffs on a hovered enemy**, Marks on its life bar, Decay under it | 0.2.0, 0.4.0d, 0.5.0 | the aimed monster's modifiers are said; its buffs are not | `DodgeThreats.cs:26` only |
| 8 | **Runic Ward** (Runes of Aldur defence that appears at 1 life) | 0.5.0 | not in vitals; paths unknown | [class-mechanics.md](class-mechanics.md):120 |
| 9 | Expedition 0.5: rune slots on remnants, runic wave modifiers, Ocean Exploring / Grand Expedition ocean maps, Runeshape Recipes | 0.5.0-0.5.4 | Expedition is wip; these not found | STATUS "Expedition … wip" |
| 10 | Atlas drawn-only marks: player markers (16, list under the legend), Grand Expedition ocean icon, failed Halls/Hive pins turning red, Hiveseeding/Jado reveals, the Arbiter of Divinity kill counter, the indicators to the Ancient Mechanism | 0.2.0f-0.5.5 | node contents, state and links are said; these marks are not in the catalog | `EndgameCatalog`, `AtlasNarrator` |
| 11 | World map: the last waypoint used | 0.5.5 | not said | — |
| 12 | Map completed: all content icons revealed on the minimap; a beacon greyed once done | 0.4.0 | objectives as quest marks; the completion reveal unchecked | `MarkDone.cs` |
| 13 | Ritual: free reroll (the button pulses), Audience with the King, Rite of the Nameless (5 maps), the hideout Totem's count | 0.5.0, 0.5.5 | favours panel read; the pulse is drawn | `UiSemantics.RitualFavours.cs` |
| 14 | Presence: allies and enemies inside the character's Presence (a ring on hover) | 0.2.0 | not modelled | — |
| 15 | Merchant Tab sales while away; party spectating after death | 0.2.0, 0.5.0 | likely generic (death-screen button, system line); unheard | — |

Covered (checked): the Vaal Temple map and Medallions (`TempleWatch`, `UiSemantics.TempleMap.cs`), shrine buffs as they come
on (`ShrineCatalog`), Rage in vitals, the Atlas tree and its finder, the Currency Exchange pickers, the Ritual tribute line,
Azak Bog's effigies and the Wildwood's wisp trails (2026-11-29 commits), the Sekhemas' relic locker, Balbala's offers.

## Done (2026-11-30)

- Gap 1, the area's modifiers: the read was the right vector, named wrong; now the Map Modifiers panel's lines are said on
  arrival and in the vitals readout ([area-modifiers.md](area-modifiers.md), `AreaModifiers`, `catalog/map-mod-texts.json`).
- Gap 2, revives left: said on arriving in a map and whenever the count changes, and in the vitals readout (`RulesetReader.RevivesLeft`).
- Gap 7, a hovered enemy's buffs: the bar's buffs (marks, Decay, ailments, curses) after the target's life
  (`BarBuffs`, `catalog/bar-buffs.json`); which of the two flags the bar uses is UNSURE (both kept), not seen on a living monster.
- Gap 8, Runic Ward: in the vitals readout, live on kehgan ([patch-gaps-data.md](patch-gaps-data.md) §5).
- From the exe, not yet seen live (docs/research/league-bars.md, map-marks.md): the Breach bar's share and seconds left (vitals, and
  "La fisura se cierra en 10 segundos"), the Delirium bar's share (vitals), the Ritual reroll's "gratis, quedan N", an Atlas map's
  "Fallido" (bit1 alone, read as completed before), the world map's "Último transportador usado" (the pin's ghost marker, LIKELY).
  Then the Delirium bar's marks ("Próxima recompensa al 60 por ciento, 3 por delante", from the player data's mark list) and the
  rares and uniques the minimap marks (the server's `monster_minimap_icon` stat within the icon's 250 cells: the scanner lists them
  off screen). Not found: the Arbiter's counter (no string; the Atlas tooltip's `{1}/{0}` counters are plain text), the Grand
  Expedition icon's element (EndgameMapContent row 66; its node is placed when the ocean is revealed).
- Gap 10, the Atlas bookmarks: the editor, its 12 symbols and the panel's rows are read (live on kehgan, §8); the other
  Atlas marks wait for kehgan's Atlas to reveal them.

Still open, each needing something only play gives (no Waystone spent, at the owner's word): the panel's lines checked in a map;
Breach time left and Delirium depth (§1-2 of patch-gaps-data.md: fields known, units not); rares far away (§4); the Ritual's
free reroll, the last waypoint, the Atlas marks (§6-8: one dump each). Presence (14) has no standing display to mirror.

## Next step

Gap 1 first: it is the owner's question, it applies to every map and both trials, and it is one feature. Validate the
area-stat vector (offset and stat ids) against a map whose waystone mods are known, or find the HUD element that lists the
mods (the area name's panel by the minimap), then say a short "N modificadores" on arrival with the list on demand. Gap 2
rides on the same arrival line. Gaps 3-8 each need one live look (or the game files) for the state to read.
