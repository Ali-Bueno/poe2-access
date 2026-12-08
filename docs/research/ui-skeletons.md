# UI skeletons: the structure of each panel, read out of the exe

Static study of `PathOfExileSteam.exe` read as a data file (no process attached), 2026-12-08, builds 25244054 to 26744644
(0.5.5). The question: on 1.0's patch day the exe is on disk twelve hours before the servers open; can it say, per UI panel,
which named controls the panel builds, in which order and nested how, so new and changed screens are known before anyone
logs in? Tool: `tools/exe_reader/uiskeleton.py`, run as `uinames.py skeleton` and `skeleton-diff`
([tools](../../tools/README.md#uinamespy--which-ui-names-a-patch-changed), [patch day](../patch-day.md), 1.0 window step 5).

**Answer:** partly, and usefully. Every control name the live dumps of 12 screens show (133 of 133 screen-specific names) is
a string in the exe, so nothing is invisible to it; the panel that holds a screen is found and its names come in the
screen's order (88% of name pairs); one panel gives two thirds right and half of the screen, and the few panels that cover
a screen give 82% of its names. A new screen shows up as a new panel (the Archon of Corruption, 0.5.5f).

## How the exe builds its UI

- Panels are classes without RTTI: the vtables have no complete object locator, so classes have no names. The only class
  names are those of lambdas, whose RTTI `std::function` keeps for `target_type` (`.?AV<lambda_4>@?CM@??OnPostControllerEvent@
  ActionBindingDisplay@Gamepad@InGame@Controls@UI@@...`): 644 functions are named this way (the function that builds the
  `std::function`; namespaces `InGame`, `PreGame`, `Standard`, `ItemControls`). 518 more lambdas are the control factory
  `Detail::Register<Class>`, not panels.
- A constructor stores its vtable in `this` (`lea rax, [rip+vtable]; mov [rsi], rax`): 725 classes are found so, with their
  constructors and virtual methods.
- Only 127 `.ui` files exist (`builds/26744644/files`); most panels are built in code. Their control names are UTF-16
  literals used four ways:
  - named by the code: `elem->name.assign(L"inventory_grid_art_frame")`, the name string at element+0x98 (the offset is
    measured per exe: the commonest object offset a layout name is written to, 562 of the uses);
  - looked up in a loaded `.ui`: a string view on the stack passed to a find-child call whose result is stored
    (`escape_menu_inner`, `buttons_layout`);
  - passed to a panel's own helper (`exit_to_login` ... `trade_market_button` each to the escape menu's add-button
    function);
  - compared inline with an element's name (an unrolled `cmp ax, [r10]` loop), always followed by the assign.
- Text is set by `Loaders::ClientStringsValues::ClientStrings`, an enum (the lambdas' template arguments say so): an
  integer, not a name. Some calls do look ids up by string; of the CamelCase ids passed to lookups with many distinct ids,
  only some callees take ClientStrings ids (195 of 195, 120 of 121, 100 of 102 for three of them), others take buff, sound,
  city-weighting or panel ids. The exe cannot tell them apart; with the build's `files/` snapshot beside the exe the tool
  marks a lookup `text` when 80% of its ids are ClientStrings rows (10 callees on 0.5.5), else `id`.

## What a skeleton holds

Per function that uses UI names (4,223 functions on 0.5.5; .pdata chained parts folded into their function): each name in
code order, the call its value reaches (followed through registers, stack slots and 16-byte copies of a string view, up to
three calls through string helpers) and that call's role, and the calls to other UI functions. Roles come from what each
callee is passed across the whole exe, never from addresses: `load-ui` (mostly `.ui` paths), `texture` (mostly Art paths),
`find-child` (layout names, result stored), `child` (layout names otherwise), `set-name` (written into element+0x98),
`id`/`text` (many distinct CamelCase ids), `style` (few ids reused: fonts `NormalSC`, colours, sizes, UI sounds), `string`
(constructors and assigns, followed through), `compare`.

A panel is a class (its constructors, its virtual methods that use names, the UI functions they call two levels down) or a
function that loads a `.ui` file, is named by RTTI, or holds 4+ control names; functions reached by more than six panels
are helpers and left out (12), and functions reached only deeper or through a virtual call join their callers' panel. A
call to another panel's constructor is a sub-panel; `skeleton.md` also says which panels build each one. Groups with no UI
evidence (no `.ui`, texture, find/set name, id lookup or named method: the particle and material parameter parsers that
also use snake_case names) are dropped. On 0.5.5: 810 panels, 21-30 s per exe.

## Measured against the live dumps of 0.5.5

Dumps: `builds/26744644/live/<screen>.txt`, recorded 2026-12-08. A screen's names are the identifiers of its dump minus
those of the two HUD dumps and minus the navigation bar's (names in more than five of the twelve screens). The main panel
is the one with most of them; the cover is up to six panels taken greedily, each adding two names. Precision counts a
panel's control names that the screen's dump shows; it is a floor, as the dumps hold visible elements only (the escape
menu's `tw_forum`, `exit_to_login`, `challenges_panel_button` exist but were hidden).

| Screen | Names | Main panel: precision | recall | Cover: panels | precision | recall |
|---|---|---|---|---|---|---|
| escape menu | 10 | 10/16 | 10/10 | 1 | 10/16 | 10/10 |
| inventory | 3 | 2/2 | 2/3 | 1 | 2/2 | 2/3 |
| stash | 18 | 5/9 | 5/18 | 6 | 17/24 | 17/18 |
| vendor | 17 | 5/9 | 5/17 | 5 | 16/32 | 16/17 |
| passive tree | 7 | 3/6 | 3/7 | 2 | 5/8 | 5/7 |
| NPC dialogue | 3 | 1/1 | 1/3 | 0 | - | 0/3 |
| options | 13 | 6/9 | 5/13 | 4 | 29/50 | 13/13 |
| character | 6 | 2/2 | 2/6 | 1 | 2/2 | 2/6 |
| skills and gems | 16 | 11/13 | 11/16 | 2 | 13/15 | 13/16 |
| quests (act map) | 18 | 9/14 | 9/18 | 3 | 14/21 | 14/18 |
| cosmetics | 10 | 4/4 | 4/10 | 4 | 10/42 | 10/10 |
| bind screen | 12 | 4/9 | 3/12 | 3 | 8/14 | 7/12 |
| **all** | **133** | **62/94 (66%)** | **60/133 (45%)** | | **126/226 (56%)** | **109/133 (82%)** |

Order: of the names a main panel shares with its dump, 107 of 122 pairs (88%) are in the same order in code and in the tree
(the longest common order holds 39 of 45 names). The escape menu is the exception: its buttons are made in one order and
laid out in another (`resume_game` is made fourth and shown first).

Missed names are of three kinds: generic names made by a shared helper (`tier_label`, `toggle_button`, `progress_frame_bg`,
which belong to every list), names in a function reached only through a virtual call or a lambda (`bind_management_display`,
`name_label_panel`), and names of a different panel than the one picked (`ActButton`).

## Across patches

`skeleton-diff` pairs panels by their names (a name in one panel of each exe weighs most; twins are told apart by their
names' order and their sub-panels) and lists new panels with their full skeleton, gone ones, and per changed panel the names
added, removed and moved and the sub-panels added and removed. About a minute per pair. On the archived builds (the hotfixes give nothing, as `uinames.py diff` gives 0 names; before
twins were told apart, two window frames swapping their title bar read as two changed panels):

| Pair | New | Gone | Changed |
|---|---|---|---|
| 25244054 -> 25740136 | 0 | 0 | 1 (login screen: `TextureQualityHigh`, `TextureQualityLow`) |
| 25740136 -> 26261440 | 0 | 0 | 1 (`gamepad_panel_mode` named) |
| 26261440 -> 26473991 (0.5.5f) | 3 | 0 | 1 |
| 26473991 -> 26476662 | 0 | 0 | 0 |
| 26476662 -> 26579160 | 0 | 0 | 0 |
| 26579160 -> 26744644 | 0 | 0 | 0 |
| 25244054 -> 26744644 | 3 | 0 | 3 (the three above) |

The 0.5.5f patch's new panels: the Archon of Corruption screen, a class (constructor, vtable) drawn from textures alone:
`ArchonOfCorruptionBg`, an info icon, four yellow dividers (one helper called four times), a drop panel box, a portal icon and
a refresh icon, a title bar sub-panel and the `FourPanelOpen`/`FourPanelClose` sounds, with no control name; the Archon of
Ash's leaderboard and exit-maze button; and `WorldMapEndgamePage::CreateBlockUIElements` reading the corruption city
weightings. The changed panel is the endgame map pin (`PlayerSubmittedHideoutMod`, `CorruptionNexus`, `DeadlyMapBoss`
added): the hideout submission.

## What the static view cannot give

- Controls made from data or by index without a name: list entries, grid cells, tabs (`entry_label`, `stack_count_label`
  come from shared helpers; the stash's tabs from the stash data). Most elements of every dump have no name at all.
- Texts: set from the ClientStrings enum by number. The enum's order would map them to `clientstrings.datc64` rows, not
  tried.
- Panels built only from textures (the Archon screen) have a skeleton but no control name for a reader to find; their
  structure must be read from the live tree.
- Which panel a screen is: a screen is several panels (the stash is the stash panel, the bag, the tab strip, the
  navigation bar), picked here by the dump's names; on a new screen the new panels and their sub-panels say it.
- Panels a constructor reaches only through a virtual call or a `std::function` are separate panels with no link; the
  `called from` line is then empty.
- Order is code order, which is creation order and usually the tree's, not always the layout's.
