PATH OF EXILE 2 ACCESS - TEST VERSION

A test mod that makes Path of Exile 2 playable without seeing the screen. It reads the menus, the inventory, the dialogue and what happens in the game through your screen reader, and adds sounds to find your way: a wall radar, enemies, items, exits and a guide toward whatever you choose.

WARNING
This is an unofficial tool. It reads the game's memory, but it never changes it or presses anything for you. Grinding Gear Games has not approved it: use it at your own risk. It is a test version and it can fail.

WHAT YOU NEED
- Windows 10 or 11, 64-bit.
- Path of Exile 2 on Steam (the international or the Taiwanese edition), or the Korean client (Kakao Games). The mod adapts by itself to most game updates. If an update changes something it cannot find, it tells you when it starts ("Compatibility warning: cannot find..."). If that happens, wait for a new version of the mod.
- A screen reader. NVDA is recommended. Without one, the Windows voice is used.
- An Xbox or PlayStation controller. The mod is built for playing with a controller. You can also play with the keyboard as a virtual Xbox 360 controller (on by default on Windows, Ctrl+Shift+Delete to toggle. The launcher offers the free ViGEmBus driver if missing. See Controls.md).
Nothing else needs installing: everything is inside this folder. Poe2Access.exe starts the mod; everything else is in the "app" folder and does not need touching.
Linux and Steam Deck (Proton): unzip this folder in your home folder, open a terminal in it and run: sh install-linux.sh   It finds the game, checks speech (Speech Dispatcher, or Orca) and sets the game's launch option in Steam to: sh "<this folder>/poe2access-proton.sh" %command%   (close Steam first, or it tells you how to set it by hand). Then start the game with Play: the mod starts with it. Questions and errors open in zenity windows, which Orca reads. To stop the mod: sh poe2access-stop.sh. To start it again with the game open: sh poe2access-restart.sh (it keeps running in that terminal until the mod is stopped, so leave the terminal open). What the launch did is in app/proton-launch.log. Still being tested. Details: https://github.com/Ali-Bueno/poe2-access/blob/main/docs/proton.md
The mod speaks the language the game is set to (all ten of the game's languages).

GETTING STARTED
1. Unzip the folder anywhere.
   If Windows says "Windows protected your PC" when you open the mod, choose "More info", then "Run anyway". To avoid it, before unzipping, open the Properties of the downloaded file (.zip or .7z), tick "Unblock" and accept.
2. Start Steam.
   With the Korean client (Kakao Games), Poe2Access.exe asks you instead to start the game from the Kakao Games website, because the game needs your login there; start it, then press OK. It also asks to run as administrator (the Windows prompt); accept it: the Korean client lets only an administrator read it, and stopping the mod asks the same. With both clients installed, Poe2Access.exe starts the Steam one; to play the Korean one, start it first, then run Poe2Access.exe. With the Taiwanese edition (its own Steam page), start the game first, then run Poe2Access.exe, or put the Steam launch option below on that edition: on its own, Poe2Access.exe opens the international edition. The mod speaks Traditional Chinese there, the language that edition starts in.
   If Steam (or the game) runs as administrator, the game runs as administrator too, and Poe2Access.exe asks to run as administrator as well (the Windows prompt), since only an administrator can read it; accept it, or run Steam without administrator rights.
3. Double-click Poe2Access.exe. It starts the game if it was not running, then the mod. The first time, and after each game update, it prepares the sounds and data from your own installation. You hear "Preparing the game data for the first time" when it starts (after a game update, "Updating the game data after the patch") and "Game data ready" when it ends: about a minute the first time, less after a game update; wait. New versions of the mod keep what was prepared (they redo only what they changed, in seconds) when they update themselves or are unzipped over the old folder; a new, empty folder prepares everything again.
   To start from Steam's Play button instead: in Steam, open the Properties of Path of Exile 2 and, under General, write in Launch Options the full path of Poe2Access.exe in quotes, a space and %command%, for example:
   "C:\Games\Poe2Access\Poe2Access.exe" %command%
   In File Explorer, select Poe2Access.exe and press Ctrl+Shift+C to copy its path with the quotes. Double-clicking Poe2Access.exe keeps working as well.
4. You will hear "Path of Exile 2 accessibility ready" and, when the mod connects to the game, "Game detected" with the screen you are on.
5. At the game's title screen, press a button on the CONTROLLER, not the mouse or keyboard. The game picks the control method at that moment, and if you go in with the mouse, it ignores the controller until you return to the main menu.

BASIC CONTROLS
The mod button is L3, the left stick click.
- In menus: tap L3 for the next line of what has focus, double-tap for the previous one, and hold it to read the whole description.
- While playing: tap L3 to hear where the scanner's choice is. Double-tap for life, mana, status effects, the boss's life, your level, the area level (its monsters' level), your gold and how much you have explored. Entering an area says its level: "Area: Clearfell, level 2". In the scanner, other players carry their level. Hold it to read the screen and the skill bar (or a ground item's tooltip when standing beside one, if enabled in the Items settings).
- Scanner: hold L3 and move the right stick. Up and down change the category (quest, exits, places such as bridges, stairs or carts, unexplored areas, waypoints and checkpoints, characters, enemies, items, chests...). Left and right go through it, from nearest to farthest.
- Guide: hold L3 and click the right stick. A ping leads you toward the chosen thing along a free path and tells you the turns. Do it again to turn it off.
- Mod settings: hold L3 for a second and a half. There you find the help, every setting and a glossary where you can listen to each sound.
- When you die, Y shows or hides the death screen. A revives you at the checkpoint.
- Local co-op (two controllers on the same PC): at the end of the mod's settings, "Local co-op: read for player 1" (on) and "read for player 2" (off) choose who the mod reads for: one, the other or both. With both, the mod reads the menus and commands of whoever pressed last, each player hears their own life, level and status effects with their name first, and player 2 has their own radar with sounds of its own: plucked strings for walls, obstacles and exits, and a whistle for the free path. If a player goes down, the other revives them by holding A next to their body; the mod says who went down.
You will find every control in "Controls.md".
If you use Steam's desktop controller layout, the DualSense turns into a mouse and keyboard while the game is in the background, and a drifting stick or the touchpad can disturb your screen reader in other windows; turn that layout off in Steam for Path of Exile 2.

TO CLOSE IT
The mod closes by itself when you quit the game. You can also use "Stop the mod.bat".

UPDATES
When it starts, Poe2Access.exe looks for a newer version and asks before installing it. Answer Yes and wait about a minute in silence: a message says when it is done, and the mod starts. Your settings are kept. To update by hand, extract the new zip over the old folder and replace the files: the package holds no settings file, so yours stay (they live in app\Plugins\Poe2Accessibility\config). To stop the question, turn off "Check for updates at start" at the end of the mod's settings; to look for one yourself, run "Poe2Access.exe update" (for example from a shortcut).

IF SOMETHING FAILS
Send these two files to whoever gave you the mod:
- app\Poe2Access.log
- app\Plugins\Poe2Accessibility\logs\accessibility.log
If you can, also say what you were doing and at what time.
Newest version and source code: https://github.com/Ali-Bueno/poe2-access

CREDITS
- GameHelper2 (GPLv3 license), whose memory-reading code the mod's host is built on: https://github.com/Gordin/GameHelper2
- PRISM 0.18.3 (MPL-2.0 license), for the screen reader output: https://github.com/ethindp/prism (its licenses are in app\Plugins\Poe2Accessibility\licenses\prism)
- Hunter Jozwiak, contributor: the corpses for Bind Spectre, the left trigger as the mod button in hideouts, strongbox currency on the gamepad, Atlas navigator and skill-tree finders, and bug reports: https://github.com/hjozwiak
- Hadi Rezaei (oasis1701), contributor: Inspect Mode navigation and affix reading, world map quest markers, pin states and connected areas, vendor search highlights, ground item filter awareness and L3-hold tooltips, exploration guidance and quest routes: https://github.com/oasis1701
- Random4358, contributor: Path of Building character calculations, enemy ailment and Cyclone ground pickup sounds, Crowbell chase hints, and weapon-set unmet passive explanations: https://github.com/Random4358
- gvendony, contributor: optional keyboard pad as a virtual Xbox 360 controller: https://github.com/gvendony
- dnz3d4c, contributor: the Korean (Kakao Games) client, Korean wording, no repeated chat history and no flask said as equipped when drunk: https://github.com/dnz3d4c
- borys22blinddev, contributor: Linux and Steam Deck, and stopping the speech with Ctrl: https://github.com/borys22blinddev
