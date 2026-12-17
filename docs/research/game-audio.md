# PoE2 game audio: where it lives and how to extract it

Status: working (12 cues + 113 item drop samples extracted, verified non-silent). Tool: `tools/Poe2UiExtract` command `sounds`.

## Windows output recovery

The report on 2026-12-17 covered a fresh five-minute session with a successful open and no write errors.
It cannot establish what silenced the earlier session. The previous mixer kept one waveOut handle for its
entire lifetime, even after a rejected write or when Windows stopped returning buffers.

`WindowsAudioRoute` reads the default render ID and the selected and active spatial formats once a second.
The Windows SDK 10.0.26100.0 declarations are in `winrt/windows.media.devices.idl` (IMediaDeviceStatics)
and `winrt/windows.media.audio.idl` (ISpatialAudioDeviceConfigurationStatics and ISpatialAudioDeviceConfiguration).
WinRT slots follow IUnknown and IInspectable. The audio driver can still accept writes on an obsolete route.
Only the mixer thread replaces the stream. `AudioPlayback` also retries failed opens, failed submissions and
a second without a returned buffer, even without WinRT. Continuous loops survive, stale one-shot alerts expire.

Verified on Windows with the real device and format queries and three stalls forced by `waveOutPause`
on the test stream. Each logged `no buffer returned` followed by `playback resumed` after the new stream
returned a buffer. `AudioPlaybackTests` simulates changes of device and spatial format, including changes
while writes still succeed. Physical switching and individual spatial providers remain unverified.

## Format
- Audio is NOT in `Bundles2/`. It is 2935 loose FMOD Studio banks in `<game>\FMOD\Desktop\*.bank` (15 GB), plus
  `Master Bank.bank` / `Master Bank.strings.bank`. The UI `Audio/Sound Effects/...` paths are FMOD event names, not files.
- Each `.bank` is RIFF `FEV `/`FMT ` with a `LIST` (event metadata) and a `SND ` chunk holding one **FSB5** archive
  (magic `FSB5` found by scanning; a few bytes of padding precede it).
- All 190,749 samples in all banks use FSB5 codec 15 = **Vorbis**, mostly 44.1 kHz mono/stereo. No PCM/FADPCM, no `.ogg`/`.wav`.
- Sample names are present in the FSB5 name table (e.g. `GoldDrop_01`, `Item_Drop_Rare_01`), so no event->sample
  resolution through the Studio metadata was needed.
- FMOD Vorbis stores only a CRC of the setup header; the codebooks live in the FMOD library. A standalone
  FSB5+NVorbis decoder is therefore not realistic (python-fsb5 was not available via pip either).

## Method that works
Load the game's own `fmod.dll` (2.03.11; header version `0x00020311`) via P/Invoke in NOSOUND output mode, write the FSB5
bytes to a temp file, `System_CreateSound(CREATESAMPLE)`, pick the sub-sound by name, `Sound_Lock` the decoded float PCM,
trim leading silence (< -50 dBFS), cap at 1.5 s with an 80 ms fade, write 16-bit WAV. Read-only on the install.
The header version is derived from `fmod.dll`'s product version (2.3.11 -> `0x00020311`), so an FMOD update needs no code change.

