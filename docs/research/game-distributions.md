# Distributions of the game and their config files

Why: a player on the Taiwanese client (Steam, Traditional Chinese by default, published by Hotcool) heard the mod in
English on 2026-12-13. The mod read the language only from `poe2_production_Config.ini`, which that client does not write.

## What the exe does (MEASURED, build 27312575; the strings are also in 27351993)

The exe is one build for every distribution. It finds out which one it is by reading its own version resource
(`GetModuleFileNameW`, then the version-info calls, function RVA 0x257a420), caches the answer as a number (global at
RVA 0x4d547dc), and asks for it through small tests: RVA 0x132b50 is "number == 2", RVA 0x132c10 is "number == 7".

The config path getter (RVA 0x1be03d0, called through a vtable) builds `<My Games folder>/<name>` where `<name>` is
the configured file name (`CONFIGURATION_NAME` + `_Config.ini`, built at RVA 0x11e1110: `poe2_production_Config.ini`):

| Distribution | Test | File name |
|---|---|---|
| 2: Taiwan (string `garena_tw_`, 10 bytes, put before the name) | 0x132b50 | `garena_tw_poe2_production_Config.ini` |
| 7: the Xbox PC app (`_XPA` put before `_Config.ini`) | 0x132c10 | `poe2_production_XPA_Config.ini` |
| any other (Steam, standalone, Kakao) | | `poe2_production_Config.ini` |

The same folder in all three branches (RVA 0x1be0220). Support from outside the exe: PoE1's Garena Taiwan client wrote
`Documents\My Games\Path of Exile\garena_tw_production_Config.ini` (a Bahamut forum thread), the same pattern. The exe
also holds `HOTCOOL_STEAM_APP_ID`: Hotcool took Taiwan over from Garena on 2024-03-01 (4Gamers), and kept the prefix.
Not found: the Taiwanese Steam app id (a separate store page exists; 2855560 is a guess, unverified).

## What the mod does

`Localization.ConfigPath` takes whichever of the three files was written last (the client played last when a PC has
more than one), Steam's when none exists; the language, the item filter option and the active build plans all read it.
The Taiwanese file with no `language=` is Traditional Chinese, that client's default (the player: "Traditional Chinese
is the default language"; not measured on that client).

To confirm on a Taiwanese install: the mod's log line `Language 'zh-TW' (game language '…',
garena_tw_poe2_production_Config.ini)`.
