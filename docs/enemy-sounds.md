# Enemy sounds

After the D2R mod's design (`d2r-access/docs/entity-cues.md`). Code: `EnemyCues` (selection), `EnemyCueScheduler`
(timing, pure), `CueSynth` (sounds), `AudioCueService` (winmm mixer, part of Windows: no new DLL).

- Every living hostile monster on screen, in play (not still buried or dormant: Targetable `+0x69`; not set aside by the game: buff `hidden_monster`) and in line of
  sight on the terrain's projectile layer (`TerrainMetadata.GridLandscapeData`, read once per area; more than two
  blocking cells in a row hide it); uniques are heard through walls. The walkable grid was tried first and hid
  almost everything: it marks every log and rock. Runs over 8 cells of it hide a monster too (`SightLine.Seen`, the live grid):
  the projectile layer leaves pits and water open, and a pack forty cells of wall away in the Mawdun foundry sounded though
  it could be neither walked to nor hit (owner, 2026-11-16).
- A thing under `Metadata/Monsters/` with neither the Monster component nor Targetable is no enemy (`EntityCatalog.IsProp`:
  the pirates' gunpowder trails, owner, 2026-11-24).
- One shared sound: a 90 ms low growl (175 → 125 Hz, fluttering at 36 Hz). Magic and rare monsters add a bright 750 Hz
  buzz chattering at 62 Hz; uniques add a struck-metal ring. So pitch only ever means up or down.
- Stereo = side of the screen (±0.9); below the player the pitch drops to 0.8 at the bottom edge.
- Tempo = nearness: 600 ms between pulses at the screen's corner down to 150 ms next to the player.
- NPCs and other players (in play, on screen, in sight): a light wooden tap (84 ms, 700 Hz knock) for the nearest
  one, on its own stream beside the enemy streams, same pan and tempo rules. Setting `NpcSounds`. Their sight is the projectile
  layer alone (`SightLine.SeenCharacter`, runs over 8): with the walkable grid's rule, Freya Hartlin inside the Karui totems'
  circle (unwalkable, 45 cells) and Tujen past it were silent from its edge (owner, 2026-11-24).
- At most four enemy streams: the nearest unique, the nearest elite, then the nearest others. Starts keep 100 ms apart; due
  streams take turns, most overdue first; a stream keeps its cadence when its target changes (no burst).
- Silent whenever a panel, menu or dialogue has the focus, the game window is in the back, or the player is dead.
  Settings: `EnemySounds`, `EnemyVolume`, `SoundVolume`. The log gets a summary every 5 s, never a line per pulse.

Live 2026-10-23: "44 pulses, up to 6 enemies in the last 5 s" in a wolf pack (~9 a second; tune by ear). A first
build never refreshed its targets (`now - long.MinValue` overflowed); timestamps start at `long.MinValue / 2`. Open: reach ping, boss life narration (D2R/LeAccess have them).

## Subtle style (setting `EnemyCueStyle`, default; 2026-11-29)

The owner found the streams tiring in packs. After Grace Kindred ([study](research/grace-kindred-study.md)): an enemy
that does not attack makes no sound, except the one the pulse follows.

- **One tracked enemy** (`EnemyTracking`, pure): the nearest unique in sight, else the nearest enemy. Another takes the
  pulse only when a tenth of the way nearer to contact (`SwitchMargin`), and a normal one never takes it from a unique.
- **Its pulse** is the same growl with the same side and pitch, slower: a smoothstep from 1500 ms at the screen's corner
  to 450 ms at contact (Grace Kindred's 3000-680 ms, halved for PoE2's fast packs; tune by ear). It waits 350 ms after a
  warning (dodge, unblockable, parry, attack growl) so the two are heard apart, but never more than one extra interval:
  a pack attacking without pause must not hide a boss. The NPC and player taps keep the classic scheduler.
- **The others when they attack:** a normal or magic monster's attack upon the player is followed by the dodge pipeline
  (`BossWatch.SoftAttacks`: the same clip timing, reach, aim and merge as the dodge warning) and plays its growl once
  from its side (glossary key `enemy_attack`, the enemy volume) where a rare's would play the whoosh. Rares and uniques
  keep the whoosh; with `DodgeWarningsAllMonsters` (or inside a trial) everyone does. No unblockable cue for them.
- **Where the blow lands:** a melee warning (the dodge whoosh and the attack growl) plays from the clip's next contact
  place turned by the monster's facing (`ContactPlace`, [facing and frames](research/dodge-timing.md#4b-facing-and-frames-proven-statically-2026-11-29-build-26476662-signatures-also-hit-once-in-26744644)),
  not from the monster's centre: a big boss's slam to the player's left is heard on the left. A projectile is heard from
  its monster. Without a contact place or a facing, the monster's centre as before. Not checked live yet.
- Not done yet: a sweep on demand; the swing's whole area (SwingInfo) rather than its contact point.

Ideas for a quieter design (nearness by loudness, engaged enemies silent, events instead of a stream, attack shapes as sound): [enemy awareness ideas](research/enemy-awareness-ideas.md).
