# Microtransaction shop (2026-10-29, 0.5.5e)

UI dumps of the shop opened from the game menu ("Tienda de microtransacciones"), yarkey with 300 points.

## Where it is
- A panel of the inventory panel root: `panels_parent` > (unnamed, `eshop_message_box`) > `EshopMainPage`
  (`GameLayout.InGameUi.ShopPageName`, `UiSemantics.ShopPage`). Top bar: `topbar_username`, `player_mtx_points_label`
  ("300", read on opening), tab title `label_tab_title` ("Destacados", "Ofertas especiales", "Tienda", "Hermandad"…).
- The game focuses nothing in it (in-game focus M+0x748 stays null): the chosen card shows a child the others hide.
  `FocusTracker` looks for those markers under the shop page only (`InGameHighlightRoot`), searched again every 300 ms
  while none shows (tabs and scrolled entries are rebuilt).

## Cards and their markers
| Page | Card | Marker (visible on the chosen one) | Texts |
|---|---|---|---|
| Featured (first tab) | `item_slot` > `item` | `highlight_picture` (moves between items) | none: a downloaded image, `…/ShopImages/public_news_2026-09-21_CotABox_small.png` |
| Special offers | unnamed card with `name_label` | its last child, unnamed, card-sized | `tips_label`, `count_label` "173/173", `name_label` "Novedades" |
| Shop categories | `eshop_category_item` > `item_frame` | `highlight_rect` | `count_label` "27/27", `name_label` "Pestañas de alijo" |
| Items of a category | `EShopItemEntry` (has the interactive bit, click sound SelectMicroPress) | `highlight` | `name_label`, `price_label` (points) under `buy_button` > `price_bar`, `new_flag_label` "¡NUEVO!", "x14", "¡Ahorras 435 puntos!" |

- Grid: each card in its own cell, cells in rows of three, rows in one list (58 rows for 173 items; the last row's
  spare cell holds no shown card). The position counts shown cards in earlier rows (`ShopEntryPosition`).
- Featured banners are named from the image file (`CardText.ShopImageTitle`): date prefix, size suffix, "client",
  "shop", "assets", "Thumb" and "PoE2" dropped, camel case split ("Early Access Supporter Packs", "Cot A Box" for
  Curse of the Allflame). A on one opens the category it advertises, read as usual.
- Hint bar: "Seleccionar, A" on categories, "Comprar, A. Añadir a la lista de deseados, mantener X" on items; A on an
  item opens its page (below), it does not buy yet.
- A card's other lines: `owned_label` "- Ya lo tienes -" (said without the dashes), `variant_count_label` "x3" on an
  item sold in variants (said "3 variantes"), `ShopPurchase.CardLine`. An owned card's hint is "Equipar cosmético [X]"
  whether or not it is equipped; the card draws no equipped mark.
- Cards of the list scrolled into view are not read when they appear (their "¡NUEVO!" flags came 200 ms later and were
  said alone): `UiSemantics.InAnotherShopCard` leaves out what appears in another card than the chosen one.
- The items' list root (`items_root`) holds the font name "Fontin" where panels keep their title; it was said before
  the first item. `UiSemantics.TitleAt` leaves out font faces.

## The item page and the purchase (2026-11-10, 0.5.5e)

The owner bought "Mascota Perro fantasma" (150 of 300 points) with the dev mod running; the tree was read from memory
with the mod's own element fields (children +0x10, flags +0x168, name +0x98, text +0x490), no new field.

- Where: `EshopMainPage` > `subpage_area` > `AllItems` > `EShopDetailPage` > `bottom_page` > `item_info_frame`
  (`GameLayout.InGameUi.ShopItemPageName`), which shows one of `single_page`, `bundle_page`, `variants_page`; all three
  hold the same parts. Only `single_page` was seen shown.
- Parts of the shown page, under `background`: `introduce_panel_top` (`new_banner_label` "¡NUEVO!", `discount_frame`
  with `discount_label` + `off_label` "de descuento", `introduction_title` the item's name, `introduction_desc` its
  text, buttons `more_info_btn` and `item_probabilities_btn`); `detail_seperate_line_top` (the item's card
  `single_item_entry`, built like a list card) > `detail_seperate_line_bottom` > the buy button.
