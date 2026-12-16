# Local computer use for PoE2 (dev only)

Lets an assistant or developer drive the game with a **virtual DualShock 4**, read what the plugin
said, and compare it with a screenshot — the test loop for menus without the user. Adapted from the
D2R mod's tool. Nothing here ships with the plugin; the plugin itself never sends input.

Requirements: Python 3.13, ViGEmBus (installed), `py -m pip install vgamepad` (bundles ViGEmClient.dll).

## Session

```powershell
py -B tools/computer_use/pad.py serve --xbox   # background: plugs one virtual pad in for the session
py -B tools/computer_use/launch.py all         # starts PoE2 via Steam if needed, (re)starts the host
py -B tools/computer_use/desktop.py list       # game PID
py -B tools/computer_use/desktop.py --pid N focus
py -B tools/computer_use/desktop.py --pid N --wait 0.8 pad dpad-down    # press, wait, print new plugin log lines
py -B tools/computer_use/desktop.py --pid N --wait 1 stick left right
py -B tools/computer_use/desktop.py --pid N capture                     # half-size PNG (--scale 1|2|4)
py -B tools/computer_use/pad.py quit
```

Couch co-op: `pad.py serve --xbox --second` plugs a second pad on its own pipe; `desktop.py --second …` drives it and
`pad.py quit --second` unplugs it (in a co-op game that disconnects both players). Joining is at character selection
([local co-op](../../docs/research/local-coop.md)).

Plugin rebuild loop: `launch.py stop` → `dotnet build Poe2Accessibility -c Release` → `launch.py host`
(the mod locks the plugin DLL; `launch.py` drives the development `Poe2Access.exe` in `host/Poe2Access/bin/Release/net10.0-windows/win-x64`:
`restart` starts it detached and returns once the plugin attached, `stop` runs `Poe2Access.exe stop`; it runs unelevated — it
only needs read access).

Dev commands for a patch day: `layout`, `structs` (the host's struct sweep), `sounds` (what played since last asked and the
output peak: the only proof of audio). A panel opened by the radial: `chord share right up|up-right|right|down-right|down|down-left|left|up-left --seconds 0.8 --select`
= inventory, cosmetics, skills, not available, bind screen, character, passives, quests. RT fires a crossbow's loaded ammo (X, Y… only load it).

Except for `list` and `capture`, each action reports every `Speech ` line written during the step plus the last
60 log lines for context (including `Focus ->` and `Screen <change>`), in order. Check the full plugin log for
earlier context or speech between steps. Review `interrupts`, `queued`, `after …` and `stopped, said again`
as announcements. `waits`, `held back`, `skipped`, `not said` and a plain `stopped` describe queue state only.

Research commands go through
`Plugins/Poe2Accessibility/debug/command.txt` (`dump`, `dump visible`, `hints`, `status`, `repeat`;
ResearchMode only) so no key press knocks the game out of controller mode. `dump` and `dump visible` announce themselves
aloud ("Volcando el árbol de la interfaz"), over whatever a listening player was hearing: while someone else plays, read
`focus-research.log` (each focus with its ancestors and nearby subtree) and the screenshots instead.

