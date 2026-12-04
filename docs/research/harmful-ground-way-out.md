# Harmful ground: the way out, traps ahead, dangerous map modifiers (2026-12-02)

The owner's ask: the harmful-ground alarm says *that* the player stands in harm, not *where it ends*; the Trial of the
Sekhemas' quicksand, its flame turrets and spikes, and a waystone's burning ground needed a beginning and an end, by sound
and speech. PoE1Access (`../PoE1Access`) was looked at first: it has the same alarm (no way out) and a trap tick
(`WorldCues.cs` `TrapAhead`, `Audio.cs` `WorldCue.Trap`) that only sounds a trap close where the stick points or right
beside the player; the owner chose that tick and asked for no new hiss (the game already sounds the sand underfoot).

## What the plugin does (`HazardZoneWatch`, pure parts in `HazardZones.cs`, `TrapAhead.cs`, `Trials/TrapShapes.cs`)

- **Stepping in** (`HazardNews`): once inside 250 ms, "Arenas movedizas, sal hacia izquierda, 2 pasos" (urgent); "Fuera" when out.
  The same ground re-entered within 8 s is not said again (the alarm and the beat tell it), so a field of burning patches
  does not chatter. Inside means a hazard buff on the player (`catalog/hazards.txt`, as the alarm) or a trap shape that
  *harms* (spikes while they rumble, said before the blow).
- **The way out** (`HazardExit`): inside a known shape, the nearest point clear of every shape by half a step, in rings
  (16 ways, 25-unit steps, 10 steps out) walked to in a straight line on the walkable grid (`FloodGeometry.NearestDry`, as
  Mektul's lava). With no shape known (a waystone's burning ground, an enemy's degen), back along the **safe trail**
  (`SafeTrail`): the points walked on unharmed in the last 20 s, a quarter step apart; a point the player is harmed on is
  dropped, so the way out moves back past the buff's lag. The alarm itself (`HazardWatch`) is panned toward the way
  out and pitched up or down by it, as every directional cue (`HazardZoneWatch.ExitVoice`, `BeaconMath.Voice`); in the middle while a boss's own lead or shelter is up (`BossMechanicsWatch.LeadTo`,
  `RefugeUp`). A heartbeat from the way out was here until 2026-12-04; the owner found the alarm, the beat and the ticks
  together too much sound and asked for the alarm panned to the nearest side instead, a little louder.
- **Traps ahead** (`TrapAhead`, sound `trap_ahead` = PoE1Access's two ticks 2400/1800 Hz): the nearest trap shape whose
  edge is within 3 steps where the stick points (45°), or within half a step whatever the stick; every 0.3 s at the edge
  to 1.6 s at 3 steps, a third of the gain far off. Hidden spikes are never ticked at rest (a sighted player cannot see
  them either); mines, pressure plates and time traps are ticked from their centre.
- **Map modifiers** (`AreaModifiers.IsHarmfulGround`): a modifier whose stat is `map_…ground…` (not consecrated) is said
  first, "Peligro: El área tiene zonas de suelo ardiente", on entering the map and in the vitals. The waystone's own
  tooltip is read as the game writes it (not marked).

## Through or out: the way the player heads (2026-12-02, second pass)

The owner: the way on is often just past the trap, and not always to another map (unexplored ground, a lever of the
Trial), and the guide is not always on. So the way the player **heads** chooses, with or without the guide
(`HazardCrossing.Heading`): the guide's route while it leads (its point two steps on), else the stick, kept 5 s after
it is let go (the player stops at the edge to wait for a trap).

- **Stepping in** says both ways when they differ: "Arenas movedizas, cruzar hacia arriba 4 pasos, salir hacia abajo 1
  paso" (`HazardCrossing.Along`: where the shape begins and ends along the heading, walls ending the look).
- **The alarm's side** is always the nearest edge, whichever way the player heads (2026-12-04; it once led across).
- **The radar** (`Radar.HazardOnWay` → `HazardZoneWatch.OnWay`): a ray whose way meets a trap's ground before its depth
  plays the trap tick, then its own cue (open, exit, wall, unexplored), so what lies beyond is still heard.
- **Wait / Now** (`TrapTiming`): the nearest timed trap whose reach the heading meets within 3 steps (a flame turret:
  its jets once their turn is known, else its whole 750 reach; spikes once seen striking in the area) says "Espera" as it
  strikes and "Ahora" as it stops.
- **The glance** (L2 + R3, before the map's glance; `HazardZoneWatch.Glance`): "Arenas movedizas hacia arriba, a 2
  pasos, 5 pasos de ancho, se rodea por izquierda" (`HazardCrossing.Around`: a turn point beside the middle reached and
  left in straight lines off the shapes and walls, the shorter side), or the nearest trap ground with no heading.
- **The guide** (`Beacon.Hazards`, `HazardGrid.Closed`): a route is searched first on a copy of the grid with the pits'
  cells and a known flame cross's cells closed (not the stretch the player or the target stands in); when that reaches
  the target it is the route, else the plain one, and "Hay que cruzar arenas movedizas, 4 pasos" is said three steps
  before the crossing (`HazardCrossing.AlongRoute`).

## Shapes from the files and what is learnt live ([trials §1.8](trials-and-campaign.md))

| Trap | Shape | Source | Live learning |
|---|---|---|---|
| QuicksandPit | circle 225, or 450 for the Large skill | GroundEffects row 277 `+0x28` (LIKELY); `CGESanctumQuicksandLarge` radius +100 % | `PitSizes`: taken as 450 until the player is unslowed within 350 (small) or slowed past 325 (large); log `Hazard zone: quicksand pit N has radius R` |
| GroundSpike (rumble/spike) | circle 6 cells = 65 | `GSSanctumGroundSpikeExplode` | — |
| LaserCrossBeamTurret (a flame turret) | 4 jets 90° apart, 750 long, 8° cone | LaserOrigin1-4 bones; `incinerate.ao`; `GSSanctumFlamethrowerTurret` | `FlameCross`: the jets lie on the model's axes, but whether on the facing's or 45° off is not in the files: two burns (a hazard buff near a firing turret) on the same kind of arm fix it, burns that disagree unfix it; log `Hazard zone: flame turret jets turned D degrees` |
| RotatingLaserPyramid (Chaos) | none (beam length not in the files) | — | buff + trail only |

Quicksand and flame jets only **guide** (their harm is told by the buff, the shape gives the way and the ticks); spikes
**harm** by shape. Map-mod patches (`Metadata/Effects/Spells/ground_effects/VisibleServerGroundEffect`) carry no radius
the files or the host's reader give (no `GroundEffect` component class in `host/`): the trail serves them.

## To confirm in play (no live run reached a Trial yet)

- `Hazard zone: in …` lines: the name said and the way out found; whether 225/450 hold for the pits.
- Whether the flame turret's burn gives a hazard buff (`sanctum_fire_beam` is in `hazards.txt`), so its jets get learnt.
