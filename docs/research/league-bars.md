# The Breach bar, the Delirium bar's marks, the Ritual reroll (offline, 2026-11-30, build 0.5.5h)

Follows [patch-gaps-data.md](patch-gaps-data.md) §1, §2, §6. The exe was read as a file only (`tools/exe_reader`, scratch scripts
`h.py`, `rng.py`, `csid.py` in the session's `re-bars/` folder); nothing was run in a game. MEASURED = the code says it; LIKELY = the
code's shape says it, the meaning is inferred; UNSURE = open. **X** below is a `PlayerServerData` (an entry of ServerData +0x48, the
vector `LocalInventories.cs:61` already reads): X+0x1A0 is the area (0x51ED51 reads area level +0xC4 from it), X+0x1A8 the ServerData
the plugin calls the session (the ruleset getter 0x284BBB `48 8B 80 A8 01 00 00`, then +0x2400 + row×8).

**ClientStrings ids in code are row + 1.** 0x5174D0 loads 0x1636/0x1637 (rows 5685/5686, `RitualRewardWindowRemainingEncounters` /
`…Encounter`), 0x51D590 loads 0x163E/0x163F (rows 5693/5694, the reroll confirmation's title and text). MEASURED.

## 1. Breach bar

HUD element built by 0x4B5CC0; its listener (element +0x2C8) takes ruleset row 92 from X (0x4B63BE `48 8B 88 E0 26 00 00`) and
builds one child per encounter (0x4B6A80, art `BreachLeague/BreachActiveBar*`). Per frame 0x4B6640 calls **0x172A9E0(rules, out, i)**
and sets three child bars (+0x2C8, +0x2D0, +0x2D8) through vcall +0x3F8 (0x4B67D7 `FF 92 F8 03 00 00`), each clamped to 0..1. No text.

Read path, encounter E = `[[rules+0x190] + 8i]`, only while E+0x38 == 1 and byte E+0x20 != 0 (0x172AA0C `83 78 38 01`, 0x172AA16):

| Value | Formula | Proof |
|---|---|---|
| progress fill | `lerp(E+0, E+4, clamp(E+0xC / E+8, 0, 1)) / f32[rules+0x1A8]`; 0 when byte E+0x1C != 0 | 0x172AA49 `F3 0F 10 40 0C`, 0x172AA8B `F3 41 0F 5E 82 A8 01 00 00` |
| target fill | `E+4 / rules+0x1A8` | 0x172AAA6 |
| timer fill | `1 − E+0x10 / E+0x14` when E+0x14 > 0, else 0 | 0x172AA94 `F3 0F 10 50 14`, 0x172AAB7 `F3 0F 10 40 10` |
| **time left, s** | `f32 E+0x10`; −dt each frame while ≥ 0, frozen while byte area+0x890 != 0; E+0x14 = its full length | update 0x172A6EF/0x172A6FD `F3 0F 11 40 10` |

- rules+0x1A8 is a float from the packet (0x172AD4F `41 89 8F A8 01 00 00`), the bar's 100 %: read it, do not assume 100. MEASURED.
- Each packet (0x172AC08): E+0 = the size reached, E+4 = new target, E+8 = pkt8 − pktC, E+0xC = 0, E+0x10 / E+0x14 / E+0x18 /
  E+0x1C straight from the packet (0x172ADE4…0x172AE02); the first packet copies 32 bytes raw (0x172AE13). So time added by a kill =
  the jump of E+0x10 at a packet. MEASURED; that E+0x10 is "time before collapse" is LIKELY (a dt countdown drawn as a bar).
- E+0xC advances `dt × (1 + i32 E+0x18 / 100)`, clamped to E+8 (0x172A737 `F3 0F 58 40 0C`). MEASURED.
- **Stabilised = state 2**: the child hides (visible only for state 1, 0x4B6C75 `83 F8 01`) and 0x4B6DF5 `BA 0B 24 00 00` shows row 9226
  `BrequelBreachEnragedNotification` = "Breach Stabilised" with sound `BreachSucceed`; state 3 → 0x4B6D51 `BA 0D 24 00 00`, row 9228
  "Unstable Breach Collapsed", sound `BreachFail`. MEASURED. Which art each of the three bars uses: UNSURE.

## 2. Delirium bar (0x3B74E0)

- Fill, player marker, paused: as [evidence/delirium-fog-port.md](evidence/delirium-fog-port.md) §3, already `FogReader`. MEASURED.
- **No time text.** The bar's only text is `trunc(front/most × 100)` + L"%" (0x3B8804 `F3 44 0F 59 2D 47 AF 26 03`, ×100.0; suffix at
  0x2FBA5A8), drawn only on the row-42 path (0x3B8797 `80 BD 30 04 00 00 00`). Time left must be derived: pause seconds R+0x88; the
  rear reaching the player = solve `FogMath.Rear` for the player's depth. LIKELY.