## Cue map (bank in `FMOD/Desktop`, sample name)
| cue | bank | sample |
|---|---|---|
| game_unblockable | UnblockableAttackIndicator | BossIndicator_FX_Unblockable_E (3.7 s stereo, body in the first 1.4 s; event `Audio/Sound Effects/MonsterSounds/4.0/General/UnblockableIndicator`, played by `metadata/effects/spells/unblockable_marker/audio/unblockablemarkeraudioao.ao`, which `epk/unblockable.epk` attaches with the red skin pulse; the tutorial's preview, 2026-12-01) |
| item | ItemDrops | Item_Drop_Magic_01 |
| item_rare | ItemDrops | Item_Drop_Rare_01 |
| item_unique | ItemDrops | Items_UniqueDrop_01 (4 s swell, peak at 0.5 s; a unique used `item_rare` until 2026-11-04, the user could not tell them apart) |
| currency | ItemDrops | OrbDrop_Chaos_01 |
| gold | ItemDrops | GoldDrop_01 (0.34 s) |
| quest_item | ItemDrops | Item_Drop_Quest_01 |
| chest | Chest_Rarity | Chests_Rarity_Magic_Open_01 |
| shrine | ChallengeShrines | Gameplay_Shrines_ChallengeShrine_Activate_Stinger_01 |
| exit | UI_General | WorldAreaTransition_02 |
| portal | PortalScrollPortal | PortalScroll_Effects_Po_Activate_01 (the portal scroll's portal; idle loop `_Po_IdleActive_01`) |
| waypoint | Waypoint4.0 | WaypointActivate_01 |
| checkpoint | BossCheckpoints | BossCheckpoints_Activate_01 |
| stash | PlayerStash_4.0 | Open_1 (the lid; six `Open_`, six `Close_`, 1.5 to 2 s, low: centroid 330-450 Hz; levelled to RMS 0.10 or its peak) |
| well | General_Gameplay | Wellwell_FX_Well_03 (water, 0.8 s, bright: centroid 5 kHz, apart from every other cue; the heal `WellRefill_UI_HealNew_*` sits in the chest's band and was not taken) |
| sign | BookandQuillPetMTX | BookandQuillPet_IdleRelaxed01_FlipPages_01 (pages turned, 0.9 s; see [signs](#signs-2026-11-12)) |
| opened_way | ExitDoorArena | Environment_Sanctum_EntranceDoor_Impact_01 (the Trial's entrance door striking home, cut to 1.5 s; the user's pick, see [an opened way](#an-opened-way-2026-11-12)) |
| closed_door | PrecursorDoor | PrecursorDoor_Mechanic_01 (a door's mechanism clicking, 0.26 s; the user's pick, see [a door to open](#a-door-to-open-2026-11-14)) |
| powder_barrel | GunpowderPirates | FLY_Barrel_Drop_01 (a barrel set down, cut to 0.6 s, the user's pick, A; see [powder barrels](powder-barrels.md)) |
| powder_fuse | G4_2_2_ExplodingBarrels | FLY_Gunpowder_Ignite_01 (gunpowder lighting, 0.8 s, RMS 0.16, the user's pick, A) |
| league_breach | BreachEncounterPortal | Environment_Breach_Portal_Open_01 (see [league encounters](#league-encounters-2026-11-14)) |
| league_delirium | Four_Delirium | Delirium_UI_SpecialReveal_01 (the user's pick, C) |
| league_essence | EssenceMonoliths | Environment_Endgame_EssenceMonoliths_Break_Foley_01 (the user's pick, C; RMS 0.13 since 2026-11-17, a little louder at the user's word) |
| league_expedition | ExplosivesMechanic_Expedition | ActivatePlunger_01 (the detonator's plunger) |
| league_abyss | Abyss_General | Abyss_QuestStart |
| league_spirit | Four_TormentedSpirits | TormentedSpirit_Possession_Effect_Activate_02 (the user's pick, C) |
| league_vaal | Four_Incursion | StartEncounter_01 |
| league_strongbox | Strongboxes | Gameplay_Endgame_Strongboxes_StrongboxBasic_Mech_01 (the user's pick, C; RMS 0.16 since 2026-11-17, heard too quiet at 0.10, peaks 0.62) |
| league_abyss_chest | AbyssChests | Abyss_Chest02_Effects_Open_01 (an Abyss pit's chest, told from a plain chest; candidate A of four on [its page](https://claude.ai/artifact/L1FD3Pt7LByCJGXGEzHKdR), not yet picked by ear) |
| league_supplies | Four_Conquerors | Chest_Conquerors_G1_4_Supplies_Pickup_01 (a Conquerors supply chest, `Metadata/Chests/Conquerors/SuppliesChest*`, whose own open is the bank `SuppliesChest`'s MarakethChest03_Open_4; the game's supplies pickup, told from a plain chest; other candidates GatherSupplies_05, OpenTreasureRoom_01; 2026-12-13, not yet picked by ear) |
| league_notable_chest | Four_Conquerors | CoW_UI_BattleHorn_1 (a campaign's notable chest, a `Metadata/Chests/` file named `…Landmark`: "Alijo de guerra faridun" is `Caravan/DreadnoughtMarakethChestQuarryLandmark`, seen live 2026-12-13; other candidates BattlePlacement_Drum_05, Four_VruunsWarhorn Warcry_03; not yet picked by ear) |
| boss_refuge_over | Endgame_Shrines | Environment_KaruiBarrier_Release_01 (2 s, RMS 0.16: a boss fight's shelter is over; the user's pick, C, see [a boss fight's shelter](#a-boss-fights-shelter-2026-11-17)) |
| npc | General_Gameplay | Quest_UI_Offer_01 (placeholder; no generic NPC greeting found) |
| switch | Foley | PlayerCharacter_Foley_HandGrabLever_01 (0.4 s, about 18 dB under `breakable`) |

## Idle loops (`loops/`, 2026-10-27)
Kept whole (up to 20 s), the seam crossfaded over 50 ms; the plugin brings each to one RMS (peaks capped at half
scale) and plays it as a bed.
No FSB5 sample carries a loop chunk: the loop regions live in the Studio events, so loops are chosen by name and
checked for a steady level (RMS of 100 ms windows) and distinct spectra.

| loop | bank | sample | character |
|---|---|---|---|
| portal | PortalScrollPortal | PortalScroll_Effects_Po_IdleActive_01 | 4 s, mid (centroid ~2.2 kHz) |
| waypoint | Waypoint4.0 | WaypointActive_01 | 19 s, low hum, very steady |
| checkpoint | BossCheckpoints | BossCheckpoints_Loop_01 | 19 s, bright (~3.9 kHz), steady |
| ~~boss_refuge~~ | HoodedMentor_Forge | TwilightOrder_GuardBoss_Effects_Descry_LOOP_02 | 4.6 s, a holy shimmer; the boss shelter's lead in v2026.11.17, dropped the same day for the chord ([below](#a-boss-fights-shelter-2026-11-17)) |
| ~~exit~~ | UI_General | WorldAreaTransition_02, frozen | 6 s of 120 ms grains from its 0.05–0.5 s (granular freeze); dropped 2026-11-02 |

Area transitions have no idle sound of their own, and the crossing sounds (`WorldAreaTransition_02`, `Travel_1..3`)
are one-shots that die out within 2 s, so the exit loop holds the crossing's loud start still (user's choice
2026-10-27). Spectra did not predict what sounds alike: the Delirium encounter-object idle loop (a 400–3200 Hz
shimmer, far from the ritual stinger's spectrum) was heard as the ritual sound, and a torch
(`Act3_Braziers/FireTorch_loop_01`) did not suit an exit (user 2026-10-27). Rejected for exits: wind loops (the radar's open floor is a
noise breath), `Doodads/SubTransition_01` (a sub-bass throb once a second that dies out, like the weak-point
heartbeat), `PortalScroll_Effects_Id_IdleInactive_*` (about -39 dB and uneven), the tormented-spirit wisp loop
(same spectrum as the waypoint).

A loop on disk wins over the cue of that name (`ObjectSounds`). The launcher swaps the whole folder, so packaged installs were never
affected, but `Poe2Accessibility/sounds/` (gitignored, copied to the dev host by every build) was extracted over the last run: its
`loops/exit.wav` of 2026-10-30 kept the old crossing playing in dev sessions until 2026-11-07 (user: "está con el sonido antiguo"). The
extractor now drops loops it no longer makes there; the build only adds, so a loop dropped later must also go from the host's folder.

Since 2026-11-02 an exit has no bed: testers could hardly hear the frozen crossing beside a checkpoint's
bright bed. It is a one-shot, `CaptainSandstorm/Whoosh_Foley_GoblinGiantBoss_02` (a low rush of air, 0.9 s), repeated
faster and louder as the player nears it, the user's pick among seven game wind and whirl sounds after six dark
candidates (stone doors, knocks, synth notes) were all rejected; extracted at RMS 0.10 (`Cue.Rms`: raw it is 0.31 with
full-scale peaks, the checkpoint 0.10). The sounds step is version 4, so every install extracts again once.

The `warning` and `heartbeat` placeholders were dropped (2026-10-24): the game plays its own low-life heartbeat.

## Deployed-object locators (2026-10-29)
Skill audio lives in per-skill banks named `Four_<Skill>` (bank sample names are readable from the FSB5 name table; the
banks hold no `.ot`/`.ao` strings). Found by listing `FMOD/Desktop` for `TempestBell`, `FrozenLocus`, `FrostWall`.

| cue | bank | sample | length / peak | why |
|---|---|---|---|---|
| tempest_bell | Four_TempestBell | TempestBell_FX_OnHit_01 | 1.78 s, stereo, peak 0.46 | a single bell toll that rings out (envelope 0.46 -> 0.01 over ~1.2 s) |
| ice_crystal | Four_FrozenLocus | FrozenLocus_FX_Appear_01 | 1.66 s, stereo, peak 0.70 | the crystal forming; the bank has no idle sound for it |

- `Four_TempestBell` (81 samples): `OnHit_01..06` (1.8-2 s), `Impact_01..06` (2-2.5 s), `Pulse_01..06`, `SmallBellPulse/Break_*`
  (2 s), `BellLong_01..06` (5-6 s), `SmallBellLoop_01..09` (7.86 s, a loop), `Swish*`, `Return_*`, `Added{Fire,Cold,Lightning}_*`
  (5 s elemental layers). `Four_Aurora_/Breach_/Djinn_/DiseaseVector_/StoneBender_TempestBell` are league/MTX variants.
  The bell has no true idle sound in the bank: `SmallBellLoop_*` is the loop the event plays while it hangs (not tried);
  the other `OnHit` takes are interchangeable alternatives.
- `Four_FrozenLocus` (25): `FrozenLocus_FX_Appear_01..06` (1.7-2 s), `Explode_01..06` (2-2.7 s), `Hit_01..06` (1.6 s),
  `FrozenGround_FX_Loop_01..07` (5 s, the frozen ground, not the crystal). `Four_FrostWall` is the Frost Wall's own bank.
- Not auditioned by ear; chosen by name and envelope.

## Item drop sounds (2026-10-24)
Every item base has its own drop sound; `item-sounds` reads which from the game's tables (offsets from the PoE2
`poe-tool-dev/dat-schema`, checked against the row sizes 360 / 968 / 33):
- `BaseItemTypes`: `Id` +0, `SoundEffect` +88 (scrolls, some quest items), `ItemVisualIdentity` +124.
- `ItemVisualIdentity`: `InventorySoundEffect` +24 (most equipment, gems, flasks: `FourSkillGemDrop.ogg`),
  `DropSoundEffect` +919 (only a generic rarity layer: `Currency.ogg`, `Item_Quest.ogg`).
- `SoundEffects`: `Id` +0, `SoundFile` +8 (the drop event), `SoundFile_2D` +16 (use/move event).
- Event → sample by name against `ItemDrops.bank` (lowercased, punctuation and a leading `Four` dropped; `Item`/`Items`
  prefix allowed; use/move/equip events rejected). Orbs carry only a use event (`OrbUse_Chaos`): the drop sample is
  derived (`OrbDrop_Chaos_01`). Result: 3,583 bases on 113 samples ("Scroll of Wisdom" → `Scroll_Drop_01`, a belt →
  `Belt_Drop_01`, an uncut gem → `UncutSkillGem_Drop_01`). Unmapped: gold (`GoldCoinDrop.ogg` vs `GoldDrop_01..08`),
  the generic `Item_Quest.ogg` / `Currency.ogg` bases, and league events living in other banks (fossils, runes, maps):
  the plugin falls back to its generic cues for them. Not auditioned by ear; the Studio API (`fmodstudio.dll` ships
  with the game) could render events exactly if a match turns out wrong.
- Other cues surveyed: no campaign checkpoint bank besides `BossCheckpoints`; `Waypoint4.0` has `WaypointActive_01`
  (likely the idle sound); `Chest_Rarity` also has `Chests_Rarity_Rare_Open_01`.

All except `gold` are capped at 1.5 s. Choices are by name only and not yet auditioned; swap entries in the `Cues` table.
Other useful finds: `Four_ItemFilter` (AlertSound_01..16, the item-filter drop alerts), `UI_General` (GenericFail,
ObjectInteractFail, Travel), `QuestStatus`. A name survey of every sample can be regenerated by scanning FSB5 name tables.

## Charge and combo candidates (2026-10-30)
Surveyed with `bank-samples` for a louder charge/combo cue than the synthesized ticks (user: too much speech, wants
cues instead); auditioned on the page https://claude.ai/artifact/1fXBPHVbfmPkZrh7Dxh669. Picked: `ChargeGain_Fork_01`
(cue `power_charge`, launcher sounds step v3); none of the combo or lose candidates.
- `Four_Charges`: the base game's own `Charge_Power_ChargeGain_01` (1.8 s), `Charge_Frenzy_Gain_01`, `Charge_Consume_01..06`
  (1.0 s). No endurance or spirit gain sample in it.
- `Four_ElectroChargesMTX` (an electric charge cosmetic): `ChargeGain_`, `ChargeConsume_`, `ChargeExpire_` in three
  styles `Fork`, `Gold`, `Goo`, 6 takes each (gain ~1.0-1.1 s). `Four_ArcaneChargesMTX`: `Arcane_ChargeGained/Consume/Expire_01..06`.
  `ChargesDaemon`: `Lightning_Shot/Cast/Boom/Loop_*` (mono, peaks at 1.0).
- Combo: `Four_QuarterstaffCombo` holds `QuarterstaffCombo_Slash_01..06` (1 s), `Finisher_OnAct_01..04` (1.25 s),
  `Slash_Finisher_01..04` (2 s). Musical stingers: `BreachStingers` (`Gameplay_Breach_WaveStart/EncounterEnrage/
  EncounterCollapse_Stinger_01`, `BreachMonsterAggro_01..04`, `TeaserLayer_UI_*`) and `Four_EssenceStingers`
  (`EssenceMonoliths_Stinger_Activate[Unique]_01`), all 3-4 s: only their first second or so works as a hit.

## The Diablo IV item set (`assets/diablo4/`, shipped, 2026-11-04)
Testers asked for sound sets as in the D2R mod; setting `ItemSounds`, default the game's own (`ItemSoundSet`). The 13 WAVs are
the loops that mod builds (`build/item-sounds/`, from `sounds/item loop sounds/loot/` and `exploration/shrine.ogg`, so with its
boosts for the short clicks and its quest bell cut to 0.7 s), played as it plays them: each item, chest, body or shrine heard
keeps one voice going (`GameSounds.LoadLoops`, `AudioCueService.Bed`), from a random place in the recording so two of one sound
are not in step. Rendered to the mixer's format (44.1 kHz, mono, 16-bit):
- Resampled by cutting the spectrum to the new length, which keeps the sound periodic: the last sample still leads into the first.
- Peak at 0.9 x 0.4 / 0.7: D2R normalizes to 0.9 and plays a near item at 0.4, and the object volume here defaults to 70 %. The
  chest 4 dB over that (D2R's `ChestLevelDb`). No level is applied on loading.

What the first version got wrong (v2026.11.04; the user: distorted, heard to stop and start). It cut the loudest 0.9 s of the 14 s
textures and repeated it every 600-3200 ms, as the game's cues are:
- Near, the level swung 8.5 dB at every repeat; from 1.2 s on there was silence between the repeats.
- It was not clipping: the clips peaked around -7 dB, and four items at once reached -5 dB, under the limiter's ceiling.
- Pitch is the direction here (0.8-1.26), and these recordings are bright. What no linear filter explains, under 12 kHz, at pitch
  1.26: gold -24 dB, magic -28 with linear reading; -27, -33 with cubic; -54, -64 with a 16-tap sinc, which `LoopReader` now is for
  every bed. Cues keep the linear reading: they are short, and the game's own sounds were never heard as distorted.

A tester found them shrill and clashing as they neared loot (2026-11-06), on the latest version. Pitch never follows distance:
the 1.26 is a thing straight up on screen, and it stays until 150 units away while the gain rises. `ItemSoundSet.LoopPitch`
stops the loops at D2R's own 1.12; down stays at 0.8, so up and down still differ. The game's own sounds keep the 1.26 the user
asked for on 2026-10-24. Not heard yet by the user or the tester.

D2R also limits the plain sum of its loops' gains to 1.25 near items. Starting at unrelated places they add in power, so that left
four near items quieter than one (-31 against -28 dB) and each 10 dB down, and this mod's far gain of 0.3 would set it off for
items merely scattered over the screen. It protected nothing here: ten loops at full gain peak at -0.3 dB, under the ceiling, at
-15 dB overall. `ItemSoundSet.PileScale` limits their power instead: four come to -25 dB, ten to -23.

Checked offline with the real `Bed`, `LoopReader` and `PeakLimiter` (no device): no gaps walking past an item, every seam under
the sound's own largest step at pitch 1 and 1.26, a stopped voice gone in 160 ms without a click. Not heard in a game yet.

Map: gold; flask → potion; currency → rune; scrolls (the game's `Scroll_Drop` sample) → scroll; gem; quest item; equipment and
other items by rarity → normal, magic, rare, legendary; chest; corpse; shrine. Uniques have their own scanner kind for this.
Exits, portals, waypoints, breakables, switches and altars keep the game's sounds: the D2R setting is about items, and those
were tuned here by ear. Last Epoch and the D2 drops were left out (user's request). The distance curve stays this mod's on screen,
as for the idle beds: items going silent on screen was a complaint here (2026-10-27). Past it, see [how sounds end](#how-sounds-end-2026-11-07).

## Quest items (2026-11-07)
A quest item keeps its own drop sound with the quest sound laid over it at the rarity layer's gain, in the game's own set: the Runic Belt's
`RunedBelt_Drop_01` alone was not told from a belt (user). It is the game's layering too: `ItemVisualIdentity.DropSoundEffect` gives
quest items `Item_Quest.ogg` beside the base's sound. Every `kind` "quest" gets it, books and scrolls among them. Not heard yet.

Everything else under a quest icon sounds too (user 2026-11-07, "para todos"): with no sound of its own it plays `quest_item`, with one
(a chest, in the game's set) the quest sound goes over it. The icon is the only sign read. The map device's base object carries
`QuestObject`, but every device placed overrides it with `MapDevice`, a sound of its own ([below](#the-map-device-2026-11-28)).

An object or device the quest tracker names sounds the same while it names it (`QuestMatcher`, `ObjectSounds.WhileWanted`, user 2026-11-07):
the Relic Altar (`Act2/2_13/Objects/SanctumRelicDevice`) carries no quest icon, only "Coloca tu barya en el Altar de reliquias".

A plain object named only by a `WorldDescription` sounds the same, whatever the tracker says: the game gives it a box of its own because it is there to be used (Blood
Chalice, `SanctumEncounterKillCounter`; Sand Hourglass, `SanctumEncounterTimerLever`; user 2026-11-07, after several of them one by one). A league device of that table
has its own rules and stays silent: out of play it would go on sounding.

A lever built as a plain object (`SanctumGenericLever`, Trial rooms) has the quest sound, chosen over the switch sound because it must stand out (user
2026-11-07); one built as a chest keeps the switch sound.

A named barrier sounds the same when a campaign area made it (`Metadata/Terrain/Gallows/Act*`, user 2026-11-07): the Ancient Seal at
Balbala's door (`Act2/2_2/Objects/BossDoor`), with secret doors, the Mawdun explodable wall, the Act 4 gates and prison doors. 33 of the
271 `.ot` with `TriggerableBlockage` have a `display_text`; the
plain doors of dungeons, hideouts, leagues and maps stay silent. Such an entry keeps the kind "barrier", which the guide reads, and marks
the sound in `ScanEntry.Sound`.

## Signs (2026-11-12)
A sign to read (a story glyph: typed NPC, minimap icon `StoryGlyph`, scanner kind `sign`) was listed and named but had no proximity
sound: "Letrero: Testamento final" stood six steps away in silence (user). The game plays nothing at one: `Metadata/NPC/Info/StoryGlyphBase.ot`
sets only the icon and the interaction, and no bank is named for glyphs. Eight samples about reading were put on an
[audition page](https://claude.ai/artifact/YT4puFNUv9kTSDQGHvWdQz) beside the scroll drop, the chest, the lever, the stash, the quest
item and the checkpoint; the user picked the pages turned. The others: the same pet's quill (`QuillA_01`, `QuillB_01`), `BookOpen_01`,
`BookClose_01`; `ItemDrops` `Scroll_Interact_01` and `SkillBook_Move_01`; `General_Gameplay` `IdentifyAll_UI_Book`. The bank is a pet
cosmetic's, shipped with every install like the other banks (as `power_charge`'s is). The nearest sign sounds, repeated as the
other one-shots are (`ObjectSounds`, group `signs`); one the quest names keeps the quest sound. Not heard in a game yet.

## An opened way (2026-11-12)
A barrier that opens on its own (`BarrierWatch`) said "Se abrió el paso" with its route and nothing else: in the middle of a fight
the line went by among the rest and the way was not found afterwards (user). In two days of the user's play 36 opened, 14 of them a
Trial room's way out (`SanctumAirlockBlocker`), then the Abyss's last node, the Trial's logic doors, arena gates and quest gates.
Now: its own sound once as it opens, in full from wherever it stands (`ObjectSounds.WayOpened`), and it stays as "Paso abierto" in
the scanner's objects, sounding like any other object within 2600 world units (twice the usual range, not measured against a
room), until the player has stood within 200 of it and walked 300 away, it shuts again, or the area is left or loaded again
(`OpenedWays`, unit-tested). Its volume and its line in the glossary are "Paso abierto", under Objects and places.
Only the latest opening sounds (2026-11-17): the user followed an Abyss fissure from pit to pit, each closed pit opening its
ground (`AbyssFinalNodeBase`), and the earlier ones still rang, "me confunde hacia donde tengo que ir". A way that opens now drops
the ways of an earlier opening; ways opened within 2 s are one opening (a boss door's two halves, 13 ms apart).

The sound is the user's pick, **E** (2026-11-12, "me gustó el sonido e"): eight recordings of the game were put on an
[audition page](https://claude.ai/artifact/YXXaB4zZL4G9fGHfTX7CtB) beside the exit, the lever, the quest item, the checkpoint, the
waypoint, the chest, the sign and the portal. They are, by bank and sample: A `GauntletGate`
`VaalIntDoor_Open_01` (wired until the pick: the sharpest attack, 90% of its energy within 0.63 s, centroid 1.5 kHz), B
`G2_3GiantStoneDoor` `KethDecoGateDoor_Open_1`, C `ArenaGate` `Environment_Door_GateGraveyard_01`, D `G2_3GiantStoneDoor`
`Doors_Temples_02`, E `ExitDoorArena` `Environment_Sanctum_EntranceDoor_Impact_01` (picked: peak at 0.08 s, 90% of its energy
within 1 s, centroid 2.1 kHz), F `Barrier`
`FallenStar_Effects_TriskelionFlame_MechanismLock`, G `Barrier` `FallenStar_Effects_TriskelionFlame_BarrierDispersal`, H `Barrier`
`FallenStar_Effects_TriskelionFlame_MechanicalClick_01`. Heard live only from the glossary (the dev command `sounds`: "opened_way 1"); no barrier opened in a test, which
would need a fight (`AGENTS.md` rule 25). A barrier the game removes as it opens, instead of turning it open, is still not
said: none is known.

## How sounds end (2026-11-07)
A tester: every sound stopped dead on walking off it, gold in both sets, town portals, waypoints; they remembered it fading. The
code had not changed there, the step had always been in it: 30 % of the level at the edge of the range (1300), then silence, in the bed's
11 ms glide. Four things cut, all softened:
- `ProximityFade`: unchanged up to the range, then to nothing over 600 more units (squared), for object sounds and placed
  objects. Measured through the real `Bed` on the portal loop, walking off at 388 units/s: before, a 75 dB fall within 100 ms at
  -41 dB; after, -41, -49, -51, -55, -65, -69 dB every 250 ms. Live: the waypoint still heard at 18 steps, gone at 20.
- `Bed.Stop`: a 120 ms release (it was the 11 ms glide), so a picked up item or an opened menu dies away: 60 dB down in 759 ms, not 92.
- Cues let go early (`StopAll`, more than `MaxVoices`) fade over 20 ms instead of stopping mid-wave. `MaxVoices` went from 16 to 32:
  its comment assumed 0.1 s cues, the game's last 0.9 s.
- The loader's 0.9 s cap left recordings still ringing behind a 50 ms fade (dB under their peak at the cut: ritual and corpse
  -12, shrine -13, portal -14, unique -15, quest item -16, waypoint -18, chest -20). A recording that is cut now dies away over its last
  0.3 s; one that ends by itself keeps the 50 ms.
Repeated cues are spaced 3.2 s apart at the far edge, about 1200 units of walking, so gold in the game's own set fades in one or
two quieter hits, not smoothly. The interval was left alone: it was tuned by ear.

## Harmful ground alarm (2026-11-04)
A tester asked for something more urgent than the 110 Hz pulse. The user went through alarms (too shrill), a family built like the
unblockable cue, and chose notes a semitone apart, lowered in steps to 73.5 + 78 Hz. An octave down the unblockable's seven harmonics
stop near 550 Hz, so it has fourteen.

Measured against a mock fight (the game's hit and shout samples, the mod's enemy cues) in third-octave bands, at about one loudness:
the old pulse, the seven-harmonic and the fourteen-harmonic versions all peak about 7-8 dB over it, so that figure does not tell them
apart. They differ in the mids: at 630 / 1000 Hz the old pulse sits -13 / -20 dB under the fight, seven harmonics -9 / -18, fourteen
-5 / -10; the new alarm also has a hard attack and grit where the old one swelled. Not judged in a real fight yet.
Raised 2 dB (peak 0.47 to 0.59) at the owner's ear on 2026-12-01, and 1.5 dB more (0.70) on 2026-12-04, when it took the
heartbeat's place as the way out: it sounds from the side of the nearest safe ground.

## The mod's own recordings (`Poe2Accessibility/assets/`, shipped)
- `combo.wav` (2026-10-30): the user's "combo build.mp3" (its note E2), lowered 4 semitones to C by resampling, stereo
  44.1 kHz, first 1.5 s faded from 1.1 s. `ChargeWatch` plays it and `power_charge` unpanned in stereo
  (`GameSounds.GetStereo`, `AudioCueService.Play(StereoSound…)`; user: the player's own news has no direction), the
  combo at the mixer's pitch a semitone higher per point (`PlayerCharges.GainPitch`).
- `cull.wav` (2026-10-30): freesound_community "old zildjian gong, quite natural" (34294, 54 s), from its strike,
  twice the speed at the same pitch (ffmpeg `atempo=2`), held 0.22 s then decaying (tau 0.17 s) to 0.85 s. Three other
  takes (1.5x same pitch, 1.5x and 2x as a sampler) are on the page above.
- The loader caps every sound at 0.9 s (`GameSoundSeconds`), so a longer recording is cut there.

## The Map Device (2026-11-28)
"Artefacto de mapas", the device that opens the Atlas, sounded only while the tracker named it ("Usa el artefacto de mapas"),
as a quest object; after that step nothing. Its icon is `MapDevice` (PROVEN, `ot-with 'icon = "MapDevice"'`): the Ziggurat's
`MiscellaneousObjects/MapDeviceSunTown.ot` (seen live, entity dumps 2026-11-27/28), the hideouts' `StrDexIntMappingDevice.ot`,
and the cosmetic devices built on it. The base `MapDevice.ot` carries `QuestObject` behind `show_league_flag`, overridden by
every device placed. Now kind `map_device`, a town service, heard as a bed like the waypoint's (quiet behind the Atlas, live).
The standard hideout device plays no sound of its own; the Ziggurat's activation (`EndgameTown_MapDevice` bank: Tonal,
Mechanical_01…06, Stone_Impact_01…05, reused Ultimatum door impacts and rumbles) is the device's. The user picked the
mechanism (C of four on [its page](https://claude.ai/artifact/UyLmaPSGVCfkpcSUYeJ8Tb)), then as a loop with no start or end
the frozen one (3 of three: two chains of the six takes crossfaded round a circle, and the freeze): `loops/map_device` =
`Mechanical_01` frozen over 0.05–2.1 s (`Cue.FreezeFrom`/`FreezeTo`, 120 ms grains, 6 s), RMS 0.10, peak 0.47.

## The Verisium Anvil (2026-11-26)
"Yunque de verisium" (`CraftingBenchExpedition.ot` in the Act 1 and Act 4 towns and the Fallen Star, the hideout's
`VerisiumCraftingBench.ot`; PROVEN by `ot-with`) sounded nothing: its icon, `ExpeditionCraftingBenchAct1`, is no
`CraftingBench*`. `ExpeditionCraftingBenchAct2` and `ExpeditionAct3Pedestal` are the Runesmithing Knowledge, not an anvil.
The anvil's world sounds (`Leagues/Rune/CraftingBench/VerisiumMetallurgyBench/Effects/*`, from `MetallurgyAnvil.ao`)
are its reveal, not a sound to find it by. Now kind `verisium_anvil`, sound `Four_Expedition` /
`VerisiumSmithing_UI_Hammer_01` (1 s, RMS 0.10), the user's pick, A of five on [its page](https://claude.ai/artifact/UhZ29Nj1rpafzRN95GjTTn).
No bank has a second take, so the round robin is six retunings (0, -0.6, +0.4, -0.3, +0.7, -0.9 semitones; `Cue.Semitones`).

## The Reforging Bench (2026-11-24)
"Mesa de reforja" (`CraftingBenchVaalHammer`, the hideout's `ReforgingBench`) rang as a quest object and was listed under
Misión: its icon, `TreasureVaultHammerActive`, reads as a lit mark (`MinimapMarks.IsLitMark`). It is a service, unlocked by
`CraftingBenchVaalHammerUsed` (PROVEN, both .ot, the only scripts with the icon). Now kind `reforging_bench`, sound
`VaalCraftingBenches` / `VaalForgeMaster_FX_HammerDoorLarge_01`…`06` in round robin (1 s, RMS 0.10), the user's pick, A of five on [its page](https://claude.ai/artifact/W3GuGC47Ynb7vqkiR97ZEi).

## A crafting bench and the waypoint (2026-11-19)
The salvage/crafting bench (`CraftingBenchIcon`, "Mesa de reciclaje": `…/1_town_ExileEncampment/Objects/CraftingBenchEzomyte`,
`…/3_town/Objects/CraftingBenchKalguuran`) was an object with no kind and no sound; the campaign benches' `.ao` reference
none (`ao-sounds CraftingBench`). Now kind `bench` (`MinimapMarks.ServiceKind`), group `benches`, sounding as the stash and the
well do. The owner's pick on the [audition page](https://claude.ai/artifact/7mJ1kMaFXXzBi3774NUyPk) of six (three
`BlacksmithMechanism` anvil hits, `MektulSalvageBenchMTX` `Hammer_Impact_01`, `Four_CraftingBench` `CraftingBench_UI_Salvage_02`
/ `_Craft_01` / `UI_Crucible_Forge_01`): the anvil, and in round robin ("haz un round robin entre los sonidos de martillo de
yunque"): `bench_1`…`bench_6` = `BlacksmithMech_AnvilHit_01`…`06` (0.66-0.77 s, RMS 0.10), any take but the last
(`GameSounds.Variant`, `RoundRobin`; launcher sounds step v18).

The waypoint ("Transportador") shared one voice with the checkpoints, so a nearer checkpoint kept it silent (the owner: it
"no tiene" sound); each has its own group now. Not heard live yet.

## A closed barrier (2026-11-19)
A barrier with nothing to click and no story name (`TriggerableBlockage` blocked, no `Targetable`: the Matlan Waterways'
`Waterway_Water`, beams, gates a quest step opens) was listed as "Barrera cerrada" with no sound, and the owner kept walking
into them ("me veo todo el rato caminando en loop por sitios donde hay barrera cerrada"). Now the nearest one sounds in a loop
from where it stands while it stays shut (`ScanEntry.Sound` `CueSynth.BarrierSound`, group `barriers` in `ObjectSounds`, a
bed of `CueSynth.BarrierLoop`: two very low dulled blows, then quiet, 1.6 s a turn; peak 0.75, 2 dB over the first 0.6 at the owner's word); it stops once open, where the
[opened way](#an-opened-way-2026-11-12) takes over, and in menus. A door to click keeps its door sound, a named story barrier
the quest's. The owner's pick, **D** of four synth candidates ("me gustó el último"; a sealed field's hum, iron bars, a stone
slab, a heavy gate), asked as a loop "como lo del sonido del paso abierto": [audition page](https://claude.ai/artifact/Wufj2EggLMhkoAmC7YwcD9).

On the same page the Carver tribe's slaughtered cattle, "Restos" (`Metadata/Chests/CarverTribeCow01-03`), which sounded as a
chest: the owner took the game's own sound for them (`Chests_4_0_Part1_Act3_G3_7_CarverCowChest_Bundle`, from
`sounds/breakables.txt`) over the common body's; they are bodies (kind `corpse`) with `Breakables.BodySound`.

## A door to open (2026-11-14)
A door the player opens (`Metadata/MiscellaneousObjects/Door` and what extends it: `TriggerableBlockage` with `start_blocked`, a
client `Targetable`, `display_text = "ObjectDisplayTextDoor"`; opening it runs `DisableTargetable()`) was listed among the
objects as "Puerta" with no sound, so it was found only when the game's target fell on it ("Puerta, A" eleven times in the
user's 25 minutes of the Lost City, where the way to the Buried Shrines lay behind such doors). Now a shut one sounds where it
stands, like the other objects: the three nearest, each on its side (`ObjectSounds`, group `doors`; the entry keeps the kind
"barrier" for the guide and carries the sound in `ScanEntry.Sound`, `ClosedDoors.Kind`). Its volume and its line in the
glossary are "Puerta por abrir". A barrier that opens on its own keeps [its own sound](#an-opened-way-2026-11-12).

The sound is the user's pick, **F** ("me gustó el f"): nine recordings of the game were put on an
[audition page](https://claude.ai/artifact/Jyzw6oyJDmmMoMLsvdZYJA), each once and repeated as on a walk toward the door, beside
the exit, the opened way, the lever, the chest, the stash, the checkpoint, the quest item, the breakable and the sign. By bank
and sample: A `ChurchDoor` `Arastas_SmallDoorDoorOpen`, B `ChurchDoor` `Environment_Arastas_ChurchDoor_Open_WoodSqueak_01`, C
`ChurchDoor` `…_Open_Mech_01`, D `G1_15_Doors` `MTX_Hideout_VampiricManor_Doors_Squeaks_01`, E `BossArena_Doors`
`Doors_CrowbellArena_WoodImpact2_06`, F `PrecursorDoor` `PrecursorDoor_Mechanic_01` (picked: 0.26 s, 90% of its energy
within 0.16 s), G `VaultDoor` `Open_01`, H `G2_4_2_KethDoor` `Slow_A` (the Lost City's own door opening, 3.5 s of low stone),
I `G1_15_Doors` `…_Doors_MetalRattle_01`. Levelled to RMS 0.10 as on the page. Not heard in a game yet. The sounds step is
version 11, so every install extracts again once.

## League encounters (2026-11-14)
Until now only the Ritual altar sounded near the player: every other league object was listed and named with the kind "encounter",
which `ObjectSounds.SoundFor` had no sound for, so a Breach, a Delirium mirror, an Essence, an Expedition or an Abyss pit stood in
silence. Each mechanic now rings with a recording of its own, the sound the game plays as that encounter starts
(`LeaguePieces.SoundOf`: by the piece, or by the league's folder for an object the table does not hold; `ScanEntry.Sound`; the
group `encounters` keeps its one voice, the nearest). A strongbox rings as itself among the chests. An Expedition marker has no
sound: there are dozens. Cues `league_*` above, levelled to RMS 0.10, cut to 1.5 s; the sounds step is version 13.

Three candidates each stand on an [audition page](https://claude.ai/artifact/EMoXQVZ5zex1Sw4p7L23UJ) (once, and repeated as on a
walk toward it), beside the Ritual altar, the shrine, the chest, the quest item, the door, the exit and the opened way. **The user
listened on 2026-11-14 and picked C for Essence, Delirium, the strongbox and, in a later message, the Azmeri spirit** ("el de la esencia me gustó más el c, el del delirio creo
que también el c está mejor, la caja fuerte creo que el c también es mejor"; "el del espíritu … me gustó el sonido c"); the other four keep candidate A, which the user did not
object to. The candidates not wired, by bank and sample: Breach B
`BreachEncounterPortal` `…Portal_Open_Foley_Hand_01`, C `…Portal_Wide_01`; Delirium A `DeliriumEncounterObject`
`Gameplay_Delirium_EncounterObject_Activate_Stinger_01`, B `Gameplay_Delirium_Gigamirror_Stinger_Activate_01`; Essence A
`Four_EssenceStingers` `Environment_Endgame_EssenceMonoliths_Stinger_Activate_01`, B `EssenceMonoliths`
`…Break_Effects_01`; Expedition B `Four_Expedition` `Expedition_UI_EncounterStartHit_01`, C
`ExplosivesMechanic_Expedition` `PlaceExplosive_01`; Abyss B `AbyssGameplay` `Abyss_Convert`, C `AbyssChasms`
`Environment_Abyss_Well_Loop_01`; spirit A `Four_TormentedSpirits` `TormentedSpirit_Wisp_Vocal_Call_01`, B
`…Wisp_Effect_Death_Rise_01`; Vaal Beacon B `Four_Incursion` `Vaal_Generator_Machine_Start_C_01`, C `UI_IncursionBanner_01`;
strongbox A `Strongboxes` `Gameplay_Endgame_Strongboxes_Stinger_Activate_01`, B `StrongBoxChest` `Strongbox_Chest_01`. Heard in
no game yet.

## Exits' ambient emitters (2026-11-16)
**Removed 2026-11-19** at the owner's word (they broke the immersion): `ExitBeacons`, the recipes and their extractor are
gone from the code; what follows is the record of how they were made.

Every exit is an ambient emitter (`ExitBeacons`, [radar](../radar.md)): per material a few soft bed loops and a pool of short
events played over a bed at uneven gaps. The owner chose, by ear on the audition page ("está bien los sonidos así"), the
22 audition sets, **A and B of each of 11 materials used together**. 219 files, mono 44.1 kHz, every file at RMS 0.05
(peak held under 0.89), written by the `sounds` step (`SoundExtractor`, `ExitSoundExtractor.cs`) into
`sounds/exits/<material>/bed_<Set><n>.wav` (3 s loops, seam baked in) and `event_<Set><n>.wav`. Game audio is never shipped:
each user's install makes them; the launcher's sounds step is at version 14 so it reruns once on every machine.

**Recipes** are data, not game audio, so they are committed: `Poe2Accessibility/catalog/exit-sounds.json` (one line per bed,
event and drop: bank, sample, `start`, `length`, ffmpeg-syntax `filter`; globals for the loop, crossfade, fades, level and peak).
`start` is seconds inside the sample **as the extractor decodes it**: mono, leading silence trimmed (below 0.003, 5 ms
lead-in kept) and capped at 4 s, exactly what `bank-samples` wrote for the audition, with each channel clipped to 16 bits
as that WAV was (a footstep decoded past full scale levels differently otherwise). A `best` event's start was chosen by
loudest window; the file holds the result.

| material | beds (banks) | events |
|---|---|---|
| bridge | A: `MapGothicCity` wind, `MapWoodland` ForestEdge, `P3_4_Ambience` Gust1.1_03, all low-passed (0.9 to 1.2 kHz); B: two rowboat wood creaks (`Debris_G4_11_2`, `Gangplank`) low-passed 2.5 kHz | A: eight `KalguuranShip_Foley` ship creaks; B: `PlayerFootsteps` hollow wood steps and wood creaks |
| stairs | `HO_Manor` ManorHideout, `Subarea_Cavern` BaseLoop_Cave and Cave_Layer_01 | 16 `PlayerFootsteps` stone and tile steps, low-passed 1.8 kHz with an echo (120/240 ms) |
| door | ManorHideout, wind (low-passed 1.2 kHz) | A: `G1_15_Doors` vampiric-manor creaks; B: `BackAlleyHideout` door creaks |
| gate | same two | A: `Gangplank` cell-door bars and `G1_15_Doors` metal rattle; B: `G2_Town` dreadnought metal creaks |
| narrow | wind band-passed 500 to 1400 Hz, `P3_4_Ambience` Gust2.1_02 band-passed at 900 Hz (Q 2) | A: `5_ProcessionBanner` cloth; B: `AkoyaTavakaiBoss` cloth and `GoblinRockPile` rubble scrapes |
| desert | `HO_Desert` VastiriOutskirts_MAIN with `MapDeserted` Base_01 (A) or `Hideout_PlainDesert` (B) | A: nine `MapDeserted` sand scatters; B: nine `P3_4_Ambience` gusts (one, Gust1.1_04, decodes to 5 ms of silence: **left out**, 8 files) |
| forest | `MapWoodland` OldForest, ForestEdge, GrimTangle | leaf rustles, foliage rustles, tree creaks |
| cave | `HO_Limestone` MudBurrow_MAIN, BaseLoop_Cave, Cave_Layer_01 | A: **eight synthesised water drops** (the game has no dripping); B: seven `P3_4_Ambience` rock debris with a 150/320 ms echo, low-passed 2.5 kHz |
| interior | ManorHideout with `MapGothicCity` G1-14_Base (low-passed 1.5 kHz) or wind (600 Hz) | carpet steps and light creaks, low-passed with a 80/160 ms echo |
| water | `MapSandspit` waves and `MapStoneCitadel` PoolLapping_01 | `G4_OceanWaves` small waves; `RopeLadder` splashes and shallow-water steps |
| city | `MapGothicCity` G1-14_Base and wind | `MapStoneCitadel` crumbles (low-passed 1.5 kHz) and wind squalls |

**DSP** (`ExitSoundDsp`, pure, unit-tested; the audition was made with ffmpeg, so each piece follows ffmpeg's definition,
checked against ffmpeg 8.1 itself): RBJ biquad low-pass, high-pass and band-pass (Q 0.707 unless `w` is given; band-pass
peak gain alpha), run from silence over the cut; `aecho in:out:delays:decays` as a feed-forward multi-tap of the *input*
(dry = in x out gain, each tap = input x decay x out gain; the output rings out past the input by the longest delay, and an
echo's event gets a 0.6 s silent pad first); a bed is a 3.25 s cut with its first 0.25 s equal-power crossfaded with the
samples after the 3 s loop; an event is faded in 10 ms and out 120 ms, levelled by the RMS of its unfaded cut (the first
`length` seconds), a bed by its whole loop; a final peak limit 0.89. A **drop** is a sine gliding from `startHz` to `endHz`
with time constant `glideS`, decaying with `decayS`, a 2 ms click of noise, echoes at `echo1S` and `echo2S` (gains 0.45 and 0.2);
its eight parameter sets are in the recipe, the click's noise is seeded by the drop's index.

**Check against the owner's hand-installed play copy** (2026-11-16, 219 of 220 files compared): duration equal to 0.05%,
RMS within 0.02 dB, correlation 0.9993 or better for all but one file (cave drop 4, 0.993, whose click noise differs: Python's
generator is not reproduced). The one not reproduced: the silent desert `event_B4`, dropped on purpose.

## A boss fight's shelter (2026-11-17)

Jamanra, the Abomination's sandstorm puts `perennial_king_sand_storm` on the player inside Asala's barrier too, so the
ground alarm kept sounding there; the user, not told to stay, walked out twice and died. Now, while a fight's shelter is up
(`BossPlacesWatch.RefugeUp`), the ground alarm is quiet (`HazardWatch.Quiet`). The way to the shelter is a pulse from its side, a
struck C major chord (`CueSynth.Refuge`, 0.3 s, peak 0.85), repeated faster as it nears (`BeaconMath.IntervalMs`, never closer
than 400 ms) and silent once the shelter's buff is on the player (`WeakPointGuide`). "A cubierto, quédate hasta el aviso" is said on
arrival; when the shelter has been down for 600 ms (`RefugeEnd`), `boss_refuge_over` plays (read whole up to 2 s,
`GameSounds.LoadOne`) with "Peligro pasado, puedes moverte".

Chosen by ear on [the audition page](https://claude.ai/artifact/J3j1ZeoyZzvNx3dCNhCB5T) over six rounds. These were
rejected: one-shot pulses from Asala's and Jamanra's banks; four of the mod's own synth chimes; loops judged too dark
(holy wall, shrines, Karui whispers); loops judged too high (wisps, crystals); and sacred loops (divinity throne, temple
sun, purity aura). Round five came from a name search of all 197,558 samples (`names.py`-style read of each bank's FSB5
name table, 3 s). The Twilight Order's holy book and beam came close, and their sibling `Descry_LOOP` won. For the end,
the Karui barrier's release won over a shrine stinger, a shrine activation, sand magic and a twilight shrine. The loop went
out in v2026.11.17. Back in the fight, the user found a loop hard to hear under the fight's noise and asked for a synthesized,
intermittent, noticeable sound. Round seven offered five struck synth pulses, tried alone, in series and over Jamanra's
sandstorm loop: a temple bell, a double glass chime, a struck bowl, a bell over a low thump, and the chord, which won.

## The minimap's arrow (2026-11-18, removed the same day)

Removed at the owner's word ([radar](../radar.md#the-minimaps-arrow-tried-and-removed-2026-11-18)); the audition below is kept as the record.

A loop from the mark the minimap's arrow points to ([radar](../radar.md#the-minimaps-arrow-tried-and-removed-2026-11-18)). Chosen by the owner on the
[audition page](https://claude.ai/artifact/G6snzirpgCerhQZMP67xQs) over three rounds: struck chimes (a loop was wanted, "un
brillibrilli"), then high shimmer loops (glitter, chimes, trill, beating tones, fairy dust: "demasiado agudo y brillante… algo
medio, parecido al sonido de los objetos de misión"), then five loops in the register of `Item_Quest` (strongest at 830 and
1040 Hz, bands at 2.5 and 3.6 kHz), where the pick was **A, the halo** ("me gustó el halo"): `CueSynth.Halo`, two pairs of tones
2.5 and 3 Hz apart beating under a 6 Hz tremolo, a faint shimmer at the quest sound's upper bands, 4 s with whole cycles of
every partial, peak 0.35. Turned down in round three: soft bells, a soft trill, a breathing A major chord, a music box.
Not heard in a game yet.
