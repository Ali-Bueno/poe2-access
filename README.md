# Path of Exile 2 Access

An unofficial accessibility mod that makes Path of Exile 2 playable for blind players. It reads the game aloud
through your screen reader and adds audio cues for what a sighted player sees on screen. It never presses a key,
moves the character or plays for you: every action is your own.

## Download

**[Download the latest version (Poe2Access.zip)](https://github.com/Ali-Bueno/poe2-access/releases/latest/download/Poe2Access.zip)**,
or the smaller [Poe2Access.7z](https://github.com/Ali-Bueno/poe2-access/releases/latest/download/Poe2Access.7z)
(Windows 11 opens it; Windows 10 needs 7-Zip or WinRAR). These links always point to the newest version. Older
versions and their changes: [Releases](https://github.com/Ali-Bueno/poe2-access/releases).

## Warning

This is a test version and it can fail. It is not made or approved by Grinding Gear Games. It reads the game's
memory, read-only, from its own single program, `Poe2Access.exe` (its memory reading is built on
[GameHelper2](https://github.com/Gordin/GameHelper2)'s code): it never writes to the game, injects code or touches
network traffic. Use it at your own risk.

## Requirements

- Windows 10 or 11, 64-bit.
- Path of Exile 2 on Steam (the international or the Taiwanese edition), or the Korean client (Kakao Games).
- A screen reader. NVDA is recommended; without one, the Windows voice is used.
- An Xbox or PlayStation controller: the mod is built for playing with a controller. You can also play with the keyboard,
  as a virtual Xbox 360 controller (on by default on Windows, Ctrl+Shift+Delete to toggle. The launcher offers the free
  [ViGEmBus](https://github.com/nefarius/ViGEmBus) driver): [the keys](docs/controls.md#keyboard).

Nothing else needs installing: everything is inside the folder.

Linux and Steam Deck (Proton): unzip the mod in your home folder and run `sh install-linux.sh` in it (with Steam
closed). It checks speech (Speech Dispatcher, or Orca) and sets the game's launch option to
`sh "<mod folder>/poe2access-proton.sh" %command%`; then the mod starts with the game from Steam's Play button, speaks
through Speech Dispatcher or Orca, and asks its questions in zenity windows that Orca reads. `sh poe2access-stop.sh`
stops it. Speech, memory reading and dialogs are checked under Proton; a full game session is still to be tried. The
details are in [docs/proton.md](docs/proton.md).

## Getting started

1. Unzip the folder anywhere. If Windows says it protected your PC when you open the mod, choose "More info", then
   "Run anyway" (or, before unzipping, open the downloaded file's Properties, tick "Unblock" and accept).
2. Start Steam. With the Korean client, `Poe2Access.exe` asks you instead to start the game from the Kakao Games
   website (it needs your login there), then press OK; and it asks to run as administrator (the Windows prompt): the
   Korean client lets only an administrator read it. With both clients installed, it starts the Steam one; to play the
   Korean one, start it first.
   If Steam (or the game) runs as administrator, the game runs as administrator too, and `Poe2Access.exe` asks to run
   as administrator as well (the Windows prompt), since only an administrator can read it; accept it, or run Steam
   without administrator rights.
3. Run `Poe2Access.exe`. It starts the game if it is not running, then the mod. The first time, and after each game
   update, it prepares the sounds and data from your own installation, and says so ("Updating the game data after
   the patch", then "Game data ready"): about a minute the first time, less after a game update. A new
   version of the mod keeps them (it redoes only what it changed, in seconds) when it updates itself or is unzipped over
   the old folder; a new, empty folder prepares them again.
4. You hear that the mod is ready, then that the game was detected.
5. At the game's title screen, press a button on the **controller**, not the mouse or keyboard: the game picks the
   control method then.

To start the game and the mod with Steam's Play button, open the game's Properties in Steam and, under General,
write this in Launch Options, with the path of your own copy:

```
"C:\Games\Poe2Access\Poe2Access.exe" %command%
```

In File Explorer, Ctrl+Shift+C on `Poe2Access.exe` copies its path with the quotes. Running `Poe2Access.exe` yourself
keeps working as before.

The Taiwanese edition (流亡黯道2, its own Steam page): put that launch option on it, or start the game first and then
`Poe2Access.exe`; on its own, `Poe2Access.exe` opens the international edition.

From then on `Poe2Access.exe` looks for a newer version when it starts and asks before installing it, keeping your
settings (the setting "Check for updates at start" turns the question off; `Poe2Access.exe update` looks now).
The mod closes with the game; `Stop the mod.bat` stops it too. It speaks the language the game is set to (all ten
of the game's languages). The full instructions are in `README.txt`, inside the download.

## What it makes accessible

- **Menus and screens:** menus, the inventory, item tooltips (including holding L3 next to an item on the ground when enabled in Items settings), skill gems, the passive tree with a finder for keystones and notables, the world map (connected areas, quest markers, waypoints and pending encounters), quests and their
  rewards, NPC dialogue (with the game in English, whose dialogue is voiced, only who speaks each line), chat and the mod's own settings. The game has no subtitles for its cinematics: in Spanish the
  narration between acts is spoken sentence by sentence as it is voiced.
- **Finding your way:** a radar for walls, open floor and exits; a scanner for the quest, exits, places, waypoints,
  characters, enemies, items and chests; and a guide ping that leads you along a free path and tells you the turns.
- **Combat:** positional sounds for enemies; a warning when a rare monster or a boss attacks you, timed by the
  attack's own animation and only when it is aimed at you, within reach and on screen; the boss's life and weak
  point; life, mana, flasks and status effects; skills ready again after a cooldown of 6 seconds or more (a setting); your class's resources
  (charges, Heat and the like); and a sound for enemy states that skills pay off on (primed for stun, heavy stunned,
  frozen, electrocuted, pinned, armour broken, dazed, parried, culling strike).
- **Harmful ground and traps:** an alarm while you stand in harmful ground, sounding from the side of the nearest safe
  ground (higher ahead, lower behind); stepping in is said with the way out (out of a quicksand pit, rumbling spikes or a flame turret's jets, or back the way
  you came out of a map's burning ground); two metal ticks from a trap or pit you are about to walk into; a map's
  harmful-ground modifiers are said first.
- **Boss fights:** what a boss is doing that you cannot see: when it vanishes and comes back, hides until you find it
  (a heartbeat leads to it), walls you in (the heartbeat leads to the way out, or to a wall to break), turns invulnerable,
  changes phase or enrages, and the way out of its danger areas as it winds up ("Out!", "To the centre!",
  "Behind it!", "Move!", or a stick direction). The bosses and their mechanics come from the game's own files, so new
  bosses are covered without a mod update.
- **Trials and league encounters:** the Trial of the Sekhemas (honour, sacred water, afflictions, the map of rooms, the
  Death Crystals) and the Trial of Chaos (what each round asks next, hazards, Ruin); and the league mechanics, each with a
  sound of its own and its progress said: Ritual, Breach, Delirium and the Simulacrum, Expedition (the markers, what a
  charge would uncover and what the charges placed already reach, the detonator, Verisium Remnants), Essence (the monster
  held in the crystal stays silent until you break it, and each crack is said), the Abyss (its open fissures and its pit),
  Azmeri spirits, strongboxes, shrines (named before you take them), rogue exiles and Vaal Beacons. Built from the game's own files; much of it has not been played yet, so tell us what
  you hear.
- **Game updates:** after a game patch the mod finds its way into the game's memory again by itself and rebuilds its
  data from your installation; anything it cannot find is said once, with what stops working.
- **Item sounds:** the game's own sounds by default, or the Diablo IV set of the Diablo II Resurrected mod (the
  Sound menu's "Item sound set").
- **Windows audio:** if you switch playback devices or change spatial sound, the mod reconnects its cues
  automatically. You may hear a short pause while Windows switches outputs.
- **A tutorial for new characters:** woven into the game's own in the first area: after each objective, how to do it by
  ear, with the sound to listen for, said only when all is calm; a dodge practice and a radar practice in the mod's menu.
- **Path of Building:** your character's numbers (damage, life, defences, resistances, the biggest hits you survive),
  and what wearing an item or taking or refunding a passive would change, worked out by Path of Building (a free
  program made by players; the mod offers to download it).
- **Local co-op:** two controllers on one PC, with speech for either player or both.

See the [controls guide](docs/controls.md) for all gestures, including [shopping in camp](docs/controls.md#dialogue).
To [listen to each sound](docs/controls.md#listening-to-sounds-and-adjusting-volumes), hold L3 for a second and a
half, release it and use the right stick to open **Sound → Sound glossary**. Choose a group, then flick left or
right on a sound to hear it.

## Reporting a problem

Send these two files, with what you were doing and at what time:

- `app\Poe2Access.log`
- `app\Plugins\Poe2Accessibility\logs\accessibility.log`

## Credits

- [GameHelper2](https://github.com/Gordin/GameHelper2) (GPLv3): the mod's host (`host/`) is built on its memory-reading
  code, with changes that find its offsets again after a game patch.
- [PRISM](https://github.com/ethindp/prism), the screen reader output.
- [Hunter Jozwiak](https://github.com/hjozwiak), contributor: the corpses for Bind Spectre
  ([#8](https://github.com/Ali-Bueno/poe2-access/pull/8)), the left trigger as the mod button in hideouts ([#10](https://github.com/Ali-Bueno/poe2-access/pull/10)),
  strongbox currency on the gamepad ([#11](https://github.com/Ali-Bueno/poe2-access/pull/11)), Atlas navigator and skill-tree finders ([#13](https://github.com/Ali-Bueno/poe2-access/pull/13)), and bug reports
  ([#7](https://github.com/Ali-Bueno/poe2-access/issues/7), [#9](https://github.com/Ali-Bueno/poe2-access/issues/9)).
- [Hadi Rezaei](https://github.com/oasis1701), contributor: Inspect Mode navigation and affix reading
  ([#12](https://github.com/Ali-Bueno/poe2-access/pull/12), [#30](https://github.com/Ali-Bueno/poe2-access/pull/30)), world map quest markers, pin states, connected areas and code-read pins
  ([#17](https://github.com/Ali-Bueno/poe2-access/pull/17), [#25](https://github.com/Ali-Bueno/poe2-access/pull/25), [#26](https://github.com/Ali-Bueno/poe2-access/pull/26), [#27](https://github.com/Ali-Bueno/poe2-access/pull/27), [#28](https://github.com/Ali-Bueno/poe2-access/pull/28), [#29](https://github.com/Ali-Bueno/poe2-access/pull/29), [#43](https://github.com/Ali-Bueno/poe2-access/pull/43), [#44](https://github.com/Ali-Bueno/poe2-access/pull/44), [#47](https://github.com/Ali-Bueno/poe2-access/pull/47)),
  vendor search highlights and counts ([#31](https://github.com/Ali-Bueno/poe2-access/pull/31), [#32](https://github.com/Ali-Bueno/poe2-access/pull/32)),
  ground item filter awareness and L3-hold tooltips ([#18](https://github.com/Ali-Bueno/poe2-access/pull/18), [#46](https://github.com/Ali-Bueno/poe2-access/pull/46)),
  exploration guidance and quest routes ([#14](https://github.com/Ali-Bueno/poe2-access/pull/14), [#21](https://github.com/Ali-Bueno/poe2-access/pull/21), [#22](https://github.com/Ali-Bueno/poe2-access/pull/22), [#23](https://github.com/Ali-Bueno/poe2-access/pull/23), [#24](https://github.com/Ali-Bueno/poe2-access/pull/24), [#42](https://github.com/Ali-Bueno/poe2-access/pull/42)),
  and gem engraving and character stats ([#15](https://github.com/Ali-Bueno/poe2-access/pull/15), [#36](https://github.com/Ali-Bueno/poe2-access/pull/36), [#37](https://github.com/Ali-Bueno/poe2-access/pull/37), [#38](https://github.com/Ali-Bueno/poe2-access/pull/38), [#40](https://github.com/Ali-Bueno/poe2-access/pull/40)).
- [Random4358](https://github.com/Random4358), contributor: Path of Building character calculations
  ([#41](https://github.com/Ali-Bueno/poe2-access/pull/41)), enemy ailment and Cyclone ground pickup sounds
  ([#33](https://github.com/Ali-Bueno/poe2-access/pull/33), [#35](https://github.com/Ali-Bueno/poe2-access/pull/35)),
  Crowbell chase hints ([#34](https://github.com/Ali-Bueno/poe2-access/pull/34)), and weapon-set unmet passive explanations
  ([#39](https://github.com/Ali-Bueno/poe2-access/pull/39)).
- [gvendony](https://github.com/gvendony), contributor: optional keyboard pad as a virtual Xbox 360 controller
  ([#45](https://github.com/Ali-Bueno/poe2-access/pull/45)).
- [dnz3d4c](https://github.com/dnz3d4c), contributor: the Korean (Kakao Games) client ([#1](https://github.com/Ali-Bueno/poe2-access/pull/1)), Korean wording
  ([#2](https://github.com/Ali-Bueno/poe2-access/pull/2)), no repeated chat history ([#3](https://github.com/Ali-Bueno/poe2-access/pull/3))
  and no flask said as equipped when drunk ([#4](https://github.com/Ali-Bueno/poe2-access/pull/4)).
- [borys22blinddev](https://github.com/borys22blinddev), contributor: Linux and Steam Deck ([#5](https://github.com/Ali-Bueno/poe2-access/pull/5))
  and stopping the speech with Ctrl ([#6](https://github.com/Ali-Bueno/poe2-access/pull/6)).

## ❤️ Support this project

I'm a blind developer from Brazil. I build these accessibility mods so that blind players can enjoy games that were never designed for us. Every mod takes many hours of reverse engineering, testing, and fixing things after each game update.

If this mod is useful to you, you can support my work with a one-time tip on Ko-fi. There's no subscription and no obligation; any amount helps me keep the mods updated and make new ones.

**[Support me on Ko-fi](https://ko-fi.com/alibueno)**

- **Español:** si este mod te resulta útil, puedes apoyarme con una donación única en [Ko-fi](https://ko-fi.com/alibueno), sin suscripción.
- **Português:** se este mod é útil para você, pode me apoiar com uma doação única no [Ko-fi](https://ko-fi.com/alibueno), sem assinatura.

## For developers

- Build and check: `pwsh tools/build.ps1` builds the executable, the plugin (deployed into the executable's build folder,
  `host/Poe2Access/bin/Release/net10.0-windows/win-x64`) and the tests, then runs the tests and the phrases check
  (`-SkipTests`, `-Configuration Debug`). `dotnet build` at the root builds the same, without the checks. Run with
  `Poe2Access.exe` from that folder (`tools/README.md`).
- Test package: `pwsh tools/package/New-TestPackage.ps1`. Release (builds, checks and packages it, then makes it the latest
  download): `pwsh tools/package/Publish-Release.ps1`, first with `-DryRun`.
- Where the project stands and what was learned about the game: [STATUS.md](STATUS.md). The accessibility playbook
  and engineering rules this mod follows: [CLAUDE.md](CLAUDE.md), [PRINCIPLES.md](PRINCIPLES.md) and
  [reference/](reference/README.md).
