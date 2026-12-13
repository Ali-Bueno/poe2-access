# Panels on a world object's label

Some objects open their window on their own label in the world, not as a panel of the HUD. In 1.0 the Valley of the
Titans' Medallion (`Metadata/Terrain/Gallows/Act2/2_6/Objects/MedallionUI`, the reward of "Promesas antiguas") is one:
pressing A on it showed two choices and the mod said nothing (owner, 2026-12-13). The strongbox's currency row is
another ([strongbox-currency.md](strongbox-currency.md) §4c), but there the game moves its focus onto the row.

## Where it lives (dump 2026-12-13 17:27:48, `evidence/world-panels-2026-12-13/`)

- `world_ui_layer_parent` is a child of the in-game layer container (child 15 in that dump). The screen watcher skips
  every layer whose name starts with `world_` (`ScreenWatcher.IgnoredControlPrefixes`): it also holds the objects' and
  NPCs' name labels.
- Under it: group → label holder → label root, named by the object's file (`Metadata/…`), its text the object's name
  ("Medallón"). The opened panel is the label root's child 0 (`background_frame`, `entry_icon_container`), with five
  children: the right half and the left half (each a check box: `FourCheckBoxPress.ogg`, interactive flag), the text
  beside each half, and a legend bar (two `entry_label` captions, "Seleccionar" and "Cerrar", each beside its glyph in
  `entry_icon`).
- The texts carry keyword markup (`[Charm|viales]`); the element's display text is plain. Both halves give
  "+1 espacio para viales"; one adds 30% charm charges gained, the other 30% charm effect duration.

## How the choice shows

- The UI manager's focus slots stay empty while the panel is open and the player moves (focus slot trace in research
  mode, 17:30, D-pad and stick): the game gives the panel no focus.
- The check box byte at `GameLayout.Element.CheckBoxStateOffset` (+0x612) moves between the halves with each press,
  one half checked at a time (read-only probe, `checkbox-probe-173138.txt`). The checked half is the player's cursor;
  Seleccionar confirms it.

## How the mod reads it

- `UiSemantics.WorldChoice` (called by `FocusTracker` only while the game focuses nothing in game): every 300 ms the
  labels are searched for a shown child holding two or more check boxes under one parent; once found, only that panel
  is read until it closes. The checked box stands in for the focus.
- `DescribeWorldChoice`: the box is a list item; its text is the text block nearest to it (`WorldChoices.Captions`),
  choices in reading order (`WorldChoices.ReadingOrder`), the lines every choice shares said last
  (`WorldChoices.DifferenceFirst`); the context is the label's name and the legend is said once as shortcuts.
- A label panel with controls that is not a choice panel, shown 1.5 s with nothing focused, is written to
  `debug/ui-findings.log` as `UnreadObjectPanel` with its texts and surroundings, so the next one is found by the mod.
- Heard live 2026-12-13 17:44: "Duración del efecto de los viales aumentada un 30%. +1 espacio para viales, 2 de 2",
  "Seleccionar, A. Cerrar, B", and each move the other half.