- Buy button `buy_button_bottom` (game focus, role button): `price_frame` > `detail_gold_button_frame_text` "150"
  beside a coin, `origin_price_label` (struck through, hidden without a discount), `confirm_tip`,
  `requires_points_tip` (seen hidden only: its words are unknown) and, as its child, the button below it,
  `equip_button_bottom` "equipar" — so the button's texts read together said "…, equipar".
- Buying: A on the button changes it in place, no dialog: the caption becomes "Confirmar" and `confirm_tip` shows
  "Confirma tu compra de 150 puntos"; A again buys, B closes the page. Then the caption is the price again, both cards
  show "- Ya lo tienes -", a line "Compra exitosa" appears and the points label goes 300 → 150.
- Equip button: A says "Mascota Perro fantasma equipado." (a line on the page); again, "Ya lo tienes equipado".
- The points: `EshopMainPage` > `bar_area` > `topbar_right` > `gold_icon` > `player_mtx_points_label`. It is filled in
  0.6 s after the shop opens and is a bare number, which the screen news leave out: `ShopBalanceWatch` says it when
  shown and when it changes (`ScreenNarrator.CheckShopBalance`), once it has shown for 600 ms: said at once, the first
  card's line cut it 14 to 160 ms in (2026-11-10; now "Exile Con Packs Full Release, destacado, 1 de 5", then "Tienes 150
  puntos").
- What is said (`UiSemantics.ShopBuyButtonOf`, pure `ShopPurchase.Button`): "Comprar Mascota Perro fantasma, 150
  puntos, tienes 300 puntos, botón"; pressed, "Confirmar, Confirma tu compra de 150 puntos, Mascota Perro fantasma,
  tienes 300 puntos, botón". The page's title is the context of its controls and its text and flags are said on entering
  it (`ShopItemPageOf`).