`fight_trace.py` records each monster's action, clip and place and the player's life and place (read-only, JSON lines);
`dodge_audit.py` sets it against the plugin log's `Dodge warning` lines (VerboseLogging) and prints the dodge warning's recall,
false warnings and timing ([dodge timing](../../docs/research/dodge-timing.md#live-protocol)).

`peek.py` reads game memory (read-only) for offset research: `ptr`, `wstr`, `hex`, `find` on chains
like `31A928F1010+988`.

`stat_lists.py` (read-only) finds the game's stat lists, sorted (key, value) pairs keyed as in `catalog/game-ids.txt`.
`pairs` lists every list holding the pairs given, `pointers` every place holding an address and `component` the pointers of a
Stats component that lead to a list starting with the level (docs/research/game-data-sources.md, "1.0 stats and the character panel").

## Controls

`pad NAME`: cross, circle, square, triangle, l1, r1, l2, r2, l3, r3, options, share, ps, touchpad,
dpad-up/down/left/right (hold `--seconds`, ≤ 2 s). `stick left|right up|down|left|right`.
`combo HELD PRESSED [--seconds S]` holds one control and presses another meanwhile (`combo l2 cross --seconds 1.8`
starts the game in town from character selection: the game wants A held; a character away from town gets a
confirmation whose Cancel is focused).
`burst NAME NAME… [--gap S]` presses controls back to back, for what must hold when the player is fast (`burst triangle
dpad-down triangle` drops two items within half a second: one `Item moves:` batch, "Tirado: … . Tirado: …").
`chord BUTTON|l2|r2 left|right DIRECTION [--seconds S] [--flicks N --gap S] [--select]` holds a button or trigger and pushes a stick meanwhile (`chord l2 right up --flicks 2` answers the mod tutorial's question); `--select`
lets go of the button while the stick still points, which opens what the radial menu points at
(`chord share right up-right --seconds 0.8 --select` opens Cosmetics). Changing `pad.py` needs `pad.py quit` and a
new `serve`, which disconnects the game to the login screen.
`type TEXT` types into a focused field (only the length is logged — safe for passwords).
`key`, `click`, `move`, `scroll` exist but a key press switches the game to keyboard mode.

## Pitfalls seen

- Every action requires the game in the foreground; `focus` taps Alt first so Windows allows the switch.
  If the user touches another window, actions stop with "lost focus" (nothing is sent).
- While the virtual pad is plugged in it is player 1 and the user's own controller gets no response: run
  `pad.py quit` before handing the game back (2026-10-23).
- The game shows Xbox glyphs for the virtual DS4 and a "P2 Connect a Controller" prompt while two pads
  are connected (the plugin filters it).
- Text entry: Triangle/Cross opens the field; type; Enter submits (character creation submitted with Enter).
- Character selection shows "J2 Presiona A para unirte" and ignores A (Client.txt: "Trying to show popup without a
  valid player index"). With the Xbox pad (`serve --xbox`) plugged in before the game starts, Enter on the keyboard
  starts the game and the pad drives it; the virtual DS4 never got past that screen (2026-10-24). Entering with the
  mouse binds the keyboard instead, and the input method can only change out of the game.
- **The start that works** (2026-11-05): `pad.py serve --xbox` running before the game starts, then at login one `pad cross`
  (it says "Método de entrada configurado para Control/Mando" and does not log in) and `key enter`: the last character
  enters and the pad is player 1, stick and menus. Enter alone gives a keyboard HUD the pad cannot reach, where a click on
  the ground does not walk either; a pad press at selection after Enter joins as J2 ("Modo cooperativo local activado",
  B leaves it). `stick left vec:X,Y --seconds S` walks in any screen direction, up to 2 s a call.
- With the DualSense paired, that `pad cross` logs in straight away (2026-11-05): then one `key enter` at selection and no pad
  input until the area has loaded, or the pad joins as J2. Check it walks: an unchanged `cell=` in the `beacon` command means it does not.
- A second `key enter` at character selection also entered the game, but then A at the Transportador only cast a skill and
  no map opened (2026-11-05): after the login, check the pad before relying on it.
- A start from Steam with a newer release waits on two launcher dialogs (install it, then "updated"): `Get-Process Poe2Access` shows a window title while one is open, and the log stops at "Installed …, latest …".
- Create Character and the characters want A held (`pad cross --seconds 1.6`); a short press does nothing.
- LB at login opens the patch notes in the browser as a child of the game: after the game closes Steam still says "App
  Running" and a new launch fails (AppError_16 in `logs/console_log.txt`) until that browser closes (2026-11-06).
- The account window (a Steam account with no Path of Exile account, after the terms): LB creates the account, from the
  name box too, even with the name of an existing account (2026-12-11: it created one). Never press LB or Enter there
  on a typed name; B closes the window, A on the link view is only Finished.
- Exit at login quits at once. Never test names that could be free: Enter or A on Continue creates the character; an
  existing one ("yarkey") tests the whole refusal safely.
- Never stand still among monsters reading logs: on 2026-11-06 a level 19 Mercenary died in a level 6 area that way.
- Scripted walking on the live servers: packs kill a character that only walks, and one session ended in "Abnormal
  disconnect" 40 s after a death with no reason given (Client.txt, 2026-11-05). Cause unknown; keep it short.
- The pad server died twice on 2026-11-08 when a client was killed while its input played: the reply hit a closed pipe
  (BrokenPipeError) and the game showed "Conecta un mando o presiona A…". Fixed in `serve` (a vanished client is ignored); a
  new `pad.py serve --xbox` and one `pad cross` resume play if it ever happens again.
- ffmpeg's `gdigrab` records the DX12 game window black; `-f lavfi -i ddagrab=output_idx=0` (Desktop Duplication) works.
- Steam's launch options start the `dist` host: `dist/Poe2Access/Poe2Access.exe stop`, then `launch.py host`, to test the build output.
  A game started by `launch.py game` starts it too, beside the development host (two mods reading and speaking, seen
  2026-11-10): end the `Poe2Access.exe` whose path is under `dist\` as soon as the game window shows.
- The play copy's update prompt (a Yes/No box titled "Poe2Access" from `dist\Poe2Access`) holds the game's start until answered: the
  box's "No" button answers it through UI Automation (`InvokePattern`), without a key press. `Poe2Access.exe stop` stops every running
  copy, the development host too: run `launch.py host` after it (2026-11-13). `decline_update.ps1` does it in one step: start the
  game (`cmd /c start "" "steam://rungameid/2694490"`), run the script (it reads the box's text, presses "No" on that question
  only and prints `declined`), wait for the game window, then `launch.py host` (2026-11-28).
- Walking by the entities dump (`entities` in `debug/command.txt`: the player's cell on the first line, each thing with its
  dx, dy): the camera is turned an eighth, so `stick left up` walks +x +y, `down` -x -y, `left` -x +y, `right` +x -y, about
  25 cells a second on each axis; a wall slides the character along it, so read the place again after each leg of a second
  or so (2026-11-28).
- A facing the wrong way talks to the wrong thing: at the hideout's waypoint A opened Farrow's shop twice, the merchant
  standing just beyond it. Press A only after the log says `moved: Transportador, A`, and stand so the thing wanted is the
  one ahead (2026-11-28).
- The teleport map: D-pad up from the places reaches the act tabs, left and right walk them, A shows that act with the cursor
  on its town. Its Y changes with where the character has been ("Regresar a Villafrey", else "Viajar al pueblo": the town of
  the act last visited, not the refuge); holding Y goes to the hideout. **El refugio del zigurat is no place of that map**: the
  way back is Marca del rey (Act 4's town), El encapuchado, "Viajar a Oriath" (four lines to continue, then a 40 s video the
  mod narrates). A test that leaves the refuge owes that trip, so the character is left where it was found (2026-11-28).
- A town refuses drops. A place that takes them: Villafrey's waypoint (Act 1, monsters of level 11; the nearest enemy stood
  148 cells away that day, and an instance is made anew each time). Note the bag first (`inventories`), pick each thing up
  again ("Recogido: …") and put it back in its cell: the bag was compared line by line afterwards (2026-11-28).
- Stick pushes with a panel open can walk the character (yarkey went from the waypoint to the well during a sweep of
  panels, 2026-11-10): check where it stands before relying on its place.
- The client's language: Options, Game, Language, then X to save and a restart (`language=` under `[LANGUAGE]` of
  `poe2_production_Config.ini`); the mod follows it.
- A second dump in the same second overwrites the first (`dump visible` lost to a full dump once): copy it at once.
- Git Bash turns `type "/played"` into `C:/Program Files/Git/played` (MSYS path conversion), and Enter sends that to the
  channel: set `MSYS_NO_PATHCONV=1` before typing a chat command (2026-12-04).
- `--wait` accepts at most 5 seconds: a larger value fails before sending anything (filtered output hides the error).
- A on the tab of the act the map already shows does nothing: the cursor stays where it was. The map opens on the act the
  character is in, and from El refugio del zigurat on the Interlude. A character entering the game stands on its town's
  waypoint, so A opens the map at once (2026-11-28).
- Another character for a check: at selection `key up` / `key down` moves (the mod reads "hairin, Nivel 4 Cazadora, …, 2 de
  6"), `key enter` enters and the pad still drives. kehgan (Monk, level 65 on 2026-11-30) is the only character with the Atlas:
  endgame checks use it, and the owner's Waystones are not spent unless nothing else answers (the owner, 2026-11-30). Afterwards the game menu's "Selección de personajes" (7 of 8, confirm
  with A), `key down` to the owner's character and `key enter`, so the one the owner plays is the last one played; then
  quit as always. hairin (Act 1, a quest that marks a place on the map) and malgdhler (Act 2) are the owner's: read only
  (2026-11-28).
- A half-size capture misleads on small icons: a glowing pillar beside a pin (a Molten Shrine) read as an orange
  exclamation mark, the shape of a quest mark. Capture with `--scale 1` and crop the place before calling an icon anything
  (2026-11-28).
- The game menu's "Salir de Path of Exile" asks to confirm (Confirmar focused): A twice (2026-11-27).
- Escape on the login screen quits the game; the host closes with it, so start both again with
  `launch.py all`.
- Stopping the pad server unplugs the virtual pad: in game that is a disconnect ("tu dispositivo de control se ha
  desconectado") back to the login screen.
- A fresh first start (no `poe2_production_Config.ini`) is tested by moving that file aside with the game closed and
  putting it back afterwards; Steam logs in without a form, the game starts in English and for the keyboard and mouse.
  An account that agreed to the terms before sees neither the terms window nor the account window
  ([a first start](../../docs/research/ui-layers.md#a-first-start-of-the-game-055g-2026-11-14)).
- **tutoBrujapfcw** (Witch, level 1, created 2026-11-30, league as the default of Create Character): the character for testing the mod's
  tutorial from step 1. Left in The Riverbank's start room, nothing advanced (do not pass TutorialBlocker1, do not talk to the
  wounded man, do not open the chests). Creation: at selection `key up` x3 to "Crear personaje", `key enter`, `stick left right
  --seconds 0.15` per class until "Bruja, 4 de 6", `pad cross --seconds 1.6`, `pad cross`, `type NAME`, `key enter` (it creates
  and enters; a cutscene prompt appears and the area loads by itself). The objective box appears ~90 s after entering. Evidence of
  its start: `docs/research/evidence/tutorial-start-2026-11-30/`.