- **Marks at set depths: X+0x8540**, a vector of 16-byte entries `{u32 id, u32 type, i32 depth, u8 seen}`; **X+0x8598** a sorted u32
  vector of taken ids. Each drawn at `left + depth / most × width − icon/2` (0x3B84AC `66 0F 6E 77 08`, 0x3B84B4 `F3 41 0F 5E F4`); icon
  by type from a map at widget+0x240 (0x3B82FB); not taken and not seen → `DeliriumProgressBarIconUnknown` (0x3B841E). Filled by
  0x2125A30 from the packets of rows 40/41/42 (calls 0x180425F, 0x1804F2D, 0x180D53F); entries parsed by 0x1F67320 (id 0x1F675DD,
  type byte 0x1F67648, depth 0x1F67619 `89 42 08`, seen 0x1F67641 `88 4A 0C`). MEASURED. The depths come from the server; a mark's
  distance = its depth − the player's `FogReader` depth, in path cells. LIKELY.
- A mark turning seen plays `DeliriumSpecialEvent` (0x3B89D0, 0x3B8A14 `41 80 78 0C 00`); each type-7 mark that becomes taken raises
  the `DeliriumProgressBarBgEmpowered{1..3}` art (widget+0x33C). MEASURED; what type 7 (or any type) is: UNSURE.

## 3. Ritual reward window's reroll

W = the window; X = W+0x3C8; **R = X+0x85D0** (0x51EF91 `4C 8B B1 D0 85 00 00`), 0x28 bytes (copy 0x2129BA0): **+0x18 u32 tribute**
(packet 0x21190E6 `89 41 18`), **+0x20 i8 rerolls used**, +0x21 u8. Stats are the area's (X+0x1A0 +0x130, getter 0x23CA990; key =
Stats row + 1). Button update 0x51EF60, gated by 0x21259A0(X):

- total = `1 + map_ritual_additional_reward_rerolls` (13169), or `2 × that + 2` with `map_ritual_unlimited_reward_rerolls` (21548),
  plus `map_ritual_bonus_rerolls` (25250) (0x51F02C…0x51F07A). **Rerolls remaining = total − used**, written as a bare number into
  the label W+0x368 (0x51F17B `2B E8`, int→text 0x255C60); "0" when R is null. No ClientStrings key. MEASURED.
- **Free** = `used < map_ritual_number_of_free_rerolls (14794) + bonus (25250)` → cost 0; else cost = `trunc(row+0x34 × (1 +
  max(map_ritual_rewards_reroll_cost_+%_final (13228), −90) / 100))`, row by area level (0x50D9D0). MEASURED.
- Enabled = `used < total && !map_ritual_cannot_reroll_rewards (25230) && tribute ≥ cost`. **Pulse = button (W+0x358) byte +0x2D5 = 1**
  when enabled (button +0x3FA == 0) and cost == 0 (0x51F153 `C6 80 D5 02 00 00 01`). MEASURED.
- Tooltip (0x51ECA0, on W+0x360): row 9247 `RitualRewardWindowCannotRerollPopup` if cannot-reroll, else row 5881 `…MultiRerollPopup`
  if additional or unlimited, else row 5691 `…RerollPopup`, `{0}` = the cost: a free reroll reads "Cost: 0 Tribute". MEASURED.

## Signatures (all pass `signatures.py check` on 0.5.5h; target `report` until a plugin field exists)