- Fixed 2026-11-10 (heard live, 150 points): a category opens on its first card alone ("Mascota Perro fantasma, 150
  puntos, ¡NUEVO!, Ya lo tienes, botón, 1 de 23") — texts inside any card but the chosen one are never the page's news
  (`UiSemantics.InAnotherShopCard`, applied to every change while the shop shows); the item page says its title first
  ("Mascota Esfinge gigante momificada. Este gato colosal… ¡NUEVO! Comprar Mascota Esfinge gigante momificada, 150
  puntos, tienes 150 puntos, botón"). The shop's pages have no panel title: judged there, the title search adopted a
  child's name ("background", "highlight") as the context and moved the title offset for the session, so `PanelTitle`
  answers nothing under `EshopMainPage`.
- A single item's page holds three controls, top to bottom: "más información", the buy button, and "equipar" on an owned
  item; the D-pad reaches nothing else, so the page's own card was not reached with the pad. While a page is open the
  chosen card is looked for under its frame only (`ShopHighlightRoot`: `subpage_area` > the tab's subpage >
  `EShopDetailPage` > `bottom_page` > `item_info_frame`), so the list's card under it is no longer read; the page's own
  card (`single_item_entry`) reads as a list card would. Not heard: no way was found to put the cursor on it.
- Open: a bundle's and a variant's page, a discount and the too-few-points line were never shown.

## The guild tab (2026-11-10)

"Hermandad", without a guild (UI dump, 90 visible nodes): `subpage_area` > `Guild` > `subpage_root` > `guild_home_page` >
`no_guild_tips` with the line `tips_str` "No formas parte de una hermandad" and one button, `create_button` "crear
hermandad", which holds the game's focus and its `highlight`. Nothing else can be reached, so the D-pad does nothing and
the mod, having read the page ("Hermandad. Crear hermandad, botón. No formas parte de una hermandad"), stayed silent: the
owner took it for a page that was not read. A D-pad press that moves nothing now says the control again (`BlockedMove`,
every menu). The bar adds the guild's points under the account's, `topbar_right_guild` > `gold_icon_guild` >
`player_guild_points_label` "0" (another name than the account's label). Hints: "Seleccionar [A]", "Cerrar [B]",
"Filtrar/buscar [L3]" (screenshot). What A on the button opens was not entered.

Since 2026-11-10 (heard live): "Hermandad. Crear hermandad, botón. No formas parte de una hermandad", then "Puntos de la
hermandad: 0" (a second `ShopBalanceWatch`, which waits 600 ms so the tab's line does not cut it), then the whole hint bar
("Seleccionar, A. Cerrar, B. Filtrar/buscar, clic del stick izquierdo"): each tab of the shop says its actions on
entering, though the bar showed the same before (`ScreenNarrator.SayShopPageActions`). A D-pad press there says "Crear
hermandad, botón" again, once a press, also when held.

## A guild member's tab, the Points tab and the Packages tab (2026-12-12, 1.0)

Visible-only UI dumps taken while the owner stood on each page (`debug/ui-tree-shop-*.txt` of the play copy, not kept);
none of these pages moves the game's focus, each shows its chosen card by a picture shown on that card only.

- **Guild tab, in a guild:** `guild_home_page` > `items_root` > six `button` tiles, each `hover`, `select` (both shown on
  the chosen tile only, compared before and after a D-pad move), `item_name` and `item_num`: "Enviar" over "Puntos de
  hermandad" (the first tile, which sends guild points: no separate page), then "Pestañas de alijo para hermandad" "16",
  "Áreas de guarida" "12", "Aspectos de utilidad" "15", "Decoraciones para guarida" "2", "Funciones de hermandad" "2".
  The mod read the page and never the tiles, so a move said nothing. Now `select` beside `hover` is a marker
  (`FocusTracker.IsNamedMarker`) and the tile reads "Enviar, Puntos de hermandad, botón, 1 de 6" (`UiSemantics.ShopTileOf`).
- **Points tab** (`Points`, real-money point packs): a list of unnamed cards, each a content child ("50", "Puntos", then
  "$5,00 " and "USD" in a pair) and an unnamed frame, its last child, shown on the chosen card only; three cards (50, 100,
  200 points). The mod said "Puntos" and the hints. Now "50 Puntos, $5,00 USD, 1 de 3" (`ShopPointsCardOf`,
  `CardText.PointsOffer`, frames added by `FocusTracker.AddPointsCardFrames`). Heard live the same day.
- **Packages tab** (`Packs` > `pack_series_page`, "Selecciona una serie"): five `pack_set_entry` buttons, each only a
  `series_image` and an `entry_frame`; the series' name is in the picture alone. Its texture, read through the alternate
  texture pointer (element +0x238; +0x240 holds floats there), is the downloaded file
  `%LOCALAPPDATA%/Path of Exile 2/PaymentPackage/es_ES/poe2fullrelease_thumb_poe2.png` (memory reads 2026-12-12); the
  folder holds `<series>_thumb`, `<pack>_title` and `<pack>_bg` per pack and the Points tab's `5dollarpack`… The mod said
  "Vacío, botón" (no text). A opens `pack_set_list` > `EShopPacksDisplayPage`: a title text ("Lanzamiento completo de
  Path of Exile 2"), and five unnamed slots of `img_container` > `img` (`archonofrebirthpack_title_poe2.png`),
  `price_container` > `price_label` ("$60,00" to "$480,00"), `cover_img`, `cover_img_hover` (shown on the chosen pack
  only) and `click_btn`; RB changes series. The stems are one lower-case run, cut by `PackImageName` into the phrases of
  the English cosmetic names (`catalog/cosmetic-art.json`), which hold every pack word: all 25 pictures of the folder came
  out right ("Return of the Ancients Bloodreaver", "Curse of the Allflame Remidus", "Archon of Rebirth Pack", "Full
  Release"). Heard on the mod's restart: "Archon of Rebirth Pack, $60,00, 1 de 5".

The same session, outside the shop: the Challenges panel's **Logros** tab cards (`achievement_card`) hold `progress_label`
"0/1" as a child and their title and goal four and five levels down, so only "0/1, botón, 1 de 3" was said, three cards
to a row; a counter alone is no name (`UiSemantics.DeepCardText`), and cards count across the grid's rows
(`UiSemantics.GridPlace`), whose rows scrolled into view are no news (`InSiblingRow`). The Social panel's guild page has a
nameless combo box "Líder primero" (the member order), which was named from its arrow's picture "optionsbutton"; a combo
box showing its value takes no name from its picture now.