```
Breach.Countdown	report	0x10	1	F3 0F 10 40 ^ ?? F3 0F 5E C2 F3 0F 5C D8	75 ?? F3 0F 10 40 ^ ?? 0F 2F C6 72 ?? F3 0F 5C C7
Breach.CountdownTotal	report	0x14	1	F3 0F 10 50 ^ ?? 0F 2F D1 F3 0F 11 44 24	0F B6 45 ?? F3 0F 11 4B ^ ?? F3 0F 11 43 ?? 89 7B
Breach.Most	report	0x1a8	4	F3 41 0F 5E 82 ^ ?? ?? ?? ?? F3 0F 10 50 ?? 0F 2F D1	41 89 8F ^ ?? ?? ?? ?? 49 83 41 ?? ?? 44 0F B6 5B ?? 45 84 DB
Breach.Speed	report	0x18	1	66 0F 6E 40 ^ ?? 4C 8D 40 ?? 0F 5B C0 48 8D 94 24	89 43 ^ ?? 0F B6 45 ?? F3 0F 11 4B ?? F3 0F 11 43
Breach.Held	report	0x1c	1	80 78 ^ ?? ?? 0F 57 C9 F3 0F 10 1D ?? ?? ?? ?? 74 ?? 0F 57 C0	88 43 ^ ?? EB ?? 0F 10 45 ?? C6 43 ?? ?? 0F 10 4D ?? 0F 11 03
Fog.Marks	report	0x8540	4	4C 8B 8F ^ ?? ?? ?? ?? 4D 3B CB 0F 84 ?? ?? ?? ?? 41 83 79 ?? ?? 0F 85	4D 8B 80 ^ ?? ?? ?? ?? 4C 3B C1 74 ?? 66 66 0F 1F 84 00 ?? ?? 00 00	49 8D BF ^ ?? ?? ?? ?? 49 3B FC 0F 84 ?? ?? ?? ?? 49 8B 14 24
Fog.MarksTaken	report	0x8598	4	4C 8B 87 ^ ?? ?? ?? ?? 49 2B C8 48 C1 F9 ?? 48 85 C9	49 8D 8F ^ ?? ?? ?? ?? 48 8B 6C 24 ?? 48 83 C4 ?? 41 5F
Fog.MarkDepth	report	0x8	1	66 0F 6E 77 ^ ?? 0F 5B F6 F3 41 0F 5E F4	89 42 ^ ?? 4C 8B 43 ?? 49 83 C0 ?? 4C 89 43 ?? 48 8B 4B
Fog.MarkSeen	report	0xc	1	41 80 78 ^ ?? ?? 0F 44 D0 49 83 C0 ?? 4C 3B C1	80 7F ^ ?? ?? 74 ?? 48 83 C0 ?? EB ?? 49 8D 86 ?? ?? ?? ?? 48 3B D0
Ritual.State	report	0x85d0	4	4C 8B B1 ^ ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B 8E ?? ?? ?? ?? 0F 57 C0 0F B6 D8	48 8B 98 ^ ?? ?? ?? ?? 48 8B 88 ?? ?? ?? ?? 48 81 C1 ?? ?? ?? ?? BA ?? ?? ?? ?? E8 ?? ?? ?? ?? 44 8B E0	49 8B 8E ^ ?? ?? ?? ?? 8B 46 ?? 89 41 ?? 49 8B 8E ?? ?? ?? ?? E8 ?? ?? ?? ?? E9
Ritual.RerollsUsed	report	0x20	1	41 0F BE 46 ^ ?? 03 EB 3B C5 7D ?? 48 8B 86	0F BE 4B ^ ?? 3B C8 7D ?? 45 33 FF EB ?? 48 8B 86
Ritual.Tribute	report	0x18	1	41 39 5E ^ ?? 72 ?? 33 D2 EB ?? B2 ?? 48 8B C8 41 FF D0	89 41 ^ ?? 49 8B 8E ?? ?? ?? ?? E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 8D 56 ?? 48 8D 8D
```

The existing `Breach.*` and `Fog.*` lines still pass on 0.5.5h. The button's +0x2D5 has one function only (0x51EF60), so no line.

## Still UNSURE

- That Breach E+0x10 is the collapse timer the patch note means (one live look: log E+0x10/+0x14 across kills next to the bar).
- What E+0x1C (hides the progress fill) and R+0x21 mean; the check 0x21259A0 (hash 0xBD0B7D78 on X+0x188) that gates the reroll button.
- Which mark type is which reward or shard (type 7 empowers; default 9); where the widget's type→icon map is filled.
- That W+0x3C8 and the Delirium widget's +0x228 are the local player's entry of ServerData +0x48 (the first one, in solo play).
